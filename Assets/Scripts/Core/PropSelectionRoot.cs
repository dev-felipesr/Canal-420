using UnityEngine;

namespace Canal420.Core
{
    // Unity selects the assembled prop on the first Scene click. Its children
    // remain independently selectable. Removed from the processed game scene.
    [SelectionBase, DisallowMultipleComponent, AddComponentMenu("")]
    public sealed class PropSelectionRoot : MonoBehaviour { }
}
