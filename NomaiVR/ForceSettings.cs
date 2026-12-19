using NomaiVR.Helpers;
using NomaiVR.ModConfig;
using UnityEngine;
using UnityEngine.XR;
using Valve.VR;

namespace NomaiVR
{
    internal class ForceSettings : NomaiVRModule<ForceSettings.Behaviour, ForceSettings.Behaviour.Patch>
    {
        protected override bool IsPersistent => true;
        protected override OWScene[] Scenes => TitleScene;

        public class Behaviour : MonoBehaviour
        {
            private static bool hasBaseQualitySettings;
            private static int baseShadowCascades;
            private static ShadowResolution baseShadowResolution;
            private static float baseShadowDistance;
            private static int basePixelLightCount;
            private static float baseLodBias;

            internal void Awake()
            {
                SteamVR_Settings.instance.legacyMixedRealityCamera = false;
                CaptureBaseQualitySettings();
                UpdateGameLogging();
                ApplyRuntimeSettings();
                ModSettings.OnConfigChange += UpdateGameLogging;
                ModSettings.OnConfigChange += ApplyRuntimeSettings;
                SetResolution();
                SetFov();
                UnlockMouse();
            }

            internal void OnDestroy()
            {
                ModSettings.OnConfigChange -= UpdateGameLogging;
                ModSettings.OnConfigChange -= ApplyRuntimeSettings;
            }

            private static void CaptureBaseQualitySettings()
            {
                baseShadowCascades = QualitySettings.shadowCascades;
                baseShadowResolution = QualitySettings.shadowResolution;
                baseShadowDistance = QualitySettings.shadowDistance;
                basePixelLightCount = QualitySettings.pixelLightCount;
                baseLodBias = QualitySettings.lodBias;
                hasBaseQualitySettings = true;
            }

            private static void UnlockMouse()
            {
                if (!ModSettings.PreventCursorLock) return;
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }

            private static void UpdateGameLogging()
            {
                Debug.unityLogger.logEnabled = ModSettings.DebugMode;
            }

            private static void ApplyRuntimeSettings()
            {
                XRSettings.showDeviceView = !ModSettings.HideDesktopMirror;
                Time.maximumDeltaTime = 0.05f;

                var targetRenderScale = Mathf.Clamp(ModSettings.VrRenderScale, 0.5f, 1.5f);
                if (!Mathf.Approximately(XRSettings.eyeTextureResolutionScale, targetRenderScale))
                {
                    XRSettings.eyeTextureResolutionScale = targetRenderScale;
                }

                ApplyShadowOptimization();

                var rateMode = ModSettings.PhysicsUpdateRate;
                SteamVR_Settings.instance.lockPhysicsUpdateRateToRenderFrequency = rateMode == "Auto (HMD)";
            }

            private static void ApplyShadowOptimization()
            {
                if (!hasBaseQualitySettings)
                {
                    CaptureBaseQualitySettings();
                }

                var mode = ModSettings.VrShadowOptimization;
                if (mode == "Performance")
                {
                    QualitySettings.shadowCascades = Mathf.Min(baseShadowCascades, 2);
                    QualitySettings.shadowResolution = baseShadowResolution > ShadowResolution.Low
                        ? ShadowResolution.Low
                        : baseShadowResolution;
                    QualitySettings.shadowDistance = baseShadowDistance * 0.65f;
                    QualitySettings.pixelLightCount = Mathf.Min(basePixelLightCount, 2);
                    QualitySettings.lodBias = Mathf.Min(baseLodBias, 0.85f);
                }
                else if (mode == "Balanced")
                {
                    QualitySettings.shadowCascades = Mathf.Min(baseShadowCascades, 2);
                    QualitySettings.shadowResolution = baseShadowResolution > ShadowResolution.Medium
                        ? ShadowResolution.Medium
                        : baseShadowResolution;
                    QualitySettings.shadowDistance = baseShadowDistance;
                    QualitySettings.pixelLightCount = basePixelLightCount;
                    QualitySettings.lodBias = baseLodBias;
                }
                else
                {
                    QualitySettings.shadowCascades = baseShadowCascades;
                    QualitySettings.shadowResolution = baseShadowResolution;
                    QualitySettings.shadowDistance = baseShadowDistance;
                    QualitySettings.pixelLightCount = basePixelLightCount;
                    QualitySettings.lodBias = baseLodBias;
                }
            }

            private static void SetResolution()
            {
                var displayResHeight = 720;
                var displayResWidth = 1280;
                var fullScreen = false;

                PlayerPrefs.SetInt("Screenmanager Resolution Width", displayResWidth);
                PlayerPrefs.SetInt("Screenmanager Resolution Height", displayResHeight);
                QualitySettings.vSyncCount = 0;
                Screen.SetResolution(displayResWidth, displayResHeight, fullScreen);
            }

            private static void SetFov()
            {
                var mainCam = CameraHelper.GetActiveMainCamera();
                if (mainCam == null) return;
                PlayerData.GetGraphicSettings().fieldOfView = mainCam.fieldOfView;
                GraphicSettings.s_fovMax = GraphicSettings.s_fovMin = mainCam.fieldOfView;
            }

            public class Patch : NomaiVRPatch
            {
                public override void ApplyPatches()
                {
                    Postfix<GraphicSettings>(nameof(GraphicSettings.ApplyAllGraphicSettings), nameof(PostApplySettings));
                    Postfix<SteamVR_Render>("Update", nameof(UpdateOwTimestep));
                    Empty<GraphicSettings>(nameof(GraphicSettings.SetSliderValFOV));
                    
                    if (ModSettings.PreventCursorLock)
                    {
                        Empty<CursorManager>(nameof(CursorManager.Update));
                    }
                }

                private static void UpdateOwTimestep()
                {
                    // Keep SteamVR_Render's `QualitySettings.maxQueuedFrames = -1` untouched:
                    // forcing `maxQueuedFrames = 1` in Unity DX11 VR serializes CPU and GPU every
                    // frame and causes a hard drop to half-rate (45 FPS at 90 Hz).
                    Time.maximumDeltaTime = 0.05f;

                    var rateMode = ModSettings.PhysicsUpdateRate;
                    if (rateMode != "Auto (HMD)" && Time.timeScale > 0f)
                    {
                        float targetHz;
                        if (rateMode == "60 Hz")
                        {
                            targetHz = 60f;
                        }
                        else
                        {
                            var vr = SteamVR.instance;
                            var hmdHz = vr != null && vr.hmd_DisplayFrequency > 1f ? vr.hmd_DisplayFrequency : 72f;
                            targetHz = Mathf.Min(hmdHz, 72f);
                        }

                        Time.fixedDeltaTime = Time.timeScale / targetHz;
                    }

                    OWTime.s_fixedTimestep = Time.fixedDeltaTime;
                }

                private static void PostApplySettings()
                {
                    SetResolution();
                    SetFov();
                    CaptureBaseQualitySettings();
                    ApplyRuntimeSettings();
                }
            }
        }
    }
}
