using System.Collections.Generic;
using UnityEngine;

namespace Canal420.Core.Campaign
{
    [CreateAssetMenu(fileName = "Day_01", menuName = "Canal 420/Campaign/Day Definition")]
    public sealed class DayDefinitionSO : ScriptableObject
    {
        public int dayNumber = 1;
        public GameDay gameDay = GameDay.Day1;
        public string displayTitle = "DIA 1";
        public string displaySubtitle = string.Empty;
        public string spawnPointName = "Spawn_Dia1";
        public string scenePropsRootName = "Props_Dia1";
        public GameObject dayPropsPrefab;
        public bool requiresFlashlight = false;
        public bool startsInBlackout = false;
        public bool isEpilogueOrFinale = false;
        public LightingMoodPresetSO lightingMood;
        public List<string> requiredTaskIds = new List<string>();
        public List<DocumentDefinitionSO> dayDocuments = new List<DocumentDefinitionSO>();
        public List<ItemDefinitionSO> dayItems = new List<ItemDefinitionSO>();
    }
}
