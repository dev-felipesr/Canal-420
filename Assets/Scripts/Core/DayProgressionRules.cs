using System;
using System.Collections.Generic;

namespace Canal420.Core
{
    internal static class DayProgressionRules
    {
        internal static bool HasCompletedDay1Tasks(HashSet<string> completed, List<string> required)
        {
            if (required == null) return true;
            foreach (string id in required)
            {
                if (!string.IsNullOrWhiteSpace(id) && !completed.Contains(id.Trim().ToLowerInvariant()))
                    return false;
            }
            return true;
        }

        internal static bool CanStartDay2News(HashSet<string> events, int eventThreshold)
        {
            return events.Contains("frascos_calmantes_dia2")
                && events.Contains("secretaria_fita_dia2")
                && (events.Contains("sussurros_porta_trancada") || events.Count >= Math.Max(3, eventThreshold));
        }

        internal static string NextDay3Objective(bool hasKey, bool hasPower, bool frameFell,
            bool hasFuse, bool panelChecked, bool tookCapsule, bool hasFlashlight)
        {
            if (hasKey) return "destrancar_porta_dia3";
            if (hasPower) return frameFell ? "cofre_1009_dia3" : "retrato_margaret_dia3";
            if (hasFuse) return "restaurar_energia_dia3";
            if (panelChecked) return "pegar_fusivel_dia3";
            if (frameFell || tookCapsule) return "restaurar_energia_dia3";
            return hasFlashlight ? "engolir_capsula_dia3" : "pegar_lanterna_dia3";
        }

        internal static string CanonicalClueId(string id)
        {
            return id == "calendario_d3_opc" ? "calendario_folha_anterior_opc" : id;
        }
    }

    // One visit begins on unlocking the door. Only time inside the room counts.
    internal sealed class DaughtersRoomVisit
    {
        private float deepSeconds;
        private float? propDelay;
        internal float InsideSeconds { get; private set; }
        internal bool IsInside { get; private set; }
        internal bool HasInspectedProp => propDelay.HasValue;
        internal bool MusicBoxPlayed { get; private set; }

        internal void Inspect(string id)
        {
            float delay;
            switch (id)
            {
                case "qf_cama_filha_1":
                case "qf_cama_filha_2": delay = 1.15f; break;
                case "qf_boneca_mesa": delay = 0.95f; break;
                case "qf_caixinha_musica":
                    MusicBoxPlayed = true;
                    delay = 2.35f;
                    break;
                default: return;
            }
            propDelay = Math.Min(delay, propDelay ?? delay);
        }

        internal bool ShouldSlam(float x, float z, float deltaTime)
        {
            IsInside = x >= 2.74f && x <= 6.34f && z >= 0.60f && z <= 6.04f;
            if (!IsInside)
            {
                deepSeconds = 0f;
                return false;
            }

            InsideSeconds += deltaTime;
            deepSeconds = x >= 4.45f ? deepSeconds + deltaTime : 0f;
            if (propDelay.HasValue) propDelay -= deltaTime;
            return deepSeconds >= 0.20f || InsideSeconds >= 18f || propDelay <= 0f;
        }
    }
}
