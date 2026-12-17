using UnityEngine;

namespace Canal420.Core.Campaign
{
    [CreateAssetMenu(fileName = "Item_Entry", menuName = "Canal 420/Campaign/Item Definition")]
    public sealed class ItemDefinitionSO : ScriptableObject
    {
        public string itemId = string.Empty;
        public string displayName = string.Empty;
        public string subtitleHint = string.Empty;
        public string inspectTargetName = string.Empty;
        [TextArea(2, 5)]
        public string description = string.Empty;
        public bool isKeyItem = true;
        public int dayAcquired = 1;
        public GameObject inspectPreviewPrefab;
    }
}
