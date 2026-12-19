using OWML.Common;
using System;

namespace NomaiVR.ModConfig
{
    public class OwmlSettingsProvider : IModSettingProvider
    {
        public event Action OnConfigChange;

        public bool LeftHandDominant { get; private set; }
        public bool DebugMode { get; private set; } = true;
        public bool PreventCursorLock { get; private set; }
        public bool ShowHelmet { get; private set; }
        public float VibrationStrength { get; private set; }
        public bool EnableGesturePrompts { get; private set; }
        public bool EnableHandLaser { get; private set; }
        public bool EnableFeetMarker { get; private set; }
        public bool PreventClipping { get; private set; }
        public bool FlashlightGesture { get; private set; }
        public bool ControllerOrientedMovement { get; private set; }
        public bool SnapTurning { get; private set; }
        public string SnapTurnIncrement { get; private set; }
        public bool AutoHideToolbelt { get; private set; }
        public float ToolbeltHeight { get; private set; }
        public float HudScale { get; private set; }
        public float HudOpacity { get; private set; }
        public float MarkersOpacity { get; private set; }
        public float LookArrowOpacity { get; private set; }
        public bool HudSmoothFollow { get; private set; } = true;
        public float HandSmoothing { get; private set; } = 0f;
        public string PhysicsUpdateRate { get; private set; } = "60 Hz";
        public string VrShadowOptimization { get; private set; } = "Balanced";
        public float VrRenderScale { get; private set; } = 1f;
        public bool DisableAmbientOcclusion { get; private set; } = true;
        public bool DisableBloom { get; private set; } = true;
        public bool HideDesktopMirror { get; private set; } = true;

        private readonly IModConfig config;
        public OwmlSettingsProvider(IModConfig config)
        {
            this.config = config;
        }

        private T GetSettingOrDefault<T>(string key, T fallback)
        {
            try
            {
                if (config.Settings != null && config.Settings.ContainsKey(key))
                {
                    return config.GetSettingsValue<T>(key);
                }
            }
            catch
            {
                // Fall back safely when upgrading from an older config.json
            }

            return fallback;
        }

        public void Configure()
        {
            LeftHandDominant = config.GetSettingsValue<bool>("leftHandDominant");
            VibrationStrength = config.GetSettingsValue<float>("vibrationIntensity");
            ShowHelmet = config.GetSettingsValue<bool>("helmetVisibility");
            ControllerOrientedMovement = config.GetSettingsValue<bool>("movementControllerOriented");
            SnapTurning = config.GetSettingsValue<bool>("snapTurning");
            SnapTurnIncrement = config.GetSettingsValue<string>("snapTurnIncrement");
            EnableGesturePrompts = config.GetSettingsValue<bool>("showGesturePrompts");
            EnableHandLaser = config.GetSettingsValue<bool>("showHandLaser");
            EnableFeetMarker = config.GetSettingsValue<bool>("showFeetMarker");
            FlashlightGesture = config.GetSettingsValue<bool>("flashlightGesture");
            PreventClipping = config.GetSettingsValue<bool>("preventClipping");
            DebugMode = config.GetSettingsValue<bool>("debug");
            AutoHideToolbelt = config.GetSettingsValue<bool>("autoHideToolbelt");
            HudScale = config.GetSettingsValue<float>("hudScale");
            HudSmoothFollow = config.GetSettingsValue<bool>("hudSmoothFollow");
            PreventCursorLock = config.GetSettingsValue<bool>("disableCursorLock");
            HudOpacity = config.GetSettingsValue<float>("hudOpacity");
            MarkersOpacity = config.GetSettingsValue<float>("markersOpacity");
            LookArrowOpacity = config.GetSettingsValue<float>("lookArrowOpacity");
            HandSmoothing = GetSettingOrDefault("handSmoothing", 0f);
            PhysicsUpdateRate = GetSettingOrDefault("physicsUpdateRate", "60 Hz");
            VrShadowOptimization = GetSettingOrDefault("vrShadowOptimization", "Balanced");
            VrRenderScale = GetSettingOrDefault("vrRenderScale", 1f);
            DisableAmbientOcclusion = GetSettingOrDefault("disableAmbientOcclusion", true);
            DisableBloom = GetSettingOrDefault("disableBloom", true);
            HideDesktopMirror = GetSettingOrDefault("hideDesktopMirror", true);

            // OWML doesn't support negative slider values so I subtract it here.
            ToolbeltHeight = config.GetSettingsValue<float>("toolbeltHeight") - 1f;

            
            OnConfigChange?.Invoke();
        }
    }
}
