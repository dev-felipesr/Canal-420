using System;
using System.Collections.Generic;
using UnityEngine;

namespace Canal420.Core
{
    [Serializable]
    internal sealed class LocalizationEntry
    {
        public string key = string.Empty;
        public string value = string.Empty;
    }

    [Serializable]
    internal sealed class LocalizationTable
    {
        public string language = "pt-BR";
        public List<LocalizationEntry> entries = new List<LocalizationEntry>();
    }

    /// <summary>
    /// Key-based JSON localization service (pt-BR canonical + en-US) loading from
    /// Resources/Localization/{lang}.json. Preserves verbatim PT-BR script parity (ADR-007)
    /// while leaving Santos/SP 1994 3D world textures authentically PT-BR (PDR-P02).
    /// </summary>
    public static class LocalizationService
    {
        public const string PtBr = "pt-BR";
        public const string EnUs = "en-US";
        public static readonly string[] SupportedLanguages = { PtBr, EnUs };

        private static string cachedLanguage;
        private static readonly Dictionary<string, Dictionary<string, string>> loadedTables =
            new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);

        public static event Action<string> OnLanguageChanged;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            cachedLanguage = null;
            loadedTables.Clear();
            OnLanguageChanged = null;
        }

        public static string CurrentLanguage
        {
            get
            {
                if (string.IsNullOrEmpty(cachedLanguage))
                {
                    cachedLanguage = SettingsStore.GetLanguage();
                }
                return cachedLanguage;
            }
        }

        public static void SetLanguage(string languageCode, bool savePrefs = true)
        {
            string normalized = SettingsStore.NormalizeLanguageCode(languageCode);
            bool changed = !string.Equals(cachedLanguage, normalized, StringComparison.OrdinalIgnoreCase);
            cachedLanguage = normalized;
            if (savePrefs)
            {
                SettingsStore.SetLanguage(normalized);
                SettingsStore.Save();
            }
            EnsureTableLoaded(normalized);
            if (changed)
            {
                OnLanguageChanged?.Invoke(normalized);
            }
        }

        public static void ReloadFromSettings()
        {
            string fromStore = SettingsStore.GetLanguage();
            SetLanguage(fromStore, savePrefs: false);
        }

        public static string Get(string key, string fallback = null)
        {
            if (string.IsNullOrWhiteSpace(key))
                return fallback ?? string.Empty;

            if (TryGetRawValue(CurrentLanguage, key, out string localized))
                return localized;

            if (!string.Equals(CurrentLanguage, PtBr, StringComparison.OrdinalIgnoreCase) &&
                TryGetRawValue(PtBr, key, out string ptFallback))
            {
                return ptFallback;
            }

            return fallback ?? key;
        }

        public static string Format(string key, string fallback, params object[] args)
        {
            string template = Get(key, fallback);
            if (args == null || args.Length == 0)
                return template;

            try
            {
                return string.Format(template, args);
            }
            catch (FormatException)
            {
                return template;
            }
        }

        public static bool TryGetRawValue(string languageCode, string key, out string value)
        {
            value = null;
            if (string.IsNullOrWhiteSpace(key))
                return false;

            Dictionary<string, string> dict = EnsureTableLoaded(SettingsStore.NormalizeLanguageCode(languageCode));
            return dict != null && dict.TryGetValue(key, out value);
        }

        public static List<string> GetAllKeys(string languageCode)
        {
            Dictionary<string, string> dict = EnsureTableLoaded(SettingsStore.NormalizeLanguageCode(languageCode));
            var list = new List<string>(dict != null ? dict.Count : 0);
            if (dict != null)
            {
                foreach (string k in dict.Keys)
                {
                    list.Add(k);
                }
            }
            list.Sort(StringComparer.Ordinal);
            return list;
        }

        private static Dictionary<string, string> EnsureTableLoaded(string lang)
        {
            if (loadedTables.TryGetValue(lang, out Dictionary<string, string> existing))
                return existing;

            var dict = new Dictionary<string, string>(StringComparer.Ordinal);
            TextAsset jsonAsset = Resources.Load<TextAsset>(Canal420AssetPaths.LocalizationResourcePath(lang));
            if (jsonAsset != null && !string.IsNullOrEmpty(jsonAsset.text))
            {
                try
                {
                    LocalizationTable table = JsonUtility.FromJson<LocalizationTable>(jsonAsset.text);
                    if (table != null && table.entries != null)
                    {
                        for (int i = 0; i < table.entries.Count; i++)
                        {
                            LocalizationEntry e = table.entries[i];
                            if (e != null && !string.IsNullOrEmpty(e.key))
                            {
                                dict[e.key] = e.value ?? string.Empty;
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[Canal 420 Loc] Failed to parse '{lang}.json': {ex.Message}");
                }
            }

            loadedTables[lang] = dict;
            return dict;
        }
    }
}
