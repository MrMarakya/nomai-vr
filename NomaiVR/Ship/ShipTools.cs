using NomaiVR.Assets;
using NomaiVR.Hands;
using UnityEngine;

namespace NomaiVR.Ship
{
    internal class ShipTools : NomaiVRModule<ShipTools.Behaviour, ShipTools.Behaviour.Patch>
    {
        protected override bool IsPersistent => false;
        protected override OWScene[] Scenes => SolarSystemScene;

        public class Behaviour : MonoBehaviour
        {
            private static Transform mapGridRenderer;

            internal void Awake()
            {
                mapGridRenderer = FindObjectOfType<MapController>()._gridRenderer.transform;
            }

            internal void LateUpdate()
            {
                Patch.EnsureCameraRestored();
            }

            public class Patch : NomaiVRPatch
            {
                public override void ApplyPatches()
                {
                    Postfix<ShipBody>(nameof(ShipBody.Start), nameof(ShipStart));
                    Prefix<ReferenceFrameTracker>(nameof(ReferenceFrameTracker.FindReferenceFrameInLineOfSight), nameof(PreFindFrame));
                    Postfix<ReferenceFrameTracker>(nameof(ReferenceFrameTracker.FindReferenceFrameInLineOfSight), nameof(PostFindFrame));
                    Prefix<ReferenceFrameTracker>(nameof(ReferenceFrameTracker.FindReferenceFrameInMapView), nameof(PreFindFrame));
                    Postfix<ReferenceFrameTracker>(nameof(ReferenceFrameTracker.FindReferenceFrameInMapView), nameof(PostFindFrame));
                    Empty<PlayerCameraController>(nameof(PlayerCameraController.OnEnterLandingView));
                    Empty<PlayerCameraController>(nameof(PlayerCameraController.OnExitLandingView));
                    Empty<PlayerCameraController>(nameof(PlayerCameraController.OnEnterShipComputer));
                    Empty<PlayerCameraController>(nameof(PlayerCameraController.OnExitShipComputer));
                    Prefix<ShipCockpitController>(nameof(ShipCockpitController.EnterLandingView), nameof(PreEnterLandingView));
                    Prefix<ShipCockpitController>(nameof(ShipCockpitController.ExitLandingView), nameof(PreExitLandingView));
                    Postfix<ShipCockpitController>(nameof(ShipCockpitController.ExitFlightConsole), nameof(PostExitFlightConsole));
                    Prefix<ShipCockpitUI>(nameof(ShipCockpitUI.Update), nameof(PreCockpitUIUpdate));
                    Postfix<ShipCockpitUI>(nameof(ShipCockpitUI.Update), nameof(PostCockpitUIUpdate));
                    Prefix(typeof(ReferenceFrameTracker).GetMethod(nameof(ReferenceFrameTracker.UntargetReferenceFrame), new[] { typeof(bool) }), nameof(PreUntargetFrame));
                }

                private static void PreCockpitUIUpdate(ShipCockpitUI __instance)
                {
                    __instance._shipSystemsCtrlr._usingLandingCam = __instance._shipSystemsCtrlr._landingCam.enabled;
                }

                private static void PostCockpitUIUpdate(ShipCockpitController ____shipSystemsCtrlr)
                {
                    ____shipSystemsCtrlr._usingLandingCam = false;
                }

                private static bool PreEnterLandingView(ShipCockpitController __instance)
                {
                    __instance._landingCam.enabled = true;
                    __instance._landingLight.SetOn(true);

                    __instance._shipAudioController.PlayLandingCamOn(__instance._landingCamComponent.isDamaged
                        ? AudioType.ShipCockpitLandingCamStatic_LP
                        : AudioType.ShipCockpitLandingCamAmbient_LP);

                    return false;
                }

                private static bool PreExitLandingView(ShipCockpitController __instance)
                {
                    __instance._landingCam.enabled = false;
                    __instance._landingLight.SetOn(false);
                    __instance._shipAudioController.PlayLandingCamOff();

                    return false;
                }

                private static void PostExitFlightConsole(ShipCockpitController __instance)
                {
                    __instance.ExitLandingView();
                }

                private static void ShipStart(ShipBody __instance)
                {
                    var cockpitUI = __instance.transform.Find("Module_Cockpit/Systems_Cockpit/ShipCockpitUI");
                    var cockpitTech = __instance.transform.Find("Module_Cockpit/Geo_Cockpit/Cockpit_Tech/Cockpit_Tech_Interior");

                    cockpitUI.Find("ProbeScreen/ProbeScreenPivot").gameObject.AddComponent<ShipProbeInteract>();
                    cockpitUI.Find("SignalScreen/SignalScreenPivot").gameObject.AddComponent<ShipSignalscopeInteract>();
                    cockpitTech.Find("LandingCamScreen").gameObject.AddComponent<ShipLandingCamInteract>();
                    
                    var autopilotButton = Instantiate(AssetLoader.AutopilotButtonPrefab, cockpitTech, false);
                    autopilotButton.AddComponent<AutopilotButtonInteract>();
                }

                private static Vector3 cameraPosition;
                private static Quaternion cameraRotation;
                private static Transform movedCameraTransform;
                private static bool cameraMoved;

                private static void PreFindFrame(ReferenceFrameTracker __instance)
                {
                    cameraMoved = false;
                    movedCameraTransform = null;
                    if (__instance._isLandingView || __instance._activeCam == null)
                    {
                        return;
                    }

                    var activeCam = __instance._activeCam.transform;
                    if (__instance._isMapView)
                    {
                        if (mapGridRenderer == null) return;
                        cameraPosition = activeCam.position;
                        cameraRotation = activeCam.rotation;
                        movedCameraTransform = activeCam;
                        cameraMoved = true;

                        var up = mapGridRenderer.up;
                        activeCam.position = mapGridRenderer.position + up * 10000;
                        activeCam.rotation = Quaternion.LookRotation(up * -1);
                    }
                    else
                    {
                        if (LaserPointer.Behaviour.Laser == null) return;
                        cameraPosition = activeCam.position;
                        cameraRotation = activeCam.rotation;
                        movedCameraTransform = activeCam;
                        cameraMoved = true;

                        activeCam.position = LaserPointer.Behaviour.Laser.position;
                        activeCam.rotation = LaserPointer.Behaviour.Laser.rotation;
                    }
                }

                private static bool PreUntargetFrame()
                {
                    return !LaserPointer.Behaviour.HasFocusedInteractible();
                }

                private static ReferenceFrame PostFindFrame(ReferenceFrame __result, ReferenceFrameTracker __instance)
                {
                    if (!cameraMoved) return __result;
                    RestoreCamera(__instance != null && __instance._activeCam != null ? __instance._activeCam.transform : null);

                    return LaserPointer.Behaviour.HasFocusedInteractible() ? __instance._currentReferenceFrame : __result;
                }

                internal static void EnsureCameraRestored()
                {
                    if (!cameraMoved) return;
                    RestoreCamera(null);
                }

                private static void RestoreCamera(Transform fallbackCam)
                {
                    cameraMoved = false;
                    var cam = movedCameraTransform != null ? movedCameraTransform : fallbackCam;
                    movedCameraTransform = null;
                    if (cam != null)
                    {
                        cam.position = cameraPosition;
                        cam.rotation = cameraRotation;
                    }
                }
            }
        }
    }
}
