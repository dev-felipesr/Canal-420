using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using Canal420.Core.Campaign;

namespace Canal420.Core.Persistence
{
    /// <summary>
    /// Atomic, versioned JSON persistence service for campaign progress and journal records
    /// (stored under Application.persistentDataPath/saves/slot_0.json + .bak), strictly separated
    /// from machine-local settings in SettingsStore/PreferenceStore.
    /// </summary>
    public static class SaveStorageService
    {
        public const string LegacyPrefKeySavedDay = "Canal420_SavedDay";
        public const string SavesFolderName = "saves";
        public const string PrimarySlotFileName = "slot_0.json";
        public const string BackupSlotFileName = "slot_0.json.bak";
        public const string TempSlotFileName = "slot_0.json.tmp";

#if UNITY_EDITOR
        private const string SessionTestSaveRootKey = "Canal420_SaveStorage_SessionTestRoot";
#endif
        private static string saveRootOverride = LoadInitialSaveRootOverride();
        private static readonly UTF8Encoding Utf8NoBom = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);

        private static string LoadInitialSaveRootOverride()
        {
#if UNITY_EDITOR
            string sessionDir = UnityEditor.SessionState.GetString(SessionTestSaveRootKey, string.Empty);
            if (!string.IsNullOrEmpty(sessionDir))
                return sessionDir;
#endif
            string envDir = Environment.GetEnvironmentVariable("C420_ISOLATED_SAVE_DIR");
            if (!string.IsNullOrWhiteSpace(envDir))
                return Path.GetFullPath(envDir);

            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length; i++)
            {
                string arg = args[i];
                if (string.IsNullOrEmpty(arg))
                    continue;

                const string prefix = "--c420-isolated-save-dir=";
                if (arg.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                {
                    string val = arg.Substring(prefix.Length).Trim();
                    if (!string.IsNullOrWhiteSpace(val))
                        return Path.GetFullPath(val);
                }
                else if (string.Equals(arg, "--c420-isolated-save-dir", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
                {
                    string val = args[i + 1]?.Trim();
                    if (!string.IsNullOrWhiteSpace(val))
                        return Path.GetFullPath(val);
                }
            }

            return null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            saveRootOverride = LoadInitialSaveRootOverride();
        }

        public static bool IsUsingTestSaveRoot => !string.IsNullOrEmpty(saveRootOverride);

        public static string ActiveSaveRootDirectory
        {
            get
            {
                if (!string.IsNullOrEmpty(saveRootOverride))
                    return saveRootOverride;

                return Path.Combine(Application.persistentDataPath, SavesFolderName);
            }
        }

        public static string PrimarySlotPath => Path.Combine(ActiveSaveRootDirectory, PrimarySlotFileName);
        public static string BackupSlotPath => Path.Combine(ActiveSaveRootDirectory, BackupSlotFileName);
        public static string TempSlotPath => Path.Combine(ActiveSaveRootDirectory, TempSlotFileName);

        public static IDisposable OverrideSaveRootForTests(string tempDirectory)
        {
            if (string.IsNullOrWhiteSpace(tempDirectory))
                throw new ArgumentException("Test save root directory must be non-empty.", nameof(tempDirectory));

            string previous = saveRootOverride;
            string full = Path.GetFullPath(tempDirectory);
            Directory.CreateDirectory(full);
            saveRootOverride = full;
#if UNITY_EDITOR
            UnityEditor.SessionState.SetString(SessionTestSaveRootKey, full);
#endif
            return new OverrideScope(previous);
        }

        public static void ClearSaveRootOverrideForTests()
        {
            saveRootOverride = null;
#if UNITY_EDITOR
            UnityEditor.SessionState.SetString(SessionTestSaveRootKey, string.Empty);
#endif
        }

        public static bool SaveSlot(SaveSlotData data)
        {
            if (data == null)
                return false;

            data.schemaVersion = SaveSlotData.CurrentSchemaVersion;
            data.currentDayIndex = CampaignSkuRules.ClampDayForActiveSku(data.currentDayIndex);
            data.savedUtcIso = DateTime.UtcNow.ToString("O");

            data.completedFlags ??= new List<string>();
            data.discoveredDocumentIds ??= new List<string>();
            data.discoveredClueIds ??= new List<string>();
            data.carryOverItemIds ??= new List<string>();
            data.journalDocuments ??= new List<SavedDocumentRecord>();
            data.journalClues ??= new List<SavedClueRecord>();

            string json = JsonUtility.ToJson(data, prettyPrint: true);
            string dir = ActiveSaveRootDirectory;
            string primaryPath = PrimarySlotPath;
            string backupPath = BackupSlotPath;
            string tempPath = TempSlotPath;

            try
            {
                Directory.CreateDirectory(dir);
                using (var fs = new FileStream(tempPath, FileMode.Create, FileAccess.Write, FileShare.None))
                using (var writer = new StreamWriter(fs, Utf8NoBom))
                {
                    writer.Write(json);
                    writer.Flush();
                    fs.Flush(flushToDisk: true);
                }

                if (File.Exists(primaryPath))
                {
                    bool primaryIsValid = TryReadValidatedSlot(primaryPath, out _);
                    if (primaryIsValid)
                    {
                        try
                        {
                            File.Replace(tempPath, primaryPath, backupPath, ignoreMetadataErrors: true);
                            return true;
                        }
                        catch (PlatformNotSupportedException)
                        {
                            File.Copy(primaryPath, backupPath, overwrite: true);
                            File.Delete(primaryPath);
                            File.Move(tempPath, primaryPath);
                            return true;
                        }
                    }

                    File.Delete(primaryPath);
                }

                File.Move(tempPath, primaryPath);
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[Canal 420 Save] Failed to save slot atomically: {ex.Message}");
                TryDeleteQuietly(tempPath);
                return false;
            }
        }

        public static bool TryLoadSlot(out SaveSlotData data, out bool recoveredFromBackup)
        {
            data = null;
            recoveredFromBackup = false;

            if (TryReadValidatedSlot(PrimarySlotPath, out data))
                return true;

            if (TryReadValidatedSlot(BackupSlotPath, out data))
            {
                recoveredFromBackup = true;
                return true;
            }

            if (TryMigrateLegacyPlayerPrefs(out data))
                return true;

            return false;
        }

        public static bool HasSaveSlot()
        {
            return TryLoadSlot(out _, out _);
        }

        public static int GetSavedDayIndex(int fallbackDay = 1)
        {
            if (TryLoadSlot(out SaveSlotData data, out _))
                return CampaignSkuRules.ClampDayForActiveSku(data.currentDayIndex);

            return CampaignSkuRules.ClampDayForActiveSku(fallbackDay);
        }

        public static void DeleteSlot()
        {
            TryDeleteQuietly(PrimarySlotPath);
            TryDeleteQuietly(BackupSlotPath);
            TryDeleteQuietly(TempSlotPath);

            if (PreferenceStore.HasKey(LegacyPrefKeySavedDay))
            {
                PreferenceStore.DeleteKey(LegacyPrefKeySavedDay);
                PreferenceStore.Save();
            }
        }

        private static bool TryMigrateLegacyPlayerPrefs(out SaveSlotData migrated)
        {
            migrated = null;
            if (!PreferenceStore.HasKey(LegacyPrefKeySavedDay))
                return false;

            int legacyDay = PreferenceStore.GetInt(LegacyPrefKeySavedDay, 0);
            if (legacyDay < 1 || legacyDay > CampaignSkuRules.FullCampaignMaxDay)
                return false;

            migrated = new SaveSlotData
            {
                schemaVersion = SaveSlotData.CurrentSchemaVersion,
                currentDayIndex = CampaignSkuRules.ClampDayForActiveSku(legacyDay),
                migratedFromLegacyPlayerPrefs = true
            };

            if (SaveSlot(migrated))
            {
                PreferenceStore.DeleteKey(LegacyPrefKeySavedDay);
                PreferenceStore.Save();
                return true;
            }

            migrated = null;
            return false;
        }

        private static bool TryReadValidatedSlot(string path, out SaveSlotData data)
        {
            data = null;
            if (string.IsNullOrEmpty(path) || !File.Exists(path))
                return false;

            try
            {
                string raw = File.ReadAllText(path, Encoding.UTF8);
                if (string.IsNullOrWhiteSpace(raw) || raw.IndexOf("\"schemaVersion\"", StringComparison.Ordinal) < 0)
                    return false;

                SaveSlotData parsed = JsonUtility.FromJson<SaveSlotData>(raw);
                if (parsed == null)
                    return false;

                if (parsed.schemaVersion < 1 || parsed.schemaVersion > SaveSlotData.CurrentSchemaVersion)
                    return false;

                if (parsed.currentDayIndex < 1 || parsed.currentDayIndex > CampaignSkuRules.FullCampaignMaxDay)
                    return false;

                parsed.completedFlags ??= new List<string>();
                parsed.discoveredDocumentIds ??= new List<string>();
                parsed.discoveredClueIds ??= new List<string>();
                parsed.carryOverItemIds ??= new List<string>();
                parsed.journalDocuments ??= new List<SavedDocumentRecord>();
                parsed.journalClues ??= new List<SavedClueRecord>();

                data = parsed;
                return true;
            }
            catch
            {
                data = null;
                return false;
            }
        }

        private static void TryDeleteQuietly(string path)
        {
            try
            {
                if (!string.IsNullOrEmpty(path) && File.Exists(path))
                    File.Delete(path);
            }
            catch
            {
                // Ignore cleanup error during recovery/reset.
            }
        }

        private sealed class OverrideScope : IDisposable
        {
            private readonly string previous;
            private bool disposed;

            public OverrideScope(string previous)
            {
                this.previous = previous;
            }

            public void Dispose()
            {
                if (disposed) return;
                disposed = true;
                saveRootOverride = previous;
#if UNITY_EDITOR
                UnityEditor.SessionState.SetString(SessionTestSaveRootKey, previous ?? string.Empty);
#endif
            }
        }
    }
}
