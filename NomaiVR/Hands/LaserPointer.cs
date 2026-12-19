using NomaiVR.Helpers;
using NomaiVR.Input;
using NomaiVR.ModConfig;
using NomaiVR.Tools;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Valve.VR;
using static InputConsts;

namespace NomaiVR.Hands
{
    internal class LaserPointer : NomaiVRModule<LaserPointer.Behaviour, LaserPointer.Behaviour.Patch>
    {
        private static readonly int color = Shader.PropertyToID("_Color");
        private static readonly Shader brightShader = Shader.Find("Unlit/Color");
        private static readonly Shader fadedShader = Shader.Find("Legacy Shaders/Particles/Alpha Blended Premultiply");
        private static readonly Color brightColor = new Color(0.8f, 0.8f, 0.8f);
        protected override bool IsPersistent => false;
        protected override OWScene[] Scenes => AllScenes;

        public class Behaviour : MonoBehaviour
        {
            public static Transform Laser;
            public static Transform OffHandLaser;
            public static Transform MovementLaser;

            private static FirstPersonManipulator manipulator;
            private LineRenderer lineRenderer;
            private const float gameLineLength = 0.5f;
            private const float menuLineLength = 3f;
            private bool rightMainHand;
            private OWMenuInputModule inputModule;
            private DialogueBoxVer2 dialogueBox;
            private PointerModelExposed fakePointer;
            private Camera cachedMainCamera;
            private Material cachedLineMaterial;
            private float lastLineLength = -1f;
            private bool? lastLineBright;
            private int uiLayerMask;

            internal void Start()
            {
                uiLayerMask = LayerMask.GetMask("UI");
                cachedMainCamera = CameraHelper.GetPlayerMainCamera();
                SetUpLaserObject();
                SetUpOffHandLaser();
                ToDominantHand();
                SetUpLineRenderer();
                UpdateLineAppearance();

                if (!SceneHelper.IsInCreditsScene())
                {
                    CreateUIColliders();
                }

                if (SceneHelper.IsInGame())
                {
                    SetUpFirstPersonManipulator();
                    dialogueBox = FindObjectOfType<DialogueBoxVer2>();
                }

                ModSettings.OnConfigChange += ToDominantHand;
                VRToolSwapper.Equipped += OnToolEquipped;
                VRToolSwapper.UnEquipped += ToDominantHand;
                //FIXME: Change movement to movement hand
                //ControllerInput.Behaviour.BindingsChanged += UpdateMovementLaser;

                fakePointer = new PointerModelExposed(new ExtendedPointerEventData(EventSystem.current));
                inputModule = FindObjectOfType<OWMenuInputModule>();
            }

            internal void OnDestroy()
            {
                ModSettings.OnConfigChange -= ToDominantHand;
                VRToolSwapper.Equipped -= OnToolEquipped;
                VRToolSwapper.UnEquipped -= ToDominantHand;
                //ControllerInput.Behaviour.BindingsChanged -= UpdateMovementLaser;
            }

            internal void Update()
            {
                UpdateLineVisibility();
                UpdateLineAppearance();

                var raycast = DoUIRaycast(menuLineLength);

                if (raycast.transform != null)
                {
                    SetLineLength(raycast.distance);

                    //Dialogue handling
                    var dialogueOption = raycast.transform.GetComponent<DialogueOptionUI>();
                    if (dialogueOption != null)
                    {
                        HandleDialogueOptionHit(dialogueOption);
                    }

                    //Send fake events
                    if (cachedMainCamera == null)
                    {
                        cachedMainCamera = CameraHelper.GetActiveMainCamera();
                    }
                    if (cachedMainCamera != null)
                    {
                        fakePointer.screenPosition = cachedMainCamera.WorldToScreenPoint(raycast.point);
                        fakePointer.leftButton.isPressed = SteamVR_Actions._default.UISelect.stateDown;
                        fakePointer.changedThisFrame = SteamVR_Actions._default.UISelect.stateDown;
                        inputModule.ProcessPointer(ref fakePointer);
                    }
                }
            }

            internal void LateUpdate()
            {
                Patch.EnsureCameraRestored();
            }

            public static bool HasFocusedInteractible()
            {
                return manipulator && manipulator.HasFocusedInteractible();
            }

            private void HandleDialogueOptionHit(DialogueOptionUI dialogueOption)
            {
                if (dialogueBox == null || dialogueBox._revealingOptions)
                {
                    return;
                }
                var options = dialogueBox._optionsUIElements;
                var newIndex = options.IndexOf(dialogueOption);
                if (newIndex < 0)
                {
                    return;
                }
                var selectedOption = dialogueBox.GetSelectedOption();
                if (selectedOption == newIndex)
                {
                    return;
                }
                options[selectedOption].SetSelected(false);
                dialogueBox._selectedOption = newIndex;
                dialogueOption.SetSelected(true);
            }

            private void SetUpLaserObject()
            {
                Laser = new GameObject("Laser").transform;
                Laser.gameObject.layer = LayerMask.NameToLayer("UI");
                Laser.localPosition = new Vector3(0f, -0.05f, 0.01f);
                Laser.localRotation = Quaternion.Euler(45f, 0, 0);
            }

            private static void SetUpOffHandLaser()
            {
                OffHandLaser = new GameObject("OffHandLaser").transform;
                OffHandLaser.gameObject.layer = LayerMask.NameToLayer("UI");
                OffHandLaser.localPosition = new Vector3(0f, -0.05f, 0.01f);
                OffHandLaser.localRotation = Quaternion.Euler(45f, 0, 0);
            }

            private void SetUpLineRenderer()
            {
                lineRenderer = Laser.gameObject.AddComponent<LineRenderer>();
                lineRenderer.useWorldSpace = false;
                lineRenderer.SetPositions(new[] { Vector3.zero, Vector3.zero });
                lineRenderer.startWidth = 0.005f;
                lineRenderer.endWidth = 0.001f;
                lineRenderer.endColor = new Color(1, 1, 1, 0.3f);
                lineRenderer.startColor = Color.clear;
                cachedLineMaterial = lineRenderer.material;
            }

            private void SetUpFirstPersonManipulator()
            {
                FindObjectOfType<FirstPersonManipulator>().enabled = false;
                manipulator = Laser.gameObject.AddComponent<FirstPersonManipulator>();
            }

            private void ToDominantHand() => ForceHand(HandsController.Behaviour.DominantHand);
            private void ForceHand(Transform mainHand)
            {
                rightMainHand = HandsController.Behaviour.RightHand == mainHand;
                Laser.transform.SetParent(mainHand, false);
                OffHandLaser.SetParent(rightMainHand ? HandsController.Behaviour.LeftHand : HandsController.Behaviour.RightHand, false);
                UpdateMovementLaser();
            }

            private void UpdateMovementLaser()
            {
                var rightHandLaser = rightMainHand ? Laser : OffHandLaser;
                var leftHandLaser = !rightMainHand ? Laser : OffHandLaser;
                var movementOnLeftHand = InputMap.GetActionInput(InputCommandType.MOVE_X)?.Action?.activeDevice == SteamVR_Input_Sources.LeftHand;
                MovementLaser = movementOnLeftHand ? leftHandLaser : rightHandLaser;
            }

            private void OnToolEquipped()
            {
                if (VRToolSwapper.InteractingHand != null)
                    ForceHand(VRToolSwapper.InteractingHand.transform);
                else
                    ToDominantHand();
            }

            private void SetLineLength(float length)
            {
                if (Mathf.Approximately(lastLineLength, length))
                {
                    return;
                }
                lastLineLength = length;
                lineRenderer.SetPosition(1, Vector3.forward * length);
            }

            private void UpdateLineAppearance()
            {
                var isUiMode = InputHelper.IsUIInteractionMode(true);
                SetLineLength(isUiMode ? menuLineLength : gameLineLength);

                var isBright = isUiMode || HasFocusedInteractible();
                if (lastLineBright == isBright || cachedLineMaterial == null)
                {
                    return;
                }
                lastLineBright = isBright;

                if (isBright)
                {
                    cachedLineMaterial.shader = brightShader;
                    cachedLineMaterial.SetColor(color, brightColor);
                }
                else
                {
                    cachedLineMaterial.shader = fadedShader;
                }
            }

            private void UpdateLineVisibility()
            {
                var isUsingTool = SceneHelper.IsInGame() && ToolHelper.IsUsingAnyTool(ToolGroup.Suit);
                if (lineRenderer.enabled && isUsingTool)
                {
                    lineRenderer.enabled = false;
                }
                else if (!lineRenderer.enabled && InputHelper.IsUIInteractionMode(true))
                {
                    lineRenderer.enabled = true;
                }
                else if (!isUsingTool && !InputHelper.IsUIInteractionMode(true) && lineRenderer.enabled != ModSettings.EnableHandLaser)
                {
                    lineRenderer.enabled = ModSettings.EnableHandLaser;
                }
            }

            public RaycastHit DoUIRaycast(float distance)
            {
                if (!InputHelper.IsUIInteractionMode(true) || LoadManager.IsBusy())
                {
                    return default;
                }

                Physics.Raycast(Laser.position, Laser.forward, out var hit, distance, uiLayerMask);

                return hit;
            }

            /// <summary>
            /// Creates box colliders for all canvases that have at least one selectable item
            /// </summary>
            private void CreateUIColliders()
            {
                var selectables = Resources.FindObjectsOfTypeAll<Selectable>();
                foreach (var selectable in selectables)
                {
                    if (selectable.targetGraphic != null &&
                       selectable.targetGraphic.canvas != null)
                    {
                        SetupInteractableCanvasCollider(selectable.targetGraphic.canvas);
                    }
                }
            }

            private void SetupInteractableCanvasCollider(Canvas canvas, GameObject proxy = null)
            {
                if (proxy == null) proxy = canvas.gameObject;
                var collider = proxy.GetComponent<BoxCollider>();
                if(collider == null)
                {
                    var rectTransform = canvas.GetComponent<RectTransform>();
                    var thickness = 0.1f;
                    collider = proxy.gameObject.AddComponent<BoxCollider>();
                    collider.size = rectTransform.sizeDelta;
                    collider.center = new Vector3(0, 0, thickness * 0.5f);
                    proxy.layer = LayerMask.NameToLayer("UI");
                    canvas.worldCamera = Camera.main;
                }
            }

            public class Patch : NomaiVRPatch
            {
                public override void ApplyPatches()
                {
                    Prefix<InteractZone>(nameof(InteractZone.OnEntry), nameof(PreInteractZoneEntry));
                    Prefix<InteractZone>(nameof(InteractZone.OnExit), nameof(PreInteractZoneExit));
                    Prefix<ToolModeSwapper>(nameof(ToolModeSwapper.Update), nameof(PreToolModeUpdate));

                    Prefix<ItemTool>(nameof(ItemTool.UpdateIsDroppable), nameof(MoveCameraToLaser));
                    Prefix<InteractZone>(nameof(InteractZone.UpdateInteractVolume), nameof(MoveCameraToLaser));
                    Prefix<InteractReceiver>(nameof(InteractReceiver.Observe), nameof(MoveCameraToLaser));
                    Prefix<MultiInteractReceiver>(nameof(MultiInteractReceiver.Observe), nameof(MoveCameraToLaser));
                    
                    Postfix<ItemTool>(nameof(ItemTool.UpdateIsDroppable), nameof(ResetCamera));
                    Postfix<InteractZone>(nameof(InteractZone.UpdateInteractVolume), nameof(ResetCamera));
                    Postfix<InteractReceiver>(nameof(InteractReceiver.Observe), nameof(ResetCamera));
                    Postfix<MultiInteractReceiver>(nameof(MultiInteractReceiver.Observe), nameof(ResetCamera));
                }

                private static bool PreInteractZoneEntry(GameObject hitObj, InteractZone __instance)
                {
                    if (hitObj.CompareTag("PlayerDetector"))
                    {
                        manipulator.OnEnterInteractZone(__instance);
                    }
                    return false;
                }

                private static bool PreInteractZoneExit(GameObject hitObj, InteractZone __instance)
                {
                    if (hitObj.CompareTag("PlayerDetector"))
                    {
                        manipulator.OnExitInteractZone(__instance);
                    }
                    return false;
                }

                private static void PreToolModeUpdate(ToolModeSwapper __instance)
                {
                    __instance._firstPersonManipulator = manipulator;
                }

                private static Quaternion cameraRotation;
                private static Vector3 cameraPosition;
                private static Transform movedCameraTransform;
                private static int cameraMoveDepth;

                private static void MoveCameraToLaser()
                {
                    var playerCam = Locator.GetPlayerCamera();
                    if (playerCam == null || Laser == null)
                    {
                        return;
                    }
                    if (cameraMoveDepth == 0)
                    {
                        movedCameraTransform = playerCam.transform;
                        cameraRotation = movedCameraTransform.rotation;
                        cameraPosition = movedCameraTransform.position;
                        movedCameraTransform.position = Laser.position;
                        movedCameraTransform.forward = Laser.forward;
                    }
                    cameraMoveDepth++;
                }

                private static void ResetCamera()
                {
                    if (cameraMoveDepth <= 0)
                    {
                        return;
                    }
                    cameraMoveDepth--;
                    if (cameraMoveDepth > 0)
                    {
                        return;
                    }
                    RestoreSavedCamera();
                }

                internal static void EnsureCameraRestored()
                {
                    if (cameraMoveDepth <= 0)
                    {
                        return;
                    }
                    cameraMoveDepth = 0;
                    RestoreSavedCamera();
                }

                private static void RestoreSavedCamera()
                {
                    var camera = movedCameraTransform;
                    movedCameraTransform = null;
                    if (camera == null)
                    {
                        var playerCam = Locator.GetPlayerCamera();
                        camera = playerCam != null ? playerCam.transform : null;
                    }
                    if (camera == null)
                    {
                        return;
                    }
                    camera.position = cameraPosition;
                    camera.rotation = cameraRotation;
                }
            }
        }
    }
}
