using System;
using System.Collections.Generic;
using UnityEngine;

namespace Canal420.Core
{
    public interface IPreferencesBackend
    {
        int GetInt(string key, int defaultValue = 0);
        void SetInt(string key, int value);
        float GetFloat(string key, float defaultValue = 0f);
        void SetFloat(string key, float value);
        string GetString(string key, string defaultValue = "");
        void SetString(string key, string value);
        bool HasKey(string key);
        void DeleteKey(string key);
        void DeleteAll();
        void Save();
    }

    public sealed class UnityPlayerPrefsBackend : IPreferencesBackend
    {
        public int GetInt(string key, int defaultValue = 0) => PlayerPrefs.GetInt(key, defaultValue);
        public void SetInt(string key, int value) => PlayerPrefs.SetInt(key, value);
        public float GetFloat(string key, float defaultValue = 0f) => PlayerPrefs.GetFloat(key, defaultValue);
        public void SetFloat(string key, float value) => PlayerPrefs.SetFloat(key, value);
        public string GetString(string key, string defaultValue = "") => PlayerPrefs.GetString(key, defaultValue);
        public void SetString(string key, string value) => PlayerPrefs.SetString(key, value);
        public bool HasKey(string key) => PlayerPrefs.HasKey(key);
        public void DeleteKey(string key) => PlayerPrefs.DeleteKey(key);
        public void DeleteAll() => PlayerPrefs.DeleteAll();
        public void Save() => PlayerPrefs.Save();
    }

    public sealed class InMemoryPreferencesBackend : IPreferencesBackend
    {
        private readonly Dictionary<string, object> values = new Dictionary<string, object>(StringComparer.Ordinal);

        public int SaveCount { get; private set; }
        public int KeyCount => values.Count;

        public int GetInt(string key, int defaultValue = 0)
        {
            if (string.IsNullOrEmpty(key)) return defaultValue;
            return values.TryGetValue(key, out object v) && v is int iv ? iv : defaultValue;
        }

        public void SetInt(string key, int value)
        {
            if (string.IsNullOrEmpty(key)) return;
            values[key] = value;
        }

        public float GetFloat(string key, float defaultValue = 0f)
        {
            if (string.IsNullOrEmpty(key)) return defaultValue;
            return values.TryGetValue(key, out object v) && v is float fv ? fv : defaultValue;
        }

        public void SetFloat(string key, float value)
        {
            if (string.IsNullOrEmpty(key)) return;
            values[key] = value;
        }

        public string GetString(string key, string defaultValue = "")
        {
            if (string.IsNullOrEmpty(key)) return defaultValue;
            return values.TryGetValue(key, out object v) && v is string sv ? sv : defaultValue;
        }

        public void SetString(string key, string value)
        {
            if (string.IsNullOrEmpty(key)) return;
            values[key] = value ?? string.Empty;
        }

        public bool HasKey(string key)
        {
            return !string.IsNullOrEmpty(key) && values.ContainsKey(key);
        }

        public void DeleteKey(string key)
        {
            if (string.IsNullOrEmpty(key)) return;
            values.Remove(key);
        }

        public void DeleteAll()
        {
            values.Clear();
        }

        public void Save()
        {
            SaveCount++;
        }
    }

    public static class PreferenceStore
    {
#if UNITY_EDITOR
        private const string SessionInMemoryKey = "Canal420_PreferenceStore_SessionInMemory";
#endif
        private static IPreferencesBackend activeBackend = CreateDefaultBackend();

        public static IPreferencesBackend CurrentBackend => activeBackend;
        public static bool IsUsingTestBackend => activeBackend != null && !(activeBackend is UnityPlayerPrefsBackend);

        private static bool IsIsolatedPrefsRequested()
        {
            if (string.Equals(Environment.GetEnvironmentVariable("C420_ISOLATED_PREFS"), "1", StringComparison.Ordinal))
                return true;

            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length; i++)
            {
                if (string.Equals(args[i], "--c420-isolated-prefs", StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }

        private static IPreferencesBackend CreateDefaultBackend()
        {
#if UNITY_EDITOR
            if (UnityEditor.SessionState.GetBool(SessionInMemoryKey, false))
            {
                return new InMemoryPreferencesBackend();
            }
#endif
            if (IsIsolatedPrefsRequested())
            {
                return new InMemoryPreferencesBackend();
            }
            return new UnityPlayerPrefsBackend();
        }

#if UNITY_EDITOR
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetBackendOnSubsystemRegistration()
        {
            activeBackend = CreateDefaultBackend();
        }

        public static void SetSessionInMemoryBackendForTests(bool enabled)
        {
            UnityEditor.SessionState.SetBool(SessionInMemoryKey, enabled);
            activeBackend = enabled
                ? (IPreferencesBackend)new InMemoryPreferencesBackend()
                : new UnityPlayerPrefsBackend();
        }
#endif

        public static IDisposable OverrideForTests(IPreferencesBackend overrideBackend)
        {
            if (overrideBackend == null)
                throw new ArgumentNullException(nameof(overrideBackend));

            IPreferencesBackend previous = activeBackend;
            activeBackend = overrideBackend;
            return new OverrideScope(previous);
        }

        public static void ResetBackend()
        {
            activeBackend = IsIsolatedPrefsRequested()
                ? (IPreferencesBackend)new InMemoryPreferencesBackend()
                : new UnityPlayerPrefsBackend();
        }

        public static int GetInt(string key, int defaultValue = 0) => activeBackend.GetInt(key, defaultValue);
        public static void SetInt(string key, int value) => activeBackend.SetInt(key, value);
        public static float GetFloat(string key, float defaultValue = 0f) => activeBackend.GetFloat(key, defaultValue);
        public static void SetFloat(string key, float value) => activeBackend.SetFloat(key, value);
        public static string GetString(string key, string defaultValue = "") => activeBackend.GetString(key, defaultValue);
        public static void SetString(string key, string value) => activeBackend.SetString(key, value);
        public static bool HasKey(string key) => activeBackend.HasKey(key);
        public static void DeleteKey(string key) => activeBackend.DeleteKey(key);
        public static void DeleteAll() => activeBackend.DeleteAll();
        public static void Save() => activeBackend.Save();

        private sealed class OverrideScope : IDisposable
        {
            private readonly IPreferencesBackend previous;
            private bool disposed;

            public OverrideScope(IPreferencesBackend previous)
            {
                this.previous = previous;
            }

            public void Dispose()
            {
                if (disposed) return;
                disposed = true;
                activeBackend = previous ?? new UnityPlayerPrefsBackend();
            }
        }
    }
}
