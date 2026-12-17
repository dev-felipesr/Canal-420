using UnityEngine;
using Canal420.Interaction;

namespace Canal420.Core.Campaign
{
    [CreateAssetMenu(fileName = "Doc_Entry", menuName = "Canal 420/Campaign/Document Definition")]
    public sealed class DocumentDefinitionSO : ScriptableObject
    {
        public string documentId = string.Empty;
        public string title = string.Empty;
        [TextArea(4, 12)]
        public string body = string.Empty;
        public DocumentStyle style = DocumentStyle.HandwrittenNote;
        public int dayIndex = 1;
        public string clueId = string.Empty;
        public string clueTitle = string.Empty;
        [TextArea(2, 5)]
        public string clueDetail = string.Empty;
        public bool isOptionalLore = false;
    }
}
