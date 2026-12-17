using UnityEngine;

namespace Canal420.Core
{
    public static class SettingsStore
    {
        public const string KeyVolume = "Canal420_MasterVolume";
        public const string KeyBrightness = "Canal420_Brightness";
        public const string KeyQuality = "Canal420_GraphicsQuality";
        public const string KeyBrightShadows = "Canal420_BrightShadows";
        public const string KeyVSync = "Canal420_VSync";
        public const string KeyResolution = "Canal420_Resolution";
        public const string KeyResWidth = "Canal420_ResWidth";
        public const string KeyResHeight = "Canal420_ResHeight";
        public const string KeyDisplayMode = "Canal420_DisplayMode";
        public const string KeyAntiAliasing = "Canal420_AntiAliasing";
        public const string KeySubtitleScale = "Canal420_SubtitleScale";
        public const string KeyInstantSubtitles = "Canal420_InstantSubtitles";
        public const string KeySensitivity = "Canal420_Sensitivity";
        public const string KeyInvertY = "Canal420_InvertY";
        public const string KeyFov = "Canal420_FOV";
        public const string KeyHeadbobScale = "Canal420_HeadbobScale";
        public const string KeyReducedFlashing = "Canal420_ReducedFlashing";
        public const string KeyPhotosensitivityAck = "Canal420_PhotosensitivityAck";
        public const string KeyVoiceTVBusVolume = "Canal420_BusVoiceTV";
        public const string KeyAmbienceSfxBusVolume = "Canal420_BusAmbienceSfx";
        public const string KeyHorrorStingersBusVolume = "Canal420_BusHorrorStingers";
        public const string KeyCrouchToggle = "Canal420_CrouchToggle";
        public const string KeySprintToggle = "Canal420_SprintToggle";
        public const string KeyZoomToggle = "Canal420_ZoomToggle";
        public const string KeyInputBindingsJson = "Canal420_InputBindings";
        public const string KeyLanguage = "Canal420_Language";

        public const float DefaultVolume = 0.85f;
        public const float DefaultBusGain = 1.00f;
        public const float DefaultBrightness = 0.50f;
        public const float MaxBrightness = 1.00f;
        public const int DefaultQualityTier = 2;
        public const bool DefaultBrightShadows = false;
        public const bool DefaultVSyncEnabled = true;
        public const int DefaultResolutionPreset = 3; // Nativa (macOS & Windows)
        public const int DefaultDisplayMode = 0; // 0 = Tela Cheia (FullScreenWindow), 1 = Janela
        public const int DefaultAntiAliasing = 2; // 0 = Desligado, 1 = FXAA, 2 = SMAA
        public const float DefaultSensitivity = 1.00f;
        public const bool DefaultInvertY = false;
        public const float DefaultFov = 60f;
        public const float DefaultHeadbobScale = 1.00f;
        public const float DefaultSubtitleScale = 1.00f;
        public const bool DefaultInstantSubtitles = false;
        public const bool DefaultReducedFlashing = false;
        public const bool DefaultPhotosensitivityAck = false;
        public const bool DefaultCrouchToggle = true;
        public const bool DefaultSprintToggle = false;
        public const bool DefaultZoomToggle = false;
        public const string DefaultLanguage = "pt-BR";

        public static float GetVolume() => Mathf.Clamp01(PreferenceStore.GetFloat(KeyVolume, DefaultVolume));
        public static void SetVolume(float value) => PreferenceStore.SetFloat(KeyVolume, Mathf.Clamp01(value));

        public static float GetBrightness() => Mathf.Clamp(PreferenceStore.GetFloat(KeyBrightness, DefaultBrightness), 0f, MaxBrightness);
        public static void SetBrightness(float value) => PreferenceStore.SetFloat(KeyBrightness, Mathf.Clamp(value, 0f, MaxBrightness));

        public static int GetQualityTier() => Mathf.Clamp(PreferenceStore.GetInt(KeyQuality, DefaultQualityTier), 0, 3);
        public static void SetQualityTier(int tier) => PreferenceStore.SetInt(KeyQuality, Mathf.Clamp(tier, 0, 3));

        public static int GetResolutionPreset() => Mathf.Clamp(PreferenceStore.GetInt(KeyResolution, DefaultResolutionPreset), 0, 3);
        public static void SetResolutionPreset(int preset) => PreferenceStore.SetInt(KeyResolution, Mathf.Clamp(preset, 0, 3));

        public static bool TryGetCustomResolution(out int width, out int height)
        {
            if (PreferenceStore.HasKey(KeyResWidth) && PreferenceStore.HasKey(KeyResHeight))
            {
                width = PreferenceStore.GetInt(KeyResWidth, 0);
                height = PreferenceStore.GetInt(KeyResHeight, 0);
                if (width >= 640 && height >= 480)
                    return true;
            }
            width = 0;
            height = 0;
            return false;
        }

        public static void SetCustomResolution(int width, int height)
        {
            PreferenceStore.SetInt(KeyResWidth, width);
            PreferenceStore.SetInt(KeyResHeight, height);
        }

        public static void ClearCustomResolution()
        {
            PreferenceStore.DeleteKey(KeyResWidth);
            PreferenceStore.DeleteKey(KeyResHeight);
        }

        public static int GetDisplayMode() => Mathf.Clamp(PreferenceStore.GetInt(KeyDisplayMode, DefaultDisplayMode), 0, 1);
        public static void SetDisplayMode(int mode) => PreferenceStore.SetInt(KeyDisplayMode, Mathf.Clamp(mode, 0, 1));

        public static bool GetBrightShadows() => PreferenceStore.GetInt(KeyBrightShadows, DefaultBrightShadows ? 1 : 0) == 1;
        public static void SetBrightShadows(bool enabled) => PreferenceStore.SetInt(KeyBrightShadows, enabled ? 1 : 0);

        public static bool GetVSyncEnabled() => PreferenceStore.GetInt(KeyVSync, DefaultVSyncEnabled ? 1 : 0) == 1;
        public static void SetVSyncEnabled(bool enabled) => PreferenceStore.SetInt(KeyVSync, enabled ? 1 : 0);

        public static int GetAntiAliasing() => Mathf.Clamp(PreferenceStore.GetInt(KeyAntiAliasing, DefaultAntiAliasing), 0, 2);
        public static void SetAntiAliasing(int mode) => PreferenceStore.SetInt(KeyAntiAliasing, Mathf.Clamp(mode, 0, 2));

        public static float GetSubtitleScale() => Mathf.Clamp(PreferenceStore.GetFloat(KeySubtitleScale, DefaultSubtitleScale), 0.85f, 1.35f);
        public static void SetSubtitleScale(float scale) => PreferenceStore.SetFloat(KeySubtitleScale, Mathf.Clamp(scale, 0.85f, 1.35f));

        public static bool GetInstantSubtitles() => PreferenceStore.GetInt(KeyInstantSubtitles, DefaultInstantSubtitles ? 1 : 0) == 1;
        public static void SetInstantSubtitles(bool instant) => PreferenceStore.SetInt(KeyInstantSubtitles, instant ? 1 : 0);

        public static float GetSensitivity() => Mathf.Clamp(PreferenceStore.GetFloat(KeySensitivity, DefaultSensitivity), 0.25f, 3.0f);
        public static void SetSensitivity(float sens) => PreferenceStore.SetFloat(KeySensitivity, Mathf.Clamp(sens, 0.25f, 3.0f));

        public static bool GetInvertY() => PreferenceStore.GetInt(KeyInvertY, DefaultInvertY ? 1 : 0) == 1;
        public static void SetInvertY(bool invert) => PreferenceStore.SetInt(KeyInvertY, invert ? 1 : 0);

        public static float GetFov(float fallbackFov = DefaultFov) => Mathf.Clamp(PreferenceStore.GetFloat(KeyFov, fallbackFov), 50f, 85f);
        public static void SetFov(float fov) => PreferenceStore.SetFloat(KeyFov, Mathf.Clamp(Mathf.Round(fov), 50f, 85f));

        public static float GetHeadbobScale() => Mathf.Clamp(PreferenceStore.GetFloat(KeyHeadbobScale, DefaultHeadbobScale), 0f, 1.5f);
        public static void SetHeadbobScale(float scale) => PreferenceStore.SetFloat(KeyHeadbobScale, Mathf.Clamp(scale, 0f, 1.5f));

        public static bool GetReducedFlashing() => PreferenceStore.GetInt(KeyReducedFlashing, DefaultReducedFlashing ? 1 : 0) == 1;
        public static void SetReducedFlashing(bool enabled) => PreferenceStore.SetInt(KeyReducedFlashing, enabled ? 1 : 0);

        public static bool GetPhotosensitivityAcknowledged() => PreferenceStore.GetInt(KeyPhotosensitivityAck, DefaultPhotosensitivityAck ? 1 : 0) == 1;
        public static void SetPhotosensitivityAcknowledged(bool ack) => PreferenceStore.SetInt(KeyPhotosensitivityAck, ack ? 1 : 0);

        public static float GetVoiceTVBusVolume() => Mathf.Clamp01(PreferenceStore.GetFloat(KeyVoiceTVBusVolume, DefaultBusGain));
        public static void SetVoiceTVBusVolume(float value) => PreferenceStore.SetFloat(KeyVoiceTVBusVolume, Mathf.Clamp01(value));

        public static float GetAmbienceSfxBusVolume() => Mathf.Clamp01(PreferenceStore.GetFloat(KeyAmbienceSfxBusVolume, DefaultBusGain));
        public static void SetAmbienceSfxBusVolume(float value) => PreferenceStore.SetFloat(KeyAmbienceSfxBusVolume, Mathf.Clamp01(value));

        public static float GetHorrorStingersBusVolume() => Mathf.Clamp01(PreferenceStore.GetFloat(KeyHorrorStingersBusVolume, DefaultBusGain));
        public static void SetHorrorStingersBusVolume(float value) => PreferenceStore.SetFloat(KeyHorrorStingersBusVolume, Mathf.Clamp01(value));

        public static bool GetCrouchToggle() => PreferenceStore.GetInt(KeyCrouchToggle, DefaultCrouchToggle ? 1 : 0) == 1;
        public static void SetCrouchToggle(bool toggle) => PreferenceStore.SetInt(KeyCrouchToggle, toggle ? 1 : 0);

        public static bool GetSprintToggle() => PreferenceStore.GetInt(KeySprintToggle, DefaultSprintToggle ? 1 : 0) == 1;
        public static void SetSprintToggle(bool toggle) => PreferenceStore.SetInt(KeySprintToggle, toggle ? 1 : 0);

        public static bool GetZoomToggle() => PreferenceStore.GetInt(KeyZoomToggle, DefaultZoomToggle ? 1 : 0) == 1;
        public static void SetZoomToggle(bool toggle) => PreferenceStore.SetInt(KeyZoomToggle, toggle ? 1 : 0);

        public static string GetInputBindingsJson() => PreferenceStore.GetString(KeyInputBindingsJson, string.Empty);
        public static void SetInputBindingsJson(string json) => PreferenceStore.SetString(KeyInputBindingsJson, json ?? string.Empty);

        public static string GetLanguage()
        {
            string raw = PreferenceStore.GetString(KeyLanguage, DefaultLanguage);
            return NormalizeLanguageCode(raw);
        }

        public static void SetLanguage(string langCode)
        {
            PreferenceStore.SetString(KeyLanguage, NormalizeLanguageCode(langCode));
        }

        public static string NormalizeLanguageCode(string raw)
        {
            if (string.Equals(raw, "en-US", System.StringComparison.OrdinalIgnoreCase) ||
                string.Equals(raw, "en", System.StringComparison.OrdinalIgnoreCase))
            {
                return "en-US";
            }
            return DefaultLanguage;
        }

        public static void Save() => PreferenceStore.Save();
    }
}
