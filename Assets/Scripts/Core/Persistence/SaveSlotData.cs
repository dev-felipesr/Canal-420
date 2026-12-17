using System;
using System.Collections.Generic;

namespace Canal420.Core.Persistence
{
    [Serializable]
    public sealed class SavedDocumentRecord
    {
        public string title = string.Empty;
        public string body = string.Empty;
        public int style = 0;
        public int dayDiscovered = 1;
    }

    [Serializable]
    public sealed class SavedClueRecord
    {
        public string id = string.Empty;
        public string title = string.Empty;
        public string detail = string.Empty;
        public int dayDiscovered = 1;
    }

    [Serializable]
    public sealed class SaveSlotData
    {
        public const int CurrentSchemaVersion = 1;

        public int schemaVersion = CurrentSchemaVersion;
        public int currentDayIndex = 1;
        public List<string> completedFlags = new List<string>();
        public List<string> discoveredDocumentIds = new List<string>();
        public List<string> discoveredClueIds = new List<string>();
        public List<string> carryOverItemIds = new List<string>();
        public List<SavedDocumentRecord> journalDocuments = new List<SavedDocumentRecord>();
        public List<SavedClueRecord> journalClues = new List<SavedClueRecord>();
        public bool migratedFromLegacyPlayerPrefs = false;
        public string savedUtcIso = string.Empty;
    }
}
