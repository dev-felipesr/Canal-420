using UnityEngine;

namespace Canal420.Core
{
    // Explicit opt-out marker preventing MarkPropSelectionRoots from marking
    // sub-assemblies (e.g., coat-rack hooks) that would steal clicks from their parent.
    // Stripped from the processed game scene alongside PropSelectionRoot.
    [DisallowMultipleComponent, AddComponentMenu("")]
    public sealed class PropSelectionOptOut : MonoBehaviour { }
}
