using System.Collections.Generic;
using UnityEngine;
using Canal420.Core;
using Canal420.Interaction;
using Canal420.Player;

namespace Canal420.Audio
{
    public enum FoleySoundId
    {
        None = 0,
        PaperRustle = 1,
        PaperPutAway = 2,
        PillBottleRattle = 3,
        WaterSplash = 4,
        AnsweringMachinePlay = 5,
        AnsweringMachineEmpty = 6,
        KeyPickup = 7,
        BatterySnap = 8,
        DrawerSlide = 9,
        DrawerLocked = 10,
        FuseClackSpark = 11,
        DoorOpen = 12,
        DoorClose = 13,
        DoorLocked = 14,
        DoorUnlockKey = 15,
        TVChannelClick = 16,
        KeypadBeep = 17,
        KeypadError = 18,
        KeypadUnlock = 19,
        FrameCrash = 20,
        ShadowWhoosh = 21,
        CorridorWhispers = 22,
        MargaretStinger = 23,
        ObjectiveStepTick = 24,
        GenericTouch = 25,
        WoodInspect = 26,
        ClothInspect = 27,
        MetalInspect = 28,
        GlassInspect = 29,
        WardrobeDoor = 30,
        CupboardDoor = 31,
        NightstandDrawer = 32,
        FileCabinetDrawer = 33,
        AnsweringMachineBeep = 34,
        BulbFlickerBuzz = 35,
        DistantFloorCreak = 36,
        DreadSubPulse = 37,
        EerieLullabyHum = 38,
        PhantomStepBehind = 39,
        DoorKnockWood = 40,
        GlassTap = 41,
        NeckBreath = 42,
        TinnitusRing = 43,
        LightSwitchClick = 44,
        PowerCutDown = 45,
        TVSubliminalBurst = 46,
        HeavyDoorSlamTrap = 47,
        VisceralSubShock = 48,
        CassetteTapeHauntD2 = 49,
        DryPillSwallow = 50,
        HeavyHeartbeatThud = 51,
        TVGlassThermalCrack = 52,
        PhoneHalfRingAborted = 53,
        InternalLatchForcedSlow = 54,
        FlashlightClick = 55,
        MusicBoxWinddown = 56,
        ClockTickQuartz = 57
    }

    public enum SpeechVoiceType
    {
        None = 0,
        CianThought = 1,
        BroadcastTV = 2,
        AnsweringMachine = 3
    }

    public enum TVAudioLoopMode
    {
        Off = 0,
        NormalBroadcast = 1,
        Canal420Hypnotic = 2,
        NewsStaticBleed = 3
    }

    public enum AudioBus
    {
        Master = 0,
        Ambience = 1,
        Diegetic3D = 2,
        Footsteps = 3,
        TV = 4,
        HorrorStingers = 5,
        UI = 6,
        Voice = 7
    }

    /// <summary>
    /// Limiter soft-clipping zero-GC executado no AudioListener para evitar ceifamento digital
    /// quando stingers, sub-bass e loops somam simultaneamente.
    /// </summary>
    public class Canal420MasterLimiter : MonoBehaviour
    {
        private const double ReferenceSampleRate = 48000.0;
        private const double ReferenceAttackCoeff = 0.03;
        private const double ReferenceReleaseCoeff = 0.0004;
        private static readonly double AttackTimeConstant = -1.0 / (ReferenceSampleRate * System.Math.Log(1.0 - ReferenceAttackCoeff));
        private static readonly double ReleaseTimeConstant = -1.0 / (ReferenceSampleRate * System.Math.Log(1.0 - ReferenceReleaseCoeff));

        private float limiterEnvelope = 0f;
        private volatile float lastPeakInput = 0f;
        private volatile float currentGainReductionDb = 0f;
        private volatile float attackCoeff = (float)ReferenceAttackCoeff;
        private volatile float releaseCoeff = (float)ReferenceReleaseCoeff;

        public float LastPeakInput => lastPeakInput;
        public float CurrentGainReductionDb => currentGainReductionDb;
        internal float AttackCoeffForTests => attackCoeff;
        internal float ReleaseCoeffForTests => releaseCoeff;

        private void Awake()
        {
            RefreshSampleRateCoefficients();
        }

        private void OnEnable()
        {
            RefreshSampleRateCoefficients();
            AudioSettings.OnAudioConfigurationChanged += HandleAudioConfigurationChanged;
        }

        private void OnDisable()
        {
            AudioSettings.OnAudioConfigurationChanged -= HandleAudioConfigurationChanged;
        }

        private void HandleAudioConfigurationChanged(bool deviceWasChanged)
        {
            RefreshSampleRateCoefficients();
        }

        public void RefreshSampleRateCoefficients()
        {
            ComputeCoefficientsForSampleRate(AudioSettings.outputSampleRate, out float atk, out float rel);
            attackCoeff = atk;
            releaseCoeff = rel;
        }

        internal static void ComputeCoefficientsForSampleRate(int sampleRate, out float atkCoeff, out float relCoeff)
        {
            if (sampleRate == 48000)
            {
                atkCoeff = (float)ReferenceAttackCoeff;
                relCoeff = (float)ReferenceReleaseCoeff;
                return;
            }

            double sr = sampleRate >= 8000 ? sampleRate : ReferenceSampleRate;
            atkCoeff = Mathf.Clamp((float)(1.0 - System.Math.Exp(-1.0 / (AttackTimeConstant * sr))), 0.0001f, 0.99f);
            relCoeff = Mathf.Clamp((float)(1.0 - System.Math.Exp(-1.0 / (ReleaseTimeConstant * sr))), 0.00001f, 0.99f);
        }

        private void OnAudioFilterRead(float[] data, int channels)
        {
            ProcessBufferWithCoefficients(data, channels, attackCoeff, releaseCoeff);
        }

        public void ProcessBuffer(float[] data, int channels)
        {
            ProcessBufferWithCoefficients(data, channels, attackCoeff, releaseCoeff);
        }

        internal void ProcessBufferForTests(float[] data, int channels, int sampleRate)
        {
            ComputeCoefficientsForSampleRate(sampleRate, out float atk, out float rel);
            ProcessBufferWithCoefficients(data, channels, atk, rel);
        }

        private void ProcessBufferWithCoefficients(float[] data, int channels, float atkCoeff, float relCoeff)
        {
            if (data == null || data.Length == 0 || channels <= 0)
                return;

            const float threshold = 0.85f;
            const float ceiling = 0.94f;

            float maxIn = 0f;
            float env = float.IsFinite(limiterEnvelope) ? Mathf.Max(0f, limiterEnvelope) : 0f;
            float minGain = 1f;

            for (int i = 0; i < data.Length; i += channels)
            {
                float framePeak = 0f;
                for (int c = 0; c < channels; c++)
                {
                    int idx = i + c;
                    if (idx >= data.Length) break;
                    float sample = data[idx];
                    if (!float.IsFinite(sample))
                    {
                        sample = 0f;
                        data[idx] = 0f;
                    }
                    float a = sample < 0f ? -sample : sample;
                    if (a > framePeak) framePeak = a;
                }

                if (framePeak > maxIn) maxIn = framePeak;

                if (framePeak > env)
                    env += (framePeak - env) * atkCoeff;
                else
                    env += (framePeak - env) * relCoeff;

                if (!float.IsFinite(env) || env < 0f)
                    env = 0f;

                float gain = env > threshold ? Mathf.Min(1f, ceiling / env) : 1f;
                if (gain < minGain) minGain = gain;

                for (int c = 0; c < channels; c++)
                {
                    int idx = i + c;
                    if (idx >= data.Length) break;
                    float x = data[idx] * gain;
                    if (!float.IsFinite(x))
                        x = 0f;
                    float ax = x < 0f ? -x : x;
                    if (ax > 0.85f)
                    {
                        x = x / (1f + ax * 0.12f);
                    }
                    if (x > 0.98f) x = 0.98f;
                    else if (x < -0.98f) x = -0.98f;
                    data[idx] = x;
                }
            }

            limiterEnvelope = env;
            lastPeakInput = maxIn;
            currentGainReductionDb = minGain < 0.9999f ? 20f * Mathf.Log10(Mathf.Max(0.0001f, minGain)) : 0f;
        }
    }

    public class Canal420AudioManager : MonoBehaviour
    {
        public static Canal420AudioManager Instance { get; private set; }

        private const int SampleRate = 44100;
        private const int BusCount = 8;

        [System.Serializable]
        public struct FoleyClipOverride
        {
            public FoleySoundId soundId;
            public AudioClip clip;
        }

        private struct BusState
        {
            public float userGain;
            public float duckMultiplier;
            public float targetDuckMultiplier;
            public float duckHoldTimer;
            public float attackRate;
            public float releaseRate;
        }

        private struct OcclusionSlotState
        {
            public AudioSource Source;
            public AudioLowPassFilter LowPass;
            public Vector3 TargetOffset;
            public float BaseVolume;
            public float CurrentCutoffHz;
            public float TargetCutoffHz;
            public float CurrentAttenMult;
            public float TargetAttenMult;
            public bool IsWindowSource;
            public float WindowUnobstructedCutoffHz;
        }

        private struct RoomReverbProfile
        {
            public int Room;
            public int RoomHF;
            public int RoomLF;
            public float DecayTime;
            public float DecayHFRatio;
            public int Reflections;
            public float ReflectionsDelay;
            public int Reverb;
            public float ReverbDelay;
            public float HFReference;
            public float LFReference;
            public float Diffusion;
            public float Density;
        }

        [Header("Volumes Gerais")]
        [Range(0f, 1f)] [SerializeField] private float masterVolume = 0.80f;
        [Range(0f, 1f)] [SerializeField] private float footstepVolume = 0.52f;
        [Range(0f, 1f)] [SerializeField] private float speechBlipVolume = 0.12f;
        [Range(0f, 1f)] [SerializeField] private float roomToneVolume = 0.08f;
        [Range(0f, 1f)] [SerializeField] private float foleyVolume = 0.50f;

        [Header("Sons Importados")]
        [SerializeField] private AudioClip[] customWoodSteps;
        [SerializeField] private AudioClip[] customTileSteps;
        [SerializeField] private AudioClip[] customHeavySteps;
        [SerializeField] private AudioClip customRoomTone;
        [SerializeField] private AudioClip customTVNormal;
        [SerializeField] private AudioClip customTV420;
        [SerializeField] private AudioClip customTVBleed;
        [SerializeField] private AudioClip customSpeechCian;
        [SerializeField] private AudioClip customSpeechBroadcast;
        [SerializeField] private AudioClip customSpeechTape;
        [SerializeField] private AudioClip customRainWindow;
        [SerializeField] private AudioClip customFridgeHum;
        [SerializeField] private AudioClip customBallastBuzz;
        [SerializeField] private AudioClip customDay4Bed;
        [SerializeField] private List<FoleyClipOverride> foleyOverrides = new List<FoleyClipOverride>();

        private AudioSource ui2DSource;
        private AudioSource uiMenuSource;
        private AudioSource speechBlipSource;
        private AudioSource footstepSourceA;
        private AudioSource footstepSourceB;
        private bool footstepSourceFlip = false;
        private AudioSource roomToneSource;
        private AudioSource dreadProximitySource;
        private AudioSource tvSpatialSource;
        private AudioSource binauralCueSource;

        private AudioSource[] rainWindowSources;
        private AudioSource exteriorFloorSource;
        private AudioSource fridgeHumSource;
        private AudioSource ballastBuzzSource;
        private AudioSource clockTickSource;
        private AudioSource tapeLoopSource;
        private AudioSource day4BedSource;
        private AudioReverbZone roomReverbZone;

        private const int Foley2DPoolSize = 6;
        private AudioSource[] foley2DPool;
        private readonly AudioBus[] foley2DBus = new AudioBus[Foley2DPoolSize];
        private readonly float[] foley2DBaseVol = new float[Foley2DPoolSize];
        private int foley2DPoolCursor = 0;

        private const int UIPoolSize = 2;
        private AudioSource[] uiPool;
        private readonly float[] uiBaseVol = new float[UIPoolSize];
        private int uiPoolCursor = 0;

        private const int BinauralPoolSize = 3;
        private AudioSource[] binauralPool;
        private readonly AudioBus[] binauralBus = new AudioBus[BinauralPoolSize];
        private readonly float[] binauralBaseVol = new float[BinauralPoolSize];
        private int binauralPoolCursor = 0;

        private const int Foley3DPoolSize = 12;
        private AudioSource[] foley3DPool;
        private readonly AudioBus[] foley3DBus = new AudioBus[Foley3DPoolSize];
        private readonly float[] foley3DBaseVol = new float[Foley3DPoolSize];
        private int foley3DPoolCursor = 0;

        private readonly List<AudioClip> runtimeCreatedClips = new List<AudioClip>();
        private readonly BusState[] busStates = new BusState[BusCount];
        private bool busStatesInitialized = false;

        // Real-time zero-GC occlusion state (0: TV, 1..12: foley3D, 13: fridge, 14: ballast, 15: clock, 16: tape, 17..20: rain windows)
        private const int OcclusionSlotTV = 0;
        private const int OcclusionSlotFoley3DStart = 1;
        private const int OcclusionSlotFridge = 13;
        private const int OcclusionSlotBallast = 14;
        private const int OcclusionSlotClock = 15;
        private const int OcclusionSlotTape = 16;
        private const int OcclusionSlotRainStart = 17;
        private const int MaxOcclusionSlots = 21;

        private readonly OcclusionSlotState[] occlusionSlots = new OcclusionSlotState[MaxOcclusionSlots];
        private readonly RaycastHit[] occlusionHitBuffer = new RaycastHit[48];
        private readonly Dictionary<EntityId, byte> colliderOccluderClass = new Dictionary<EntityId, byte>(256);
        private readonly Dictionary<EntityId, DoorInteractable> doorByColliderId = new Dictionary<EntityId, DoorInteractable>(16);
        private readonly HashSet<EntityId> frameUniqueDoorIds = new HashSet<EntityId>(8);
        private float nextOcclusionUpdateTime = -10f;
        private int acousticOccluderLayerMask = 0;

        private Camera cachedMainCamera;
        private Transform cachedPlayerRoot;
        private Canal420MasterLimiter masterLimiter;

        private readonly Dictionary<FoleySoundId, AudioClip> foleyClips = new Dictionary<FoleySoundId, AudioClip>();
        private AudioClip[] woodStepClips;
        private AudioClip[] tileStepClips;
        private AudioClip[] heavyStepClips;

        private AudioClip speechCianClip;
        private AudioClip speechBroadcastClip;
        private AudioClip speechTapeClip;

        private AudioClip tvNormalLoopClip;
        private AudioClip tv420LoopClip;
        private AudioClip tvBleedLoopClip;
        private AudioClip roomToneLoopClip;
        private AudioClip dreadProximityLoopClip;
        private AudioClip rainWindowLoopClip;
        private AudioClip fridgeHumLoopClip;
        private AudioClip ballastBuzzLoopClip;
        private AudioClip day4BedLoopClip;

        private float targetRoomToneVolume = 0.08f;
        private float targetRoomTonePitch = 1.0f;
        private float targetDreadWeight = 0f;
        private float baseTvSpatialTargetVolume = 0f;
        private float tvFadeMultiplier = 1f;
        private float tvFadeOutRate = 0f;
        private float silenceDuckTimer = 0f;
        private float silenceDuckMultiplier = 1f;
        private float silenceDuckRecoverySpeed = 1.2f;
        private float stimulantClarity01 = 0f;

        // Diegetic ambience & electrical grid state
        private bool isPowerGridActive = true;
        private float fridgeStartupRamp = 1f;
        private float fridgeThermostatTimer = 42f;
        private float ballastFlickerFactor = 0f;
        private bool isDay4MelancholicBedActive = false;
        private float day4BedFade01 = 0f;
        private float tapeLoopBaseVol = 0.34f;

        // Room acoustics
        private string manualRoomProfileOverride = null;
        private string currentRoomAcousticId = "QuartoCasal";
        private RoomReverbProfile activeReverbValues;
        private float smoothReverbRoom;
        private float smoothReverbRoomHF;
        private float smoothReverbRoomLF;
        private float smoothReverbReflections;
        private float smoothReverbReverb;
        private bool reverbSettled = false;
        private bool hasInitializedReverb = false;

        internal AudioClip[] CustomWoodStepsRef => customWoodSteps;
        internal AudioClip[] CustomTileStepsRef => customTileSteps;
        internal AudioClip[] CustomHeavyStepsRef => customHeavySteps;
        internal AudioClip CustomRainWindowRef => customRainWindow;
        internal AudioClip CustomFridgeHumRef => customFridgeHum;
        internal AudioClip CustomBallastBuzzRef => customBallastBuzz;
        internal AudioClip CustomDay4BedRef => customDay4Bed;
        internal List<FoleyClipOverride> FoleyOverridesRef => foleyOverrides;
        internal AudioSource RoomToneSourceRef => roomToneSource;
        internal AudioSource DreadProximitySourceRef => dreadProximitySource;
        internal AudioSource TVSpatialSourceRef => tvSpatialSource;
        internal AudioSource[] Foley2DPoolRef => foley2DPool;
        internal AudioSource[] UIPoolRef => uiPool;
        internal int ReverbApplyCountForTests { get; private set; }
        internal int OcclusionLpfWriteCountForTests { get; private set; }
        internal AudioSource[] RainWindowSourcesRef => rainWindowSources;
        internal AudioSource ExteriorFloorSourceRef => exteriorFloorSource;
        internal AudioSource FridgeHumSourceRef => fridgeHumSource;
        internal bool IsPowerGridActiveRef => isPowerGridActive;

        internal static AudioClip CreateDryPillSwallowForTests(System.Random rng) => CreateDryPillSwallow(rng);
        internal static AudioClip CreateHeavyHeartbeatThudForTests(System.Random rng) => CreateHeavyHeartbeatThud(rng);
        internal static AudioClip CreateTVGlassThermalCrackForTests(System.Random rng) => CreateTVGlassThermalCrack(rng);
        internal static AudioClip CreatePhoneHalfRingAbortedForTests(System.Random rng) => CreatePhoneHalfRingAborted(rng);
        internal static AudioClip CreateInternalLatchForcedSlowForTests(System.Random rng) => CreateInternalLatchForcedSlow(rng);
        internal static AudioClip CreateRainWindowLoopForTests(System.Random rng) => CreateRainWindowLoop(rng);
        private RoomReverbProfile targetReverbValues;

        private int lastStepIndex = -1;
        private float lastSpeechBlipTime = -10f;
        private float userMasterVolume = 0.85f;
        private float lastPreviewTickUnscaledTime = -10f;

        public float UserMasterVolume => userMasterVolume;
        public bool IsPowerGridActive => isPowerGridActive;
        public bool IsDay4MelancholicBedActive => isDay4MelancholicBedActive;
        public string CurrentRoomAcousticId => currentRoomAcousticId;
        public AudioReverbZone RoomReverbZone => roomReverbZone;
        public Canal420MasterLimiter MasterLimiter => masterLimiter;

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
            InitializeBusStates();

            WarnIfSerializedClipsMissing();

            ApplyImportedOverrides();
            SynthesizeMissingProceduralFallbacks();

            SetupCoreAudioSources();
            userMasterVolume = SettingsStore.GetVolume();
            AudioListener.volume = userMasterVolume;
            ApplyGroupedBusVolumes(
                SettingsStore.GetVoiceTVBusVolume(),
                SettingsStore.GetAmbienceSfxBusVolume(),
                SettingsStore.GetHorrorStingersBusVolume());
        }

        private void InitializeBusStates()
        {
            if (busStatesInitialized) return;
            for (int i = 0; i < BusCount; i++)
            {
                busStates[i] = new BusState
                {
                    userGain = 1f,
                    duckMultiplier = 1f,
                    targetDuckMultiplier = 1f,
                    duckHoldTimer = 0f,
                    attackRate = 12f,
                    releaseRate = 1.5f
                };
            }
            busStatesInitialized = true;
        }

        public void SetUserMasterVolume(float volume01, bool playFeedbackTick = false)
        {
            userMasterVolume = Mathf.Clamp01(volume01);
            AudioListener.volume = userMasterVolume;

            if (playFeedbackTick && userMasterVolume > 0.01f && (Time.unscaledTime - lastPreviewTickUnscaledTime) >= 0.09f)
            {
                lastPreviewTickUnscaledTime = Time.unscaledTime;
                PlayMenuClick(0.35f, UnityEngine.Random.Range(1.04f, 1.12f));
            }
        }

        public void SetBusVolume(AudioBus bus, float gain01)
        {
            InitializeBusStates();
            busStates[(int)bus].userGain = Mathf.Clamp01(gain01);
            RefreshLiveBusVolumesImmediate();
        }

        public void ApplyGroupedBusVolumes(float voiceTvGain01, float ambienceSfxGain01, float horrorStingersGain01)
        {
            InitializeBusStates();
            float vtv = Mathf.Clamp01(voiceTvGain01);
            float amb = Mathf.Clamp01(ambienceSfxGain01);
            float stg = Mathf.Clamp01(horrorStingersGain01);

            busStates[(int)AudioBus.Voice].userGain = vtv;
            busStates[(int)AudioBus.TV].userGain = vtv;
            busStates[(int)AudioBus.Ambience].userGain = amb;
            busStates[(int)AudioBus.Diegetic3D].userGain = amb;
            busStates[(int)AudioBus.Footsteps].userGain = amb;
            busStates[(int)AudioBus.UI].userGain = amb;
            busStates[(int)AudioBus.HorrorStingers].userGain = stg;
            RefreshLiveBusVolumesImmediate();
        }

        public float GetBusEffectiveGain(AudioBus bus)
        {
            InitializeBusStates();
            int idx = (int)bus;
            if (idx == (int)AudioBus.Master)
                return Mathf.Clamp01(busStates[0].userGain);

            return Mathf.Clamp01(busStates[0].userGain * busStates[idx].userGain * busStates[idx].duckMultiplier);
        }

        public void PlayMenuClick(float volMultiplier = 0.32f, float pitchMultiplier = 0.96f)
        {
            AudioSource target = AcquirePoolSlot(uiPool, ref uiPoolCursor, uiMenuSource != null ? uiMenuSource : ui2DSource, out int slotIdx);
            if (target == null) return;

            if (foleyClips.TryGetValue(FoleySoundId.TVChannelClick, out AudioClip clip) && clip != null)
            {
                float baseCalibration = GetCalibratedFoleyVolume(FoleySoundId.TVChannelClick);
                float baseVol = Mathf.Clamp01(baseCalibration * foleyVolume * 1.25f * volMultiplier * masterVolume);
                if (slotIdx >= 0 && slotIdx < uiBaseVol.Length) uiBaseVol[slotIdx] = baseVol;
                float finalVol = Mathf.Clamp01(baseVol * GetBusEffectiveGain(AudioBus.UI));
                target.Stop();
                target.clip = clip;
                target.pitch = Mathf.Clamp(pitchMultiplier, 0.5f, 2.0f);
                target.volume = finalVol;
                target.Play();
            }
        }

        private AudioClip RegisterRuntimeClip(AudioClip clip)
        {
            if (clip != null)
            {
                runtimeCreatedClips.Add(clip);
            }
            return clip;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            for (int i = 0; i < runtimeCreatedClips.Count; i++)
            {
                AudioClip clip = runtimeCreatedClips[i];
                if (clip != null)
                {
                    if (Application.isPlaying) Destroy(clip);
                    else DestroyImmediate(clip);
                }
            }
            runtimeCreatedClips.Clear();
        }

        private void SetupCoreAudioSources()
        {
            InitializeBusStates();

            foley2DPool = new AudioSource[Foley2DPoolSize];
            for (int i = 0; i < Foley2DPoolSize; i++)
            {
                foley2DPool[i] = CreateChild2DSource($"Audio_Foley2D_{i:00}", 1f);
                foley2DBus[i] = AudioBus.Diegetic3D;
                foley2DBaseVol[i] = 1f;
            }
            ui2DSource = foley2DPool[0];

            uiPool = new AudioSource[UIPoolSize];
            for (int i = 0; i < UIPoolSize; i++)
            {
                uiPool[i] = CreateChild2DSource($"Audio_MenuUI_{i:00}", 1f);
                uiPool[i].ignoreListenerPause = true;
                uiPool[i].bypassReverbZones = true;
                uiBaseVol[i] = 1f;
            }
            uiMenuSource = uiPool[0];

            speechBlipSource = CreateChild2DSource("Audio_SpeechBlips", 1f);
            speechBlipSource.bypassReverbZones = true;

            footstepSourceA = CreateChild2DSource("Audio_Footsteps_A", 1f);
            footstepSourceA.bypassReverbZones = false;
            footstepSourceA.reverbZoneMix = 0.68f;

            footstepSourceB = CreateChild2DSource("Audio_Footsteps_B", 1f);
            footstepSourceB.bypassReverbZones = false;
            footstepSourceB.reverbZoneMix = 0.68f;

            targetRoomToneVolume = roomToneVolume * 1.15f * masterVolume;
            targetRoomTonePitch = 0.92f;
            roomToneSource = CreateChild2DSource("Audio_RoomTone", targetRoomToneVolume * GetBusEffectiveGain(AudioBus.Ambience));
            roomToneSource.clip = roomToneLoopClip;
            roomToneSource.pitch = targetRoomTonePitch;
            roomToneSource.loop = true;
            roomToneSource.bypassReverbZones = true;
            roomToneSource.Play();

            dreadProximitySource = CreateChild2DSource("Audio_DreadProximity", 0f);
            dreadProximitySource.clip = dreadProximityLoopClip;
            dreadProximitySource.loop = true;
            dreadProximitySource.bypassReverbZones = true;
            dreadProximitySource.volume = 0f;

            binauralPool = new AudioSource[BinauralPoolSize];
            for (int i = 0; i < BinauralPoolSize; i++)
            {
                binauralPool[i] = CreateChild2DSource($"Audio_BinauralCue_{i:00}", 1f);
                binauralPool[i].bypassReverbZones = true;
                binauralBus[i] = AudioBus.HorrorStingers;
                binauralBaseVol[i] = 1f;
            }
            binauralCueSource = binauralPool[0];

            foley3DPool = new AudioSource[Foley3DPoolSize];
            for (int i = 0; i < Foley3DPoolSize; i++)
            {
                GameObject slotObj = new GameObject($"Audio_Foley3D_{i:00}");
                slotObj.transform.SetParent(transform, false);
                AudioSource src = slotObj.AddComponent<AudioSource>();
                src.playOnAwake = false;
                src.loop = false;
                src.spatialBlend = 1f;
                src.rolloffMode = AudioRolloffMode.Logarithmic;
                src.dopplerLevel = 0f;
                src.bypassReverbZones = false;
                src.reverbZoneMix = 1.0f;
                foley3DPool[i] = src;
                foley3DBus[i] = AudioBus.Diegetic3D;
                foley3DBaseVol[i] = 1f;
                ConfigureOcclusionSlot(OcclusionSlotFoley3DStart + i, src, Vector3.zero, isWindow: false, windowCutoffHz: 22000f);
            }

            SetupDiegeticAmbienceAndReverbSources();
            EnsureListenerMasterLimiter();
            RefreshAcousticCache();
            SnapOcclusionImmediate();
        }

        private const float ExteriorFloorBaseVolume = 0.011f;

        public static readonly Vector3[] RainWindowWorldPositions =
        {
            new Vector3(0.28f, 1.54f, -5.82f),   // Sala Sul (2cm inside inner south face Z=-5.84)
            new Vector3(-2.28f, 1.54f, 6.02f),   // Quarto Norte (2cm inside inner north face Z=6.04)
            new Vector3(-6.52f, 1.54f, -3.10f),  // Cozinha Oeste (2cm inside inner west face X=-6.54)
            new Vector3(6.32f, 1.58f, 3.29f)     // Quarto Filhas (2cm inside inner east face X=6.34)
        };

        public static void ApplySmoothZeroTailRolloff(AudioSource src, float minDist, float maxDist)
        {
            if (src == null) return;
            float d0 = Mathf.Max(0.25f, minDist);
            float dMax = Mathf.Max(d0 + 0.5f, maxDist);
            src.minDistance = d0;
            src.maxDistance = dMax;
            src.rolloffMode = AudioRolloffMode.Custom;

            // Unity AudioSource CustomRolloff uses normalized [0..1] time over [0..maxDistance].
            // Use strictly monotonic, convex Fritsch-Carlson PCHIP tangents so there are zero flat shelves or overshoots.
            float tMin = Mathf.Clamp(d0 / dMax, 0.02f, 0.90f);
            float span = Mathf.Max(0.05f, 1f - tMin);
            float tNear = tMin + 0.30f * span;
            float tFar = tMin + 0.64f * span;

            float sStart = -2.40f / span;
            float sNear = -1.21f / span;
            float sFar = -0.54f / span;
            float sEnd = -0.20f / span;

            AnimationCurve curve = new AnimationCurve(
                new Keyframe(0f, 1f, 0f, 0f),
                new Keyframe(tMin, 1f, 0f, sStart),
                new Keyframe(tNear, 0.44f, sNear, sNear),
                new Keyframe(tFar, 0.14f, sFar, sFar),
                new Keyframe(1f, 0f, sEnd, 0f)
            );
            src.SetCustomCurve(AudioSourceCurveType.CustomRolloff, curve);
        }

        private void SetupDiegeticAmbienceAndReverbSources()
        {
            // 1) Rain-on-window spatial sources just inside each window face (staggered phase + pitch + zero-tail custom rolloff)
            Vector3[] winPositions = RainWindowWorldPositions;
            string[] winNames = { "SalaSul", "QuartoNorte", "CozinhaOeste", "QuartoFilhas" };
            float[] winPhaseFracs = { 0.00f, 0.27f, 0.53f, 0.79f };
            float[] winPitches = { 1.00f, 0.968f, 1.032f, 0.938f };

            rainWindowSources = new AudioSource[winPositions.Length];
            float rainClipLen = rainWindowLoopClip != null ? rainWindowLoopClip.length : 0f;
            for (int i = 0; i < winPositions.Length; i++)
            {
                bool isBoarded = i == 3;
                float minD = isBoarded ? 1.25f : 1.35f;
                float maxD = i == 0 ? 8.5f : (isBoarded ? 8.0f : 7.8f);
                float baseVol = isBoarded ? 0.088f : 0.105f;
                AudioSource wSrc = CreateChild3DSource($"Ambience_RainWindow_{winNames[i]}", winPositions[i], minD, maxD, loop: true);
                ApplySmoothZeroTailRolloff(wSrc, minD, maxD);
                wSrc.clip = rainWindowLoopClip;
                wSrc.pitch = winPitches[i];
                wSrc.volume = baseVol * masterVolume * GetBusEffectiveGain(AudioBus.Ambience);
                wSrc.spread = 45f; // Physical 1.24m window glass width (avoids pinpoint mono snap up close)
                wSrc.bypassReverbZones = false;
                wSrc.reverbZoneMix = 0.38f;
                if (rainClipLen > 0.25f)
                {
                    wSrc.time = Mathf.Clamp(rainClipLen * winPhaseFracs[i], 0f, rainClipLen - 0.05f);
                }
                wSrc.Play();
                rainWindowSources[i] = wSrc;

                float baseCut = isBoarded ? 2200f : 4600f;
                ConfigureOcclusionSlot(OcclusionSlotRainStart + i, wSrc, Vector3.zero, isWindow: true, windowCutoffHz: baseCut);
                occlusionSlots[OcclusionSlotRainStart + i].BaseVolume = baseVol;
            }

            // 2) Subtle exterior roof/yard rain floor (kept well below nearby 3D window rain so spatial glass patter dominates)
            exteriorFloorSource = CreateChild2DSource("Ambience_ExteriorFloor2D", ExteriorFloorBaseVolume * masterVolume * GetBusEffectiveGain(AudioBus.Ambience));
            exteriorFloorSource.clip = rainWindowLoopClip;
            exteriorFloorSource.loop = true;
            exteriorFloorSource.pitch = 0.88f;
            exteriorFloorSource.bypassReverbZones = true;
            AudioLowPassFilter extLpf = exteriorFloorSource.gameObject.AddComponent<AudioLowPassFilter>();
            extLpf.cutoffFrequency = 580f;
            extLpf.lowpassResonanceQ = 1.0f;
            if (rainClipLen > 0.25f)
            {
                exteriorFloorSource.time = Mathf.Clamp(rainClipLen * 0.41f, 0f, rainClipLen - 0.05f);
            }
            exteriorFloorSource.Play();

            // 3) Kitchen refrigerator compressor hum at Geladeira_Copa (-6.13, 0.42, -5.32)
            fridgeHumSource = CreateChild3DSource("Ambience_FridgeHum", new Vector3(-6.13f, 0.42f, -5.32f), 0.65f, 8.2f, loop: true);
            ApplySmoothZeroTailRolloff(fridgeHumSource, 0.65f, 8.2f);
            fridgeHumSource.clip = fridgeHumLoopClip;
            fridgeHumSource.bypassReverbZones = false;
            fridgeHumSource.reverbZoneMix = 0.65f;
            ConfigureOcclusionSlot(OcclusionSlotFridge, fridgeHumSource, Vector3.zero, isWindow: false, windowCutoffHz: 22000f);
            occlusionSlots[OcclusionSlotFridge].BaseVolume = 0.14f;
            if (isPowerGridActive)
            {
                fridgeHumSource.volume = 0.14f * masterVolume * GetBusEffectiveGain(AudioBus.Diegetic3D);
                fridgeHumSource.Play();
            }
            else
            {
                fridgeHumSource.volume = 0f;
            }

            // 4) East corridor fluorescent ballast buzz at Luz_Corredor_Leste (1.78, 2.55, 4.03)
            ballastBuzzSource = CreateChild3DSource("Ambience_BallastBuzz", new Vector3(1.78f, 2.55f, 4.03f), 0.80f, 9.5f, loop: true);
            ballastBuzzSource.clip = ballastBuzzLoopClip;
            ballastBuzzSource.bypassReverbZones = false;
            ballastBuzzSource.reverbZoneMix = 0.70f;
            ballastBuzzSource.volume = 0f;
            ConfigureOcclusionSlot(OcclusionSlotBallast, ballastBuzzSource, Vector3.zero, isWindow: false, windowCutoffHz: 22000f);
            occlusionSlots[OcclusionSlotBallast].BaseVolume = 0f;

            // 5) Dedicated 3D analog clock tick source
            clockTickSource = CreateChild3DSource("Audio_ClockTick", new Vector3(-2.10f, 0.628f, 5.774f), 0.45f, 6.5f, loop: false);
            clockTickSource.bypassReverbZones = false;
            clockTickSource.reverbZoneMix = 0.85f;
            ConfigureOcclusionSlot(OcclusionSlotClock, clockTickSource, Vector3.zero, isWindow: false, windowCutoffHz: 22000f);
            occlusionSlots[OcclusionSlotClock].BaseVolume = 0.30f;

            // 6) Dedicated 3D tape hiss/haunt loop source for replayable answering machine
            tapeLoopSource = CreateChild3DSource("Audio_TapeLoop", new Vector3(-3.06f, 0.765f, 1.825f), 0.55f, 7.5f, loop: true);
            foleyClips.TryGetValue(FoleySoundId.CassetteTapeHauntD2, out AudioClip tapeClip);
            tapeLoopSource.clip = tapeClip;
            tapeLoopSource.bypassReverbZones = false;
            tapeLoopSource.reverbZoneMix = 0.75f;
            tapeLoopSource.volume = 0f;
            ConfigureOcclusionSlot(OcclusionSlotTape, tapeLoopSource, Vector3.zero, isWindow: false, windowCutoffHz: 22000f);
            occlusionSlots[OcclusionSlotTape].BaseVolume = tapeLoopBaseVol;

            // 7) Day 4 melancholic soundbed (2D)
            day4BedSource = CreateChild2DSource("Ambience_Day4MelancholicBed", 0f);
            day4BedSource.clip = day4BedLoopClip;
            day4BedSource.loop = true;
            day4BedSource.bypassReverbZones = true;

            // 8) Dynamic room acoustic reverb zone
            GameObject revGo = new GameObject("Audio_RoomReverbZone");
            revGo.transform.SetParent(transform, false);
            roomReverbZone = revGo.AddComponent<AudioReverbZone>();
            roomReverbZone.reverbPreset = AudioReverbPreset.User;
            roomReverbZone.minDistance = 50f;
            roomReverbZone.maxDistance = 60f;

            currentRoomAcousticId = "QuartoCasal";
            activeReverbValues = GetRoomReverbProfile(currentRoomAcousticId);
            targetReverbValues = activeReverbValues;
            SyncSmoothReverbFromActive();
            ApplyReverbProfileToZone(activeReverbValues);
            hasInitializedReverb = true;
            reverbSettled = true;
        }

        private void SyncSmoothReverbFromActive()
        {
            smoothReverbRoom = activeReverbValues.Room;
            smoothReverbRoomHF = activeReverbValues.RoomHF;
            smoothReverbRoomLF = activeReverbValues.RoomLF;
            smoothReverbReflections = activeReverbValues.Reflections;
            smoothReverbReverb = activeReverbValues.Reverb;
        }

        private AudioSource CreateChild3DSource(string childName, Vector3 worldPos, float minDist, float maxDist, bool loop)
        {
            GameObject go = new GameObject(childName);
            go.transform.SetParent(transform, false);
            go.transform.position = worldPos;
            AudioSource src = go.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.loop = loop;
            src.spatialBlend = 1f;
            src.minDistance = Mathf.Max(0.25f, minDist);
            src.maxDistance = Mathf.Max(src.minDistance + 0.5f, maxDist);
            src.rolloffMode = AudioRolloffMode.Logarithmic;
            src.dopplerLevel = 0f;
            return src;
        }

        private void EnsureListenerMasterLimiter()
        {
            if (masterLimiter != null)
                return;

            AudioListener listener = null;
            Camera cam = ResolveMainCamera();
            if (cam != null)
            {
                listener = cam.GetComponent<AudioListener>();
            }
            if (listener == null)
            {
                listener = FindAnyObjectByType<AudioListener>();
            }
            if (listener == null)
                return;

            masterLimiter = listener.GetComponent<Canal420MasterLimiter>();
            if (masterLimiter == null)
            {
                masterLimiter = listener.gameObject.AddComponent<Canal420MasterLimiter>();
            }
        }

        private void Update()
        {
            if (Time.timeScale <= 0.001f)
                return;

            float unscaledDt = Time.unscaledDeltaTime;

            if (masterLimiter == null)
            {
                EnsureListenerMasterLimiter();
            }

            UpdateBusDucking(unscaledDt);

            if (silenceDuckTimer > 0f)
            {
                silenceDuckTimer -= unscaledDt;
                silenceDuckMultiplier = 0f;
            }
            else if (silenceDuckMultiplier < 1f)
            {
                silenceDuckMultiplier = Mathf.MoveTowards(silenceDuckMultiplier, 1f, unscaledDt * silenceDuckRecoverySpeed);
            }

            if (Time.unscaledTime >= nextOcclusionUpdateTime)
            {
                nextOcclusionUpdateTime = Time.unscaledTime + 0.10f;
                UpdateAllOcclusionTargets();
            }
            SmoothOcclusionSlots(unscaledDt);
            UpdateRoomAcoustics(unscaledDt);

            float ambienceGain = GetBusEffectiveGain(AudioBus.Ambience);
            float tvBusGain = GetBusEffectiveGain(AudioBus.TV);
            float diegeticGain = GetBusEffectiveGain(AudioBus.Diegetic3D);

            if (roomToneSource != null)
            {
                float clarityRoomScale = Mathf.Lerp(1f, 0.72f, stimulantClarity01);
                float desiredRoomVol = targetRoomToneVolume * clarityRoomScale * silenceDuckMultiplier * ambienceGain;
                float moveSpeed = silenceDuckTimer > 0f ? 20f : 0.14f;
                roomToneSource.volume = Mathf.MoveTowards(roomToneSource.volume, desiredRoomVol, unscaledDt * moveSpeed);
                float desiredPitch = Mathf.Lerp(targetRoomTonePitch, Mathf.Min(1.0f, targetRoomTonePitch + 0.14f), stimulantClarity01);
                roomToneSource.pitch = Mathf.MoveTowards(roomToneSource.pitch, desiredPitch, unscaledDt * 0.28f);
            }

            if (dreadProximitySource != null)
            {
                float clarityDreadScale = Mathf.Lerp(1f, 0.68f, stimulantClarity01);
                float targetVol = Mathf.Clamp01(targetDreadWeight) * 0.34f * masterVolume * clarityDreadScale * silenceDuckMultiplier * ambienceGain;
                if (targetVol <= 0.0001f && dreadProximitySource.volume <= 0.0001f)
                {
                    if (dreadProximitySource.volume > 0f) dreadProximitySource.volume = 0f;
                    if (dreadProximitySource.isPlaying) dreadProximitySource.Stop();
                }
                else
                {
                    if (!dreadProximitySource.isPlaying && dreadProximitySource.clip != null && (targetVol > 0.0001f || targetDreadWeight > 0.001f))
                    {
                        dreadProximitySource.Play();
                    }
                    float moveSpeed = silenceDuckTimer > 0f ? 20f : 0.45f;
                    dreadProximitySource.volume = Mathf.MoveTowards(dreadProximitySource.volume, targetVol, unscaledDt * moveSpeed);
                    dreadProximitySource.pitch = Mathf.Lerp(0.88f, 1.08f, Mathf.Clamp01(targetDreadWeight));
                }
            }

            if (rainWindowSources != null)
            {
                for (int i = 0; i < rainWindowSources.Length; i++)
                {
                    AudioSource wSrc = rainWindowSources[i];
                    if (wSrc == null || !wSrc.isPlaying) continue;
                    OcclusionSlotState slot = occlusionSlots[OcclusionSlotRainStart + i];
                    float desired = slot.BaseVolume * masterVolume * ambienceGain * silenceDuckMultiplier * slot.CurrentAttenMult;
                    wSrc.volume = Mathf.MoveTowards(wSrc.volume, desired, unscaledDt * 0.6f);
                }
            }

            if (exteriorFloorSource != null && exteriorFloorSource.isPlaying)
            {
                float desiredExt = ExteriorFloorBaseVolume * masterVolume * ambienceGain * silenceDuckMultiplier;
                exteriorFloorSource.volume = Mathf.MoveTowards(exteriorFloorSource.volume, desiredExt, unscaledDt * 0.4f);
            }

            // Fridge compressor hum & occasional thermostat click
            if (fridgeHumSource != null)
            {
                if (isPowerGridActive)
                {
                    fridgeStartupRamp = Mathf.MoveTowards(fridgeStartupRamp, 1f, unscaledDt / 1.2f);
                    OcclusionSlotState slot = occlusionSlots[OcclusionSlotFridge];
                    float desiredFridge = slot.BaseVolume * fridgeStartupRamp * masterVolume * diegeticGain * silenceDuckMultiplier * slot.CurrentAttenMult;
                    fridgeHumSource.volume = Mathf.MoveTowards(fridgeHumSource.volume, desiredFridge, unscaledDt * 0.9f);

                    fridgeThermostatTimer -= Time.deltaTime;
                    if (fridgeThermostatTimer <= 0f)
                    {
                        fridgeThermostatTimer = UnityEngine.Random.Range(45f, 90f);
                        PlayFoley3DPanned(FoleySoundId.LightSwitchClick, fridgeHumSource.transform.position, 0.22f, 0.5f, 7.0f, 0.86f);
                    }
                }
                else if (fridgeHumSource.isPlaying)
                {
                    fridgeHumSource.volume = Mathf.MoveTowards(fridgeHumSource.volume, 0f, unscaledDt * 4f);
                    if (fridgeHumSource.volume <= 0.001f) fridgeHumSource.Stop();
                }
            }

            // Corridor fluorescent ballast buzz
            if (ballastBuzzSource != null)
            {
                if (isPowerGridActive && ballastFlickerFactor > 0.01f)
                {
                    if (!ballastBuzzSource.isPlaying && ballastBuzzSource.clip != null) ballastBuzzSource.Play();
                    OcclusionSlotState slot = occlusionSlots[OcclusionSlotBallast];
                    float buzzBase = ballastFlickerFactor < 0.45f
                        ? Mathf.Lerp(0.16f, 0.08f, ballastFlickerFactor / 0.45f)
                        : Mathf.Lerp(0.02f, 0.055f, ballastFlickerFactor);
                    float desiredBallast = buzzBase * masterVolume * diegeticGain * silenceDuckMultiplier * slot.CurrentAttenMult;
                    ballastBuzzSource.volume = Mathf.MoveTowards(ballastBuzzSource.volume, desiredBallast, unscaledDt * 5.0f);
                    float jitter = ballastFlickerFactor < 0.45f ? Mathf.Sin(Time.unscaledTime * 37f) * 0.055f : 0f;
                    ballastBuzzSource.pitch = Mathf.Clamp(0.96f + jitter + (1f - ballastFlickerFactor) * 0.06f, 0.80f, 1.18f);
                }
                else if (ballastBuzzSource.isPlaying)
                {
                    ballastBuzzSource.volume = Mathf.MoveTowards(ballastBuzzSource.volume, 0f, unscaledDt * 6.0f);
                    if (ballastBuzzSource.volume <= 0.001f) ballastBuzzSource.Stop();
                }
            }

            // Tape loop live ducking & occlusion
            if (tapeLoopSource != null && tapeLoopSource.isPlaying)
            {
                OcclusionSlotState slot = occlusionSlots[OcclusionSlotTape];
                float tapeBusGain = GetBusEffectiveGain(GetBusForFoley(FoleySoundId.CassetteTapeHauntD2));
                float desiredTape = tapeLoopBaseVol * masterVolume * tapeBusGain * silenceDuckMultiplier * slot.CurrentAttenMult;
                tapeLoopSource.volume = Mathf.MoveTowards(tapeLoopSource.volume, desiredTape, unscaledDt * 2.5f);
            }

            // Day 4 melancholic soundbed fade
            if (day4BedSource != null)
            {
                float targetFade = isDay4MelancholicBedActive ? 1f : 0f;
                day4BedFade01 = Mathf.MoveTowards(day4BedFade01, targetFade, unscaledDt / 1.5f);
                if (isDay4MelancholicBedActive && !day4BedSource.isPlaying && day4BedSource.clip != null)
                {
                    day4BedSource.Play();
                }
                day4BedSource.volume = 0.16f * day4BedFade01 * masterVolume * ambienceGain;
                if (!isDay4MelancholicBedActive && day4BedFade01 <= 0.001f && day4BedSource.isPlaying)
                {
                    day4BedSource.Stop();
                }
            }

            // Active 3D foley pool bus + occlusion tracking
            if (foley3DPool != null)
            {
                for (int i = 0; i < foley3DPool.Length; i++)
                {
                    AudioSource src = foley3DPool[i];
                    if (src == null || !src.isPlaying) continue;
                    OcclusionSlotState slot = occlusionSlots[OcclusionSlotFoley3DStart + i];
                    float busGain = GetBusEffectiveGain(foley3DBus[i]);
                    float desiredVol = foley3DBaseVol[i] * busGain * slot.CurrentAttenMult;
                    src.volume = Mathf.MoveTowards(src.volume, desiredVol, unscaledDt * 8.0f);
                }
            }

            if (tvSpatialSource != null && tvSpatialSource.isPlaying && tvSpatialSource.clip != null && baseTvSpatialTargetVolume > 0f)
            {
                if (tvFadeOutRate > 0f)
                {
                    tvFadeMultiplier = Mathf.MoveTowards(tvFadeMultiplier, 0f, Time.deltaTime * tvFadeOutRate);
                    if (tvFadeMultiplier <= 0.001f)
                    {
                        SetTVLoopMode(TVAudioLoopMode.Off);
                        return;
                    }
                }

                OcclusionSlotState tvSlot = occlusionSlots[OcclusionSlotTV];
                float tvTarget = baseTvSpatialTargetVolume * silenceDuckMultiplier * tvFadeMultiplier * tvBusGain * tvSlot.CurrentAttenMult;
                float moveSpeed = silenceDuckTimer > 0f
                    ? 20f
                    : (tvFadeOutRate > 0f
                        ? Mathf.Max(0.8f, baseTvSpatialTargetVolume * tvFadeOutRate * 1.4f)
                        : Mathf.Max(0.45f, silenceDuckRecoverySpeed * 0.45f));
                tvSpatialSource.volume = Mathf.MoveTowards(tvSpatialSource.volume, tvTarget, unscaledDt * moveSpeed);
            }
        }

        private AudioSource CreateChild2DSource(string childName, float vol)
        {
            GameObject go = new GameObject(childName);
            go.transform.SetParent(transform, false);
            AudioSource src = go.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.spatialBlend = 0f;
            src.volume = vol;
            return src;
        }

        public void ApplyImportedOverrides()
        {
            AudioClip[] preparedWood = PrepareTightStepClips(customWoodSteps);
            if (preparedWood != null && preparedWood.Length > 0)
            {
                woodStepClips = preparedWood;
            }
            AudioClip[] preparedTile = PrepareTightStepClips(customTileSteps);
            if (preparedTile != null && preparedTile.Length > 0)
            {
                tileStepClips = preparedTile;
            }
            AudioClip[] preparedHeavy = PrepareTightStepClips(customHeavySteps);
            if (preparedHeavy != null && preparedHeavy.Length > 0)
            {
                heavyStepClips = preparedHeavy;
            }

            if (customRoomTone != null)
            {
                roomToneLoopClip = customRoomTone;
                if (roomToneSource != null)
                {
                    roomToneSource.clip = roomToneLoopClip;
                    if (!roomToneSource.isPlaying) roomToneSource.Play();
                }
            }
            if (customTVNormal != null) tvNormalLoopClip = customTVNormal;
            if (customTV420 != null) tv420LoopClip = customTV420;
            if (customTVBleed != null) tvBleedLoopClip = customTVBleed;

            if (customSpeechCian != null) speechCianClip = customSpeechCian;
            if (customSpeechBroadcast != null) speechBroadcastClip = customSpeechBroadcast;
            if (customSpeechTape != null) speechTapeClip = customSpeechTape;

            if (customRainWindow != null) rainWindowLoopClip = customRainWindow;
            if (customFridgeHum != null) fridgeHumLoopClip = customFridgeHum;
            if (customBallastBuzz != null) ballastBuzzLoopClip = customBallastBuzz;
            if (customDay4Bed != null) day4BedLoopClip = customDay4Bed;

            if (foleyOverrides != null)
            {
                for (int i = 0; i < foleyOverrides.Count; i++)
                {
                    if (foleyOverrides[i].soundId == FoleySoundId.ObjectiveStepTick)
                        continue;

                    if (foleyOverrides[i].clip != null)
                    {
                        foleyClips[foleyOverrides[i].soundId] = foleyOverrides[i].clip;
                    }
                }
            }
        }

        private AudioClip[] PrepareTightStepClips(AudioClip[] sourceClips)
        {
            if (sourceClips == null || sourceClips.Length == 0)
                return null;

            List<AudioClip> result = new List<AudioClip>(sourceClips.Length);
            for (int i = 0; i < sourceClips.Length; i++)
            {
                AudioClip src = sourceClips[i];
                if (src == null)
                    continue;

                AudioClip tight = TrimLeadingSilenceIfPossible(src);
                if (tight != null)
                {
                    result.Add(tight);
                }
            }
            return result.Count > 0 ? result.ToArray() : null;
        }

        private AudioClip TrimLeadingSilenceIfPossible(AudioClip src)
        {
            if (src == null || src.loadType != AudioClipLoadType.DecompressOnLoad || src.samples <= 256)
                return src;

            try
            {
                int channels = Mathf.Max(1, src.channels);
                float[] data = new float[src.samples * channels];
                if (!src.GetData(data, 0))
                    return src;

                float peak = 0f;
                for (int s = 0; s < data.Length; s++)
                {
                    float a = Mathf.Abs(data[s]);
                    if (a > peak) peak = a;
                }

                if (peak < 0.01f)
                    return src;

                float threshold = Mathf.Max(0.012f, peak * 0.10f);
                int firstFrame = 0;
                int totalFrames = src.samples;
                for (int f = 0; f < totalFrames; f++)
                {
                    float frameMax = 0f;
                    int baseIdx = f * channels;
                    for (int c = 0; c < channels; c++)
                    {
                        float a = Mathf.Abs(data[baseIdx + c]);
                        if (a > frameMax) frameMax = a;
                    }
                    if (frameMax >= threshold)
                    {
                        firstFrame = f;
                        break;
                    }
                }

                int preRollFrames = Mathf.RoundToInt(src.frequency * 0.002f);
                int trimStartFrame = Mathf.Max(0, firstFrame - preRollFrames);

                if (trimStartFrame < Mathf.RoundToInt(src.frequency * 0.005f))
                    return src;

                int keptFrames = totalFrames - trimStartFrame;
                if (keptFrames < 256)
                    return src;

                float[] trimmed = new float[keptFrames * channels];
                System.Array.Copy(data, trimStartFrame * channels, trimmed, 0, trimmed.Length);

                int fadeSamples = Mathf.Min(32, keptFrames);
                for (int f = 0; f < fadeSamples; f++)
                {
                    float gain = f / (float)fadeSamples;
                    for (int c = 0; c < channels; c++)
                    {
                        trimmed[f * channels + c] *= gain;
                    }
                }

                AudioClip tightClip = RegisterRuntimeClip(AudioClip.Create(src.name + "_Tight", keptFrames, channels, src.frequency, false));
                tightClip.SetData(trimmed, 0);
                return tightClip;
            }
            catch
            {
                return src;
            }
        }

        private void WarnIfSerializedClipsMissing()
        {
            bool missingSteps = customWoodSteps == null || customWoodSteps.Length == 0
                || customTileSteps == null || customTileSteps.Length == 0
                || customHeavySteps == null || customHeavySteps.Length == 0;
            bool missingAmb = customRoomTone == null || customTVNormal == null || customTV420 == null
                || customTVBleed == null || customRainWindow == null || customFridgeHum == null
                || customBallastBuzz == null || customDay4Bed == null;

            if (missingSteps || missingAmb)
            {
                Debug.LogWarning("[Canal 420 Audio] Alguns clipes serializados estão ausentes no Canal420AudioManager; usando fallbacks procedurais (BUILD-007).");
            }
        }

#if UNITY_EDITOR
        [ContextMenu("Buscar e Conectar Áudios do Projeto")]
        public void AutoAssignImportedClips()
        {
            var woodList = new List<AudioClip>();
            for (int i = 1; i <= 10; i++)
            {
                string path = Canal420AssetPaths.FootstepClipPath("wood", i);
                var clip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                if (clip != null) woodList.Add(clip);
            }
            if (woodList.Count > 0) customWoodSteps = woodList.ToArray();

            var tileList = new List<AudioClip>();
            for (int i = 1; i <= 10; i++)
            {
                string path = Canal420AssetPaths.FootstepClipPath("tile", i);
                var clip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                if (clip != null) tileList.Add(clip);
            }
            if (tileList.Count > 0) customTileSteps = tileList.ToArray();

            var heavyList = new List<AudioClip>();
            for (int i = 1; i <= 10; i++)
            {
                string path = Canal420AssetPaths.FootstepClipPath("heavy", i);
                var clip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                if (clip != null) heavyList.Add(clip);
            }
            if (heavyList.Count > 0) customHeavySteps = heavyList.ToArray();

            customRoomTone = TryLoadClip("Ambience/house_room_tone");
            customTVNormal = TryLoadClip("Ambience/tv_static_normal");
            customTV420 = TryLoadClip("Ambience/tv_420_hypnotic");
            customTVBleed = TryLoadClip("Ambience/tv_static_bleed") ?? customTVNormal;
            customRainWindow = TryLoadClip("Ambience/rain_window_loop");
            customFridgeHum = TryLoadClip("Ambience/fridge_hum_loop");
            customBallastBuzz = TryLoadClip("Ambience/ballast_buzz_loop");
            customDay4Bed = TryLoadClip("Ambience/day4_melancholic_bed");

            foleyOverrides.Clear();
            MapFoley(FoleySoundId.DoorOpen, "Foley/door_open");
            MapFoley(FoleySoundId.DoorClose, "Foley/door_close");
            MapFoley(FoleySoundId.DoorLocked, "Foley/door_locked");
            MapFoley(FoleySoundId.DoorUnlockKey, "Foley/door_unlock_key");
            MapFoley(FoleySoundId.PaperRustle, "Foley/paper_open");
            MapFoley(FoleySoundId.PaperPutAway, "Foley/paper_close");
            MapFoley(FoleySoundId.PillBottleRattle, "Foley/pill_bottle_rattle");
            MapFoley(FoleySoundId.WaterSplash, "Foley/water_faucet");
            MapFoley(FoleySoundId.KeyPickup, "Foley/keys_pickup");
            MapFoley(FoleySoundId.DrawerSlide, "Foley/drawer_open");
            MapFoley(FoleySoundId.DrawerLocked, "Foley/drawer_locked", "Foley/drawer_open");
            MapFoley(FoleySoundId.FuseClackSpark, "Foley/fuse_spark");
            MapFoley(FoleySoundId.BatterySnap, "Foley/battery_snap");
            MapFoley(FoleySoundId.KeypadBeep, "Foley/keypad_beep");
            MapFoley(FoleySoundId.KeypadError, "Foley/keypad_error");
            MapFoley(FoleySoundId.KeypadUnlock, "Foley/keypad_unlock");
            MapFoley(FoleySoundId.FrameCrash, "Foley/frame_crash");
            MapFoley(FoleySoundId.MargaretStinger, "Foley/margaret_jumpscare");
            MapFoley(FoleySoundId.AnsweringMachineEmpty, "Foley/answering_machine_empty");
            MapFoley(FoleySoundId.AnsweringMachinePlay, "Foley/answering_machine_play");
            MapFoley(FoleySoundId.TVChannelClick, "Foley/tv_channel_click");
            MapFoley(FoleySoundId.GenericTouch, "Foley/generic_touch", "Foley/wood_inspect");
            MapFoley(FoleySoundId.WoodInspect, "Foley/wood_inspect");
            MapFoley(FoleySoundId.ClothInspect, "Foley/cloth_inspect");
            MapFoley(FoleySoundId.MetalInspect, "Foley/metal_inspect");
            MapFoley(FoleySoundId.GlassInspect, "Foley/glass_inspect");
            MapFoley(FoleySoundId.WardrobeDoor, "Foley/wardrobe_door", "Foley/drawer_open");
            MapFoley(FoleySoundId.CupboardDoor, "Foley/cupboard_door", "Foley/drawer_open");
            MapFoley(FoleySoundId.NightstandDrawer, "Foley/nightstand_drawer", "Foley/drawer_open");
            MapFoley(FoleySoundId.FileCabinetDrawer, "Foley/file_cabinet_drawer", "Foley/drawer_open");
            MapFoley(FoleySoundId.ShadowWhoosh, "Foley/shadow_whoosh");
            MapFoley(FoleySoundId.CorridorWhispers, "Foley/corridor_whispers");
            MapFoley(FoleySoundId.BulbFlickerBuzz, "Foley/bulb_flicker_buzz");
            MapFoley(FoleySoundId.DistantFloorCreak, "Foley/distant_floor_creak");
            MapFoley(FoleySoundId.DreadSubPulse, "Foley/dread_sub_pulse");
            // Foley/eerie_lullaby_hum.mp3 was formerly on disk (exact duplicate of Ambience/tv_420_hypnotic.mp3) and removed in 513d60a;
            // only map EerieLullabyHum to dedicated Foley/eerie_lullaby_vocals.
            MapFoley(FoleySoundId.EerieLullabyHum, "Foley/eerie_lullaby_vocals");
            MapFoley(FoleySoundId.PhantomStepBehind, "Foley/phantom_step_behind", "Footsteps/step_heavy_01");
            MapFoley(FoleySoundId.DoorKnockWood, "Foley/door_knock_wood", "Foley/wood_inspect");
            MapFoley(FoleySoundId.GlassTap, "Foley/glass_tap", "Foley/glass_inspect");
            MapFoley(FoleySoundId.NeckBreath, "Foley/neck_breath");
            MapFoley(FoleySoundId.TinnitusRing, "Foley/tinnitus_ring");
            MapFoley(FoleySoundId.LightSwitchClick, "Foley/light_switch_click", "Foley/tv_channel_click");
            MapFoley(FoleySoundId.PowerCutDown, "Foley/power_cut_down");
            MapFoley(FoleySoundId.TVSubliminalBurst, "Foley/tv_subliminal_burst");
            MapFoley(FoleySoundId.HeavyDoorSlamTrap, "Foley/heavy_door_slam_trap");
            MapFoley(FoleySoundId.VisceralSubShock, "Foley/visceral_sub_shock");
            MapFoley(FoleySoundId.FlashlightClick, "Foley/flashlight_click", "Foley/battery_snap");
            MapFoley(FoleySoundId.CassetteTapeHauntD2, "Foley/cassette_tape_haunt_d2");
            MapFoley(FoleySoundId.MusicBoxWinddown, "Foley/music_box_winddown");
            MapFoley(FoleySoundId.ClockTickQuartz, "Foley/clock_tick_quartz");

            customSpeechCian = TryLoadClip("Voice/speech_cian");
            customSpeechBroadcast = TryLoadClip("Voice/speech_broadcast");
            customSpeechTape = TryLoadClip("Voice/speech_tape");

            if (!Application.isPlaying)
            {
                UnityEditor.EditorUtility.SetDirty(this);
            }
        }

        private static AudioClip TryLoadClip(string relPathNoExt)
        {
            string[] exts = { ".mp3", ".wav", ".ogg" };
            foreach (var ext in exts)
            {
                string p = Canal420AssetPaths.AudioClipPath($"{relPathNoExt}{ext}");
                var c = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>(p);
                if (c != null) return c;
            }
            return null;
        }

        private void MapFoley(FoleySoundId id, string primaryPath, string fallbackPath = null)
        {
            var clip = TryLoadClip(primaryPath) ?? (fallbackPath != null ? TryLoadClip(fallbackPath) : null);
            if (clip != null)
            {
                foleyOverrides.Add(new FoleyClipOverride { soundId = id, clip = clip });
            }
        }
#endif

        public void SetDayAmbienceMood(int dayNumber)
        {
            targetDreadWeight = 0f;
            stimulantClarity01 = 0f;
            switch (dayNumber)
            {
                case 1:
                    targetRoomTonePitch = 0.90f;
                    targetRoomToneVolume = roomToneVolume * 1.15f * masterVolume;
                    SetPowerGridStateInternal(true, playTransitionRelay: false);
                    SetDay4MelancholicBed(false);
                    break;
                case 2:
                    targetRoomTonePitch = 0.76f;
                    targetRoomToneVolume = roomToneVolume * 1.55f * masterVolume;
                    SetPowerGridStateInternal(true, playTransitionRelay: false);
                    SetDay4MelancholicBed(false);
                    break;
                case 3:
                    targetRoomTonePitch = 0.62f;
                    targetRoomToneVolume = roomToneVolume * 2.10f * masterVolume;
                    SetPowerGridStateInternal(false, playTransitionRelay: false);
                    SetDay4MelancholicBed(false);
                    break;
                default:
                    targetRoomTonePitch = 0.84f;
                    targetRoomToneVolume = roomToneVolume * 0.85f * masterVolume;
                    SetPowerGridStateInternal(false, playTransitionRelay: false);
                    SetDay4MelancholicBed(dayNumber >= 4);
                    break;
            }

            if (roomToneSource != null && !roomToneSource.isPlaying)
            {
                roomToneSource.pitch = targetRoomTonePitch;
                roomToneSource.volume = targetRoomToneVolume * GetBusEffectiveGain(AudioBus.Ambience);
                roomToneSource.Play();
            }
        }

        public void SetPowerGridState(bool powered)
        {
            SetPowerGridStateInternal(powered, playTransitionRelay: true);
        }

        private void SetPowerGridStateInternal(bool powered, bool playTransitionRelay)
        {
            bool changed = isPowerGridActive != powered;
            isPowerGridActive = powered;

            if (!powered)
            {
                ballastFlickerFactor = 0f;
                if (fridgeHumSource != null)
                {
                    if (changed && playTransitionRelay && fridgeHumSource.isPlaying)
                    {
                        PlayFoley3DPanned(FoleySoundId.LightSwitchClick, fridgeHumSource.transform.position, 0.30f, 0.5f, 8.0f, 0.76f);
                    }
                    fridgeHumSource.volume = 0f;
                    fridgeHumSource.Stop();
                }
                if (ballastBuzzSource != null)
                {
                    ballastBuzzSource.volume = 0f;
                    ballastBuzzSource.Stop();
                }
            }
            else
            {
                fridgeStartupRamp = (changed && playTransitionRelay) ? 0.25f : 1f;
                if (fridgeHumSource != null)
                {
                    if (fridgeHumSource.clip == null && fridgeHumLoopClip != null)
                        fridgeHumSource.clip = fridgeHumLoopClip;

                    OcclusionSlotState slot = occlusionSlots[OcclusionSlotFridge];
                    float atten = slot.CurrentAttenMult > 0.01f ? slot.CurrentAttenMult : 1f;
                    fridgeHumSource.volume = (slot.BaseVolume > 0f ? slot.BaseVolume : 0.14f) * fridgeStartupRamp * masterVolume * GetBusEffectiveGain(AudioBus.Diegetic3D) * atten;
                    if (!fridgeHumSource.isPlaying && fridgeHumSource.clip != null)
                    {
                        fridgeHumSource.Play();
                    }
                    if (changed && playTransitionRelay)
                    {
                        PlayFoley3DPanned(FoleySoundId.LightSwitchClick, fridgeHumSource.transform.position, 0.26f, 0.5f, 8.0f, 0.92f);
                    }
                }
            }
        }

        public void SetCorridorFlickerBuzz(float flickerFactor01)
        {
            ballastFlickerFactor = isPowerGridActive ? Mathf.Clamp01(flickerFactor01) : 0f;
            if (ballastBuzzSource == null) return;

            if (!isPowerGridActive || ballastFlickerFactor <= 0.01f)
            {
                ballastBuzzSource.volume = 0f;
                if (ballastBuzzSource.isPlaying) ballastBuzzSource.Stop();
                return;
            }

            if (ballastBuzzSource.clip == null && ballastBuzzLoopClip != null)
                ballastBuzzSource.clip = ballastBuzzLoopClip;
            if (!ballastBuzzSource.isPlaying && ballastBuzzSource.clip != null)
                ballastBuzzSource.Play();
        }

        public void SetDay4MelancholicBed(bool active)
        {
            isDay4MelancholicBedActive = active;
            if (day4BedSource == null) return;

            if (active)
            {
                if (day4BedSource.clip == null && day4BedLoopClip != null)
                    day4BedSource.clip = day4BedLoopClip;
                if (!day4BedSource.isPlaying && day4BedSource.clip != null)
                {
                    day4BedFade01 = Mathf.Max(day4BedFade01, 0.05f);
                    day4BedSource.volume = 0.16f * day4BedFade01 * masterVolume * GetBusEffectiveGain(AudioBus.Ambience);
                    day4BedSource.Play();
                }
            }
            else if (day4BedFade01 <= 0.01f && day4BedSource.isPlaying)
            {
                day4BedSource.volume = 0f;
                day4BedSource.Stop();
            }
        }

        public void SetRoomAcousticProfile(string roomId)
        {
            if (string.IsNullOrWhiteSpace(roomId) || string.Equals(roomId.Trim(), "auto", System.StringComparison.OrdinalIgnoreCase))
            {
                manualRoomProfileOverride = null;
                reverbSettled = false;
                return;
            }

            string canonical = NormalizeRoomProfileId(roomId);
            manualRoomProfileOverride = canonical;
            currentRoomAcousticId = canonical;
            targetReverbValues = GetRoomReverbProfile(canonical);
            activeReverbValues = targetReverbValues;
            SyncSmoothReverbFromActive();
            ApplyReverbProfileToZone(activeReverbValues);
            hasInitializedReverb = true;
            reverbSettled = true;
        }

        public void PlayTapeLoop(bool play)
        {
            PlayTapeLoop(play, new Vector3(-3.06f, 0.765f, 1.825f));
        }

        public void PlayTapeLoop(bool play, Vector3 worldPosition)
        {
            if (tapeLoopSource == null) return;

            if (!play)
            {
                tapeLoopSource.volume = 0f;
                tapeLoopSource.Stop();
                return;
            }

            tapeLoopSource.transform.position = worldPosition;
            if (tapeLoopSource.clip == null && foleyClips.TryGetValue(FoleySoundId.CassetteTapeHauntD2, out AudioClip clip))
            {
                tapeLoopSource.clip = clip;
            }

            if (tapeLoopSource.clip != null)
            {
                EvaluateOcclusionForSlot(OcclusionSlotTape, snapImmediately: true);
                OcclusionSlotState slot = occlusionSlots[OcclusionSlotTape];
                float tapeBusGain = GetBusEffectiveGain(GetBusForFoley(FoleySoundId.CassetteTapeHauntD2));
                tapeLoopSource.volume = tapeLoopBaseVol * masterVolume * tapeBusGain * slot.CurrentAttenMult;
                if (!tapeLoopSource.isPlaying) tapeLoopSource.Play();
            }
        }

        public void PlayMusicBoxLullaby(Vector3 pos)
        {
            PlayMusicBoxLullaby(pos, 1f);
        }

        public void PlayMusicBoxLullaby(Vector3 pos, float volMultiplier)
        {
            PlayFoley3DPanned(FoleySoundId.MusicBoxWinddown, pos, volMultiplier, minDistance: 0.70f, maxDistance: 11.5f, pitchMultiplier: 1.0f);
        }

        public void PlaySubliminalCue(float intensity01 = 1f, float panStereo = 0f)
        {
            PlaySubliminalCue(FoleySoundId.TVSubliminalBurst, intensity01, panStereo);
        }

        public void PlaySubliminalCue(FoleySoundId soundId, float intensity01 = 1f, float panStereo = 0f)
        {
            float clamped = Mathf.Clamp01(intensity01);
            if (soundId == FoleySoundId.None) soundId = FoleySoundId.TVSubliminalBurst;
            PlayBinauralCue(soundId, panStereo, Mathf.Lerp(0.35f, 1.0f, clamped), UnityEngine.Random.Range(0.95f, 1.05f));
        }

        public void PlayClockTick(Vector3 worldPos, bool isTock, float volMultiplier = 1f)
        {
            if (clockTickSource == null) return;
            if (!foleyClips.TryGetValue(FoleySoundId.ClockTickQuartz, out AudioClip clip) || clip == null)
                return;

            clockTickSource.transform.position = worldPos;
            EvaluateOcclusionForSlot(OcclusionSlotClock, snapImmediately: true);
            OcclusionSlotState slot = occlusionSlots[OcclusionSlotClock];

            float baseCalibration = GetCalibratedFoleyVolume(FoleySoundId.ClockTickQuartz);
            float finalVol = Mathf.Clamp01(baseCalibration * foleyVolume * 1.15f * volMultiplier * masterVolume * GetBusEffectiveGain(AudioBus.Diegetic3D) * slot.CurrentAttenMult);
            clockTickSource.pitch = Mathf.Clamp((isTock ? 0.94f : 1.04f) + UnityEngine.Random.Range(-0.015f, 0.015f), 0.75f, 1.25f);
            clockTickSource.PlayOneShot(clip, finalVol);
        }

        public void StopClockTick()
        {
            if (clockTickSource != null)
            {
                clockTickSource.Stop();
            }
        }

        public void SetDreadProximityWeight(float weight01)
        {
            targetDreadWeight = Mathf.Clamp01(weight01);
        }

        public void SetStimulantRoomToneClarity(float clarity01)
        {
            stimulantClarity01 = Mathf.Clamp01(clarity01);
        }

        public void PulseSilenceDread(float silenceDuration, float recoverySpeed = 1.2f)
        {
            silenceDuckTimer = Mathf.Max(silenceDuckTimer, Mathf.Max(0.10f, silenceDuration));
            silenceDuckMultiplier = 0f;
            silenceDuckRecoverySpeed = Mathf.Max(0.20f, recoverySpeed);

            if (roomToneSource != null) roomToneSource.volume = 0f;
            if (dreadProximitySource != null) dreadProximitySource.volume = 0f;
            if (exteriorFloorSource != null) exteriorFloorSource.volume = 0f;
            if (fridgeHumSource != null) fridgeHumSource.volume = 0f;
            if (ballastBuzzSource != null) ballastBuzzSource.volume = 0f;
            if (day4BedSource != null) day4BedSource.volume = 0f;
            if (rainWindowSources != null)
            {
                for (int i = 0; i < rainWindowSources.Length; i++)
                {
                    if (rainWindowSources[i] != null) rainWindowSources[i].volume = 0f;
                }
            }
            if (tvSpatialSource != null && tvSpatialSource.isPlaying) tvSpatialSource.volume = 0f;
        }

        private static AudioSource AcquirePoolSlot(AudioSource[] pool, ref int cursor, AudioSource fallback, out int chosenIndex)
        {
            if (pool != null && pool.Length > 0)
            {
                for (int i = 0; i < pool.Length; i++)
                {
                    int idx = (cursor + i) % pool.Length;
                    AudioSource candidate = pool[idx];
                    if (candidate != null && !candidate.isPlaying)
                    {
                        cursor = (idx + 1) % pool.Length;
                        chosenIndex = idx;
                        return candidate;
                    }
                }
                chosenIndex = cursor;
                AudioSource next = pool[cursor];
                cursor = (cursor + 1) % pool.Length;
                if (next != null) return next;
            }
            chosenIndex = -1;
            return fallback;
        }

        private bool TryGetOrSynthesizeFoleyClip(FoleySoundId soundId, out AudioClip clip)
        {
            if (foleyClips.TryGetValue(soundId, out clip) && clip != null)
                return true;

            if (soundId == FoleySoundId.PhoneHalfRingAborted)
            {
                clip = RegisterRuntimeClip(CreatePhoneHalfRingAborted(new System.Random(4253)));
                foleyClips[soundId] = clip;
                return clip != null;
            }

            return false;
        }

        public void PlayBinauralCue(FoleySoundId soundId, float panStereo = 0f, float volMultiplier = 1f, float pitchMultiplier = 1f)
        {
            AudioSource targetSource = AcquirePoolSlot(binauralPool, ref binauralPoolCursor, binauralCueSource != null ? binauralCueSource : ui2DSource, out int slotIdx);
            if (soundId == FoleySoundId.None || targetSource == null)
                return;

            AudioBus bus = GetBusForFoley(soundId);
            if (bus == AudioBus.HorrorStingers)
            {
                TriggerStingerDuck(soundId, Mathf.Clamp01(volMultiplier));
            }

            if (TryGetOrSynthesizeFoleyClip(soundId, out AudioClip clip))
            {
                float baseCalibration = GetCalibratedFoleyVolume(soundId);
                float baseVol = Mathf.Clamp01(baseCalibration * foleyVolume * 1.25f * volMultiplier * masterVolume);
                if (slotIdx >= 0 && slotIdx < binauralBus.Length)
                {
                    binauralBus[slotIdx] = bus;
                    binauralBaseVol[slotIdx] = baseVol;
                }
                float finalVol = Mathf.Clamp01(baseVol * GetBusEffectiveGain(bus));
                targetSource.Stop();
                targetSource.clip = clip;
                targetSource.panStereo = Mathf.Clamp(panStereo, -1f, 1f);
                targetSource.pitch = Mathf.Clamp(pitchMultiplier * UnityEngine.Random.Range(0.96f, 1.04f), 0.5f, 2.0f);
                targetSource.volume = finalVol;
                targetSource.Play();
            }
        }

        public void PlayBehindPlayer(FoleySoundId soundId, Transform playerTransform, float distanceBehind = 1.15f, float lateralOffset = 0.28f, float volMultiplier = 1f, float panSign = 0f)
        {
            if (soundId == FoleySoundId.None) return;

            float side = Mathf.Abs(panSign) > 0.05f ? Mathf.Sign(panSign) : (UnityEngine.Random.value < 0.5f ? -1f : 1f);
            if (playerTransform == null)
            {
                PlayBinauralCue(soundId, side * 0.72f, volMultiplier, 1f);
                return;
            }

            Vector3 fwd = playerTransform.forward;
            fwd.y = 0f;
            if (fwd.sqrMagnitude < 0.001f) fwd = Vector3.forward;
            fwd.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, fwd).normalized;

            Vector3 worldPos = playerTransform.position
                + Vector3.up * 1.48f
                - fwd * Mathf.Max(0.45f, distanceBehind)
                + right * (side * Mathf.Abs(lateralOffset));

            PlayFoley3DPanned(soundId, worldPos, volMultiplier, minDistance: 0.65f, maxDistance: 9.5f);
            PlayBinauralCue(soundId, side * 0.72f, volMultiplier * 0.55f, UnityEngine.Random.Range(0.95f, 1.03f));
        }

        public void PlayFootstep(bool isColdTile, bool isDepressantHeavy)
        {
            bool useB = footstepSourceFlip;
            AudioSource src = useB ? footstepSourceB : footstepSourceA;
            footstepSourceFlip = !footstepSourceFlip;
            if (src == null) src = footstepSourceA;
            if (src == null) return;

            AudioClip clip = null;
            float volScale = 1.0f;

            AudioClip[] pool = woodStepClips;
            if (isDepressantHeavy && heavyStepClips != null && heavyStepClips.Length > 0)
            {
                pool = heavyStepClips;
                volScale = 0.92f;
            }
            else if (isColdTile && tileStepClips != null && tileStepClips.Length > 0)
            {
                pool = tileStepClips;
                volScale = 0.88f;
            }
            else if (woodStepClips != null && woodStepClips.Length > 0)
            {
                pool = woodStepClips;
                volScale = 1.0f;
            }

            if (pool != null && pool.Length > 0)
            {
                int nextIdx = lastStepIndex;
                if (pool.Length > 1)
                {
                    int attempts = 0;
                    while (nextIdx == lastStepIndex && attempts < 8)
                    {
                        nextIdx = UnityEngine.Random.Range(0, pool.Length);
                        attempts++;
                    }
                }
                else
                {
                    nextIdx = 0;
                }
                lastStepIndex = nextIdx;
                clip = pool[nextIdx];
            }

            if (clip != null)
            {
                src.panStereo = useB ? 0.055f : -0.055f;
                src.pitch = UnityEngine.Random.Range(0.96f, 1.03f);
                src.PlayOneShot(clip, Mathf.Clamp01(footstepVolume * 0.68f * volScale * masterVolume * GetBusEffectiveGain(AudioBus.Footsteps)));
            }
        }

        public void PlaySpeechBlip(SpeechVoiceType voice)
        {
            if (voice == SpeechVoiceType.None || speechBlipSource == null)
                return;

            if (Time.unscaledTime - lastSpeechBlipTime < 0.055f)
                return;

            lastSpeechBlipTime = Time.unscaledTime;

            TriggerBusDuck(AudioBus.Ambience, 0.65f, 0.30f, 10f, 1.8f);
            TriggerBusDuck(AudioBus.TV, 0.58f, 0.30f, 10f, 1.8f);

            AudioClip clip = speechCianClip;
            float pitchMin = 0.94f;
            float pitchMax = 1.06f;

            switch (voice)
            {
                case SpeechVoiceType.CianThought:
                    clip = speechCianClip;
                    pitchMin = 0.92f;
                    pitchMax = 1.08f;
                    break;
                case SpeechVoiceType.BroadcastTV:
                    clip = speechBroadcastClip;
                    pitchMin = 0.97f;
                    pitchMax = 1.03f;
                    break;
                case SpeechVoiceType.AnsweringMachine:
                    clip = speechTapeClip;
                    pitchMin = 0.98f;
                    pitchMax = 1.02f;
                    break;
            }

            if (clip != null)
            {
                speechBlipSource.pitch = UnityEngine.Random.Range(pitchMin, pitchMax);
                speechBlipSource.PlayOneShot(clip, Mathf.Clamp01(speechBlipVolume * 0.72f * masterVolume * GetBusEffectiveGain(AudioBus.Voice)));
            }
        }

        public void PlayFoley2D(FoleySoundId soundId, float volMultiplier = 1f, float pitchMultiplier = 1f)
        {
            if (soundId == FoleySoundId.None)
                return;

            AudioBus bus = GetBusForFoley(soundId);
            bool isUiBus = bus == AudioBus.UI;
            int slotIdx;
            AudioSource targetSource = isUiBus
                ? AcquirePoolSlot(uiPool, ref uiPoolCursor, uiMenuSource != null ? uiMenuSource : ui2DSource, out slotIdx)
                : AcquirePoolSlot(foley2DPool, ref foley2DPoolCursor, ui2DSource, out slotIdx);
            if (targetSource == null)
                return;

            if (!isUiBus)
            {
                targetSource.ignoreListenerPause = false;
                targetSource.bypassReverbZones = (bus == AudioBus.Voice);
            }

            if (bus == AudioBus.HorrorStingers)
            {
                TriggerStingerDuck(soundId, Mathf.Clamp01(volMultiplier));
            }

            if (TryGetOrSynthesizeFoleyClip(soundId, out AudioClip clip))
            {
                float baseCalibration = GetCalibratedFoleyVolume(soundId);
                float baseVol = Mathf.Clamp01(baseCalibration * foleyVolume * 1.25f * volMultiplier * masterVolume);
                if (isUiBus)
                {
                    if (slotIdx >= 0 && slotIdx < uiBaseVol.Length)
                    {
                        uiBaseVol[slotIdx] = baseVol;
                    }
                }
                else
                {
                    if (slotIdx >= 0 && slotIdx < foley2DBus.Length)
                    {
                        foley2DBus[slotIdx] = bus;
                        foley2DBaseVol[slotIdx] = baseVol;
                    }
                }
                float finalVol = Mathf.Clamp01(baseVol * GetBusEffectiveGain(bus));
                targetSource.Stop();
                targetSource.clip = clip;
                targetSource.pitch = Mathf.Clamp(pitchMultiplier * UnityEngine.Random.Range(0.97f, 1.03f), 0.5f, 2.0f);
                targetSource.volume = finalVol;
                targetSource.Play();
            }
        }

        public void PlayFoley3D(FoleySoundId soundId, Vector3 worldPosition, float volMultiplier = 1f)
        {
            PlayFoley3DPanned(soundId, worldPosition, volMultiplier, minDistance: 0.9f, maxDistance: 15f, pitchMultiplier: 1f);
        }

        public void PlayFoley3DPanned(FoleySoundId soundId, Vector3 worldPosition, float volMultiplier = 1f, float minDistance = 0.8f, float maxDistance = 14f, float pitchMultiplier = 1f)
        {
            if (soundId == FoleySoundId.None)
                return;

            if (TryGetOrSynthesizeFoleyClip(soundId, out AudioClip clip) && foley3DPool != null && foley3DPool.Length > 0)
            {
                AudioBus bus = GetBusForFoley(soundId);
                if (bus == AudioBus.HorrorStingers)
                {
                    TriggerStingerDuck(soundId, Mathf.Clamp01(volMultiplier));
                }

                float baseCalibration = GetCalibratedFoleyVolume(soundId);
                float baseUnoccludedVol = Mathf.Clamp01(baseCalibration * foleyVolume * 1.45f * volMultiplier * masterVolume);
                AudioSource src = AcquirePoolSlot(foley3DPool, ref foley3DPoolCursor, null, out int chosenIdx);
                if (src == null || chosenIdx < 0) return;

                src.Stop();
                src.transform.position = worldPosition;
                src.clip = clip;
                src.spatialBlend = 1f;
                src.rolloffMode = AudioRolloffMode.Logarithmic;
                src.minDistance = Mathf.Max(0.25f, minDistance);
                src.maxDistance = Mathf.Max(src.minDistance + 1f, maxDistance);
                src.dopplerLevel = 0f;
                src.bypassReverbZones = false;
                src.reverbZoneMix = 1.0f;
                src.pitch = Mathf.Clamp(pitchMultiplier * UnityEngine.Random.Range(0.97f, 1.03f), 0.5f, 2.0f);

                foley3DBus[chosenIdx] = bus;
                foley3DBaseVol[chosenIdx] = baseUnoccludedVol;

                int occIdx = OcclusionSlotFoley3DStart + chosenIdx;
                EvaluateOcclusionForSlot(occIdx, snapImmediately: true);
                src.volume = baseUnoccludedVol * GetBusEffectiveGain(bus) * occlusionSlots[occIdx].CurrentAttenMult;
                src.Play();
            }
        }

        private static AudioBus GetBusForFoley(FoleySoundId id)
        {
            switch (id)
            {
                case FoleySoundId.ObjectiveStepTick:
                case FoleySoundId.KeypadBeep:
                case FoleySoundId.KeypadError:
                case FoleySoundId.KeypadUnlock:
                case FoleySoundId.TVChannelClick:
                    return AudioBus.UI;

                case FoleySoundId.MargaretStinger:
                case FoleySoundId.VisceralSubShock:
                case FoleySoundId.HeavyDoorSlamTrap:
                case FoleySoundId.PowerCutDown:
                case FoleySoundId.TVSubliminalBurst:
                case FoleySoundId.FrameCrash:
                case FoleySoundId.ShadowWhoosh:
                case FoleySoundId.CorridorWhispers:
                case FoleySoundId.NeckBreath:
                case FoleySoundId.TinnitusRing:
                case FoleySoundId.DreadSubPulse:
                case FoleySoundId.EerieLullabyHum:
                case FoleySoundId.CassetteTapeHauntD2:
                case FoleySoundId.PhantomStepBehind:
                    return AudioBus.HorrorStingers;

                default:
                    return AudioBus.Diegetic3D;
            }
        }

        private void TriggerBusDuck(AudioBus bus, float targetDuck, float holdSeconds, float attackRate, float releaseRate)
        {
            InitializeBusStates();
            int idx = (int)bus;
            if (idx <= 0 || idx >= BusCount) return;

            BusState state = busStates[idx];
            float clampedTarget = Mathf.Clamp(targetDuck, 0.05f, 1f);
            state.targetDuckMultiplier = state.duckHoldTimer > 0f
                ? Mathf.Min(state.targetDuckMultiplier, clampedTarget)
                : clampedTarget;
            state.duckHoldTimer = Mathf.Max(state.duckHoldTimer, Mathf.Max(0.05f, holdSeconds));
            state.attackRate = Mathf.Max(1f, attackRate);
            state.releaseRate = Mathf.Max(0.2f, releaseRate);
            busStates[idx] = state;
        }

        private void TriggerStingerDuck(FoleySoundId soundId, float intensity01)
        {
            float k = Mathf.Clamp01(intensity01);
            switch (soundId)
            {
                case FoleySoundId.VisceralSubShock:
                case FoleySoundId.MargaretStinger:
                case FoleySoundId.HeavyDoorSlamTrap:
                case FoleySoundId.PowerCutDown:
                case FoleySoundId.TVSubliminalBurst:
                    TriggerBusDuck(AudioBus.Ambience, Mathf.Lerp(0.75f, 0.18f, k), 0.85f, 18f, 1.4f);
                    TriggerBusDuck(AudioBus.TV, Mathf.Lerp(0.78f, 0.22f, k), 0.85f, 18f, 1.4f);
                    TriggerBusDuck(AudioBus.Diegetic3D, Mathf.Lerp(0.82f, 0.38f, k), 0.65f, 16f, 1.6f);
                    TriggerBusDuck(AudioBus.Footsteps, Mathf.Lerp(0.88f, 0.55f, k), 0.50f, 14f, 1.8f);
                    break;

                case FoleySoundId.CorridorWhispers:
                case FoleySoundId.NeckBreath:
                case FoleySoundId.EerieLullabyHum:
                case FoleySoundId.CassetteTapeHauntD2:
                case FoleySoundId.DreadSubPulse:
                case FoleySoundId.FrameCrash:
                case FoleySoundId.ShadowWhoosh:
                case FoleySoundId.TinnitusRing:
                case FoleySoundId.PhantomStepBehind:
                    TriggerBusDuck(AudioBus.Ambience, Mathf.Lerp(0.82f, 0.42f, k), 0.55f, 12f, 1.6f);
                    TriggerBusDuck(AudioBus.TV, Mathf.Lerp(0.85f, 0.50f, k), 0.55f, 12f, 1.6f);
                    break;
            }
        }

        private void UpdateBusDucking(float unscaledDt)
        {
            for (int i = 1; i < BusCount; i++)
            {
                BusState state = busStates[i];
                if (state.duckHoldTimer > 0f)
                {
                    state.duckHoldTimer -= unscaledDt;
                    state.duckMultiplier = Mathf.MoveTowards(state.duckMultiplier, state.targetDuckMultiplier, unscaledDt * state.attackRate);
                }
                else
                {
                    state.targetDuckMultiplier = 1f;
                    if (state.duckMultiplier < 1f)
                    {
                        state.duckMultiplier = Mathf.MoveTowards(state.duckMultiplier, 1f, unscaledDt * state.releaseRate);
                    }
                }
                busStates[i] = state;
            }
        }

        private void RefreshLiveBusVolumesImmediate()
        {
            float amb = GetBusEffectiveGain(AudioBus.Ambience);
            float diegetic = GetBusEffectiveGain(AudioBus.Diegetic3D);
            if (roomToneSource != null)
                roomToneSource.volume = targetRoomToneVolume * Mathf.Lerp(1f, 0.72f, stimulantClarity01) * silenceDuckMultiplier * amb;
            if (dreadProximitySource != null)
                dreadProximitySource.volume = Mathf.Clamp01(targetDreadWeight) * 0.34f * masterVolume * silenceDuckMultiplier * amb;
            if (rainWindowSources != null)
            {
                for (int i = 0; i < rainWindowSources.Length; i++)
                {
                    AudioSource wSrc = rainWindowSources[i];
                    if (wSrc == null || !wSrc.isPlaying) continue;
                    OcclusionSlotState slot = occlusionSlots[OcclusionSlotRainStart + i];
                    wSrc.volume = slot.BaseVolume * masterVolume * amb * silenceDuckMultiplier * slot.CurrentAttenMult;
                }
            }
            if (exteriorFloorSource != null && exteriorFloorSource.isPlaying)
                exteriorFloorSource.volume = ExteriorFloorBaseVolume * masterVolume * amb * silenceDuckMultiplier;
            if (fridgeHumSource != null && fridgeHumSource.isPlaying && isPowerGridActive)
            {
                OcclusionSlotState slot = occlusionSlots[OcclusionSlotFridge];
                fridgeHumSource.volume = slot.BaseVolume * fridgeStartupRamp * masterVolume * diegetic * silenceDuckMultiplier * slot.CurrentAttenMult;
            }
            if (ballastBuzzSource != null && ballastBuzzSource.isPlaying && isPowerGridActive && ballastFlickerFactor > 0.01f)
            {
                OcclusionSlotState slot = occlusionSlots[OcclusionSlotBallast];
                float buzzBase = ballastFlickerFactor < 0.45f
                    ? Mathf.Lerp(0.16f, 0.08f, ballastFlickerFactor / 0.45f)
                    : Mathf.Lerp(0.02f, 0.055f, ballastFlickerFactor);
                ballastBuzzSource.volume = buzzBase * masterVolume * diegetic * silenceDuckMultiplier * slot.CurrentAttenMult;
            }
            if (tapeLoopSource != null && tapeLoopSource.isPlaying)
            {
                OcclusionSlotState slot = occlusionSlots[OcclusionSlotTape];
                float tapeBusGain = GetBusEffectiveGain(GetBusForFoley(FoleySoundId.CassetteTapeHauntD2));
                tapeLoopSource.volume = tapeLoopBaseVol * masterVolume * tapeBusGain * silenceDuckMultiplier * slot.CurrentAttenMult;
            }
            if (day4BedSource != null && day4BedSource.isPlaying)
                day4BedSource.volume = 0.16f * day4BedFade01 * masterVolume * amb * silenceDuckMultiplier;
            if (tvSpatialSource != null && tvSpatialSource.isPlaying)
                tvSpatialSource.volume = baseTvSpatialTargetVolume * silenceDuckMultiplier * tvFadeMultiplier * GetBusEffectiveGain(AudioBus.TV) * occlusionSlots[OcclusionSlotTV].CurrentAttenMult;
            if (foley3DPool != null)
            {
                for (int i = 0; i < foley3DPool.Length; i++)
                {
                    AudioSource src = foley3DPool[i];
                    if (src == null || !src.isPlaying) continue;
                    OcclusionSlotState slot = occlusionSlots[OcclusionSlotFoley3DStart + i];
                    src.volume = Mathf.Clamp01(foley3DBaseVol[i] * GetBusEffectiveGain(foley3DBus[i]) * slot.CurrentAttenMult);
                }
            }
            if (foley2DPool != null)
            {
                for (int i = 0; i < foley2DPool.Length; i++)
                {
                    AudioSource src = foley2DPool[i];
                    if (src == null || !src.isPlaying) continue;
                    src.volume = Mathf.Clamp01(foley2DBaseVol[i] * GetBusEffectiveGain(foley2DBus[i]));
                }
            }
            if (binauralPool != null)
            {
                for (int i = 0; i < binauralPool.Length; i++)
                {
                    AudioSource src = binauralPool[i];
                    if (src == null || !src.isPlaying) continue;
                    src.volume = Mathf.Clamp01(binauralBaseVol[i] * GetBusEffectiveGain(binauralBus[i]));
                }
            }
            if (uiPool != null)
            {
                float uiGain = GetBusEffectiveGain(AudioBus.UI);
                for (int i = 0; i < uiPool.Length; i++)
                {
                    AudioSource src = uiPool[i];
                    if (src == null || !src.isPlaying) continue;
                    src.volume = Mathf.Clamp01(uiBaseVol[i] * uiGain);
                }
            }
        }

        private static float GetCalibratedFoleyVolume(FoleySoundId id)
        {
            switch (id)
            {
                case FoleySoundId.WaterSplash: return 0.36f;
                case FoleySoundId.PillBottleRattle: return 0.36f;
                case FoleySoundId.KeyPickup: return 0.35f;
                case FoleySoundId.PaperRustle: return 0.34f;
                case FoleySoundId.PaperPutAway: return 0.30f;
                case FoleySoundId.DoorOpen: return 0.44f;
                case FoleySoundId.DoorClose: return 0.46f;
                case FoleySoundId.DoorLocked: return 0.40f;
                case FoleySoundId.DoorUnlockKey: return 0.44f;
                case FoleySoundId.DrawerSlide: return 0.38f;
                case FoleySoundId.WardrobeDoor: return 0.42f;
                case FoleySoundId.CupboardDoor: return 0.35f;
                case FoleySoundId.NightstandDrawer: return 0.34f;
                case FoleySoundId.FileCabinetDrawer: return 0.40f;
                case FoleySoundId.BatterySnap: return 0.32f;
                case FoleySoundId.KeypadBeep: return 0.28f;
                case FoleySoundId.KeypadError: return 0.36f;
                case FoleySoundId.KeypadUnlock: return 0.45f;
                case FoleySoundId.GenericTouch: return 0.28f;
                case FoleySoundId.WoodInspect: return 0.32f;
                case FoleySoundId.ClothInspect: return 0.28f;
                case FoleySoundId.MetalInspect: return 0.32f;
                case FoleySoundId.GlassInspect: return 0.30f;
                case FoleySoundId.TVChannelClick: return 0.38f;
                case FoleySoundId.ObjectiveStepTick: return 0.28f;
                case FoleySoundId.FrameCrash: return 0.72f;
                case FoleySoundId.ShadowWhoosh: return 0.74f;
                case FoleySoundId.CorridorWhispers: return 0.66f;
                case FoleySoundId.MargaretStinger: return 0.88f;
                case FoleySoundId.AnsweringMachineBeep: return 0.20f;
                case FoleySoundId.BulbFlickerBuzz: return 0.30f;
                case FoleySoundId.DistantFloorCreak: return 0.34f;
                case FoleySoundId.DreadSubPulse: return 0.54f;
                case FoleySoundId.EerieLullabyHum: return 0.32f;
                case FoleySoundId.PhantomStepBehind: return 0.56f;
                case FoleySoundId.DoorKnockWood: return 0.78f;
                case FoleySoundId.GlassTap: return 0.62f;
                case FoleySoundId.NeckBreath: return 0.68f;
                case FoleySoundId.TinnitusRing: return 0.40f;
                case FoleySoundId.LightSwitchClick: return 0.48f;
                case FoleySoundId.PowerCutDown: return 0.82f;
                case FoleySoundId.TVSubliminalBurst: return 0.74f;
                case FoleySoundId.HeavyDoorSlamTrap: return 0.94f;
                case FoleySoundId.VisceralSubShock: return 0.92f;
                case FoleySoundId.CassetteTapeHauntD2: return 0.68f;
                case FoleySoundId.DryPillSwallow: return 0.48f;
                case FoleySoundId.HeavyHeartbeatThud: return 0.56f;
                case FoleySoundId.TVGlassThermalCrack: return 0.40f;
                case FoleySoundId.PhoneHalfRingAborted: return 0.60f;
                case FoleySoundId.InternalLatchForcedSlow: return 0.68f;
                case FoleySoundId.AnsweringMachinePlay: return 0.42f;
                case FoleySoundId.AnsweringMachineEmpty: return 0.36f;
                case FoleySoundId.DrawerLocked: return 0.36f;
                case FoleySoundId.FuseClackSpark: return 0.52f;
                case FoleySoundId.FlashlightClick: return 0.34f;
                case FoleySoundId.MusicBoxWinddown: return 0.44f;
                case FoleySoundId.ClockTickQuartz: return 0.28f;
                default: return 0.38f;
            }
        }

        public void AttachTVAudioSource(Transform tvTransform)
        {
            if (tvTransform == null) return;

            tvSpatialSource = tvTransform.GetComponent<AudioSource>();
            if (tvSpatialSource == null)
            {
                tvSpatialSource = tvTransform.gameObject.AddComponent<AudioSource>();
            }

            tvSpatialSource.playOnAwake = false;
            tvSpatialSource.loop = true;
            tvSpatialSource.spatialBlend = 1f;
            tvSpatialSource.minDistance = 1.2f;
            tvSpatialSource.maxDistance = 16.5f;
            tvSpatialSource.rolloffMode = AudioRolloffMode.Linear;
            tvSpatialSource.dopplerLevel = 0f;
            tvSpatialSource.bypassReverbZones = false;
            tvSpatialSource.reverbZoneMix = 0.95f;
            tvSpatialSource.volume = 0f;

            ConfigureOcclusionSlot(OcclusionSlotTV, tvSpatialSource, new Vector3(0f, 0.32f, 0f), isWindow: false, windowCutoffHz: 22000f);
        }

        public void FadeOutAndStopTVLoop(float durationSeconds)
        {
            if (tvSpatialSource == null || !tvSpatialSource.isPlaying || baseTvSpatialTargetVolume <= 0.001f)
            {
                SetTVLoopMode(TVAudioLoopMode.Off);
                return;
            }

            if (durationSeconds <= 0.05f)
            {
                SetTVLoopMode(TVAudioLoopMode.Off);
                return;
            }

            tvFadeOutRate = 1f / durationSeconds;
        }

        public void Stop2DFoleyImmediate(bool stop3DPool = false)
        {
            if (foley2DPool != null)
            {
                for (int i = 0; i < foley2DPool.Length; i++)
                {
                    if (foley2DPool[i] != null) foley2DPool[i].Stop();
                }
            }
            else if (ui2DSource != null)
            {
                ui2DSource.Stop();
            }

            if (binauralPool != null)
            {
                for (int i = 0; i < binauralPool.Length; i++)
                {
                    if (binauralPool[i] != null) binauralPool[i].Stop();
                }
            }
            else if (binauralCueSource != null)
            {
                binauralCueSource.Stop();
            }

            if (stop3DPool && foley3DPool != null)
            {
                for (int i = 0; i < foley3DPool.Length; i++)
                {
                    if (foley3DPool[i] != null) foley3DPool[i].Stop();
                }
            }
        }

        public void ResetTransientAudioForTransition()
        {
            Stop2DFoleyImmediate(stop3DPool: true);
            PlayTapeLoop(false);
            StopClockTick();
            day4BedFade01 = 0f;
            SetDay4MelancholicBed(false);
            ballastFlickerFactor = 0f;
            if (ballastBuzzSource != null)
            {
                ballastBuzzSource.volume = 0f;
                ballastBuzzSource.Stop();
            }

            for (int i = 1; i < BusCount; i++)
            {
                BusState state = busStates[i];
                state.duckHoldTimer = 0f;
                state.duckMultiplier = 1f;
                state.targetDuckMultiplier = 1f;
                busStates[i] = state;
            }

            targetDreadWeight = 0f;
            stimulantClarity01 = 0f;
            silenceDuckTimer = 0f;
            silenceDuckMultiplier = 1f;
            tvFadeMultiplier = 1f;
            tvFadeOutRate = 0f;
            SetTVLoopMode(TVAudioLoopMode.Off);
            if (dreadProximitySource != null)
            {
                dreadProximitySource.volume = 0f;
                if (dreadProximitySource.isPlaying) dreadProximitySource.Stop();
            }
        }

        public void SetTVLoopMode(TVAudioLoopMode mode, Transform tvTransform = null)
        {
            if (tvSpatialSource == null && tvTransform != null)
            {
                AttachTVAudioSource(tvTransform);
            }

            if (tvSpatialSource == null) return;

            if (mode == TVAudioLoopMode.Off)
            {
                baseTvSpatialTargetVolume = 0f;
                tvFadeMultiplier = 1f;
                tvFadeOutRate = 0f;
                tvSpatialSource.Stop();
                tvSpatialSource.clip = null;
                tvSpatialSource.volume = 0f;
                return;
            }

            AudioClip targetClip = null;
            float targetVol = 0.42f;

            switch (mode)
            {
                case TVAudioLoopMode.NormalBroadcast:
                    targetClip = tvNormalLoopClip;
                    targetVol = 0.38f;
                    break;
                case TVAudioLoopMode.Canal420Hypnotic:
                    targetClip = tv420LoopClip;
                    targetVol = 0.52f;
                    break;
                case TVAudioLoopMode.NewsStaticBleed:
                    targetClip = tvBleedLoopClip;
                    targetVol = 0.45f;
                    break;
            }

            if (targetClip != null)
            {
                tvFadeMultiplier = 1f;
                tvFadeOutRate = 0f;
                baseTvSpatialTargetVolume = targetVol * masterVolume;
                EvaluateOcclusionForSlot(OcclusionSlotTV, snapImmediately: true);
                tvSpatialSource.clip = targetClip;
                tvSpatialSource.volume = baseTvSpatialTargetVolume * silenceDuckMultiplier * GetBusEffectiveGain(AudioBus.TV) * occlusionSlots[OcclusionSlotTV].CurrentAttenMult;
                if (!tvSpatialSource.isPlaying) tvSpatialSource.Play();
            }
        }

        // =====================================================================
        // REAL-TIME ZERO-GC ACOUSTIC OCCLUSION & ROOM REVERB PROFILES
        // =====================================================================

        private void ConfigureOcclusionSlot(int slotIdx, AudioSource src, Vector3 targetOffset, bool isWindow, float windowCutoffHz)
        {
            if (slotIdx < 0 || slotIdx >= MaxOcclusionSlots || src == null) return;

            AudioLowPassFilter lpf = src.GetComponent<AudioLowPassFilter>();
            if (lpf == null)
            {
                lpf = src.gameObject.AddComponent<AudioLowPassFilter>();
            }
            float startCutoff = isWindow ? windowCutoffHz : 22000f;
            lpf.lowpassResonanceQ = 1.0f;
            lpf.cutoffFrequency = startCutoff;

            occlusionSlots[slotIdx] = new OcclusionSlotState
            {
                Source = src,
                LowPass = lpf,
                TargetOffset = targetOffset,
                BaseVolume = occlusionSlots[slotIdx].BaseVolume,
                CurrentCutoffHz = startCutoff,
                TargetCutoffHz = startCutoff,
                CurrentAttenMult = 1.0f,
                TargetAttenMult = 1.0f,
                IsWindowSource = isWindow,
                WindowUnobstructedCutoffHz = windowCutoffHz
            };
        }

        private void RefreshAcousticCache()
        {
            colliderOccluderClass.Clear();
            doorByColliderId.Clear();
            DoorInteractable[] doors = FindObjectsByType<DoorInteractable>(FindObjectsInactive.Include);
            if (doors != null)
            {
                for (int i = 0; i < doors.Length; i++)
                {
                    DoorInteractable door = doors[i];
                    if (door == null) continue;
                    Collider[] cols = door.GetComponentsInChildren<Collider>(true);
                    for (int c = 0; c < cols.Length; c++)
                    {
                        if (cols[c] == null) continue;
                        EntityId id = cols[c].GetEntityId();
                        doorByColliderId[id] = door;
                        colliderOccluderClass[id] = 2;
                    }
                }
            }
        }

        private Camera ResolveMainCamera()
        {
            if (cachedMainCamera == null)
            {
                cachedMainCamera = Camera.main;
            }
            return cachedMainCamera;
        }

        private Transform ResolvePlayerRoot()
        {
            if (cachedPlayerRoot == null)
            {
                PlayerController pc = PlayerController.Instance ?? FindAnyObjectByType<PlayerController>();
                if (pc != null) cachedPlayerRoot = pc.transform;
            }
            return cachedPlayerRoot;
        }

        private byte GetOrClassifyCollider(Collider col)
        {
            if (col == null) return 0;
            EntityId id = col.GetEntityId();
            if (colliderOccluderClass.TryGetValue(id, out byte cls))
                return cls;

            byte classified = 0;
            if (!col.isTrigger)
            {
                Transform pRoot = ResolvePlayerRoot();
                if (pRoot == null || !col.transform.IsChildOf(pRoot))
                {
                    DoorInteractable door = col.GetComponentInParent<DoorInteractable>();
                    if (door != null)
                    {
                        doorByColliderId[id] = door;
                        classified = 2;
                    }
                    else
                    {
                        string n = col.gameObject.name;
                        if (n.StartsWith("Parede_", System.StringComparison.Ordinal)
                            || n == "Teto_Residencia"
                            || n.StartsWith("Piso_", System.StringComparison.Ordinal)
                            || n == "Base1")
                        {
                            classified = 1;
                        }
                    }
                }
            }

            colliderOccluderClass[id] = classified;
            return classified;
        }

        public void SnapOcclusionImmediate()
        {
            Physics.SyncTransforms();
            UpdateAllOcclusionTargets(snapImmediately: true);
            RefreshLiveBusVolumesImmediate();
        }

        private void UpdateAllOcclusionTargets(bool snapImmediately = false)
        {
            Camera cam = ResolveMainCamera();
            if (cam == null) return;
            Vector3 listenerPos = cam.transform.position;

            for (int i = 0; i < MaxOcclusionSlots; i++)
            {
                AudioSource src = occlusionSlots[i].Source;
                if (src == null || !src.isPlaying) continue;
                EvaluateOcclusionSlotWithListener(i, listenerPos, snapImmediately);
            }
        }

        private void EvaluateOcclusionForSlot(int slotIdx, bool snapImmediately)
        {
            if (slotIdx < 0 || slotIdx >= MaxOcclusionSlots) return;
            Camera cam = ResolveMainCamera();
            if (cam == null) return;
            EvaluateOcclusionSlotWithListener(slotIdx, cam.transform.position, snapImmediately);
        }

        private int GetAcousticOccluderLayerMask()
        {
            if (acousticOccluderLayerMask == 0)
            {
                int layer = LayerMask.NameToLayer("AcousticOccluder");
                acousticOccluderLayerMask = layer >= 0 ? (1 << layer) : ~0;
            }
            return acousticOccluderLayerMask;
        }

        public float ComputeOcclusionWeight(Vector3 listenerPos, Vector3 targetPos, float maxDistance)
        {
            Vector3 delta = targetPos - listenerPos;
            float dist = delta.magnitude;
            float occluderWeight = 0f;

            if (dist >= 0.15f && dist <= maxDistance + 1.5f)
            {
                Vector3 dir = delta / dist;
                float rayDist = Mathf.Max(0.05f, dist - 0.02f);
                int hitCount = Physics.RaycastNonAlloc(listenerPos, dir, occlusionHitBuffer, rayDist, GetAcousticOccluderLayerMask(), QueryTriggerInteraction.Ignore);
                frameUniqueDoorIds.Clear();

                for (int h = 0; h < hitCount; h++)
                {
                    RaycastHit hit = occlusionHitBuffer[h];
                    byte cls = GetOrClassifyCollider(hit.collider);
                    if (cls == 0) continue;

                    if (cls == 1)
                    {
                        if (hit.distance >= rayDist - 0.04f)
                            continue;
                        occluderWeight += 1.0f;
                    }
                    else if (cls == 2 && doorByColliderId.TryGetValue(hit.collider.GetEntityId(), out DoorInteractable door) && door != null)
                    {
                        if (frameUniqueDoorIds.Add(door.GetEntityId()))
                        {
                            float deg = door.CurrentOpenDegrees;
                            if (deg < 8f) occluderWeight += 1.0f;
                            else if (deg < 35f) occluderWeight += 0.45f;
                        }
                    }
                }
            }

            return occluderWeight;
        }

        private void EvaluateOcclusionSlotWithListener(int slotIdx, Vector3 listenerPos, bool snapImmediately)
        {
            OcclusionSlotState slot = occlusionSlots[slotIdx];
            if (slot.Source == null) return;

            Vector3 targetPos = slot.Source.transform.position + slot.TargetOffset;
            float occluderWeight = ComputeOcclusionWeight(listenerPos, targetPos, slot.Source.maxDistance);

            float targetCutoff;
            float targetAtten;
            if (slot.IsWindowSource)
            {
                if (occluderWeight <= 0.1f)
                {
                    targetCutoff = slot.WindowUnobstructedCutoffHz;
                    targetAtten = 1.00f;
                }
                else if (occluderWeight <= 1.3f)
                {
                    targetCutoff = 1100f;
                    targetAtten = 0.48f;
                }
                else
                {
                    targetCutoff = 480f;
                    targetAtten = 0.20f;
                }
            }
            else
            {
                if (occluderWeight <= 0.1f)
                {
                    targetCutoff = 22000f;
                    targetAtten = 1.00f;
                }
                else if (occluderWeight <= 0.7f)
                {
                    targetCutoff = 5200f;
                    targetAtten = 0.90f;
                }
                else if (occluderWeight <= 1.3f)
                {
                    targetCutoff = 1800f;
                    targetAtten = 0.72f;
                }
                else
                {
                    targetCutoff = 650f;
                    targetAtten = 0.52f;
                }
            }

            slot.TargetCutoffHz = targetCutoff;
            slot.TargetAttenMult = targetAtten;

            if (snapImmediately)
            {
                slot.CurrentCutoffHz = targetCutoff;
                slot.CurrentAttenMult = targetAtten;
                if (slot.LowPass != null) slot.LowPass.cutoffFrequency = targetCutoff;
            }

            occlusionSlots[slotIdx] = slot;
        }

        private void SmoothOcclusionSlots(float unscaledDt)
        {
            float tCut = Mathf.Clamp01(unscaledDt * 12f);
            float tAtten = unscaledDt * 6f;

            for (int i = 0; i < MaxOcclusionSlots; i++)
            {
                OcclusionSlotState slot = occlusionSlots[i];
                if (slot.Source == null || slot.LowPass == null) continue;

                float curC = Mathf.Max(200f, slot.CurrentCutoffHz);
                float tgtC = Mathf.Max(200f, slot.TargetCutoffHz);
                bool cutoffSettled = Mathf.Abs(curC - tgtC) <= 0.5f;
                bool attenSettled = Mathf.Abs(slot.CurrentAttenMult - slot.TargetAttenMult) <= 0.0005f;

                if (!slot.Source.isPlaying && cutoffSettled)
                    continue;

                if (cutoffSettled && attenSettled)
                {
                    if (slot.CurrentCutoffHz != tgtC || slot.CurrentAttenMult != slot.TargetAttenMult)
                    {
                        slot.CurrentCutoffHz = tgtC;
                        slot.CurrentAttenMult = slot.TargetAttenMult;
                        slot.LowPass.cutoffFrequency = tgtC;
                        OcclusionLpfWriteCountForTests++;
                        occlusionSlots[i] = slot;
                    }
                    continue;
                }

                double logCur = System.Math.Log((double)curC);
                double logTgt = System.Math.Log((double)tgtC);
                slot.CurrentCutoffHz = cutoffSettled
                    ? tgtC
                    : (float)System.Math.Exp(logCur + (logTgt - logCur) * (double)tCut);
                slot.CurrentAttenMult = attenSettled
                    ? slot.TargetAttenMult
                    : Mathf.MoveTowards(slot.CurrentAttenMult, slot.TargetAttenMult, tAtten);
                if (Mathf.Abs(slot.LowPass.cutoffFrequency - slot.CurrentCutoffHz) > 0.25f)
                {
                    slot.LowPass.cutoffFrequency = slot.CurrentCutoffHz;
                    OcclusionLpfWriteCountForTests++;
                }
                occlusionSlots[i] = slot;
            }
        }

        private void UpdateRoomAcoustics(float unscaledDt)
        {
            if (roomReverbZone == null) return;

            string desiredRoom = manualRoomProfileOverride;
            if (string.IsNullOrEmpty(desiredRoom))
            {
                Camera cam = ResolveMainCamera();
                if (cam != null)
                {
                    desiredRoom = ResolveRoomIdFromPosition(cam.transform.position);
                }
                else
                {
                    desiredRoom = currentRoomAcousticId;
                }
            }

            if (!string.Equals(desiredRoom, currentRoomAcousticId, System.StringComparison.Ordinal))
            {
                currentRoomAcousticId = desiredRoom;
                targetReverbValues = GetRoomReverbProfile(currentRoomAcousticId);
                reverbSettled = false;
            }

            if (hasInitializedReverb && reverbSettled)
                return;

            float k = Mathf.Clamp01(unscaledDt * 6.0f);
            smoothReverbRoom = Mathf.Lerp(smoothReverbRoom, targetReverbValues.Room, k);
            smoothReverbRoomHF = Mathf.Lerp(smoothReverbRoomHF, targetReverbValues.RoomHF, k);
            smoothReverbRoomLF = Mathf.Lerp(smoothReverbRoomLF, targetReverbValues.RoomLF, k);
            smoothReverbReflections = Mathf.Lerp(smoothReverbReflections, targetReverbValues.Reflections, k);
            smoothReverbReverb = Mathf.Lerp(smoothReverbReverb, targetReverbValues.Reverb, k);

            activeReverbValues.Room = Mathf.RoundToInt(smoothReverbRoom);
            activeReverbValues.RoomHF = Mathf.RoundToInt(smoothReverbRoomHF);
            activeReverbValues.RoomLF = Mathf.RoundToInt(smoothReverbRoomLF);
            activeReverbValues.DecayTime = Mathf.Lerp(activeReverbValues.DecayTime, targetReverbValues.DecayTime, k);
            activeReverbValues.DecayHFRatio = Mathf.Lerp(activeReverbValues.DecayHFRatio, targetReverbValues.DecayHFRatio, k);
            activeReverbValues.Reflections = Mathf.RoundToInt(smoothReverbReflections);
            activeReverbValues.ReflectionsDelay = Mathf.Lerp(activeReverbValues.ReflectionsDelay, targetReverbValues.ReflectionsDelay, k);
            activeReverbValues.Reverb = Mathf.RoundToInt(smoothReverbReverb);
            activeReverbValues.ReverbDelay = Mathf.Lerp(activeReverbValues.ReverbDelay, targetReverbValues.ReverbDelay, k);
            activeReverbValues.HFReference = Mathf.Lerp(activeReverbValues.HFReference, targetReverbValues.HFReference, k);
            activeReverbValues.LFReference = Mathf.Lerp(activeReverbValues.LFReference, targetReverbValues.LFReference, k);
            activeReverbValues.Diffusion = Mathf.Lerp(activeReverbValues.Diffusion, targetReverbValues.Diffusion, k);
            activeReverbValues.Density = Mathf.Lerp(activeReverbValues.Density, targetReverbValues.Density, k);

            bool converged =
                Mathf.Abs(smoothReverbRoom - targetReverbValues.Room) <= 0.5f &&
                Mathf.Abs(smoothReverbRoomHF - targetReverbValues.RoomHF) <= 0.5f &&
                Mathf.Abs(smoothReverbRoomLF - targetReverbValues.RoomLF) <= 0.5f &&
                Mathf.Abs(smoothReverbReflections - targetReverbValues.Reflections) <= 0.5f &&
                Mathf.Abs(smoothReverbReverb - targetReverbValues.Reverb) <= 0.5f &&
                Mathf.Abs(activeReverbValues.DecayTime - targetReverbValues.DecayTime) <= 0.002f &&
                Mathf.Abs(activeReverbValues.DecayHFRatio - targetReverbValues.DecayHFRatio) <= 0.002f &&
                Mathf.Abs(activeReverbValues.ReflectionsDelay - targetReverbValues.ReflectionsDelay) <= 0.0005f &&
                Mathf.Abs(activeReverbValues.ReverbDelay - targetReverbValues.ReverbDelay) <= 0.0005f &&
                Mathf.Abs(activeReverbValues.HFReference - targetReverbValues.HFReference) <= 1.0f &&
                Mathf.Abs(activeReverbValues.LFReference - targetReverbValues.LFReference) <= 1.0f &&
                Mathf.Abs(activeReverbValues.Diffusion - targetReverbValues.Diffusion) <= 0.05f &&
                Mathf.Abs(activeReverbValues.Density - targetReverbValues.Density) <= 0.05f;

            if (converged)
            {
                activeReverbValues = targetReverbValues;
                SyncSmoothReverbFromActive();
                reverbSettled = true;
            }

            hasInitializedReverb = true;
            ApplyReverbProfileToZone(activeReverbValues);
        }

        private void ApplyReverbProfileToZone(RoomReverbProfile p)
        {
            if (roomReverbZone == null) return;
            ReverbApplyCountForTests++;
            roomReverbZone.reverbPreset = AudioReverbPreset.User;
            roomReverbZone.room = p.Room;
            roomReverbZone.roomHF = p.RoomHF;
            roomReverbZone.roomLF = p.RoomLF;
            roomReverbZone.decayTime = p.DecayTime;
            roomReverbZone.decayHFRatio = p.DecayHFRatio;
            roomReverbZone.reflections = p.Reflections;
            roomReverbZone.reflectionsDelay = p.ReflectionsDelay;
            roomReverbZone.reverb = p.Reverb;
            roomReverbZone.reverbDelay = p.ReverbDelay;
            roomReverbZone.HFReference = p.HFReference;
            roomReverbZone.LFReference = p.LFReference;
            roomReverbZone.diffusion = p.Diffusion;
            roomReverbZone.density = p.Density;
        }

        private static string ResolveRoomIdFromPosition(Vector3 p)
        {
            if (p.x >= 2.60f && p.z >= 0.46f) return "QuartoFilhas";
            if (p.x <= -3.44f && p.z >= 2.10f) return "Banheiro";
            if (p.x > -3.44f && p.x <= 0.96f && p.z >= 2.10f) return "QuartoCasal";
            if ((p.x <= 2.60f && p.z >= 0.46f && p.z < 2.10f) || (p.x > 0.96f && p.x < 2.60f && p.z >= 2.10f))
                return "Corredor";
            if (p.x <= -2.86f && p.z < 0.46f) return "Cozinha";
            if (p.x > -2.86f && p.x <= 1.40f && p.z < 0.46f) return "Sala";
            if (p.x > 1.40f && p.z < 0.46f) return "Escritorio";
            return "Sala";
        }

        private static string NormalizeRoomProfileId(string raw)
        {
            string key = raw.Trim().ToLowerInvariant();
            switch (key)
            {
                case "banheiro":
                case "bathroom":
                    return "Banheiro";
                case "cozinha":
                case "kitchen":
                    return "Cozinha";
                case "corredor":
                case "corridor":
                    return "Corredor";
                case "sala":
                case "livingroom":
                case "living_room":
                    return "Sala";
                case "quartocasal":
                case "quarto_casal":
                case "bedroom":
                    return "QuartoCasal";
                case "escritorio":
                case "office":
                    return "Escritorio";
                case "quartofilhas":
                case "quarto_filhas":
                    return "QuartoFilhas";
                default:
                    return "Sala";
            }
        }

        private static RoomReverbProfile GetRoomReverbProfile(string roomId)
        {
            switch (roomId)
            {
                case "Banheiro":
                    return new RoomReverbProfile
                    {
                        Room = -550, RoomHF = -120, RoomLF = -200,
                        DecayTime = 0.55f, DecayHFRatio = 1.15f,
                        Reflections = -320, ReflectionsDelay = 0.008f,
                        Reverb = -260, ReverbDelay = 0.014f,
                        HFReference = 5000f, LFReference = 250f,
                        Diffusion = 88f, Density = 92f
                    };
                case "Cozinha":
                    return new RoomReverbProfile
                    {
                        Room = -700, RoomHF = -250, RoomLF = -150,
                        DecayTime = 0.52f, DecayHFRatio = 1.02f,
                        Reflections = -480, ReflectionsDelay = 0.011f,
                        Reverb = -420, ReverbDelay = 0.018f,
                        HFReference = 5000f, LFReference = 250f,
                        Diffusion = 85f, Density = 88f
                    };
                case "Corredor":
                    return new RoomReverbProfile
                    {
                        Room = -600, RoomHF = -750, RoomLF = 0,
                        DecayTime = 0.65f, DecayHFRatio = 0.78f,
                        Reflections = -420, ReflectionsDelay = 0.009f,
                        Reverb = -340, ReverbDelay = 0.016f,
                        HFReference = 4200f, LFReference = 250f,
                        Diffusion = 72f, Density = 78f
                    };
                case "Escritorio":
                    return new RoomReverbProfile
                    {
                        Room = -1250, RoomHF = -1250, RoomLF = -150,
                        DecayTime = 0.32f, DecayHFRatio = 0.54f,
                        Reflections = -1200, ReflectionsDelay = 0.014f,
                        Reverb = -1180, ReverbDelay = 0.020f,
                        HFReference = 3800f, LFReference = 250f,
                        Diffusion = 64f, Density = 70f
                    };
                case "QuartoFilhas":
                    return new RoomReverbProfile
                    {
                        Room = -2200, RoomHF = -2800, RoomLF = -400,
                        DecayTime = 0.18f, DecayHFRatio = 0.32f,
                        Reflections = -2600, ReflectionsDelay = 0.004f,
                        Reverb = -3200, ReverbDelay = 0.008f,
                        HFReference = 3200f, LFReference = 250f,
                        Diffusion = 35f, Density = 40f
                    };
                case "QuartoCasal":
                case "Sala":
                default:
                    return new RoomReverbProfile
                    {
                        Room = -1150, RoomHF = -1100, RoomLF = -100,
                        DecayTime = 0.35f, DecayHFRatio = 0.58f,
                        Reflections = -1100, ReflectionsDelay = 0.015f,
                        Reverb = -1050, ReverbDelay = 0.022f,
                        HFReference = 3800f, LFReference = 250f,
                        Diffusion = 68f, Density = 74f
                    };
            }
        }

        private void SynthesizeMissingProceduralFallbacks()
        {
            var rng = new System.Random(4207);

            if (woodStepClips == null || woodStepClips.Length == 0)
            {
                woodStepClips = new[]
                {
                    RegisterRuntimeClip(CreateFootstepWood(rng, 0.11f, 0.032f, 0.18f)),
                    RegisterRuntimeClip(CreateFootstepWood(rng, 0.12f, 0.038f, 0.22f)),
                    RegisterRuntimeClip(CreateFootstepWood(rng, 0.10f, 0.030f, 0.16f))
                };
            }

            if (tileStepClips == null || tileStepClips.Length == 0)
            {
                tileStepClips = new[]
                {
                    RegisterRuntimeClip(CreateFootstepTile(rng, 0.080f, 0.055f)),
                    RegisterRuntimeClip(CreateFootstepTile(rng, 0.088f, 0.065f)),
                    RegisterRuntimeClip(CreateFootstepTile(rng, 0.076f, 0.050f))
                };
            }

            if (heavyStepClips == null || heavyStepClips.Length == 0)
            {
                heavyStepClips = new[]
                {
                    RegisterRuntimeClip(CreateFootstepHeavyDrag(rng, 0.18f)),
                    RegisterRuntimeClip(CreateFootstepHeavyDrag(rng, 0.21f))
                };
            }

            if (speechCianClip == null) speechCianClip = RegisterRuntimeClip(CreateSpeechPip(135f, 0.028f, 0.15f, rng));
            if (speechBroadcastClip == null) speechBroadcastClip = RegisterRuntimeClip(CreateSpeechPip(240f, 0.024f, 0.25f, rng));
            if (speechTapeClip == null) speechTapeClip = RegisterRuntimeClip(CreateSpeechPip(310f, 0.022f, 0.35f, rng));

            if (tvNormalLoopClip == null) tvNormalLoopClip = RegisterRuntimeClip(CreateTVStaticLoop(rng, hypnotic420: false, heavyBleed: false));
            if (tv420LoopClip == null) tv420LoopClip = RegisterRuntimeClip(CreateTVStaticLoop(rng, hypnotic420: true, heavyBleed: false));
            if (tvBleedLoopClip == null) tvBleedLoopClip = RegisterRuntimeClip(CreateTVStaticLoop(rng, hypnotic420: true, heavyBleed: true));
            if (roomToneLoopClip == null) roomToneLoopClip = RegisterRuntimeClip(CreateRoomToneLoop(rng));
            if (dreadProximityLoopClip == null) dreadProximityLoopClip = RegisterRuntimeClip(CreateDreadProximityLoop(rng));
            if (rainWindowLoopClip == null) rainWindowLoopClip = RegisterRuntimeClip(CreateRainWindowLoop(rng));
            if (fridgeHumLoopClip == null) fridgeHumLoopClip = RegisterRuntimeClip(CreateFridgeHumLoop(rng));
            if (ballastBuzzLoopClip == null) ballastBuzzLoopClip = RegisterRuntimeClip(CreateBallastBuzzLoop(rng));
            if (day4BedLoopClip == null) day4BedLoopClip = RegisterRuntimeClip(CreateDay4MelancholicBed(rng));

            void EnsureFoley(FoleySoundId id, System.Func<AudioClip> factory)
            {
                if (!foleyClips.TryGetValue(id, out AudioClip existing) || existing == null)
                {
                    foleyClips[id] = RegisterRuntimeClip(factory());
                }
            }

            EnsureFoley(FoleySoundId.PaperRustle, () => CreatePaperRustle(rng, opening: true));
            EnsureFoley(FoleySoundId.PaperPutAway, () => CreatePaperRustle(rng, opening: false));
            EnsureFoley(FoleySoundId.PillBottleRattle, () => CreatePillBottleRattle(rng));
            EnsureFoley(FoleySoundId.WaterSplash, () => CreateWaterFaucet(rng));
            EnsureFoley(FoleySoundId.AnsweringMachinePlay, () => CreateAnsweringMachineSequence(rng, hasTape: true));
            EnsureFoley(FoleySoundId.AnsweringMachineEmpty, () => CreateAnsweringMachineSequence(rng, hasTape: false));
            EnsureFoley(FoleySoundId.KeyPickup, () => CreateKeyJingle(rng));
            EnsureFoley(FoleySoundId.BatterySnap, () => CreateMechanicalSnap(rng, 780f, 1450f));
            EnsureFoley(FoleySoundId.DrawerSlide, () => CreateDrawerSlide(rng, locked: false));
            EnsureFoley(FoleySoundId.DrawerLocked, () => CreateDrawerSlide(rng, locked: true));
            EnsureFoley(FoleySoundId.FuseClackSpark, () => CreateFuseSpark(rng));
            EnsureFoley(FoleySoundId.DoorOpen, () => CreateDoorSound(rng, opening: true));
            EnsureFoley(FoleySoundId.DoorClose, () => CreateDoorSound(rng, opening: false));
            EnsureFoley(FoleySoundId.DoorLocked, () => CreateDoorLockedKnob(rng));
            EnsureFoley(FoleySoundId.DoorUnlockKey, () => CreateDoorKeyTurn(rng));
            EnsureFoley(FoleySoundId.TVChannelClick, () => CreateTVRotarySwitch(rng));
            EnsureFoley(FoleySoundId.KeypadBeep, () => CreateKeypadTone(rng, 880f));
            EnsureFoley(FoleySoundId.KeypadError, () => CreateKeypadTone(rng, 330f, isError: true));
            EnsureFoley(FoleySoundId.KeypadUnlock, () => CreateKeypadUnlockRelay(rng));
            EnsureFoley(FoleySoundId.FrameCrash, () => CreateFrameCrashSound(rng));
            EnsureFoley(FoleySoundId.ShadowWhoosh, () => CreateShadowWhooshSound(rng));
            EnsureFoley(FoleySoundId.CorridorWhispers, () => CreateCorridorWhispersSound(rng));
            EnsureFoley(FoleySoundId.MargaretStinger, () => CreateMargaretStingerSound(rng));
            EnsureFoley(FoleySoundId.ObjectiveStepTick, () => CreateObjectiveTick(rng));
            EnsureFoley(FoleySoundId.GenericTouch, () => CreateGenericTouchTap(rng));
            EnsureFoley(FoleySoundId.WoodInspect, () => CreateGenericTouchTap(rng));
            EnsureFoley(FoleySoundId.ClothInspect, () => CreatePaperRustle(rng, opening: false));
            EnsureFoley(FoleySoundId.MetalInspect, () => CreateKeypadTone(rng, 640f));
            EnsureFoley(FoleySoundId.GlassInspect, () => CreateKeypadTone(rng, 1750f));
            EnsureFoley(FoleySoundId.WardrobeDoor, () => CreateDrawerSlide(rng, locked: false));
            EnsureFoley(FoleySoundId.CupboardDoor, () => CreateDrawerSlide(rng, locked: false));
            EnsureFoley(FoleySoundId.NightstandDrawer, () => CreateDrawerSlide(rng, locked: false));
            EnsureFoley(FoleySoundId.FileCabinetDrawer, () => CreateDrawerSlide(rng, locked: false));
            EnsureFoley(FoleySoundId.AnsweringMachineBeep, () => CreateAnsweringMachineBeep(rng));
            EnsureFoley(FoleySoundId.BulbFlickerBuzz, () => CreateBulbFlickerBuzz(rng));
            EnsureFoley(FoleySoundId.DistantFloorCreak, () => CreateDistantFloorCreak(rng));
            EnsureFoley(FoleySoundId.DreadSubPulse, () => CreateDreadSubPulse(rng));
            EnsureFoley(FoleySoundId.EerieLullabyHum, () => CreateEerieLullabyHum(rng));
            EnsureFoley(FoleySoundId.PhantomStepBehind, () => CreatePhantomStepBehind(rng));
            EnsureFoley(FoleySoundId.DoorKnockWood, () => CreateDoorKnockWood(rng));
            EnsureFoley(FoleySoundId.GlassTap, () => CreateGlassTap(rng));
            EnsureFoley(FoleySoundId.NeckBreath, () => CreateNeckBreath(rng));
            EnsureFoley(FoleySoundId.TinnitusRing, () => CreateTinnitusRing(rng));
            EnsureFoley(FoleySoundId.LightSwitchClick, () => CreateLightSwitchClick(rng));
            EnsureFoley(FoleySoundId.PowerCutDown, () => CreatePowerCutDown(rng));
            EnsureFoley(FoleySoundId.TVSubliminalBurst, () => CreateTVSubliminalBurst(rng));
            EnsureFoley(FoleySoundId.HeavyDoorSlamTrap, () => CreateHeavyDoorSlamTrap(rng));
            EnsureFoley(FoleySoundId.VisceralSubShock, () => CreateVisceralSubShock(rng));
            EnsureFoley(FoleySoundId.CassetteTapeHauntD2, () => CreateCassetteTapeHauntD2(rng));
            EnsureFoley(FoleySoundId.DryPillSwallow, () => CreateDryPillSwallow(rng));
            EnsureFoley(FoleySoundId.HeavyHeartbeatThud, () => CreateHeavyHeartbeatThud(rng));
            EnsureFoley(FoleySoundId.TVGlassThermalCrack, () => CreateTVGlassThermalCrack(rng));
            // PhoneHalfRingAborted is intentionally lazy-only (ADR-005 zero Day 3 phone ringing)
            EnsureFoley(FoleySoundId.InternalLatchForcedSlow, () => CreateInternalLatchForcedSlow(rng));
            EnsureFoley(FoleySoundId.FlashlightClick, () => CreateMechanicalSnap(rng, 1180f, 2400f));
            EnsureFoley(FoleySoundId.MusicBoxWinddown, () => CreateMusicBoxWinddown(rng));
            EnsureFoley(FoleySoundId.ClockTickQuartz, () => CreateClockTickQuartz(rng));
        }

        private static AudioClip CreateFootstepWood(System.Random rng, float dur, float lowCutoff, float scuffDelay)
        {
            int n = Mathf.RoundToInt(SampleRate * dur);
            float[] buf = new float[n];
            float lp1 = 0f, lp2 = 0f;
            float hp = 0f;

            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float raw = NextSigned(rng);
                lp1 += lowCutoff * (raw - lp1);
                lp2 += lowCutoff * (lp1 - lp2);
                float thudEnv = Mathf.Exp(-t * 52f);
                float thud = lp2 * thudEnv * 3.8f;

                float bodyEnv = Mathf.Exp(-t * 65f);
                float body = (lp1 - lp2) * bodyEnv * 1.6f;

                hp += 0.24f * (raw - hp);
                float scuffEnv = Mathf.Exp(-Mathf.Abs(t - scuffDelay) * 90f);
                float scuff = (raw - hp) * scuffEnv * 0.16f;

                buf[i] = Mathf.Clamp(thud + body + scuff, -0.95f, 0.95f);
            }
            return MakeClip("Step_Wood", buf);
        }

        private static AudioClip CreateFootstepTile(System.Random rng, float dur, float tapCutoff)
        {
            int n = Mathf.RoundToInt(SampleRate * dur);
            float[] buf = new float[n];
            float lp1 = 0f, lp2 = 0f;
            float hp1 = 0f;

            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float raw = NextSigned(rng);
                hp1 += 0.36f * (raw - hp1);
                float clickEnv = Mathf.Exp(-t * 110f);
                float click = (raw - hp1) * clickEnv * 0.78f;

                lp1 += tapCutoff * (raw - lp1);
                lp2 += tapCutoff * (lp1 - lp2);
                float tapEnv = Mathf.Exp(-t * 70f);
                float tap = lp2 * tapEnv * 2.4f;

                float gritEnv = Mathf.Exp(-Mathf.Abs(t - 0.012f) * 120f);
                float grit = (raw - hp1) * gritEnv * 0.12f;

                buf[i] = Mathf.Clamp(click + tap + grit, -0.95f, 0.95f);
            }
            return MakeClip("Step_Tile", buf);
        }

        private static AudioClip CreateFootstepHeavyDrag(System.Random rng, float dur)
        {
            int n = Mathf.RoundToInt(SampleRate * dur);
            float[] buf = new float[n];
            float lp1 = 0f, lp2 = 0f;
            float hp1 = 0f;

            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float raw = NextSigned(rng);
                lp1 += 0.026f * (raw - lp1);
                lp2 += 0.026f * (lp1 - lp2);
                float att = Mathf.Clamp01(t / 0.025f);
                float dec = Mathf.Exp(-Mathf.Max(0f, t - 0.025f) * 26f);
                float thud = lp2 * att * dec * 4.0f;

                hp1 += 0.18f * (raw - hp1);
                float dragEnv = Mathf.Sin(Mathf.Clamp01(t / dur) * Mathf.PI) * 0.20f;
                float drag = (raw - hp1) * dragEnv;

                buf[i] = Mathf.Clamp(thud + drag, -0.95f, 0.95f);
            }
            return MakeClip("Step_HeavyDrag", buf);
        }

        private static AudioClip CreateSpeechPip(float baseFreq, float dur, float grit, System.Random rng)
        {
            int n = Mathf.RoundToInt(SampleRate * dur);
            float[] buf = new float[n];
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float norm = i / (float)n;
                float attack = Mathf.Clamp01(norm * 14f);
                float decay = Mathf.Exp(-t * 90f);

                float raw = NextSigned(rng);
                lp += 0.18f * (raw - lp);

                float s = Mathf.Sin(2f * Mathf.PI * baseFreq * t) * 0.65f + lp * grit * 0.22f;
                buf[i] = s * attack * decay * 0.38f;
            }
            return MakeClip($"SpeechPip_{Mathf.RoundToInt(baseFreq)}", buf);
        }

        private static AudioClip CreateKeypadTone(System.Random rng, float freq, bool isError = false)
        {
            float dur = isError ? 0.14f : 0.045f;
            int n = Mathf.RoundToInt(SampleRate * dur);
            float[] buf = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float env = Mathf.Exp(-t * (isError ? 24f : 55f));
                float s = Mathf.Sin(2f * Mathf.PI * freq * t) * 0.45f;
                if (isError)
                {
                    s += Mathf.Sin(2f * Mathf.PI * (freq * 0.95f) * t) * 0.35f;
                }
                buf[i] = s * env;
            }
            return MakeClip(isError ? "Keypad_Error" : "Keypad_Beep", buf);
        }

        private static AudioClip CreateObjectiveTick(System.Random rng)
        {
            float dur = 0.095f;
            int n = Mathf.RoundToInt(SampleRate * dur);
            float[] buf = new float[n];
            float band = 0f;
            float hp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float norm = t / dur;
                float strokeEnv = Mathf.Sin(Mathf.Clamp01(norm) * Mathf.PI) * (0.65f + 0.35f * Mathf.Sin(t * 170f));
                float raw = NextSigned(rng);
                band += 0.24f * (raw - band);
                hp += 0.42f * (band - hp);
                buf[i] = Mathf.Clamp((band - hp) * strokeEnv * 0.48f, -0.75f, 0.75f);
            }
            return MakeClip("Objective_GraphiteStroke", buf);
        }

        private static AudioClip CreateGenericTouchTap(System.Random rng)
        {
            int n = Mathf.RoundToInt(SampleRate * 0.045f);
            float[] buf = new float[n];
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float raw = NextSigned(rng);
                lp += 0.12f * (raw - lp);
                float env = Mathf.Exp(-t * 70f);
                buf[i] = lp * env * 0.65f;
            }
            return MakeClip("Generic_Touch", buf);
        }

        private static AudioClip CreatePaperRustle(System.Random rng, bool opening)
        {
            float dur = opening ? 0.32f : 0.24f;
            int n = Mathf.RoundToInt(SampleRate * dur);
            float[] buf = new float[n];
            float band = 0f, hp = 0f;

            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float env = Mathf.Sin(Mathf.Clamp01(t / dur) * Mathf.PI);
                float raw = NextSigned(rng);
                band += 0.18f * (raw - band);
                hp += 0.45f * (band - hp);
                float crackle = (rng.NextDouble() > 0.94) ? NextSigned(rng) * 0.45f : 0f;
                buf[i] = Mathf.Clamp((band - hp) * env * 0.55f + crackle * env, -0.9f, 0.9f);
            }
            return MakeClip(opening ? "Paper_Open" : "Paper_Close", buf);
        }

        private static AudioClip CreatePillBottleRattle(System.Random rng)
        {
            int n = Mathf.RoundToInt(SampleRate * 0.38f);
            float[] buf = new float[n];
            float lp = 0f;

            for (int click = 0; click < 6; click++)
            {
                float offsetT = click * 0.052f + (float)rng.NextDouble() * 0.015f;
                int start = Mathf.RoundToInt(offsetT * SampleRate);
                int clickLen = Mathf.RoundToInt(0.022f * SampleRate);

                for (int i = 0; i < clickLen && (start + i) < n; i++)
                {
                    float t = i / (float)SampleRate;
                    float raw = NextSigned(rng);
                    lp += 0.32f * (raw - lp);
                    float clickEnv = Mathf.Exp(-t * 110f);
                    buf[start + i] += lp * clickEnv * 0.35f;
                }
            }
            return MakeClip("PillBottle_Rattle", buf);
        }

        private static AudioClip CreateWaterFaucet(System.Random rng)
        {
            int n = Mathf.RoundToInt(SampleRate * 0.55f);
            float[] buf = new float[n];
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float env = Mathf.Sin(Mathf.Clamp01(t / 0.55f) * Mathf.PI);
                float raw = NextSigned(rng);
                lp += 0.16f * (raw - lp);
                float bubble = Mathf.Sin(2f * Mathf.PI * 340f * t) * 0.08f;
                buf[i] = Mathf.Clamp((lp + bubble) * env * 0.48f, -0.9f, 0.9f);
            }
            return MakeClip("Water_Faucet", buf);
        }

        private static AudioClip CreateAnsweringMachineSequence(System.Random rng, bool hasTape)
        {
            float dur = hasTape ? 0.72f : 0.45f;
            int n = Mathf.RoundToInt(SampleRate * dur);
            float[] buf = new float[n];

            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float clunk = 0f;
                if (t < 0.06f)
                {
                    clunk = Mathf.Sin(2f * Mathf.PI * 88f * t) * Mathf.Exp(-t * 45f) * 0.65f;
                }
                float hiss = (hasTape && t > 0.08f) ? NextSigned(rng) * 0.04f : 0f;
                buf[i] = Mathf.Clamp(clunk + hiss, -0.85f, 0.85f);
            }
            return MakeClip(hasTape ? "AnsweringMachine_Tape" : "AnsweringMachine_Empty", buf);
        }

        private static AudioClip CreateKeyJingle(System.Random rng)
        {
            int n = Mathf.RoundToInt(SampleRate * 0.32f);
            float[] buf = new float[n];

            for (int j = 0; j < 4; j++)
            {
                float startT = j * 0.065f;
                int start = Mathf.RoundToInt(startT * SampleRate);
                int ringLen = Mathf.RoundToInt(0.045f * SampleRate);
                float freq = 2200f + j * 380f;

                for (int i = 0; i < ringLen && (start + i) < n; i++)
                {
                    float t = i / (float)SampleRate;
                    float env = Mathf.Exp(-t * 90f);
                    buf[start + i] += Mathf.Sin(2f * Mathf.PI * freq * t) * env * 0.22f;
                }
            }
            return MakeClip("Key_Jingle", buf);
        }

        private static AudioClip CreateMechanicalSnap(System.Random rng, float f1, float f2)
        {
            int n = Mathf.RoundToInt(SampleRate * 0.075f);
            float[] buf = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float env = Mathf.Exp(-t * 70f);
                float snap = Mathf.Sin(2f * Mathf.PI * f1 * t) * 0.5f + Mathf.Sin(2f * Mathf.PI * f2 * t) * 0.35f;
                buf[i] = snap * env * 0.75f;
            }
            return MakeClip("Mechanical_Snap", buf);
        }

        private static AudioClip CreateDrawerSlide(System.Random rng, bool locked)
        {
            float dur = locked ? 0.18f : 0.42f;
            int n = Mathf.RoundToInt(SampleRate * dur);
            float[] buf = new float[n];
            float lp = 0f;

            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float raw = NextSigned(rng);
                lp += 0.15f * (raw - lp);
                if (locked)
                {
                    float thud = Mathf.Sin(2f * Mathf.PI * 115f * t) * Mathf.Exp(-t * 35f) * 0.72f;
                    buf[i] = Mathf.Clamp(thud + lp * Mathf.Exp(-t * 22f) * 0.35f, -0.9f, 0.9f);
                }
                else
                {
                    float env = Mathf.Sin(Mathf.Clamp01(t / dur) * Mathf.PI);
                    buf[i] = Mathf.Clamp(lp * env * 0.45f, -0.8f, 0.8f);
                }
            }
            return MakeClip(locked ? "Drawer_Locked" : "Drawer_Slide", buf);
        }

        private static AudioClip CreateFuseSpark(System.Random rng)
        {
            int n = Mathf.RoundToInt(SampleRate * 0.16f);
            float[] buf = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float clack = Mathf.Sin(2f * Mathf.PI * 140f * t) * Mathf.Exp(-t * 40f) * 0.65f;
                float buzz = (t < 0.08f) ? Mathf.Sin(2f * Mathf.PI * 60f * t) * NextSigned(rng) * 0.35f : 0f;
                buf[i] = Mathf.Clamp(clack + buzz, -0.9f, 0.9f);
            }
            return MakeClip("Fuse_Spark", buf);
        }

        private static AudioClip CreateDoorSound(System.Random rng, bool opening)
        {
            float dur = opening ? 0.65f : 0.48f;
            int n = Mathf.RoundToInt(SampleRate * dur);
            float[] buf = new float[n];
            float lp = 0f;

            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float raw = NextSigned(rng);
                lp += 0.08f * (raw - lp);

                if (opening)
                {
                    float creak = Mathf.Sin(2f * Mathf.PI * (165f + 45f * Mathf.Sin(t * 18f)) * t) * Mathf.Sin(Mathf.Clamp01(t / dur) * Mathf.PI) * 0.28f;
                    buf[i] = Mathf.Clamp(creak + lp * 0.22f, -0.85f, 0.85f);
                }
                else
                {
                    float thud = Mathf.Sin(2f * Mathf.PI * 72f * t) * Mathf.Exp(-t * 22f) * 0.85f;
                    buf[i] = Mathf.Clamp(thud + lp * Mathf.Exp(-t * 30f) * 0.35f, -0.95f, 0.95f);
                }
            }
            return MakeClip(opening ? "Door_Open" : "Door_Close", buf);
        }

        private static AudioClip CreateDoorLockedKnob(System.Random rng)
        {
            int n = Mathf.RoundToInt(SampleRate * 0.24f);
            float[] buf = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                // Crisp double brass latch clack + dull hollow door thud (zero white-noise hiss)
                float click1 = Mathf.Sin(2f * Mathf.PI * 115f * t) * Mathf.Exp(-t * 36f) * 0.55f
                             + Mathf.Sin(2f * Mathf.PI * 520f * t) * Mathf.Exp(-t * 75f) * 0.28f;
                float dt2 = t - 0.085f;
                float click2 = (dt2 > 0f)
                    ? Mathf.Sin(2f * Mathf.PI * 102f * dt2) * Mathf.Exp(-dt2 * 40f) * 0.45f
                    + Mathf.Sin(2f * Mathf.PI * 460f * dt2) * Mathf.Exp(-dt2 * 85f) * 0.22f
                    : 0f;
                buf[i] = Mathf.Clamp(click1 + click2, -0.9f, 0.9f);
            }
            return MakeClip("Door_Locked", buf);
        }

        private static AudioClip CreateDoorKeyTurn(System.Random rng)
        {
            int n = Mathf.RoundToInt(SampleRate * 0.38f);
            float[] buf = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float scrape = (t < 0.18f) ? NextSigned(rng) * 0.18f * Mathf.Exp(-t * 18f) : 0f;
                float clunk = (t >= 0.16f) ? Mathf.Sin(2f * Mathf.PI * 88f * (t - 0.16f)) * Mathf.Exp(-(t - 0.16f) * 32f) * 0.80f : 0f;
                buf[i] = Mathf.Clamp(scrape + clunk, -0.9f, 0.9f);
            }
            return MakeClip("Door_UnlockKey", buf);
        }

        private static AudioClip CreateTVRotarySwitch(System.Random rng)
        {
            int n = Mathf.RoundToInt(SampleRate * 0.065f);
            float[] buf = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float env = Mathf.Exp(-t * 75f);
                float clack = Mathf.Sin(2f * Mathf.PI * 260f * t) * 0.65f + NextSigned(rng) * 0.35f;
                buf[i] = clack * env * 0.85f;
            }
            return MakeClip("TV_RotarySwitch", buf);
        }

        private static AudioClip CreateKeypadUnlockRelay(System.Random rng)
        {
            int n = Mathf.RoundToInt(SampleRate * 0.45f);
            float[] buf = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float solenoid = (t >= 0.14f) ? Mathf.Sin(2f * Mathf.PI * 75f * (t - 0.14f)) * Mathf.Exp(-(t - 0.14f) * 22f) * 0.85f : 0f;
                buf[i] = Mathf.Clamp(solenoid, -0.9f, 0.9f);
            }
            return MakeClip("Keypad_Unlock", buf);
        }

        private static AudioClip CreateFrameCrashSound(System.Random rng)
        {
            int n = Mathf.RoundToInt(SampleRate * 0.68f);
            float[] buf = new float[n];
            var glassBp = new BiquadFilter();
            glassBp.SetBandpass(2850f, 1.8f);
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float raw = NextSigned(rng);
                lp += 0.14f * (raw - lp);
                float woodThud = Mathf.Sin(2f * Mathf.PI * 68f * t) * Mathf.Exp(-t * 18f) * 0.82f;
                float glass = (t > 0.04f && t < 0.30f) ? glassBp.Process(raw) * Mathf.Exp(-(t - 0.04f) * 20f) * 0.72f : 0f;
                buf[i] = Mathf.Clamp(woodThud + glass + lp * Mathf.Exp(-t * 15f) * 0.32f, -0.95f, 0.95f);
            }
            ApplySchroederReverbTail(buf, wetMix: 0.25f, decaySeconds: 0.45f, preDelayMs: 6);
            return MakeClip("Frame_Crash", buf);
        }

        private static AudioClip CreateShadowWhooshSound(System.Random rng)
        {
            int n = Mathf.RoundToInt(SampleRate * 0.75f);
            float[] buf = new float[n];
            var bp = new BiquadFilter();
            bp.SetBandpass(420f, 1.3f);
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float env = Mathf.Sin(Mathf.Clamp01(t / 0.75f) * Mathf.PI);
                if ((i & 31) == 0) bp.SetBandpass(220f + 560f * env, 1.4f);
                float raw = NextSigned(rng);
                buf[i] = Mathf.Clamp(bp.Process(raw) * env * 1.15f, -0.9f, 0.9f);
            }
            return MakeStereoHaasClip("Shadow_Whoosh", buf, itdMs: 0.68f);
        }

        private static AudioClip CreateCorridorWhispersSound(System.Random rng)
        {
            // Muffled behind-wood air breath formants + subtle wood thuds + stereo Haas width
            int n = Mathf.RoundToInt(SampleRate * 1.90f);
            float[] buf = new float[n];
            var f1 = new BiquadFilter(); f1.SetBandpass(550f, 3.2f);
            var f2 = new BiquadFilter(); f2.SetBandpass(1450f, 4.5f);
            var f3 = new BiquadFilter(); f3.SetBandpass(2600f, 5.0f);
            var lpDoor = new BiquadFilter(); lpDoor.SetLowpass(1250f, 0.75f);
            float lp1 = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float fade = Mathf.Clamp01(t / 0.14f) * Mathf.Clamp01((1.90f - t) / 0.28f);

                float breath1 = Mathf.Exp(-Mathf.Pow((t - 0.52f) / 0.24f, 2f));
                float breath2 = Mathf.Exp(-Mathf.Pow((t - 1.28f) / 0.28f, 2f)) * 0.85f;
                float raw = NextSigned(rng);
                lp1 += 0.16f * (raw - lp1);
                float formantMix = f1.Process(raw) * 0.80f + f2.Process(raw) * 0.55f + f3.Process(raw) * 0.28f;
                float breathAir = formantMix * (breath1 + breath2) * 0.92f;

                float tapA = (t > 0.34f) ? lp1 * Mathf.Exp(-(t - 0.34f) * 32f) * 0.35f : 0f;
                float tapB = (t > 0.96f) ? lp1 * Mathf.Exp(-(t - 0.96f) * 36f) * 0.30f : 0f;

                float mixed = (breathAir + tapA + tapB) * fade;
                buf[i] = Mathf.Clamp(lpDoor.Process(mixed), -0.84f, 0.84f);
            }
            ApplySchroederReverbTail(buf, wetMix: 0.24f, decaySeconds: 0.48f, preDelayMs: 8);
            return MakeStereoHaasClip("Corridor_Whispers", buf, itdMs: 0.48f);
        }

        private static AudioClip CreateMargaretStingerSound(System.Random rng)
        {
            int n = Mathf.RoundToInt(SampleRate * 1.6f);
            float[] buf = new float[n];
            var scrapeBp = new BiquadFilter();
            scrapeBp.SetBandpass(890f, 2.5f);
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float impact = Mathf.Sin(2f * Mathf.PI * 45f * t) * Mathf.Exp(-t * 6f) * 0.88f;
                float dissonance = Mathf.Sin(2f * Mathf.PI * 432f * t) * 0.32f
                                 + Mathf.Sin(2f * Mathf.PI * 468f * t) * 0.32f;
                float raw = NextSigned(rng);
                float decay = Mathf.Exp(-t * 2.2f);
                buf[i] = Mathf.Clamp(impact + (dissonance + scrapeBp.Process(raw) * 0.65f) * decay, -0.96f, 0.96f);
            }
            ApplySchroederReverbTail(buf, wetMix: 0.28f, decaySeconds: 0.65f, preDelayMs: 6);
            return MakeStereoHaasClip("Margaret_Stinger", buf, itdMs: 0.40f);
        }

        private static AudioClip CreateTVStaticLoop(System.Random rng, bool hypnotic420, bool heavyBleed)
        {
            int n = SampleRate * 2;
            float[] buf = new float[n];
            float lp = 0f;

            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float raw = NextSigned(rng);
                lp += 0.28f * (raw - lp);
                float hum60 = Mathf.Sin(2f * Mathf.PI * 60f * t) * 0.12f;
                float flyback15k = Mathf.Sin(2f * Mathf.PI * 15734f * t) * 0.025f;

                float drone = 0f;
                if (hypnotic420)
                {
                    drone = (Mathf.Sin(2f * Mathf.PI * 110f * t) + Mathf.Sin(2f * Mathf.PI * 116.5f * t)) * 0.16f;
                }

                float bleedHiss = heavyBleed ? NextSigned(rng) * 0.18f : 0f;
                buf[i] = Mathf.Clamp(lp * 0.35f + hum60 + flyback15k + drone + bleedHiss, -0.9f, 0.9f);
            }
            return MakeClip("TV_Static_Loop", buf);
        }

        private static AudioClip CreateRoomToneLoop(System.Random rng)
        {
            int n = SampleRate * 3;
            float[] buf = new float[n];
            float lp1 = 0f, lp2 = 0f;

            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float raw = NextSigned(rng);
                lp1 += 0.022f * (raw - lp1);
                lp2 += 0.022f * (lp1 - lp2);
                float subHum = Mathf.Sin(2f * Mathf.PI * 52f * t) * 0.035f
                             + Mathf.Sin(2f * Mathf.PI * 78.5f * t) * 0.018f;
                buf[i] = Mathf.Clamp(lp2 * 0.24f + subHum, -0.55f, 0.55f);
            }
            return MakeClip("House_RoomTone", buf);
        }

        private static AudioClip CreateDreadProximityLoop(System.Random rng)
        {
            int n = SampleRate * 4;
            float[] buf = new float[n];
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float pulse = 0.55f + 0.45f * Mathf.Sin(2f * Mathf.PI * 0.75f * t);
                float sub = Mathf.Sin(2f * Mathf.PI * 45f * t) * 0.42f
                          + Mathf.Sin(2f * Mathf.PI * 91.5f * t) * 0.16f;
                float raw = NextSigned(rng);
                lp += 0.018f * (raw - lp);
                buf[i] = Mathf.Clamp((sub * pulse) + lp * 0.20f, -0.85f, 0.85f);
            }
            return MakeClip("Dread_Proximity_Loop", buf);
        }

        private static AudioClip CreateAnsweringMachineBeep(System.Random rng)
        {
            float dur = 0.085f;
            int n = Mathf.RoundToInt(SampleRate * dur);
            float[] buf = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float env = Mathf.Sin(Mathf.Clamp01(t / dur) * Mathf.PI);
                float tone = Mathf.Sin(2f * Mathf.PI * 1040f * t) * 0.40f
                           + Mathf.Sin(2f * Mathf.PI * 2080f * t) * 0.10f;
                buf[i] = Mathf.Clamp(tone * env, -0.65f, 0.65f);
            }
            return MakeClip("AnsweringMachine_Beep", buf);
        }

        private static AudioClip CreateBulbFlickerBuzz(System.Random rng)
        {
            float dur = 0.24f;
            int n = Mathf.RoundToInt(SampleRate * dur);
            float[] buf = new float[n];
            float bp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float gate = (Mathf.Sin(t * 95f) > -0.15f) ? 1f : 0.15f;
                float env = Mathf.Exp(-t * 8.5f) * gate;
                float raw = NextSigned(rng);
                bp += 0.30f * (raw - bp);
                float hum = Mathf.Sin(2f * Mathf.PI * 120f * t) * 0.45f
                          + Mathf.Sin(2f * Mathf.PI * 240f * t) * 0.25f;
                buf[i] = Mathf.Clamp((hum + (raw - bp) * 0.32f) * env * 0.65f, -0.85f, 0.85f);
            }
            return MakeClip("Bulb_Flicker_Buzz", buf);
        }

        private static AudioClip CreateDistantFloorCreak(System.Random rng)
        {
            float dur = 0.78f;
            int n = Mathf.RoundToInt(SampleRate * dur);
            float[] buf = new float[n];
            var woodBp = new BiquadFilter();
            woodBp.SetBandpass(185f, 2.8f);
            float phase = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float env = Mathf.Sin(Mathf.Clamp01(t / dur) * Mathf.PI);
                float stickSlip = 0.45f + 0.55f * Mathf.Max(0f, Mathf.Sin(t * 46f + 1.4f * Mathf.Sin(t * 11f)));
                float f = 148f - 26f * (t / dur) + 9f * Mathf.Sin(t * 14f);
                phase += (2f * Mathf.PI * f) / SampleRate;
                float creak = Mathf.Sin(phase) * 0.28f + Mathf.Sin(phase * 1.98f) * 0.13f;
                float raw = NextSigned(rng);
                buf[i] = Mathf.Clamp((creak * stickSlip + woodBp.Process(raw) * 0.34f) * env, -0.82f, 0.82f);
            }
            ApplySchroederReverbTail(buf, wetMix: 0.26f, decaySeconds: 0.45f, preDelayMs: 10);
            return MakeClip("Distant_Floor_Creak", buf);
        }

        private static AudioClip CreateDreadSubPulse(System.Random rng)
        {
            float dur = 1.15f;
            int n = Mathf.RoundToInt(SampleRate * dur);
            float[] buf = new float[n];
            float lp = 0f;
            float phase = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float att = Mathf.Clamp01(t / 0.04f);
                float dec = Mathf.Exp(-t * 2.8f);
                float freq = Mathf.Lerp(64f, 34f, Mathf.Clamp01(t / dur));
                phase += (2f * Mathf.PI * freq) / SampleRate;
                float sub = Mathf.Sin(phase) * 0.72f;
                float raw = NextSigned(rng);
                lp += 0.03f * (raw - lp);
                buf[i] = Mathf.Clamp((sub + lp * 0.22f) * att * dec, -0.92f, 0.92f);
            }
            return MakeClip("Dread_Sub_Pulse", buf);
        }

        private static AudioClip CreateEerieLullabyHum(System.Random rng)
        {
            float dur = 3.20f;
            int n = Mathf.RoundToInt(SampleRate * dur);
            float[] buf = new float[n];
            var f1 = new BiquadFilter(); f1.SetBandpass(460f, 4.0f);
            var f2 = new BiquadFilter(); f2.SetBandpass(980f, 5.0f);
            var f3 = new BiquadFilter(); f3.SetBandpass(2420f, 5.5f);
            var lpDoor = new BiquadFilter(); lpDoor.SetLowpass(1450f, 0.72f);
            float phase = 0f;
            float[] noteStarts = { 0.08f, 0.88f, 1.65f, 2.38f };
            float[] noteEnds = { 0.85f, 1.62f, 2.35f, 3.08f };
            float[] noteHz = { 329.63f, 392.00f, 369.99f, 293.66f };
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float raw = NextSigned(rng);
                float amp = 0f;
                float hz = 329.63f;
                for (int k = 0; k < noteStarts.Length; k++)
                {
                    if (t >= noteStarts[k] && t <= noteEnds[k])
                    {
                        float u = (t - noteStarts[k]) / (noteEnds[k] - noteStarts[k]);
                        amp = Mathf.Sin(Mathf.Pow(u, 0.55f) * Mathf.PI);
                        hz = noteHz[k] * (1f - 0.008f * u) * (1f + 0.014f * Mathf.Sin(2f * Mathf.PI * 4.8f * t));
                        break;
                    }
                }
                if (amp > 0.001f)
                {
                    phase += (2f * Mathf.PI * hz) / SampleRate;
                    float glot = Mathf.Sin(phase) * 0.55f + Mathf.Sin(2f * phase) * 0.28f + Mathf.Sin(3f * phase) * 0.14f;
                    float exc = (glot * 0.6f + raw * 0.35f) * amp;
                    float form = f1.Process(exc) * 1.1f + f2.Process(exc) * 0.7f + f3.Process(exc) * 0.3f;
                    buf[i] = Mathf.Clamp(lpDoor.Process(form), -0.82f, 0.82f);
                }
                else
                {
                    buf[i] = lpDoor.Process(0f);
                }
            }
            ApplySchroederReverbTail(buf, wetMix: 0.36f, decaySeconds: 0.60f, preDelayMs: 12);
            return MakeStereoHaasClip("Eerie_Lullaby_Hum", buf, itdMs: 0.42f);
        }

        private static AudioClip CreatePhantomStepBehind(System.Random rng)
        {
            float dur = 0.28f;
            int n = Mathf.RoundToInt(SampleRate * dur);
            float[] buf = new float[n];
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float thudEnv = Mathf.Exp(-t * 22f);
                float thud = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(115f, 52f, Mathf.Clamp01(t / 0.14f)) * t) * thudEnv * 0.52f;
                float creakEnv = Mathf.Sin(Mathf.Clamp01(t / dur) * Mathf.PI) * Mathf.Exp(-t * 7f);
                float creak = (Mathf.Sin(2f * Mathf.PI * (240f + 35f * Mathf.Sin(t * 28f)) * t)
                    + 0.45f * Mathf.Sin(2f * Mathf.PI * 395f * t)) * creakEnv * 0.22f;
                float raw = NextSigned(rng);
                lp += 0.08f * (raw - lp);
                buf[i] = Mathf.Clamp(thud + creak + lp * thudEnv * 0.35f, -0.88f, 0.88f);
            }
            return MakeClip("Phantom_Step_Behind", buf);
        }

        private static AudioClip CreateDoorKnockWood(System.Random rng)
        {
            float dur = 0.28f;
            int n = Mathf.RoundToInt(SampleRate * dur);
            float[] buf = new float[n];
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float impactEnv = Mathf.Exp(-t * 24f);
                float cavityEnv = Mathf.Exp(-t * 14f);
                float cavity = Mathf.Sin(2f * Mathf.PI * 142f * t) * 0.58f
                    + Mathf.Sin(2f * Mathf.PI * 224f * t) * 0.28f
                    + Mathf.Sin(2f * Mathf.PI * 84f * t) * 0.36f;
                float raw = NextSigned(rng);
                lp += 0.24f * (raw - lp);
                float transient = (t < 0.012f) ? raw * (1f - t / 0.012f) * 0.45f : 0f;
                buf[i] = Mathf.Clamp(cavity * cavityEnv + lp * impactEnv * 0.45f + transient, -0.94f, 0.94f);
            }
            ApplySchroederReverbTail(buf, wetMix: 0.22f, decaySeconds: 0.35f, preDelayMs: 6);
            return MakeClip("Door_Knock_Wood", buf);
        }

        private static AudioClip CreateGlassTap(System.Random rng)
        {
            float dur = 0.16f;
            int n = Mathf.RoundToInt(SampleRate * dur);
            float[] buf = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float s = 0f;
                float[] hits = { 0.0f, 0.068f };
                for (int h = 0; h < hits.Length; h++)
                {
                    float dt = t - hits[h];
                    if (dt < 0f) continue;
                    float amp = h == 0 ? 0.72f : 0.90f;
                    float ringEnv = Mathf.Exp(-dt * 48f);
                    float tick = Mathf.Sin(2f * Mathf.PI * (2480f + h * 190f) * dt) * 0.42f
                        + Mathf.Sin(2f * Mathf.PI * 3920f * dt) * 0.24f
                        + NextSigned(rng) * Mathf.Exp(-dt * 190f) * 0.40f;
                    s += tick * ringEnv * amp;
                }
                buf[i] = Mathf.Clamp(s, -0.90f, 0.90f);
            }
            return MakeClip("Glass_Tap", buf);
        }

        private static AudioClip CreateNeckBreath(System.Random rng)
        {
            float dur = 1.05f;
            int n = Mathf.RoundToInt(SampleRate * dur);
            float[] buf = new float[n];
            var f1 = new BiquadFilter(); f1.SetBandpass(680f, 2.8f);
            var f2 = new BiquadFilter(); f2.SetBandpass(1850f, 3.4f);
            var sib = new BiquadFilter(); sib.SetBandpass(4000f, 2.0f);
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float inhale = (t >= 0.01f && t < 0.14f) ? Mathf.Sin(((t - 0.01f) / 0.13f) * Mathf.PI) * 0.28f : 0f;
                float exhale = (t >= 0.14f && t < 0.96f) ? Mathf.Sin(Mathf.Pow((t - 0.14f) / 0.82f, 0.60f) * Mathf.PI) : 0f;
                float env = inhale + exhale;
                float raw = NextSigned(rng);
                float rasp = Mathf.Sin(2f * Mathf.PI * 145f * t) * 0.16f;
                float exc = raw + rasp;
                float mixed = f1.Process(exc) * 0.95f + f2.Process(exc) * 0.72f + sib.Process(raw) * 0.26f;
                buf[i] = Mathf.Clamp(mixed * env, -0.84f, 0.84f);
            }
            return MakeStereoHaasClip("Neck_Breath", buf, itdMs: 0.55f);
        }

        private static AudioClip CreateTinnitusRing(System.Random rng)
        {
            float dur = 2.60f;
            int n = Mathf.RoundToInt(SampleRate * dur);
            float[] buf = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float att = Mathf.Clamp01(t / 0.045f);
                float dec = Mathf.Exp(-t * 1.25f) * Mathf.Clamp01((dur - t) / 0.35f);
                float thump = t < 0.15f ? Mathf.Sin(2f * Mathf.PI * 120f * t) * Mathf.Exp(-t * 28f) * 0.28f : 0f;
                float ring = Mathf.Sin(2f * Mathf.PI * 3840f * t) * 0.34f
                    + Mathf.Sin(2f * Mathf.PI * 3995f * t) * 0.18f
                    + NextSigned(rng) * 0.025f;
                buf[i] = Mathf.Clamp(ring * att * dec + thump, -0.50f, 0.50f);
            }
            return MakeStereoHaasClip("Tinnitus_Ring", buf, itdMs: 0.62f);
        }

        private static AudioClip CreateLightSwitchClick(System.Random rng)
        {
            float dur = 0.068f;
            int n = Mathf.RoundToInt(SampleRate * dur);
            float[] buf = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float click1 = Mathf.Exp(-t * 145f) * (Mathf.Sin(2f * Mathf.PI * 1450f * t) * 0.45f + NextSigned(rng) * 0.55f);
                float click2 = (t > 0.018f)
                    ? Mathf.Exp(-(t - 0.018f) * 180f) * (Mathf.Sin(2f * Mathf.PI * 2180f * (t - 0.018f)) * 0.52f + NextSigned(rng) * 0.42f)
                    : 0f;
                buf[i] = Mathf.Clamp((click1 + click2) * 0.90f, -0.92f, 0.92f);
            }
            return MakeClip("Light_Switch_Click", buf);
        }

        private static AudioClip CreatePowerCutDown(System.Random rng)
        {
            float dur = 0.68f;
            int n = Mathf.RoundToInt(SampleRate * dur);
            float[] buf = new float[n];
            float lp = 0f;
            float phase = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float u = Mathf.Clamp01(t / dur);
                float clack = (t < 0.045f) ? Mathf.Exp(-t * 95f) * (NextSigned(rng) * 0.65f + Mathf.Sin(2f * Mathf.PI * 185f * t) * 0.55f) : 0f;
                float humFreq = Mathf.Lerp(120f, 34f, u);
                phase += (2f * Mathf.PI * humFreq) / SampleRate;
                float hum = (Mathf.Sin(phase) * 0.58f + Mathf.Sin(phase * 2.0f) * 0.22f) * Mathf.Exp(-t * 3.8f);
                float raw = NextSigned(rng);
                lp += 0.10f * (raw - lp);
                float pop = (t > 0.025f && t < 0.14f) ? lp * Mathf.Exp(-(t - 0.025f) * 28f) * 0.42f : 0f;
                buf[i] = Mathf.Clamp(clack + hum + pop, -0.95f, 0.95f);
            }
            return MakeClip("Power_Cut_Down", buf);
        }

        private static AudioClip CreateTVSubliminalBurst(System.Random rng)
        {
            float dur = 0.26f;
            int n = Mathf.RoundToInt(SampleRate * dur);
            float[] buf = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float env = Mathf.Exp(-t * 15f);
                float noise = NextSigned(rng) * 0.52f;
                float flyback = Mathf.Sin(2f * Mathf.PI * 1560f * t) * Mathf.Exp(-t * 28f) * 0.28f;
                float sub = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(95f, 40f, t / dur) * t) * 0.64f;
                buf[i] = Mathf.Clamp((noise + flyback + sub) * env, -0.94f, 0.94f);
            }
            return MakeClip("TV_Subliminal_Burst", buf);
        }

        private static AudioClip CreateHeavyDoorSlamTrap(System.Random rng)
        {
            float dur = 0.92f;
            int n = Mathf.RoundToInt(SampleRate * dur);
            float[] buf = new float[n];
            float lp1 = 0f, lp2 = 0f;
            float subPhase = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float raw = NextSigned(rng);
                lp1 += 0.18f * (raw - lp1);
                lp2 += 0.045f * (lp1 - lp2);

                float thumpFreq = Mathf.Lerp(92f, 36f, Mathf.Clamp01(t / 0.18f));
                subPhase += (2f * Mathf.PI * thumpFreq) / SampleRate;
                float subThump = Mathf.Sin(subPhase) * Mathf.Exp(-t * 11f) * 0.94f;
                float woodCrack = (t < 0.032f) ? (lp1 * 0.85f + Mathf.Sin(2f * Mathf.PI * 210f * t) * 0.45f) * Mathf.Exp(-t * 68f) : 0f;
                float wallRumble = lp2 * Mathf.Exp(-t * 6.5f) * 0.65f;

                float dtLatch = t - 0.045f;
                float latchClack = (dtLatch >= 0f && dtLatch < 0.09f)
                    ? (Mathf.Sin(2f * Mathf.PI * 640f * dtLatch) * 0.38f + Mathf.Sin(2f * Mathf.PI * 1420f * dtLatch) * 0.24f + raw * 0.25f) * Mathf.Exp(-dtLatch * 75f)
                    : 0f;

                buf[i] = Mathf.Clamp(subThump + woodCrack + wallRumble + latchClack, -0.96f, 0.96f);
            }
            ApplySchroederReverbTail(buf, wetMix: 0.22f, decaySeconds: 0.42f, preDelayMs: 8);
            return MakeClip("Heavy_Door_Slam_Trap", buf);
        }

        private static AudioClip CreateVisceralSubShock(System.Random rng)
        {
            float dur = 0.72f;
            int n = Mathf.RoundToInt(SampleRate * dur);
            float[] buf = new float[n];
            var chokeBp = new BiquadFilter();
            chokeBp.SetBandpass(950f, 2.4f);
            float lp = 0f;
            float subPhase = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float raw = NextSigned(rng);
                lp += 0.09f * (raw - lp);

                float subFreq = Mathf.Lerp(58f, 27f, Mathf.Clamp01(t / 0.35f));
                subPhase += (2f * Mathf.PI * subFreq) / SampleRate;
                float subDrop = Mathf.Sin(subPhase) * Mathf.Exp(-t * 4.5f) * 0.90f;
                float bowedDissonance = (Mathf.Sin(2f * Mathf.PI * 293f * t) * 0.28f
                    + Mathf.Sin(2f * Mathf.PI * 311f * t) * 0.26f
                    + Mathf.Sin(2f * Mathf.PI * 622f * t) * 0.14f) * Mathf.Exp(-t * 5.8f);
                float chokeTransient = (t < 0.10f) ? chokeBp.Process(raw) * Mathf.Exp(-t * 24f) * 0.85f : 0f;

                buf[i] = Mathf.Clamp(subDrop + bowedDissonance + chokeTransient + lp * Mathf.Exp(-t * 8f) * 0.32f, -0.96f, 0.96f);
            }
            ApplySchroederReverbTail(buf, wetMix: 0.20f, decaySeconds: 0.40f, preDelayMs: 6);
            return MakeStereoHaasClip("Visceral_Sub_Shock", buf, itdMs: 0.38f);
        }

        private static AudioClip CreateCassetteTapeHauntD2(System.Random rng)
        {
            const float dur = 6.20f;
            const float stopTime = 6.00f;
            int n = Mathf.RoundToInt(SampleRate * dur);
            float[] buf = new float[n];

            var hissBp = new BiquadFilter(); hissBp.SetBandpass(2400f, 0.7f);
            var bF1 = new BiquadFilter(); bF1.SetBandpass(420f, 3.2f);
            var bF2 = new BiquadFilter(); bF2.SetBandpass(1150f, 4.0f);
            var cF1 = new BiquadFilter(); cF1.SetBandpass(580f, 3.8f);
            var cF2 = new BiquadFilter(); cF2.SetBandpass(1220f, 4.5f);
            var cryLp = new BiquadFilter(); cryLp.SetLowpass(1200f, 0.8f);
            float knockLp = 0f;
            float cryPhase = 0f;

            float[] knockTimes = { 2.22f, 2.64f, 3.24f };
            float[] knockPitch = { 104f, 96f, 110f };

            float[] cryStarts = { 3.45f, 4.26f, 5.04f };
            float[] cryDurs = { 0.60f, 0.58f, 0.52f };
            float[] cryBaseHz = { 540f, 505f, 465f };

            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float raw = NextSigned(rng);

                float startClick = 0f;
                if (t >= 0.012f && t < 0.075f)
                {
                    float dt = t - 0.012f;
                    startClick += (Mathf.Sin(2f * Mathf.PI * 105f * dt) * 0.52f + Mathf.Sin(2f * Mathf.PI * 680f * dt) * 0.24f + raw * 0.28f) * Mathf.Exp(-dt * 72f);
                }
                if (t >= 0.088f && t < 0.155f)
                {
                    float dt = t - 0.088f;
                    startClick += (Mathf.Sin(2f * Mathf.PI * 140f * dt) * 0.44f + Mathf.Sin(2f * Mathf.PI * 980f * dt) * 0.26f) * Mathf.Exp(-dt * 95f);
                }

                float stopClick = 0f;
                if (t >= stopTime && t < 6.18f)
                {
                    float dt = t - stopTime;
                    stopClick = (Mathf.Sin(2f * Mathf.PI * 96f * dt) * 0.56f + Mathf.Sin(2f * Mathf.PI * 840f * dt) * 0.34f + raw * 0.30f) * Mathf.Exp(-dt * 58f);
                }

                float transportEnv = 0f;
                if (t >= 0.11f && t < stopTime)
                {
                    transportEnv = Mathf.Clamp01((t - 0.11f) / 0.06f);
                }
                else if (t >= stopTime && t < stopTime + 0.004f)
                {
                    transportEnv = 1f - (t - stopTime) / 0.004f;
                }

                float flutter = 1f + 0.006f * Mathf.Sin(2f * Mathf.PI * 1.9f * t) + 0.0025f * Mathf.Sin(2f * Mathf.PI * 5.7f * t);

                float tapeHiss = hissBp.Process(raw) * 0.14f
                    + (Mathf.Sin(2f * Mathf.PI * 60f * t) * 0.024f + Mathf.Sin(2f * Mathf.PI * 120f * t) * 0.012f);

                float breath = 0f;
                if (t >= 0.45f && t <= 2.22f)
                {
                    float cycle = (t - 0.45f) / 0.88f;
                    float local = cycle - Mathf.Floor(cycle);
                    float bEnv = Mathf.Sin(Mathf.Pow(Mathf.Clamp01(local), 0.70f) * Mathf.PI);
                    float bExc = raw * 0.85f + Mathf.Sin(2f * Mathf.PI * 158f * flutter * t) * 0.18f;
                    breath = (bF1.Process(bExc) * 0.75f + bF2.Process(bExc) * 0.55f) * bEnv * 0.75f;
                }

                knockLp += 0.09f * (raw - knockLp);
                float knocks = 0f;
                for (int k = 0; k < knockTimes.Length; k++)
                {
                    float dt = t - knockTimes[k];
                    if (dt >= 0f && dt < 0.28f)
                    {
                        float kEnv = Mathf.Exp(-dt * 19f);
                        float cavity = Mathf.Sin(2f * Mathf.PI * knockPitch[k] * dt) * 0.62f
                            + Mathf.Sin(2f * Mathf.PI * (knockPitch[k] * 1.56f) * dt) * 0.24f;
                        knocks += (cavity + knockLp * 0.38f) * kEnv * 0.44f;
                    }
                }

                float rawCry = 0f;
                for (int c = 0; c < cryStarts.Length; c++)
                {
                    float dt = t - cryStarts[c];
                    float cdur = cryDurs[c];
                    if (dt >= 0f && dt < cdur)
                    {
                        float u = dt / cdur;
                        float sobPulse = 0.72f + 0.28f * Mathf.Sin(2f * Mathf.PI * 4.4f * dt);
                        float cEnv = Mathf.Sin(Mathf.Pow(u, 0.55f) * Mathf.PI) * sobPulse;
                        float pitchHz = cryBaseHz[c] * Mathf.Lerp(1.06f, 0.78f, u) * flutter * (1f + 0.025f * Mathf.Sin(2f * Mathf.PI * 6.3f * dt));
                        cryPhase += (2f * Mathf.PI * pitchHz) / SampleRate;
                        float glot = Mathf.Sin(cryPhase) * 0.55f
                            + Mathf.Sin(cryPhase * 1.98f) * 0.24f
                            + Mathf.Sin(cryPhase * 3.04f) * 0.10f;
                        float exc = (glot * 0.55f + raw * 0.30f) * cEnv;
                        rawCry += cF1.Process(exc) * 0.78f + cF2.Process(exc) * 0.52f;
                    }
                }
                float submergedCry = (float)System.Math.Tanh(cryLp.Process(rawCry) * 1.35f) * 0.72f;

                float tapeMix = (tapeHiss + breath + knocks + submergedCry) * transportEnv;
                buf[i] = Mathf.Clamp(startClick + tapeMix + stopClick, -0.90f, 0.90f);
            }

            return MakeClip("Cassette_Tape_Haunt_D2", buf);
        }

        private static AudioClip CreateDryPillSwallow(System.Random rng)
        {
            const float dur = 0.72f;
            int n = Mathf.RoundToInt(SampleRate * dur);
            float[] buf = new float[n];
            float foilLp = 0f, foilHp = 0f;
            float throatLp = 0f;
            float gulpPhase = 0f;

            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float raw = NextSigned(rng);

                // 1) Blister foil pop + dry gelatin capsule tap (0.00..0.15s)
                foilLp += 0.42f * (raw - foilLp);
                foilHp += 0.14f * (foilLp - foilHp);
                float foilPop = 0f;
                if (t < 0.12f)
                {
                    float popEnv = Mathf.Exp(-t * 44f);
                    float crackle = (foilLp - foilHp) * (0.65f + 0.35f * Mathf.Sin(t * 210f));
                    float pillClick = (t >= 0.032f && t < 0.068f)
                        ? Mathf.Sin(2f * Mathf.PI * 2450f * (t - 0.032f)) * Mathf.Exp(-(t - 0.032f) * 150f) * 0.38f
                        : 0f;
                    foilPop = crackle * popEnv * 0.72f + pillClick;
                }

                // 2) Dry swallow without water (0.24..0.60s): muscular gulp thump + dry throat friction + tight exhale
                throatLp += 0.09f * (raw - throatLp);
                float swallow = 0f;
                if (t >= 0.24f && t < 0.54f)
                {
                    float dt = t - 0.24f;
                    float u = dt / 0.30f;
                    float gulpFreq = Mathf.Lerp(112f, 64f, u);
                    gulpPhase += (2f * Mathf.PI * gulpFreq) / SampleRate;
                    float gulpEnv = Mathf.Sin(Mathf.Pow(Mathf.Clamp01(u), 0.70f) * Mathf.PI);
                    float muscular = Mathf.Sin(gulpPhase) * 0.46f * gulpEnv;
                    float dryFriction = (foilLp - throatLp) * Mathf.Exp(-Mathf.Pow((dt - 0.11f) / 0.055f, 2f)) * 0.34f;
                    swallow = muscular + dryFriction;
                }

                float dryExhale = 0f;
                if (t >= 0.50f && t < 0.70f)
                {
                    float dt = t - 0.50f;
                    float exEnv = Mathf.Sin(Mathf.Clamp01(dt / 0.20f) * Mathf.PI);
                    dryExhale = (foilLp - throatLp) * exEnv * 0.16f;
                }

                buf[i] = Mathf.Clamp(foilPop + swallow + dryExhale, -0.88f, 0.88f);
            }
            return MakeClip("Dry_Pill_Swallow", buf);
        }

        private static AudioClip CreateHeavyHeartbeatThud(System.Random rng)
        {
            const float dur = 0.52f;
            int n = Mathf.RoundToInt(SampleRate * dur);
            float[] buf = new float[n];
            float lp = 0f;
            float phase1 = 0f;
            float phase2 = 0f;

            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float raw = NextSigned(rng);
                lp += 0.025f * (raw - lp);

                // First systolic thud ("lub") at t = 0.00s
                float f1 = Mathf.Lerp(66f, 32f, Mathf.Clamp01(t / 0.16f));
                phase1 += (2f * Mathf.PI * f1) / SampleRate;
                float att1 = Mathf.Clamp01(t / 0.014f);
                float env1 = att1 * Mathf.Exp(-t * 17.5f);
                float lub = (Mathf.Sin(phase1) * 0.82f + Mathf.Sin(phase1 * 2f) * 0.16f + lp * 0.24f) * env1;

                // Second diastolic thud ("dub") at t = 0.175s
                float dub = 0f;
                float dt2 = t - 0.175f;
                if (dt2 >= 0f)
                {
                    float f2 = Mathf.Lerp(56f, 29f, Mathf.Clamp01(dt2 / 0.14f));
                    phase2 += (2f * Mathf.PI * f2) / SampleRate;
                    float att2 = Mathf.Clamp01(dt2 / 0.012f);
                    float env2 = att2 * Mathf.Exp(-dt2 * 22f);
                    dub = (Mathf.Sin(phase2) * 0.62f + Mathf.Sin(phase2 * 2f) * 0.12f + lp * 0.18f) * env2;
                }

                buf[i] = Mathf.Clamp(lub + dub, -0.92f, 0.92f);
            }
            return MakeClip("Heavy_Heartbeat_Thud", buf);
        }

        private static AudioClip CreateTVGlassThermalCrack(System.Random rng)
        {
            const float dur = 0.15f;
            int n = Mathf.RoundToInt(SampleRate * dur);
            float[] buf = new float[n];
            float hp = 0f;

            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float raw = NextSigned(rng);
                hp += 0.28f * (raw - hp);
                float crispNoise = raw - hp;

                // Primary dry CRT tube glass thermal contraction tick
                float tick1 = (Mathf.Sin(2f * Mathf.PI * 3180f * t) * 0.42f
                    + Mathf.Sin(2f * Mathf.PI * 5240f * t) * 0.28f
                    + Mathf.Sin(2f * Mathf.PI * 940f * t) * 0.22f
                    + crispNoise * 0.48f) * Mathf.Exp(-t * 155f);

                // Tiny secondary plastic cabinet settle tick 24ms later
                float dt2 = t - 0.024f;
                float tick2 = dt2 >= 0f
                    ? (Mathf.Sin(2f * Mathf.PI * 1680f * dt2) * 0.28f
                        + Mathf.Sin(2f * Mathf.PI * 2890f * dt2) * 0.18f
                        + crispNoise * 0.24f) * Mathf.Exp(-dt2 * 185f)
                    : 0f;

                buf[i] = Mathf.Clamp(tick1 + tick2, -0.88f, 0.88f);
            }
            return MakeClip("TV_Glass_Thermal_Crack", buf);
        }

        private static AudioClip CreatePhoneHalfRingAborted(System.Random rng)
        {
            // ~0.11s aborted 1990s electromechanical twin-gong metallic ring + dead mechanical cutoff tail
            const float dur = 0.19f;
            const float cutTime = 0.108f;
            int n = Mathf.RoundToInt(SampleRate * dur);
            float[] buf = new float[n];
            float[] strikeTimes = { 0.002f, 0.038f, 0.074f };

            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float raw = NextSigned(rng);
                float bell = 0f;

                for (int s = 0; s < strikeTimes.Length; s++)
                {
                    float dt = t - strikeTimes[s];
                    if (dt < 0f) continue;
                    float gongOffset = (s % 2 == 0) ? 1.0f : 1.085f;
                    float strikeEnv = Mathf.Exp(-dt * 28f);
                    float hammerTransient = (dt < 0.0035f) ? raw * (1f - dt / 0.0035f) * 0.42f : 0f;
                    float ringModes = Mathf.Sin(2f * Mathf.PI * (1520f * gongOffset) * dt) * 0.42f
                        + Mathf.Sin(2f * Mathf.PI * (1835f * gongOffset) * dt) * 0.34f
                        + Mathf.Sin(2f * Mathf.PI * (2960f * gongOffset) * dt) * 0.20f
                        + Mathf.Sin(2f * Mathf.PI * (4180f * gongOffset) * dt) * 0.12f;
                    bell += (ringModes * strikeEnv + hammerTransient) * (s == 2 ? 0.84f : 0.95f);
                }

                // Abrupt electromechanical cutoff around 0.108s leaving only damped brass shell decay
                float gate = t < cutTime ? 1f : Mathf.Exp(-(t - cutTime) * 52f);
                float cutClick = (t >= cutTime && t < cutTime + 0.012f)
                    ? (Mathf.Sin(2f * Mathf.PI * 520f * (t - cutTime)) * 0.22f + raw * 0.18f) * Mathf.Exp(-(t - cutTime) * 180f)
                    : 0f;

                buf[i] = Mathf.Clamp(bell * gate * 0.78f + cutClick, -0.92f, 0.92f);
            }
            return MakeClip("Phone_HalfRing_Aborted", buf);
        }

        private static AudioClip CreateInternalLatchForcedSlow(System.Random rng)
        {
            // 3D slow press & strain of an internal brass lever against a door deadbolted from outside
            const float dur = 1.35f;
            int n = Mathf.RoundToInt(SampleRate * dur);
            float[] buf = new float[n];
            float lp = 0f, hp = 0f;
            float scrapePhase = 0f;

            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float raw = NextSigned(rng);
                lp += 0.14f * (raw - lp);
                hp += 0.04f * (lp - hp);
                float metalFrictionNoise = (lp - hp);

                float sig = 0f;

                // Phase 1 (0.04..0.48s): slow downward rotation of brass handle under spring tension
                if (t >= 0.04f && t < 0.48f)
                {
                    float dt = t - 0.04f;
                    float u = dt / 0.44f;
                    float env = Mathf.Sin(u * Mathf.PI);
                    float stickSlip = 0.55f + 0.45f * Mathf.Sin(dt * 54f);
                    float squeakHz = Mathf.Lerp(620f, 840f, u) + 38f * Mathf.Sin(dt * 23f);
                    scrapePhase += (2f * Mathf.PI * squeakHz) / SampleRate;
                    float brassCreak = (Mathf.Sin(scrapePhase) * 0.24f + Mathf.Sin(scrapePhase * 2.02f) * 0.10f) * stickSlip;
                    float springClick = (Mathf.Abs(dt - 0.19f) < 0.014f)
                        ? Mathf.Sin(2f * Mathf.PI * 1120f * (dt - 0.176f)) * Mathf.Exp(-Mathf.Abs(dt - 0.19f) * 180f) * 0.28f
                        : 0f;
                    sig += (brassCreak + metalFrictionNoise * 0.42f) * env + springClick;
                }

                // Phase 2 (0.46..0.66s): latch hits exterior deadbolt (dull hollow wood + iron bolt knock)
                if (t >= 0.46f && t < 0.68f)
                {
                    float dt = t - 0.46f;
                    float woodStop = (Mathf.Sin(2f * Mathf.PI * 126f * dt) * 0.58f + Mathf.Sin(2f * Mathf.PI * 212f * dt) * 0.24f) * Mathf.Exp(-dt * 26f);
                    float boltClink = (Mathf.Sin(2f * Mathf.PI * 640f * dt) * 0.34f + Mathf.Sin(2f * Mathf.PI * 1280f * dt) * 0.18f) * Mathf.Exp(-dt * 42f);
                    sig += woodStop + boltClink + metalFrictionNoise * Mathf.Exp(-dt * 30f) * 0.28f;
                }

                // Phase 3 (0.76..0.98s): second slow desperate press/strain against the locked bolt
                if (t >= 0.76f && t < 0.98f)
                {
                    float dt = t - 0.76f;
                    float u = dt / 0.22f;
                    float env = Mathf.Sin(u * Mathf.PI);
                    float woodFlex = Mathf.Sin(2f * Mathf.PI * 108f * dt) * 0.42f * Mathf.Exp(-dt * 14f);
                    float boltGrind = (Mathf.Sin(2f * Mathf.PI * 510f * dt) * 0.24f + metalFrictionNoise * 0.36f) * env;
                    sig += woodFlex + boltGrind;
                }

                // Phase 4 (1.04..1.30s): handle slowly released back up into rest position
                if (t >= 1.04f && t < 1.30f)
                {
                    float dt = t - 1.04f;
                    float env = Mathf.Sin(Mathf.Clamp01(dt / 0.26f) * Mathf.PI);
                    float retScrape = metalFrictionNoise * env * 0.24f;
                    float restClick = (dt >= 0.16f)
                        ? (Mathf.Sin(2f * Mathf.PI * 490f * (dt - 0.16f)) * 0.32f + Mathf.Sin(2f * Mathf.PI * 970f * (dt - 0.16f)) * 0.18f) * Mathf.Exp(-(dt - 0.16f) * 65f)
                        : 0f;
                    sig += retScrape + restClick;
                }

                buf[i] = Mathf.Clamp(sig * 0.90f, -0.92f, 0.92f);
            }
            return MakeClip("Internal_Latch_Forced_Slow", buf);
        }

        private static AudioClip CreateMusicBoxWinddown(System.Random rng)
        {
            const float dur = 5.60f;
            int n = Mathf.RoundToInt(SampleRate * dur);
            float[] buf = new float[n];
            float[] notesHz = { 659.25f, 783.99f, 739.99f, 493.88f, 659.25f, 783.99f, 739.99f, 587.33f };
            float[] onsets = { 0.15f, 0.65f, 1.20f, 1.82f, 2.52f, 3.30f, 4.18f, 5.05f };

            for (int k = 0; k < onsets.Length; k++)
            {
                int start = Mathf.RoundToInt(onsets[k] * SampleRate);
                float hz = k == onsets.Length - 1 ? notesHz[k] * 0.965f : notesHz[k];
                int len = Mathf.Min(n - start, Mathf.RoundToInt(1.5f * SampleRate));
                for (int j = 0; j < len; j++)
                {
                    float dt = j / (float)SampleRate;
                    float hammer = Mathf.Exp(-dt * 1200f) * 0.22f;
                    float tine = Mathf.Sin(2f * Mathf.PI * hz * dt) * Mathf.Exp(-dt * 2.8f) * 0.60f
                        + Mathf.Sin(2f * Mathf.PI * (hz * 2.76f) * dt) * Mathf.Exp(-dt * 6.5f) * 0.20f
                        + Mathf.Sin(2f * Mathf.PI * (hz * 5.40f) * dt) * Mathf.Exp(-dt * 14f) * 0.08f;
                    buf[start + j] += tine + hammer;
                }
            }

            var boxBp = new BiquadFilter();
            boxBp.SetBandpass(380f, 2.2f);
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float gear = NextSigned(rng) * 0.015f * Mathf.Clamp01(1f - t / dur);
                buf[i] = Mathf.Clamp(buf[i] * 0.70f + boxBp.Process(buf[i] + gear) * 0.40f, -0.88f, 0.88f);
            }
            ApplySchroederReverbTail(buf, wetMix: 0.20f, decaySeconds: 0.35f, preDelayMs: 5);
            return MakeClip("MusicBox_Winddown", buf);
        }

        private static AudioClip CreateClockTickQuartz(System.Random rng)
        {
            const float dur = 0.12f;
            int n = Mathf.RoundToInt(SampleRate * dur);
            float[] buf = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float raw = NextSigned(rng);
                float sol = (Mathf.Sin(2f * Mathf.PI * 2100f * t) * 0.48f
                    + Mathf.Sin(2f * Mathf.PI * 4400f * t) * 0.32f
                    + raw * 0.28f) * Mathf.Exp(-t * 175f);
                float body = Mathf.Sin(2f * Mathf.PI * 320f * t) * Mathf.Exp(-t * 85f) * 0.40f;
                buf[i] = Mathf.Clamp(sol + body, -0.88f, 0.88f);
            }
            return MakeClip("Clock_Tick_Quartz", buf);
        }

        private static AudioClip CreateRainWindowLoop(System.Random rng)
        {
            int n = SampleRate * 6;
            int xfade = Mathf.RoundToInt(SampleRate * 0.75f);
            int total = n + xfade;
            float[] rawBed = new float[total];
            var lpWash = new BiquadFilter(); lpWash.SetLowpass(1850f, 0.707f);
            var hpWash = new BiquadFilter(); hpWash.SetHighpass(240f, 0.707f);
            var lpMid = new BiquadFilter(); lpMid.SetLowpass(4200f, 0.707f);
            var hpMid = new BiquadFilter(); hpMid.SetHighpass(950f, 0.707f);
            var bpMist = new BiquadFilter(); bpMist.SetBandpass(5400f, 0.65f);
            float b0 = 0f, b1 = 0f, b2 = 0f, b3 = 0f, b4 = 0f, b5 = 0f, b6 = 0f;

            for (int i = 0; i < total; i++)
            {
                float w = NextSigned(rng);
                b0 = 0.99886f * b0 + w * 0.0555179f;
                b1 = 0.99332f * b1 + w * 0.0750759f;
                b2 = 0.96900f * b2 + w * 0.1538520f;
                b3 = 0.86650f * b3 + w * 0.3104856f;
                b4 = 0.55000f * b4 + w * 0.5329522f;
                b5 = -0.7616f * b5 - w * 0.0168980f;
                float pink = (b0 + b1 + b2 + b3 + b4 + b5 + b6 + w * 0.5362f) * 0.11f;
                b6 = w * 0.115926f;

                float phase = (2f * Mathf.PI * (i % n)) / n;
                float swell = 1.0f + 0.13f * Mathf.Sin(phase + 0.45f) + 0.07f * Mathf.Sin(2f * phase + 2.0f);
                float wash = hpWash.Process(lpWash.Process(pink));
                float mid = hpMid.Process(lpMid.Process(w)) * 0.16f;
                float mist = bpMist.Process(w) * 0.11f;
                rawBed[i] = (wash * 0.74f + mid + mist) * swell;
            }

            float[] buf = new float[n];
            for (int i = 0; i < n; i++)
            {
                if (i < xfade)
                {
                    float u = i / (float)xfade;
                    float gIn = Mathf.Sin(u * Mathf.PI * 0.5f);
                    float gOut = Mathf.Cos(u * Mathf.PI * 0.5f);
                    buf[i] = rawBed[i] * gIn + rawBed[n + i] * gOut;
                }
                else
                {
                    buf[i] = rawBed[i];
                }
            }

            // Tactile broadband damped glass/sill raindrop patters (zero tonal pings or Dirac clicks)
            var dropBp = new BiquadFilter();
            for (int d = 0; d < 210; d++)
            {
                int start = rng.Next(n);
                float roll = (float)rng.NextDouble();
                float freq = roll < 0.50f
                    ? 2200f + (float)rng.NextDouble() * 3800f
                    : (roll < 0.84f ? 1000f + (float)rng.NextDouble() * 2200f : 600f + (float)rng.NextDouble() * 1050f);
                float q = 0.90f + (float)rng.NextDouble() * 0.45f;
                float amp = roll < 0.50f ? 0.12f : (roll < 0.84f ? 0.17f : 0.22f);
                amp *= 0.75f + (float)rng.NextDouble() * 0.50f;
                int dn = roll < 0.50f ? rng.Next(220, 440) : (roll < 0.84f ? rng.Next(360, 700) : rng.Next(560, 1020));
                dropBp.SetBandpass(freq, q);
                for (int k = 0; k < dn; k++)
                {
                    float u = k / (float)dn;
                    float env = (u < 0.12f ? u / 0.12f : Mathf.Exp(-(u - 0.12f) * 4.8f)) * (1f - u);
                    float s = dropBp.Process(NextSigned(rng)) * env * amp * 2.4f;
                    buf[(start + k) % n] += s;
                }
            }

            for (int i = 0; i < n; i++)
            {
                buf[i] = Mathf.Clamp((float)System.Math.Tanh(buf[i] * 1.50f) * 0.68f, -0.68f, 0.68f);
            }
            return MakeClip("Rain_Window_Loop", buf);
        }

        private static AudioClip CreateFridgeHumLoop(System.Random rng)
        {
            int n = SampleRate * 2;
            float[] buf = new float[n];
            var rattle = new BiquadFilter();
            rattle.SetBandpass(415f, 8.0f);
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float beat = 0.90f + 0.10f * Mathf.Sin(2f * Mathf.PI * 1.5f * t);
                float hum = (Mathf.Sin(2f * Mathf.PI * 60f * t) * 0.50f
                    + Mathf.Sin(2f * Mathf.PI * 120f * t) * 0.28f
                    + Mathf.Sin(2f * Mathf.PI * 180f * t) * 0.12f) * beat;
                buf[i] = Mathf.Clamp(hum + rattle.Process(NextSigned(rng)) * 0.18f, -0.82f, 0.82f);
            }
            return MakeClip("Fridge_Hum_Loop", buf);
        }

        private static AudioClip CreateBallastBuzzLoop(System.Random rng)
        {
            int n = SampleRate * 2;
            float[] buf = new float[n];
            var arc = new BiquadFilter();
            arc.SetBandpass(4400f, 2.2f);
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float buzz = Mathf.Sin(2f * Mathf.PI * 120f * t) * 0.42f
                    + Mathf.Sin(2f * Mathf.PI * 240f * t) * 0.28f
                    + Mathf.Sin(2f * Mathf.PI * 360f * t) * 0.18f;
                float crackle = arc.Process(NextSigned(rng)) * (rng.NextDouble() > 0.96 ? 0.65f : 0.12f);
                buf[i] = Mathf.Clamp(buzz + crackle, -0.84f, 0.84f);
            }
            return MakeClip("Ballast_Buzz_Loop", buf);
        }

        private static AudioClip CreateDay4MelancholicBed(System.Random rng)
        {
            int n = SampleRate * 5;
            float[] buf = new float[n];
            var lp = new BiquadFilter();
            lp.SetLowpass(620f, 0.7f);
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float breath = 0.72f + 0.28f * Mathf.Sin(2f * Mathf.PI * 0.20f * t);
                float pad = (Mathf.Sin(2f * Mathf.PI * 110f * t) * 0.30f
                    + Mathf.Sin(2f * Mathf.PI * 165f * t) * 0.20f
                    + Mathf.Sin(2f * Mathf.PI * 261.6f * t) * 0.12f) * breath;
                buf[i] = Mathf.Clamp(pad + lp.Process(NextSigned(rng)) * 0.22f, -0.82f, 0.82f);
            }
            return MakeStereoHaasClip("Day4_Melancholic_Bed", buf, itdMs: 0.55f);
        }

        private struct BiquadFilter
        {
            private float b0, b1, b2, a1, a2, z1, z2;

            public void SetLowpass(float freq, float q = 0.707f)
            {
                float w0 = 2f * Mathf.PI * Mathf.Clamp(freq, 20f, SampleRate * 0.45f) / SampleRate;
                float cw = Mathf.Cos(w0);
                float sw = Mathf.Sin(w0);
                float alpha = sw / (2f * Mathf.Max(0.05f, q));
                float a0 = 1f + alpha;
                b0 = ((1f - cw) * 0.5f) / a0;
                b1 = (1f - cw) / a0;
                b2 = b0;
                a1 = (-2f * cw) / a0;
                a2 = (1f - alpha) / a0;
            }

            public void SetHighpass(float freq, float q = 0.707f)
            {
                float w0 = 2f * Mathf.PI * Mathf.Clamp(freq, 20f, SampleRate * 0.45f) / SampleRate;
                float cw = Mathf.Cos(w0);
                float sw = Mathf.Sin(w0);
                float alpha = sw / (2f * Mathf.Max(0.05f, q));
                float a0 = 1f + alpha;
                b0 = ((1f + cw) * 0.5f) / a0;
                b1 = -(1f + cw) / a0;
                b2 = b0;
                a1 = (-2f * cw) / a0;
                a2 = (1f - alpha) / a0;
            }

            public void SetBandpass(float freq, float q = 2.0f)
            {
                float w0 = 2f * Mathf.PI * Mathf.Clamp(freq, 20f, SampleRate * 0.45f) / SampleRate;
                float cw = Mathf.Cos(w0);
                float sw = Mathf.Sin(w0);
                float alpha = sw / (2f * Mathf.Max(0.05f, q));
                float a0 = 1f + alpha;
                b0 = alpha / a0;
                b1 = 0f;
                b2 = -alpha / a0;
                a1 = (-2f * cw) / a0;
                a2 = (1f - alpha) / a0;
            }

            public float Process(float x)
            {
                float y = b0 * x + z1;
                z1 = b1 * x - a1 * y + z2;
                z2 = b2 * x - a2 * y;
                return y;
            }
        }

        private static void ApplySchroederReverbTail(float[] buf, float wetMix, float decaySeconds, int preDelayMs)
        {
            if (buf == null || buf.Length == 0) return;
            int n = buf.Length;
            int preDelay = Mathf.Max(0, Mathf.RoundToInt(preDelayMs * 0.001f * SampleRate));
            int[] combLens = { 1301, 1489, 1657, 1811 };
            int[] apLens = { 225, 556 };
            float rt60 = Mathf.Max(0.12f, decaySeconds);
            float[] combSum = new float[n];

            for (int c = 0; c < combLens.Length; c++)
            {
                int cLen = combLens[c];
                float g = Mathf.Min(0.92f, Mathf.Pow(0.001f, cLen / (rt60 * SampleRate)));
                float[] dl = new float[cLen];
                int idx = 0;
                float lp = 0f;
                for (int i = 0; i < n; i++)
                {
                    float inp = i >= preDelay ? buf[i - preDelay] : 0f;
                    float delayed = dl[idx];
                    lp += 0.35f * (delayed - lp);
                    dl[idx] = inp + lp * g;
                    idx++;
                    if (idx >= cLen) idx = 0;
                    combSum[i] += delayed * 0.25f;
                }
            }

            float[] apBuf = combSum;
            for (int a = 0; a < apLens.Length; a++)
            {
                int aLen = apLens[a];
                float[] dl = new float[aLen];
                int idx = 0;
                const float g = 0.5f;
                float[] next = new float[n];
                for (int i = 0; i < n; i++)
                {
                    float inp = apBuf[i];
                    float delayed = dl[idx];
                    float o = -g * inp + delayed;
                    dl[idx] = inp + g * o;
                    idx++;
                    if (idx >= aLen) idx = 0;
                    next[i] = o;
                }
                apBuf = next;
            }

            float dry = 1f - wetMix * 0.35f;
            for (int i = 0; i < n; i++)
            {
                buf[i] = Mathf.Clamp(buf[i] * dry + apBuf[i] * wetMix, -0.96f, 0.96f);
            }
        }

        private static AudioClip MakeStereoHaasClip(string name, float[] monoBuf, float itdMs, float sideGainDiff = 0.92f)
        {
            int n = monoBuf.Length;
            int itdSamples = Mathf.Clamp(Mathf.RoundToInt(itdMs * 0.001f * SampleRate), 15, 36);
            float[] stereo = new float[n * 2];
            const int apLen = 19;
            float[] apDelay = new float[apLen];
            int apIdx = 0;
            const float apG = 0.42f;

            for (int i = 0; i < n; i++)
            {
                float l = monoBuf[i];
                float delayed = i >= itdSamples ? monoBuf[i - itdSamples] : 0f;
                float apOut = -apG * delayed + apDelay[apIdx];
                apDelay[apIdx] = delayed + apG * apOut;
                apIdx++;
                if (apIdx >= apLen) apIdx = 0;

                float r = Mathf.Clamp(apOut * sideGainDiff, -0.98f, 0.98f);
                stereo[i * 2] = l;
                stereo[i * 2 + 1] = r;
            }

            AudioClip clip = AudioClip.Create(name, n, 2, SampleRate, false);
            clip.SetData(stereo, 0);
            return clip;
        }

        private static float NextSigned(System.Random rng)
        {
            return (float)(rng.NextDouble() * 2.0 - 1.0);
        }

        private static AudioClip MakeClip(string name, float[] buffer)
        {
            AudioClip clip = AudioClip.Create(name, buffer.Length, 1, SampleRate, false);
            clip.SetData(buffer, 0);
            return clip;
        }
    }
}
