using System.Collections;
using Canal420.UI;
using UnityEngine;

namespace Canal420.Core
{
    // Gameplay may be blocked even when timeScale is still 1 (reader, journal, safe).
    internal static class NarrativeTime
    {
        internal static float DeltaTime => ObjectiveHUD.IsGameplayInputSuppressed ? 0f : Time.deltaTime;

        internal static IEnumerator Wait(float seconds)
        {
            // Task completion can start a timer one call before the reader opens.
            do
            {
                yield return null;
                seconds -= DeltaTime;
            } while (seconds > 0f);
        }
    }
}
