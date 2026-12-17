using UnityEngine;
using Canal420.Effects;

namespace Canal420.Core.Campaign
{
    [CreateAssetMenu(fileName = "LightingMood_Day", menuName = "Canal 420/Campaign/Lighting Mood Preset")]
    public sealed class LightingMoodPresetSO : ScriptableObject
    {
        public string moodId = "day_01";
        public Color ambientSkyColor = InteriorLightingController.DayOneSky;
        public Color ambientEquatorColor = InteriorLightingController.DayOneEquator;
        public Color ambientGroundColor = InteriorLightingController.DayOneGround;
        public Color fogColor = InteriorLightingController.DayOneFog;
        public float fogDensity = InteriorLightingController.DayOneFogDensity;
        public float reflectionIntensity = InteriorLightingController.DayOneProbeIntensity;
        public float probeIntensity = InteriorLightingController.DayOneProbeIntensity;
        public float dawnFactor = 0f;
        public int dayAmbienceMood = 1;
        public PsychologicalState psychologicalState = PsychologicalState.Day1_Burnout;
        public bool startsInBlackout = false;
    }
}
