using System;
using System.Collections;
using UnityEngine;
using Canal420.Audio;
using Canal420.Effects;
using Canal420.Interaction;
using Canal420.Player;
using Canal420.UI;

namespace Canal420.Core
{
    public class Day3ConditionController : MonoBehaviour
    {
        public static Day3ConditionController Instance { get; private set; }

        private PlayerController player;
        private SanityEffects sanityEffects;
        private Canal420AudioManager audioManager;
        private ObjectiveHUD objectiveHUD;

        private bool day3MandatoryPillTaken = false;
        private bool day3BaseStimulantActive = false;
        private int day3CapsulesConsumedCount = 0;
        private bool day3PostCrashVertigoActive = false;
        private float day3BlackoutVertigo01 = 0f;
        private float day3VertigoHeartbeatTimer = 0f;
        private bool day3Phase1VertigoHintShown = false;
        private bool day3Phase2VertigoHintShown = false;
        private bool day3VertigoWasDrivingModulation = false;
        private bool isStimulantBoostOrReboundActive = false;
        private Coroutine stimulantEffectCoroutine;

        public bool Day3MandatoryPillTaken => day3MandatoryPillTaken;
        public bool Day3BaseStimulantActive => day3BaseStimulantActive;
        public int Day3CapsulesConsumedCount => day3CapsulesConsumedCount;
        public bool Day3PostCrashVertigoActive => day3PostCrashVertigoActive;
        public float Day3BlackoutVertigo01 => day3BlackoutVertigo01;
        public bool IsStimulantBoostOrReboundActive => isStimulantBoostOrReboundActive;

        internal void SetStimulantStateForTests(bool mandatoryPillTaken, bool boostOrReboundActive)
        {
            day3MandatoryPillTaken = mandatoryPillTaken;
            isStimulantBoostOrReboundActive = boostOrReboundActive;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            Instance = null;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        public void BindDependencies(
            PlayerController playerRef,
            SanityEffects sanityRef,
            Canal420AudioManager audioRef,
            ObjectiveHUD hudRef)
        {
            player = playerRef;
            sanityEffects = sanityRef;
            audioManager = audioRef;
            objectiveHUD = hudRef;
        }

        public void ResetForDay(GameDay day)
        {
            StopAndResetImmediate(clearPlayerDrugState: true);
            day3MandatoryPillTaken = false;
            day3BaseStimulantActive = false;
            day3CapsulesConsumedCount = 0;
            day3PostCrashVertigoActive = false;
            day3BlackoutVertigo01 = 0f;
            day3VertigoHeartbeatTimer = 0f;
            day3Phase1VertigoHintShown = false;
            day3Phase2VertigoHintShown = false;
            day3VertigoWasDrivingModulation = false;
        }

        public void RegisterMandatoryPillTaken()
        {
            day3MandatoryPillTaken = true;
            day3BaseStimulantActive = true;
        }

        public void ClearBaseStimulantIfPendingNewspaperCrash(bool hasPendingNewspaperCrash)
        {
            if (hasPendingNewspaperCrash)
            {
                day3BaseStimulantActive = false;
            }
        }

        public void RegisterStimulantCapsuleConsumed()
        {
            day3CapsulesConsumedCount++;
            day3PostCrashVertigoActive = false;
            day3BlackoutVertigo01 = 0f;
            day3VertigoHeartbeatTimer = 0f;
            day3VertigoWasDrivingModulation = false;
        }

        public void ClearStimulantCoroutineOnly()
        {
            if (stimulantEffectCoroutine != null)
            {
                StopCoroutine(stimulantEffectCoroutine);
                stimulantEffectCoroutine = null;
            }
            isStimulantBoostOrReboundActive = false;
            day3BlackoutVertigo01 = 0f;
            day3VertigoHeartbeatTimer = 0f;
            day3VertigoWasDrivingModulation = false;
            if (audioManager != null) audioManager.SetStimulantRoomToneClarity(0f);
            if (sanityEffects != null) sanityEffects.ClearStimulantModulationImmediate();
            if (player != null) player.ResetChemicalEffectsImmediate();
        }

        public void UpdateSystemicVertigo(
            GameDay currentDay,
            bool isTransitioning,
            bool day3DoorTrapWaitingForEntry,
            int completedDay3CluesCount)
        {
            bool activeWindow = currentDay == GameDay.Day3
                && !isTransitioning
                && !day3DoorTrapWaitingForEntry
                && !isStimulantBoostOrReboundActive
                && player != null
                && ((!day3MandatoryPillTaken && InventoryState.HasItem("lanterna_dia3")) || day3PostCrashVertigoActive);

            if (!activeWindow)
            {
                if (!isStimulantBoostOrReboundActive && (day3BlackoutVertigo01 > 0.001f || day3VertigoWasDrivingModulation))
                {
                    day3BlackoutVertigo01 = Mathf.MoveTowards(day3BlackoutVertigo01, 0f, Time.deltaTime * 1.5f);
                    if (player != null)
                    {
                        player.SetChemicalVertigo(day3BlackoutVertigo01);
                    }
                    if (day3BlackoutVertigo01 <= 0.001f)
                    {
                        day3BlackoutVertigo01 = 0f;
                        day3VertigoWasDrivingModulation = false;
                        if (sanityEffects != null) sanityEffects.ClearStimulantModulationImmediate();
                    }
                    else if (sanityEffects != null)
                    {
                        sanityEffects.SetStimulantModulation(0f, day3BlackoutVertigo01 * 0.72f, 0f);
                    }
                }
                return;
            }

            bool isMoving = player.Controller != null && new Vector2(player.Controller.velocity.x, player.Controller.velocity.z).magnitude > 0.25f;
            float clueScale = Mathf.Clamp01((completedDay3CluesCount + (InventoryState.HasDay3CorridorPower ? 1 : 0)) / 4f);
            float moveRate = Mathf.Lerp(0.055f, 0.095f, clueScale) * (player.IsSprinting ? 1.35f : 1.0f);
            float idleFloor = day3PostCrashVertigoActive ? 0.28f : 0.22f;

            if (isMoving)
            {
                day3BlackoutVertigo01 = Mathf.MoveTowards(day3BlackoutVertigo01, 0.92f, Time.deltaTime * moveRate);
            }
            else
            {
                day3BlackoutVertigo01 = Mathf.MoveTowards(day3BlackoutVertigo01, idleFloor, Time.deltaTime * 0.12f);
            }

            player.SetChemicalVertigo(day3BlackoutVertigo01);

            float beatPulse01 = 0f;
            if (day3BlackoutVertigo01 >= 0.45f)
            {
                float sev = Mathf.InverseLerp(0.45f, 0.92f, day3BlackoutVertigo01);
                float interval = Mathf.Lerp(1.25f, 0.78f, sev);
                day3VertigoHeartbeatTimer -= Time.deltaTime;
                if (day3VertigoHeartbeatTimer <= 0f)
                {
                    day3VertigoHeartbeatTimer = interval;
                    if (audioManager != null)
                    {
                        float beatVol = Mathf.Lerp(0.42f, 0.86f, sev);
                        float beatPitch = Mathf.Lerp(1.02f, 0.90f, sev);
                        audioManager.PlayFoley2D(FoleySoundId.HeavyHeartbeatThud, beatVol, beatPitch);
                    }
                }

                float sinceBeat = Mathf.Max(0f, interval - day3VertigoHeartbeatTimer);
                if (sinceBeat < 0.72f)
                {
                    beatPulse01 = Mathf.Clamp01(Mathf.Exp(-sinceBeat * 5.8f) + 0.52f * Mathf.Exp(-Mathf.Abs(sinceBeat - 0.175f) * 20f));
                }
            }
            else
            {
                day3VertigoHeartbeatTimer = 0f;
            }

            if (sanityEffects != null)
            {
                sanityEffects.SetStimulantModulation(0f, day3BlackoutVertigo01 * 0.72f, beatPulse01);
            }
            day3VertigoWasDrivingModulation = true;

            if (day3BlackoutVertigo01 >= 0.48f && (InteractionSystem.Instance == null || !InteractionSystem.Instance.IsDocumentOpen))
            {
                if (!day3MandatoryPillTaken && !day3Phase1VertigoHintShown)
                {
                    day3Phase1VertigoHintShown = true;
                    if (InteractionSystem.Instance != null)
                    {
                        InteractionSystem.Instance.ShowSubtitle(
                            "Minha vista tá escurecendo de novo... preciso tomar aquelas pílulas na sala antes que eu apague.",
                            5.6f);
                    }
                    if (objectiveHUD != null)
                    {
                        objectiveHUD.SetObjectiveVisible("engolir_capsula_dia3", true);
                    }
                }
                else if (day3PostCrashVertigoActive && day3CapsulesConsumedCount < 2 && !day3Phase2VertigoHintShown)
                {
                    day3Phase2VertigoHintShown = true;
                    if (InteractionSystem.Instance != null)
                    {
                        InteractionSystem.Instance.ShowSubtitle(
                            "A tontura voltou com tudo... ainda tem mais uma cápsula na cartela da sala.",
                            5.6f);
                    }
                    if (objectiveHUD != null)
                    {
                        objectiveHUD.SetObjectiveVisible("engolir_capsula_dia3", true);
                    }
                }
            }
        }

        public bool CanConsumeStimulantCapsule(
            GameDay currentDay,
            bool isTransitioning,
            bool day3DoorTrapWaitingForEntry,
            bool hasPendingNewspaperClue,
            out string blockedReason,
            Action onMissingFlashlightRefreshObjective)
        {
            blockedReason = string.Empty;
            if (currentDay != GameDay.Day3 || isTransitioning || day3DoorTrapWaitingForEntry)
            {
                blockedReason = "Agora não.";
                return false;
            }

            if (!InventoryState.HasItem("lanterna_dia3"))
            {
                blockedReason = "Tá escuro demais, não consigo nem ver o que tô pegando.";
                onMissingFlashlightRefreshObjective?.Invoke();
                return false;
            }

            // The clipping may be waiting behind another clue. Do not consume a dose
            // that its pending crash would immediately cancel.
            if (isStimulantBoostOrReboundActive || hasPendingNewspaperClue)
                return false;

            return true;
        }

        public void TriggerDrySwallowBoost(
            GameDay currentDay,
            bool isTransitioning,
            bool day3DoorTrapWaitingForEntry,
            Func<bool> shouldAbort)
        {
            if (currentDay != GameDay.Day3 || isTransitioning || day3DoorTrapWaitingForEntry)
                return;

            float startSpeedBlend = player != null
                ? player.CurrentStimulantSpeedBlend
                : (day3BaseStimulantActive ? 1f : 0f);
            StopAndResetImmediate(clearPlayerDrugState: false);
            stimulantEffectCoroutine = StartCoroutine(RunStimulantDrySwallowRoutine(startSpeedBlend, shouldAbort));
        }

        public void BeginNewspaperChemicalCrash(
            GameDay currentDay,
            bool isTransitioning,
            bool day3DoorTrapWaitingForEntry,
            Func<bool> shouldAbort)
        {
            day3BaseStimulantActive = false;
            if (currentDay != GameDay.Day3 || isTransitioning || day3DoorTrapWaitingForEntry)
            {
                StopAndResetImmediate(clearPlayerDrugState: true);
                return;
            }

            float startSpeedBlend = player != null ? player.CurrentStimulantSpeedBlend : 1f;
            float startRebound = sanityEffects != null ? sanityEffects.CurrentChemicalRebound01 : 0f;
            if (stimulantEffectCoroutine != null)
            {
                StopCoroutine(stimulantEffectCoroutine);
                stimulantEffectCoroutine = null;
            }
            if (audioManager != null) audioManager.SetStimulantRoomToneClarity(0f);
            stimulantEffectCoroutine = StartCoroutine(RunNewspaperChemicalCrashRoutine(startSpeedBlend, startRebound, shouldAbort));
        }

        public void StopAndResetImmediate(bool clearPlayerDrugState)
        {
            if (stimulantEffectCoroutine != null)
            {
                StopCoroutine(stimulantEffectCoroutine);
                stimulantEffectCoroutine = null;
            }

            isStimulantBoostOrReboundActive = false;
            day3BlackoutVertigo01 = 0f;
            day3VertigoHeartbeatTimer = 0f;
            day3VertigoWasDrivingModulation = false;
            if (audioManager != null) audioManager.SetStimulantRoomToneClarity(0f);
            if (sanityEffects != null) sanityEffects.ClearStimulantModulationImmediate();

            if (player != null)
            {
                if (clearPlayerDrugState)
                {
                    player.SetActivatingDrugEffect(false);
                }
                player.ResetChemicalEffectsImmediate();
            }
        }

        private IEnumerator RunStimulantDrySwallowRoutine(float startSpeedBlend, Func<bool> shouldAbort)
        {
            const float stabilizeDuration = 14.0f;
            const float reboundDuration = 8.0f;
            const float totalDuration = stabilizeDuration + reboundDuration;
            const float beatInterval = 0.86f;

            isStimulantBoostOrReboundActive = true;
            float elapsed = 0f;
            float nextBeatTime = stabilizeDuration + 0.12f;
            float lastBeatTime = -10f;

            while (elapsed < totalDuration)
            {
                if (shouldAbort != null && shouldAbort())
                {
                    StopAndResetImmediate(clearPlayerDrugState: !day3BaseStimulantActive);
                    yield break;
                }

                float dt = NarrativeTime.DeltaTime;
                if (dt <= 0f)
                {
                    yield return null;
                    continue;
                }
                elapsed += dt;

                if (elapsed < stabilizeDuration)
                {
                    float rampIn = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / 1.10f));
                    float tailFade = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((elapsed - (stabilizeDuration - 1.15f)) / 1.15f));
                    float stab01 = rampIn * tailFade;
                    float currentSpeedBlend = Mathf.Lerp(startSpeedBlend, 1f, rampIn);

                    if (player != null)
                    {
                        player.SetChemicalEffectModifiers(
                            speedBlend01: currentSpeedBlend,
                            speedMultiplier: 1f,
                            lookDrag01: 0f,
                            eyeDropMeters: 0f,
                            pitchOffsetDeg: 0f,
                            rollOffsetDeg: 0f,
                            fovOffsetDeg: 0.9f * stab01);
                    }

                    if (sanityEffects != null) sanityEffects.SetStimulantModulation(stab01, 0f, 0f);
                    if (audioManager != null) audioManager.SetStimulantRoomToneClarity(stab01);
                }
                else
                {
                    float rebElapsed = elapsed - stabilizeDuration;
                    float u = Mathf.Clamp01(rebElapsed / reboundDuration);
                    float rise = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(u / 0.22f));
                    float recover = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((u - 0.66f) / 0.34f));
                    float rebound01 = rise * recover;

                    if (elapsed >= nextBeatTime && rebound01 > 0.16f)
                    {
                        lastBeatTime = elapsed;
                        nextBeatTime = elapsed + beatInterval;
                        float beatVol = Mathf.Lerp(0.55f, 0.94f, rebound01);
                        float beatPitch = Mathf.Lerp(1.04f, 0.90f, u);
                        if (audioManager != null) audioManager.PlayFoley2D(FoleySoundId.HeavyHeartbeatThud, beatVol, beatPitch);
                    }

                    float sinceBeat = elapsed - lastBeatTime;
                    float beatPulse01 = (sinceBeat >= 0f && sinceBeat < 0.72f)
                        ? Mathf.Clamp01(Mathf.Exp(-sinceBeat * 5.8f) + 0.56f * Mathf.Exp(-Mathf.Abs(sinceBeat - 0.175f) * 20f))
                        : 0f;

                    float speedBlend = day3BaseStimulantActive ? 1f : Mathf.Lerp(1f, 0f, Mathf.SmoothStep(0f, 1f, u));
                    float speedMult = 1f - (0.12f * rebound01);
                    float fovNarrow = -rebound01 * (2.5f + 1.8f * beatPulse01);
                    float camWeightPitch = rebound01 * (1.45f + 0.55f * beatPulse01);
                    float camWeightRoll = Mathf.Sin(elapsed * 1.85f) * 1.10f * rebound01;

                    if (player != null)
                    {
                        player.SetChemicalEffectModifiers(
                            speedBlend01: speedBlend,
                            speedMultiplier: speedMult,
                            lookDrag01: rebound01 * 0.85f,
                            eyeDropMeters: rebound01 * 0.045f,
                            pitchOffsetDeg: camWeightPitch,
                            rollOffsetDeg: camWeightRoll,
                            fovOffsetDeg: fovNarrow);
                    }

                    if (sanityEffects != null) sanityEffects.SetStimulantModulation(0f, rebound01, beatPulse01);
                    if (audioManager != null) audioManager.SetStimulantRoomToneClarity(0f);
                }

                yield return null;
            }

            StopAndResetImmediate(clearPlayerDrugState: !day3BaseStimulantActive);
        }

        private IEnumerator RunNewspaperChemicalCrashRoutine(
            float startSpeedBlend,
            float startRebound,
            Func<bool> shouldAbort)
        {
            const float crashDuration = 4.6f;
            const float beatInterval = 0.92f;

            isStimulantBoostOrReboundActive = true;
            float clampedStartSpeed = Mathf.Clamp01(startSpeedBlend);
            float clampedStartRebound = Mathf.Clamp01(startRebound);
            float elapsed = 0f;
            float nextBeatTime = 0.25f;
            float lastBeatTime = -10f;

            while (elapsed < crashDuration)
            {
                if (shouldAbort != null && shouldAbort())
                {
                    StopAndResetImmediate(clearPlayerDrugState: true);
                    yield break;
                }

                float dt = NarrativeTime.DeltaTime;
                if (dt <= 0f)
                {
                    yield return null;
                    continue;
                }
                elapsed += dt;
                float u = Mathf.Clamp01(elapsed / crashDuration);

                float speedBlend = Mathf.Lerp(clampedStartSpeed, 0f, Mathf.SmoothStep(0f, 1f, u));
                float waveEnv = Mathf.Sin(u * Mathf.PI);
                float carryEnv = clampedStartRebound * (1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(u / 0.35f)));
                float crashEnv = Mathf.Clamp01(Mathf.Max(waveEnv, carryEnv));
                float speedMult = 1f - (0.09f * crashEnv);

                if (elapsed >= nextBeatTime && crashEnv > 0.24f)
                {
                    lastBeatTime = elapsed;
                    nextBeatTime = elapsed + beatInterval;
                    if (audioManager != null) audioManager.PlayFoley2D(FoleySoundId.HeavyHeartbeatThud, 0.62f + 0.28f * crashEnv, Mathf.Lerp(0.96f, 0.84f, u));
                }

                float sinceBeat = elapsed - lastBeatTime;
                float beatPulse01 = (sinceBeat >= 0f && sinceBeat < 0.72f)
                    ? Mathf.Clamp01(Mathf.Exp(-sinceBeat * 5.8f) + 0.52f * Mathf.Exp(-Mathf.Abs(sinceBeat - 0.175f) * 20f))
                    : 0f;

                if (player != null)
                {
                    player.SetChemicalEffectModifiers(
                        speedBlend01: speedBlend,
                        speedMultiplier: speedMult,
                        lookDrag01: crashEnv * 0.78f,
                        eyeDropMeters: crashEnv * 0.040f,
                        pitchOffsetDeg: crashEnv * (1.25f + 0.45f * beatPulse01),
                        rollOffsetDeg: Mathf.Sin(elapsed * 1.65f) * 0.90f * crashEnv,
                        fovOffsetDeg: -crashEnv * (2.2f + 1.3f * beatPulse01));
                }

                if (sanityEffects != null) sanityEffects.SetStimulantModulation(0f, crashEnv * 0.88f, beatPulse01);
                if (audioManager != null) audioManager.SetStimulantRoomToneClarity(0f);

                yield return null;
            }

            StopAndResetImmediate(clearPlayerDrugState: true);
            if ((shouldAbort == null || !shouldAbort()) && day3CapsulesConsumedCount < 2)
            {
                day3PostCrashVertigoActive = true;
                day3BlackoutVertigo01 = 0.22f;
            }
        }
    }
}
