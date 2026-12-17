using UnityEngine;

namespace Canal420.Core
{
    /// <summary>
    /// Semantic deterministic anchor identifier attached to generated greybox assemblies
    /// and sub-parts in the editable scene so sparse manual overrides survive builder
    /// regeneration. Stripped at PlayMode/build scene processing in PrepareGameGeometry.
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("")]
    public sealed class Canal420AnchorId : MonoBehaviour
    {
        [SerializeField] private string stableId = string.Empty;

        public string StableId
        {
            get => stableId;
            internal set => stableId = NormalizeId(value);
        }

        internal static string NormalizeId(string raw)
        {
            return string.IsNullOrWhiteSpace(raw) ? string.Empty : raw.Trim();
        }
    }
}
