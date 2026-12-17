using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Canal420.Audio;
using Canal420.Effects;
using Canal420.Interaction;
using Canal420.Player;
using Canal420.Puzzles;
using Canal420.UI;

namespace Canal420.Core
{
    public enum RoomLightRole
    {
        Unknown = 0,
        Sala = 1,
        Cozinha = 2,
        Escritorio = 3,
        Banheiro = 4,
        QuartoCian = 5,
        CorredorOeste = 6,
        CorredorCentro = 7,
        CorredorLeste = 8,
        QuartoFilhas = 9
    }

    public enum SecondaryLightRole
    {
        Unknown = 0,
        AbajurMargaret = 1,
        LuminariaColunaSala = 2,
        ArandelaBanheiro = 3
    }

    public readonly struct LightingEvaluationContext
    {
        public readonly GameDay CurrentDay;
        public readonly GameDay LastAppliedLightingDay;
        public readonly GameDay StartingDay;
        public readonly bool IsMainMenuShowcaseActive;
        public readonly bool IsTransitioning;
        public readonly bool Day3SafeUnlocked;
        public readonly bool Day3DoorTrapWaitingForEntry;
        public readonly bool Day3DoorTrapRoutineActive;
        public readonly float DaughtersRoomTrapScale;

        public LightingEvaluationContext(
            GameDay currentDay,
            GameDay lastAppliedLightingDay,
            GameDay startingDay,
            bool isMainMenuShowcaseActive,
            bool isTransitioning,
            bool day3SafeUnlocked,
            bool day3DoorTrapWaitingForEntry,
            bool day3DoorTrapRoutineActive,
            float daughtersRoomTrapScale)
        {
            CurrentDay = currentDay;
            LastAppliedLightingDay = lastAppliedLightingDay;
            StartingDay = startingDay;
            IsMainMenuShowcaseActive = isMainMenuShowcaseActive;
            IsTransitioning = isTransitioning;
            Day3SafeUnlocked = day3SafeUnlocked;
            Day3DoorTrapWaitingForEntry = day3DoorTrapWaitingForEntry;
            Day3DoorTrapRoutineActive = day3DoorTrapRoutineActive;
            DaughtersRoomTrapScale = daughtersRoomTrapScale;
        }
    }

    public class InteriorLightingController : MonoBehaviour
    {
        public static InteriorLightingController Instance { get; private set; }

        [Header("Referências de Iluminação e Reflexão")]
        [SerializeField] private Light houseMainLight;
        [SerializeField] private Light[] houseInteriorLights;
        [SerializeField] private Light day3RestoredCircuitLight;
        [SerializeField] private Light[] secondaryMotivatedLights;
        [SerializeField] private Light[] architecturalFillLights;
        [SerializeField] private ReflectionProbe[] interiorReflectionProbes;

        private GameObject casaBase;
        private GameObject propsDia3;
        private PlayerController player;
        private TVController tvController;
        private Canal420AudioManager audioManager;
        private FlashlightController flashlightController;
        private GameObject margaretJumpscareObject;

        private Light eastCorridorLight;
        private Light centerCorridorLight;
        private Light westCorridorLight;
        private Light daughtersRoomLight;
        private Light livingRoomLight;
        private Light kitchenLight;

        private readonly Dictionary<Light, RoomLightRole> roomLightRoles = new Dictionary<Light, RoomLightRole>();
        private readonly Dictionary<Light, SecondaryLightRole> secondaryLightRoles = new Dictionary<Light, SecondaryLightRole>();
        private readonly Dictionary<Light, int> baseLightShadowTiers = new Dictionary<Light, int>();
        private int currentQualityTierForShadows = SettingsStore.DefaultQualityTier;

        private Light margaretFlashLight;
        private Light margaretFaceGrazeLight;
        private float eastCorridorBaseIntensity = 0.45f;
        private Color eastCorridorBaseColor = new Color(0.94f, 0.76f, 0.54f);
        private float currentReflectionProbeBaseIntensity = DayOneProbeIntensity;
        private int corridorAutoSputterSuppressDepth = 0;
        private float userBrightnessNormalized = 0.50f;
        private bool softShadowsEnabledByQuality = true;
        private bool brightShadowsEnabled = false;
        private GameDay lastAppliedLightingDay = GameDay.Day1;
        private int lastProbeRefreshFrame = -1;
        private bool suppressNextProbeRefresh = false;

        private bool probeRefreshPending;
        private Coroutine probeRefreshCoroutine;
        private ReflectionProbe inFlightProbe;
        private int inFlightProbeRenderId = -1;
        private Coroutine doorProbeRefreshCoroutine;
        private float nextDoorProbeRefreshTime = -10f;

        private bool editModeProbeRefreshSubscribed = false;
        private bool editModeProbeRefreshPending;
        private int editModeProbeNextIndex = 0;
        private ReflectionProbe editModeActiveProbe;
        private int editModeActiveProbeRenderId = -1;
        private double editModeProbeStartTime = 0.0;
        private double editModeNextLaunchTime = 0.0;

        public const float DayOneProbeIntensity = 0.64f;

        internal Light MargaretFlashLightRef => margaretFlashLight;
        internal Light MargaretFaceGrazeLightRef => margaretFaceGrazeLight;
        internal float UserBrightnessNormalizedRef => userBrightnessNormalized;
        internal Coroutine ProbeRefreshCoroutineRef => probeRefreshCoroutine;
        public static readonly Color DayOneSky = new Color(0.052f, 0.058f, 0.070f);
        public static readonly Color DayOneEquator = new Color(0.064f, 0.065f, 0.068f);
        public static readonly Color DayOneGround = new Color(0.032f, 0.028f, 0.024f);
        public static readonly Color DayOneFog = new Color(0.011f, 0.0105f, 0.010f);
        public const float DayOneFogDensity = 0.0040f;
        public const float DayOneSpill = 0.15f;
        private const float AfterCutProbeIntensity = 0.08f;
        private const float DayTwoWarmIntensity = 0.90f;
        private const float DayTwoLivingLoad = 0.56f;
        private static readonly int TrapBlackout = Shader.PropertyToID("_Canal420TrapBlackout");
        private static readonly int DawnFactor = Shader.PropertyToID("_Canal420DawnFactor");
        private static readonly Color MargaretLampTint = new Color(1.00f, 0.785f, 0.565f);

        public const float CeilingReturn = 0.198f;
        public const float DeskPower = 0.44f;
        private const float RestoredDeskPower = 0.62f;
        public const float ProbeShadowDistance = 7.5f;
        public const float ProbeWallPaddingXZ = 0.15f;
        public const float ProbeVerticalPaddingY = 0.24f;
        public const float ProbeWallBlendDistance = 0.07f;

        // The same inner faces delimit static batches and diffuse light transport.
        // XZ min, XZ max. Keep the two legs of the hall separate at the elbow.
        private static readonly Vector4[] RoomBounds =
        {
            new Vector4(-6.54f, -5.84f, -2.94f, 0.38f),
            new Vector4(-2.78f, -5.84f,  1.32f, 0.38f),
            new Vector4( 1.48f, -5.84f,  6.34f, 0.38f),
            new Vector4( 2.68f,  0.54f,  6.34f, 6.04f),
            new Vector4(-6.54f,  0.54f,  2.52f, 2.02f),
            new Vector4( 1.04f,  2.02f,  2.52f, 6.04f),
            new Vector4(-6.54f,  2.18f, -3.52f, 6.04f),
            new Vector4(-3.36f,  2.18f,  0.88f, 6.04f)
        };

        private static readonly string[] RoomNames =
            { "Copa", "Sala", "Escritorio", "Filhas", "Corredor", "AlaLeste", "Banheiro", "Casal" };

        private static readonly Vector4[] PortalBounds =
        {
            new Vector4(-2.94f, -3.70f, -2.78f, -1.62f),
            new Vector4(-1.48f,  0.38f,  0.20f,  0.54f),
            new Vector4(-5.40f,  0.38f, -4.40f,  0.54f),
            Vector4.zero
        };

        // x = cellA, y = cellB, z = maxY
        private static readonly Vector4[] PortalMeta =
        {
            new Vector4(0f, 1f, 2.26f, 0f),
            new Vector4(1f, 4f, 2.26f, 0f),
            new Vector4(0f, 4f, 2.14f, 0f),
            Vector4.zero
        };

        private const int ActivePortalCount = 3;

        internal static bool IsPositionInLivingRoomOrArch(Vector3 p)
        {
            return p.x >= -2.96f && p.x <= 1.36f && p.z >= -5.92f && p.z <= 0.60f;
        }

        private sealed class LampVisualCache
        {
            public Transform fixtureRoot;
            public Transform onState;
            public Transform offState;
            public Light halo;
            public Renderer plafonRenderer;
            public Renderer cupulaRenderer;
            public Renderer bulboRenderer;
            public bool hasEmissive;
            public bool lastLit;
            public float lastWeight;
            public Color lastTint;
        }

        private static readonly Dictionary<EntityId, LampVisualCache> lampVisualCache =
            new Dictionary<EntityId, LampVisualCache>();
        private static MaterialPropertyBlock sharedEmissiveBlock;
        private static readonly int PropBaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int PropColor = Shader.PropertyToID("_Color");
        private static readonly int PropEmissionColor = Shader.PropertyToID("_EmissionColor");
        private static readonly int DiffuserMode = Shader.PropertyToID("_DiffuserMode");
        private static readonly int DiffuserCenter = Shader.PropertyToID("_DiffuserCenter");
        private static readonly int DiffuserScale = Shader.PropertyToID("_DiffuserScale");

        // Fixtures fade independently. Bound the number of copies by the number of actual
        // renderers, never by the number of intermediate colors in a flicker or day transition.
        private readonly Dictionary<Renderer, (Material source, Material live)> fixtureMaterials = new();

        public Light HouseMainLight => houseMainLight;
        public Light[] HouseInteriorLights => houseInteriorLights;
        public Light Day3RestoredCircuitLight => day3RestoredCircuitLight;
        public Light[] SecondaryMotivatedLights => secondaryMotivatedLights;
        public Light[] ArchitecturalFillLights => architecturalFillLights;
        public ReflectionProbe[] InteriorReflectionProbes => interiorReflectionProbes;

        public Light EastCorridorLight => eastCorridorLight;
        public Light CenterCorridorLight => centerCorridorLight;
        public Light WestCorridorLight => westCorridorLight;
        public Light DaughtersRoomLight => daughtersRoomLight;
        public Light LivingRoomLight => livingRoomLight;
        public Light KitchenLight => kitchenLight;
        internal float EastCorridorBaseIntensityRef => eastCorridorBaseIntensity;
        public float CurrentReflectionProbeBaseIntensity => currentReflectionProbeBaseIntensity;
        public GameDay LastAppliedLightingDay => lastAppliedLightingDay;
        public bool SoftShadowsEnabledByQuality => softShadowsEnabledByQuality;

        private bool IsInteriorProbeInFlight =>
            inFlightProbe != null && inFlightProbeRenderId >= 0 && !inFlightProbe.IsFinishedRendering(inFlightProbeRenderId);

        public bool IsRefreshingReflectionProbes =>
            probeRefreshCoroutine != null || doorProbeRefreshCoroutine != null || IsInteriorProbeInFlight;

        internal IReadOnlyDictionary<Light, RoomLightRole> RoomLightRoleCache => roomLightRoles;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            Instance = null;
            lampVisualCache.Clear();
            sharedEmissiveBlock = null;
        }

        private void Awake()
        {
            Instance = this;
            UploadRoomBounds();
            InitializePreferencesFromStore();
            CacheRoomLights();
            DisableLegacyHeadlightAndMainLight(player);
        }

        private void OnDisable()
        {
            if (Instance == this)
            {
                Shader.SetGlobalFloat(TrapBlackout, 0f);
                Shader.SetGlobalFloat(DawnFactor, 0f);
            }
            CancelRuntimeProbeRefresh();
#if UNITY_EDITOR
            CancelEditModeProbeRefresh();
#endif
        }

        private void OnDestroy()
        {
            probeRefreshCoroutine = null;
            doorProbeRefreshCoroutine = null;
            inFlightProbe = null;
            inFlightProbeRenderId = -1;
#if UNITY_EDITOR
            CancelEditModeProbeRefresh();
#endif
            foreach (var pair in fixtureMaterials)
            {
                Renderer fixture = pair.Key;
                var (source, live) = pair.Value;
                if (fixture != null && fixture.sharedMaterial == live) fixture.sharedMaterial = source;
                if (live != null) Destroy(live);
            }
            fixtureMaterials.Clear();
            if (Instance == this) Instance = null;
            lampVisualCache.Clear();
        }

        public void InitializePreferencesFromStore()
        {
            userBrightnessNormalized = SettingsStore.GetBrightness();
            currentQualityTierForShadows = SettingsStore.GetQualityTier();
            softShadowsEnabledByQuality = currentQualityTierForShadows > 0;
            brightShadowsEnabled = SettingsStore.GetBrightShadows();
        }

        public void ConfigureLightingReferences(
            Light mainLight,
            Light[] roomLights,
            Light day3CircuitLight,
            Light[] secondaryLights,
            Light[] architecturalFills,
            ReflectionProbe[] reflectionProbes)
        {
            houseMainLight = mainLight;
            houseInteriorLights = roomLights;
            day3RestoredCircuitLight = day3CircuitLight;
            secondaryMotivatedLights = secondaryLights;
            architecturalFillLights = architecturalFills;
            interiorReflectionProbes = reflectionProbes;
            CacheRoomLights();
        }

        public void BindRuntimeDependencies(
            GameObject casa,
            GameObject p3,
            PlayerController pl,
            TVController tv,
            Canal420AudioManager audioMgr,
            FlashlightController flashlight,
            GameObject margaretObj)
        {
            casaBase = casa;
            propsDia3 = p3;
            player = pl;
            tvController = tv;
            audioManager = audioMgr;
            flashlightController = flashlight;
            margaretJumpscareObject = margaretObj;
        }

        public void ResetFrameAndSuppressionState()
        {
            lastProbeRefreshFrame = -1;
            corridorAutoSputterSuppressDepth = 0;
        }

        public void SetCorridorAutoSputterSuppressed(bool suppressed)
        {
            if (suppressed)
                corridorAutoSputterSuppressDepth++;
            else
                corridorAutoSputterSuppressDepth = Mathf.Max(0, corridorAutoSputterSuppressDepth - 1);
        }

        public void ResetCorridorAutoSputterSuppression()
        {
            corridorAutoSputterSuppressDepth = 0;
        }

        private static bool ContainsOrdinalIgnoreCase(string source, string token)
        {
            return !string.IsNullOrEmpty(source) && source.IndexOf(token, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static bool MatchesLampToken(Light l, string token)
        {
            if (l == null) return false;
            if (ContainsOrdinalIgnoreCase(l.name, token)) return true;
            Transform parent = l.transform.parent;
            return parent != null && ContainsOrdinalIgnoreCase(parent.name, token);
        }

        private static RoomLightRole ClassifyRoomLight(Light l)
        {
            if (l == null) return RoomLightRole.Unknown;
            if (MatchesLampToken(l, "corredor_leste")) return RoomLightRole.CorredorLeste;
            if (MatchesLampToken(l, "corredor_centro")) return RoomLightRole.CorredorCentro;
            if (MatchesLampToken(l, "corredor_oeste")) return RoomLightRole.CorredorOeste;
            if (MatchesLampToken(l, "quartofilhas")) return RoomLightRole.QuartoFilhas;
            if (MatchesLampToken(l, "banheiro")) return RoomLightRole.Banheiro;
            if (MatchesLampToken(l, "cozinha")) return RoomLightRole.Cozinha;
            if (MatchesLampToken(l, "quarto_cian")) return RoomLightRole.QuartoCian;
            if (MatchesLampToken(l, "escritorio")) return RoomLightRole.Escritorio;
            if (MatchesLampToken(l, "sala")) return RoomLightRole.Sala;
            return RoomLightRole.Unknown;
        }

        private static SecondaryLightRole ClassifySecondaryLight(Light sec)
        {
            if (sec == null) return SecondaryLightRole.Unknown;
            string sn = sec.name;
            if (ContainsOrdinalIgnoreCase(sn, "abajur_margaret")) return SecondaryLightRole.AbajurMargaret;
            if (ContainsOrdinalIgnoreCase(sn, "luminaria_coluna_sala")) return SecondaryLightRole.LuminariaColunaSala;
            if (ContainsOrdinalIgnoreCase(sn, "arandela_banheiro")) return SecondaryLightRole.ArandelaBanheiro;
            return SecondaryLightRole.Unknown;
        }

        public RoomLightRole GetRoomLightRole(Light l)
        {
            if (l == null) return RoomLightRole.Unknown;
            if (roomLightRoles.TryGetValue(l, out RoomLightRole role))
                return role;

            role = ClassifyRoomLight(l);
            roomLightRoles[l] = role;
            return role;
        }

        public SecondaryLightRole GetSecondaryLightRole(Light sec)
        {
            if (sec == null) return SecondaryLightRole.Unknown;
            if (secondaryLightRoles.TryGetValue(sec, out SecondaryLightRole role))
                return role;

            role = ClassifySecondaryLight(sec);
            secondaryLightRoles[sec] = role;
            return role;
        }

        public void CacheRoomLights()
        {
            eastCorridorLight = null;
            centerCorridorLight = null;
            westCorridorLight = null;
            daughtersRoomLight = null;
            livingRoomLight = null;
            kitchenLight = null;
            roomLightRoles.Clear();
            secondaryLightRoles.Clear();

            if (houseInteriorLights != null)
            {
                for (int i = 0; i < houseInteriorLights.Length; i++)
                {
                    Light l = houseInteriorLights[i];
                    if (l == null) continue;
                    RoomLightRole role = ClassifyRoomLight(l);
                    roomLightRoles[l] = role;
                    switch (role)
                    {
                        case RoomLightRole.CorredorLeste:
                            eastCorridorLight = l;
                            break;
                        case RoomLightRole.CorredorCentro:
                            centerCorridorLight = l;
                            break;
                        case RoomLightRole.CorredorOeste:
                            westCorridorLight = l;
                            break;
                        case RoomLightRole.QuartoFilhas:
                            daughtersRoomLight = l;
                            break;
                        case RoomLightRole.Sala:
                            livingRoomLight = l;
                            break;
                        case RoomLightRole.Cozinha:
                            kitchenLight = l;
                            break;
                    }
                }
            }

            if (secondaryMotivatedLights != null)
            {
                for (int i = 0; i < secondaryMotivatedLights.Length; i++)
                {
                    Light sec = secondaryMotivatedLights[i];
                    if (sec == null) continue;
                    secondaryLightRoles[sec] = ClassifySecondaryLight(sec);
                }
            }
        }

        public void DisableLegacyHeadlightAndMainLight(PlayerController targetPlayer = null)
        {
            if (houseMainLight != null)
            {
                houseMainLight.intensity = 0f;
                houseMainLight.enabled = false;
            }

            PlayerController resolvedPlayer = targetPlayer != null ? targetPlayer : player;
            if (resolvedPlayer != null && resolvedPlayer.CameraTransform != null)
            {
                Transform legacyHeadlight = resolvedPlayer.CameraTransform.Find("Luz_Adaptacao_Escuro");
                if (legacyHeadlight != null)
                {
                    if (legacyHeadlight.TryGetComponent<Light>(out Light l))
                    {
                        l.intensity = 0f;
                        l.enabled = false;
                    }
                    Destroy(legacyHeadlight.gameObject);
                }
            }
        }

        public void UpdateEastCorridorSputter(
            GameDay currentDay,
            bool day3SafeUnlocked,
            int completedDay3CluesCount,
            Canal420AudioManager targetAudioManager)
        {
            Canal420AudioManager resolvedAudio = targetAudioManager != null ? targetAudioManager : audioManager;
            if (corridorAutoSputterSuppressDepth == 0
                && eastCorridorLight != null
                && eastCorridorLight.enabled
                && eastCorridorBaseIntensity > 0.02f)
            {
                // Ageing contact in the east arm only. The filament cools during a
                // dip and needs longer to recover. Scripted blackouts still cut instantly.
                bool strained = currentDay == GameDay.Day3 && (day3SafeUnlocked || completedDay3CluesCount >= 2);
                float t = Time.time;
                float contact = Mathf.PerlinNoise(t * (strained ? 5.7f : 2.6f), 2.3f);
                float threshold = strained ? 0.34f : currentDay == GameDay.Day1 ? 0.17f : 0.235f;
                float dip = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(threshold + 0.06f, threshold - 0.07f, contact));
                float voltage = 0.965f + 0.065f * Mathf.PerlinNoise(1.7f, t * 0.69f) - dip * (strained ? 0.76f : 0.44f);
                bool reducedFlashing = SettingsStore.GetReducedFlashing();
                if (reducedFlashing)
                {
                    voltage = Mathf.Max(0.72f, voltage);
                }
                float previous = Mathf.Clamp01(eastCorridorLight.intensity / eastCorridorBaseIntensity);
                float rate = voltage < previous ? 31f : 13f;
                if (reducedFlashing)
                {
                    rate *= 0.35f;
                }
                float response = 1f - Mathf.Exp(-Time.deltaTime * rate);
                float sputter = Mathf.Lerp(previous, voltage, response);
                if (reducedFlashing)
                {
                    sputter = Mathf.Max(0.72f, sputter);
                }
                eastCorridorLight.intensity = eastCorridorBaseIntensity * sputter;
                // Cooling tungsten filament shifts physically warmer during voltage dips (strictly sat <= 0.45).
                float dipCool = Mathf.Clamp01((1f - sputter) * 1.15f);
                eastCorridorLight.color = Color.Lerp(eastCorridorBaseColor, new Color(0.94f, 0.67f, 0.52f), dipCool * 0.62f);
                SyncFixtureEmissive(eastCorridorLight, sputter);
                if (resolvedAudio != null)
                {
                    resolvedAudio.SetCorridorFlickerBuzz(Mathf.Clamp01(sputter));
                }
            }
            else if (corridorAutoSputterSuppressDepth == 0
                     && (eastCorridorLight == null || !eastCorridorLight.enabled || eastCorridorBaseIntensity <= 0.02f))
            {
                if (resolvedAudio != null) resolvedAudio.SetCorridorFlickerBuzz(0f);
            }
        }

        public Light FindSecondaryLight(SecondaryLightRole targetRole)
        {
            if (secondaryMotivatedLights == null || targetRole == SecondaryLightRole.Unknown) return null;
            for (int i = 0; i < secondaryMotivatedLights.Length; i++)
            {
                Light sec = secondaryMotivatedLights[i];
                if (sec != null && GetSecondaryLightRole(sec) == targetRole)
                {
                    return sec;
                }
            }
            return null;
        }

        public Light[] BuildCorridorFlickerLightArray()
        {
            var list = new List<Light>();
            if (westCorridorLight != null) list.Add(westCorridorLight);
            if (centerCorridorLight != null) list.Add(centerCorridorLight);
            if (eastCorridorLight != null) list.Add(eastCorridorLight);
            return list.ToArray();
        }

        public void SetUserBrightnessNormalized(float normalized01, in LightingEvaluationContext ctx)
        {
            userBrightnessNormalized = Mathf.Clamp(normalized01, 0f, GameSettingsUI.MaxBrightness);
            RefreshLightingSettings(ctx);
        }

        public void SetUserBrightnessNormalizedDeferredProbes(float normalized01, in LightingEvaluationContext ctx)
        {
            suppressNextProbeRefresh = true;
            try
            {
                SetUserBrightnessNormalized(normalized01, ctx);
            }
            finally
            {
                suppressNextProbeRefresh = false;
            }
        }

        public void SetBrightShadowsEnabled(bool enabled, in LightingEvaluationContext ctx)
        {
            brightShadowsEnabled = enabled;
            RefreshLightingSettings(ctx);
        }

        public void RefreshLightingSettings(in LightingEvaluationContext ctx)
        {
            // The trap sequence owns the lamps until it hands control to Day 4.
            if (ctx.CurrentDay == GameDay.Day3 && ctx.Day3DoorTrapRoutineActive) return;
            ApplyAtmosphericLightingForDay(ResolveEditableLightingDay(ctx), ctx);
        }

        private GameDay ResolveEditableLightingDay(in LightingEvaluationContext ctx)
        {
            if (Enum.IsDefined(typeof(GameDay), ctx.CurrentDay))
                return ctx.CurrentDay;
            if (Enum.IsDefined(typeof(GameDay), lastAppliedLightingDay))
                return lastAppliedLightingDay;
            if (Enum.IsDefined(typeof(GameDay), ctx.LastAppliedLightingDay))
                return ctx.LastAppliedLightingDay;
            return ctx.StartingDay;
        }

        public void ApplyShadowQualityToInteriorLights(bool enableSoftShadows, int qualityTier = -1)
        {
            softShadowsEnabledByQuality = enableSoftShadows;
            if (qualityTier >= 0)
            {
                currentQualityTierForShadows = Mathf.Clamp(qualityTier, 0, 3);
            }
            bool compactAtlas = currentQualityTierForShadows <= 1;
            LightShadows casterMode = enableSoftShadows ? LightShadows.Soft : LightShadows.Hard;

            if (houseInteriorLights != null)
            {
                for (int i = 0; i < houseInteriorLights.Length; i++)
                {
                    Light l = houseInteriorLights[i];
                    if (l == null) continue;
                    l.shadows = casterMode;
                    ApplyShadowResolutionTierForAtlas(l, compactAtlas);
                }
            }

            if (day3RestoredCircuitLight != null)
            {
                day3RestoredCircuitLight.shadows = casterMode;
                ApplyShadowResolutionTierForAtlas(day3RestoredCircuitLight, compactAtlas);
            }

            if (secondaryMotivatedLights != null)
            {
                for (int i = 0; i < secondaryMotivatedLights.Length; i++)
                {
                    Light sec = secondaryMotivatedLights[i];
                    if (sec == null) continue;
                    sec.shadows = casterMode;
                    ApplyShadowResolutionTierForAtlas(sec, compactAtlas);
                }
            }

            if (architecturalFillLights != null)
            {
                for (int i = 0; i < architecturalFillLights.Length; i++)
                {
                    Light fill = architecturalFillLights[i];
                    if (fill == null) continue;
                    fill.shadows = casterMode;
                    ApplyShadowResolutionTierForAtlas(fill, compactAtlas);
                }
            }

            if (margaretFlashLight != null)
            {
                margaretFlashLight.shadows = casterMode;
                if (Application.isPlaying && margaretFlashLight.TryGetComponent(out UniversalAdditionalLightData mUrp))
                {
                    mUrp.additionalLightsShadowResolutionTier = compactAtlas ? 0 : 1;
                }
            }

            if (tvController != null)
            {
                tvController.SetTvLightShadowMode(casterMode);
                tvController.SetTvLightShadowResolutionTier(compactAtlas ? 1 : 2);
            }

            if (flashlightController != null)
            {
                flashlightController.SetShadowQuality(enableSoftShadows);
                flashlightController.SetShadowResolutionTier(compactAtlas ? 1 : 2);
            }
        }

        private void ApplyShadowResolutionTierForAtlas(Light l, bool compactAtlas)
        {
            if (!Application.isPlaying || l == null) return;
            if (!l.TryGetComponent(out UniversalAdditionalLightData urpLightData)) return;
            if (!baseLightShadowTiers.TryGetValue(l, out int baseTier))
            {
                baseTier = Mathf.Clamp(urpLightData.additionalLightsShadowResolutionTier, 0, 2);
                baseLightShadowTiers[l] = baseTier;
            }
            urpLightData.additionalLightsShadowResolutionTier = compactAtlas ? Mathf.Max(0, baseTier - 1) : baseTier;
        }

        public float GetUserAmbientMultiplier()
        {
            return userBrightnessNormalized < 0.5f
                ? Mathf.Lerp(0.58f, 1.0f, userBrightnessNormalized / 0.5f)
                : Mathf.Lerp(1.0f, 2.42f, (userBrightnessNormalized - 0.5f) / 0.50f);
        }

        public float GetUserLampMultiplier()
        {
            return userBrightnessNormalized < 0.5f
                ? Mathf.Lerp(0.75f, 1.0f, userBrightnessNormalized / 0.5f)
                : Mathf.Lerp(1.0f, 1.70f, (userBrightnessNormalized - 0.5f) / 0.50f);
        }

        private static Color ScaleLinear(Color srgbColor, float linearMultiplier)
        {
            return (srgbColor.linear * Mathf.Max(0f, linearMultiplier)).gamma;
        }

        private void ApplyShadowCornerAmbient(
            Color normalSky, Color normalEquator, Color normalGround,
            Color clearSky, Color clearEquator, Color clearGround,
            float ambMult)
        {
            if (!brightShadowsEnabled)
            {
                RenderSettings.ambientSkyColor = ScaleLinear(normalSky, ambMult);
                RenderSettings.ambientEquatorColor = ScaleLinear(normalEquator, ambMult);
                RenderSettings.ambientGroundColor = ScaleLinear(normalGround, ambMult);
                return;
            }

            float clearScale = userBrightnessNormalized < 0.5f
                ? Mathf.Lerp(0.72f, 1.0f, userBrightnessNormalized / 0.5f)
                : Mathf.Lerp(1.0f, 1.42f, (userBrightnessNormalized - 0.5f) / 0.50f);

            RenderSettings.ambientSkyColor = ScaleLinear(clearSky, clearScale);
            RenderSettings.ambientEquatorColor = ScaleLinear(clearEquator, clearScale);
            RenderSettings.ambientGroundColor = ScaleLinear(clearGround, clearScale);
        }

        public void ApplyAtmosphericLightingForDay(GameDay day, in LightingEvaluationContext ctx)
        {
            if (Enum.IsDefined(typeof(GameDay), day))
            {
                lastAppliedLightingDay = day;
            }
            DisableLegacyHeadlightAndMainLight(player);
            Shader.SetGlobalFloat(TrapBlackout, 0f);
            Shader.SetGlobalFloat(DawnFactor, day == GameDay.Day4_Prelude ? 1f : 0f);

            RenderSettings.skybox = null;
            RenderSettings.sun = null;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
            RenderSettings.reflectionIntensity = brightShadowsEnabled ? 0.52f : 0.28f;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;

            float ambMult = GetUserAmbientMultiplier();
            float lampMult = GetUserLampMultiplier();

            bool day3CircuitActiveForProbes = day == GameDay.Day3 && InventoryState.HasDay3CorridorPower;

            switch (day)
            {
                case GameDay.Day1:
                    ApplyShadowCornerAmbient(
                        DayOneSky,
                        DayOneEquator,
                        DayOneGround,
                        new Color(0.156f, 0.153f, 0.148f),
                        new Color(0.194f, 0.190f, 0.184f),
                        new Color(0.122f, 0.119f, 0.115f),
                        ambMult
                    );
                    RenderSettings.fogColor = DayOneFog;
                    RenderSettings.fogDensity = DayOneFogDensity;

                    ConfigureRoomLamps(
                        day: GameDay.Day1,
                        warmTungstenColor: new Color(1.00f, 0.81f, 0.595f),
                        warmIntensity: 1.34f * lampMult,
                        coolFluorescentColor: new Color(0.84f, 0.935f, 0.955f),
                        coolIntensity: 1.64f * lampMult,
                        eastCorridorIntensity: 0.48f * lampMult,
                        blackoutCorridorCircuit: false,
                        day3SafeUnlocked: ctx.Day3SafeUnlocked
                    );
                    ConfigureSecondaryAndFillLights(GameDay.Day1, ambMult, lampMult, corridorRestored: true, day3SafeUnlocked: ctx.Day3SafeUnlocked);
                    break;

                case GameDay.Day2:
                    ApplyShadowCornerAmbient(
                        new Color(0.039f, 0.052f, 0.059f),
                        new Color(0.049f, 0.058f, 0.057f),
                        new Color(0.024f, 0.024f, 0.024f),
                        new Color(0.146f, 0.144f, 0.142f),
                        new Color(0.182f, 0.180f, 0.177f),
                        new Color(0.114f, 0.112f, 0.110f),
                        ambMult
                    );
                    RenderSettings.fogColor = new Color(0.0085f, 0.0085f, 0.009f);
                    RenderSettings.fogDensity = 0.0054f;

                    ConfigureRoomLamps(
                        day: GameDay.Day2,
                        warmTungstenColor: new Color(0.89f, 0.834f, 0.683f),
                        warmIntensity: DayTwoWarmIntensity * lampMult,
                        coolFluorescentColor: new Color(0.703f, 0.91f, 0.875f),
                        coolIntensity: 1.28f * lampMult,
                        eastCorridorIntensity: 0.36f * lampMult,
                        blackoutCorridorCircuit: false,
                        day3SafeUnlocked: ctx.Day3SafeUnlocked
                    );
                    ConfigureSecondaryAndFillLights(GameDay.Day2, ambMult, lampMult, corridorRestored: true, day3SafeUnlocked: ctx.Day3SafeUnlocked);
                    break;

                case GameDay.Day3:
                    ApplyShadowCornerAmbient(
                        new Color(0.032f, 0.040f, 0.052f),
                        new Color(0.045f, 0.051f, 0.054f),
                        new Color(0.020f, 0.020f, 0.021f),
                        new Color(0.128f, 0.128f, 0.132f),
                        new Color(0.160f, 0.160f, 0.165f),
                        new Color(0.098f, 0.098f, 0.101f),
                        ambMult
                    );
                    RenderSettings.fogColor = new Color(0.0045f, 0.0045f, 0.005f);
                    RenderSettings.fogDensity = 0.0062f;

                    bool circuitActive = day3CircuitActiveForProbes;
                    ConfigureRoomLamps(
                        day: GameDay.Day3,
                        warmTungstenColor: new Color(0.95f, 0.76f, 0.54f),
                        warmIntensity: 0.62f * lampMult,
                        coolFluorescentColor: new Color(0.88f, 0.91f, 0.89f),
                        coolIntensity: 0.76f * lampMult,
                        eastCorridorIntensity: 0.0f,
                        blackoutCorridorCircuit: !circuitActive,
                        day3SafeUnlocked: ctx.Day3SafeUnlocked
                    );
                    ConfigureSecondaryAndFillLights(GameDay.Day3, ambMult, lampMult, corridorRestored: circuitActive, day3SafeUnlocked: ctx.Day3SafeUnlocked);

                    if (circuitActive)
                    {
                        SetDay3CircuitLightsState(true, 1f, ctx.Day3SafeUnlocked, ctx.IsMainMenuShowcaseActive);
                        if (Application.isPlaying && audioManager != null)
                        {
                            audioManager.SetPowerGridState(true);
                        }
                    }
                    if (ctx.DaughtersRoomTrapScale > 0.01f && (ctx.Day3SafeUnlocked || ctx.Day3DoorTrapWaitingForEntry))
                    {
                        RefreshDaughtersRoomTrapLight(ctx.DaughtersRoomTrapScale);
                    }
                    break;

                case GameDay.Day4_Prelude:
                    ApplyShadowCornerAmbient(
                        new Color(0.072f, 0.086f, 0.104f),
                        new Color(0.078f, 0.090f, 0.096f),
                        new Color(0.042f, 0.047f, 0.054f),
                        new Color(0.140f, 0.140f, 0.144f),
                        new Color(0.176f, 0.176f, 0.180f),
                        new Color(0.108f, 0.108f, 0.112f),
                        ambMult
                    );
                    RenderSettings.fogColor = new Color(0.012f, 0.013f, 0.014f);
                    RenderSettings.fogDensity = 0.0048f;

                    ConfigureRoomLamps(
                        day: GameDay.Day4_Prelude,
                        warmTungstenColor: new Color(0.82f, 0.89f, 0.96f),
                        warmIntensity: 1.24f * lampMult,
                        coolFluorescentColor: new Color(0.82f, 0.89f, 0.96f),
                        coolIntensity: 1.24f * lampMult,
                        eastCorridorIntensity: 0.0f,
                        blackoutCorridorCircuit: true,
                        day3SafeUnlocked: ctx.Day3SafeUnlocked
                    );
                    ConfigureSecondaryAndFillLights(GameDay.Day4_Prelude, ambMult, lampMult, corridorRestored: false, day3SafeUnlocked: ctx.Day3SafeUnlocked);
                    break;
            }

            SyncAppliancePowerIndicators(day, blackoutOverride: false);
            if (ctx.IsMainMenuShowcaseActive)
            {
                ApplyMainMenuShowcaseLightingOverlay(lampMult);
            }
            SyncInteriorReflectionProbeIntensities(day, day3CircuitActiveForProbes, blackoutOverride: false, ctx.Day3SafeUnlocked, ctx.IsMainMenuShowcaseActive);
            ApplyShadowQualityToInteriorLights(softShadowsEnabledByQuality);
            if (Application.isPlaying && !suppressNextProbeRefresh)
            {
                RefreshInteriorReflectionProbes();
            }
        }

        internal void ApplyMainMenuShowcaseLightingOverlay(float lampMult)
        {
            // Cinematic late-night chiaroscuro: low overhead fill so the cold phosphor cyan CRT TV on the right
            // and the warm amber corner floor lamp on the left sculpt dramatic contrast across the living room.
            if (houseInteriorLights != null)
            {
                for (int i = 0; i < houseInteriorLights.Length; i++)
                {
                    Light l = houseInteriorLights[i];
                    if (l == null) continue;
                    RoomLightRole role = GetRoomLightRole(l);
                    if (role == RoomLightRole.Sala)
                    {
                        l.enabled = true;
                        l.color = new Color(0.95f, 0.76f, 0.54f);
                        l.intensity = 0.15f * lampMult;
                        SyncLampFixtureVisual(l, true, l.color, ComputeCeilingEmissionWeight(l.intensity));
                    }
                    else if (role == RoomLightRole.Cozinha ||
                             role == RoomLightRole.CorredorOeste ||
                             role == RoomLightRole.CorredorCentro ||
                             role == RoomLightRole.CorredorLeste)
                    {
                        l.enabled = true;
                        l.intensity = 0.10f * lampMult;
                        SyncLampFixtureVisual(l, true, l.color, ComputeCeilingEmissionWeight(l.intensity));
                    }
                }
            }

            // With the kitchen in standby there is no visible bounce at the arch.
            SyncKitchenSpill(0f);
            Light floorLamp = FindSecondaryLight(SecondaryLightRole.LuminariaColunaSala);
            if (floorLamp != null)
            {
                floorLamp.enabled = true;
                floorLamp.color = new Color(1.00f, 0.76f, 0.56f);
                floorLamp.intensity = 0.58f * lampMult;
                SyncSecondaryFixtureVisual(floorLamp, true, floorLamp.color, 0.92f);
            }
        }

        private void ConfigureRoomLamps(
            GameDay day,
            Color warmTungstenColor,
            float warmIntensity,
            Color coolFluorescentColor,
            float coolIntensity,
            float eastCorridorIntensity,
            bool blackoutCorridorCircuit,
            bool day3SafeUnlocked)
        {
            eastCorridorBaseIntensity = eastCorridorIntensity;
            if (houseInteriorLights == null) return;

            for (int i = 0; i < houseInteriorLights.Length; i++)
            {
                Light l = houseInteriorLights[i];
                if (l == null) continue;

                RoomLightRole role = GetRoomLightRole(l);
                if (day == GameDay.Day4_Prelude)
                {
                    bool isDaughtersLamp = role == RoomLightRole.QuartoFilhas;
                    l.enabled = isDaughtersLamp;
                    l.color = new Color(0.82f, 0.89f, 0.96f);
                    l.intensity = isDaughtersLamp ? warmIntensity : 0f;
                    SyncLampFixtureVisual(l, isDaughtersLamp && l.intensity > 0.02f, l.color, isDaughtersLamp ? ComputeCeilingEmissionWeight(l.intensity) : 0f);
                    continue;
                }

                // True total blackout at Day 3 start until circuit breaker is restored
                if (day == GameDay.Day3 && blackoutCorridorCircuit)
                {
                    l.enabled = false;
                    l.intensity = 0f;
                    SyncLampFixtureVisual(l, false, Color.black, 0f);
                    continue;
                }

                if ((blackoutCorridorCircuit || day == GameDay.Day3) &&
                    (role == RoomLightRole.Sala || role == RoomLightRole.QuartoFilhas))
                {
                    l.enabled = false;
                    l.intensity = 0f;
                    SyncLampFixtureVisual(l, false, Color.black, 0f);
                    continue;
                }

                if (blackoutCorridorCircuit &&
                    (role == RoomLightRole.CorredorOeste ||
                     role == RoomLightRole.CorredorCentro ||
                     role == RoomLightRole.CorredorLeste ||
                     role == RoomLightRole.Escritorio))
                {
                    l.enabled = false;
                    l.intensity = 0f;
                    SyncLampFixtureVisual(l, false, Color.black, 0f);
                    continue;
                }

                l.enabled = true;
                switch (role)
                {
                    case RoomLightRole.CorredorLeste:
                        eastCorridorBaseColor = day == GameDay.Day2
                            ? new Color(0.90f, 0.76f, 0.59f)
                            : new Color(0.94f, 0.75f, 0.535f);
                        l.color = eastCorridorBaseColor;
                        l.intensity = eastCorridorIntensity;
                        SyncLampFixtureVisual(l, eastCorridorIntensity > 0.02f, l.color, ComputeCeilingEmissionWeight(l.intensity));
                        break;

                    case RoomLightRole.Banheiro:
                        l.enabled = true;
                        l.color = new Color(0.79f, 0.906f, 0.98f);
                        if (day == GameDay.Day3)
                        {
                            l.intensity = day3SafeUnlocked ? coolIntensity * 0.22f : coolIntensity * 0.44f;
                        }
                        else
                        {
                            // Restrained ceiling fill so the vanity sconce over the mirror anchors the damp bathroom.
                            l.intensity = coolIntensity * 0.72f;
                        }
                        SyncLampFixtureVisual(l, l.intensity > 0.02f, l.color, ComputeCeilingEmissionWeight(l.intensity));
                        break;

                    case RoomLightRole.Cozinha:
                        l.enabled = true;
                        l.color = coolFluorescentColor;
                        l.intensity = (day == GameDay.Day3 && day3SafeUnlocked)
                            ? coolIntensity * 0.28f
                            : coolIntensity;
                        SyncLampFixtureVisual(l, l.intensity > 0.02f, l.color, ComputeCeilingEmissionWeight(l.intensity));
                        break;

                    case RoomLightRole.QuartoCian:
                        // Subdued, slightly desaturated overhead so deep corner shadows frame Margaret's warm amber bedside vigil.
                        l.enabled = true;
                        if (day == GameDay.Day1)
                        {
                            l.color = Color.Lerp(warmTungstenColor, new Color(0.94f, 0.89f, 0.80f), 0.24f);
                            l.intensity = warmIntensity * 0.64f;
                        }
                        else if (day == GameDay.Day2)
                        {
                            l.color = Color.Lerp(warmTungstenColor, new Color(0.84f, 0.88f, 0.88f), 0.22f);
                            l.intensity = warmIntensity * 0.56f;
                        }
                        else if (day == GameDay.Day3)
                        {
                            l.color = warmTungstenColor;
                            l.intensity = day3SafeUnlocked ? warmIntensity * 0.22f : warmIntensity * 0.34f;
                        }
                        else
                        {
                            l.color = warmTungstenColor;
                            l.intensity = warmIntensity * 0.64f;
                        }
                        SyncLampFixtureVisual(l, l.intensity > 0.02f, l.color, ComputeCeilingEmissionWeight(l.intensity));
                        break;

                    case RoomLightRole.Escritorio:
                        l.color = new Color(0.84f, 0.93f, 0.97f);
                        // Cool overhead stays subdued so the green banker lamp carves an intimate warm desk island.
                        l.intensity = day == GameDay.Day1 ? coolIntensity * 0.70f : coolIntensity * 0.64f;
                        SyncLampFixtureVisual(l, l.intensity > 0.02f, l.color, ComputeCeilingEmissionWeight(l.intensity));
                        break;

                    case RoomLightRole.Sala:
                        l.color = warmTungstenColor;
                        l.intensity = warmIntensity * (day == GameDay.Day2 ? DayTwoLivingLoad : 0.76f);
                        SyncLampFixtureVisual(l, l.intensity > 0.02f, l.color, ComputeCeilingEmissionWeight(l.intensity));
                        break;

                    case RoomLightRole.CorredorOeste:
                    case RoomLightRole.CorredorCentro:
                        bool west = role == RoomLightRole.CorredorOeste;
                        float load = day == GameDay.Day2 ? (west ? 0.60f : 0.48f) : (west ? 0.68f : 0.56f);
                        l.color = west
                            ? (day == GameDay.Day2
                                ? Color.Lerp(warmTungstenColor, new Color(0.85f, 0.87f, 0.85f), 0.14f)
                                : Color.Lerp(warmTungstenColor, new Color(0.95f, 0.86f, 0.72f), 0.16f))
                            : Color.Lerp(warmTungstenColor, new Color(0.98f, 0.90f, 0.78f), 0.42f);
                        l.intensity = warmIntensity * load;
                        SyncLampFixtureVisual(l, l.intensity > 0.02f, l.color, ComputeCeilingEmissionWeight(l.intensity));
                        break;

                    default:
                        l.color = warmTungstenColor;
                        l.intensity = warmIntensity;
                        SyncLampFixtureVisual(l, l.intensity > 0.02f, l.color, ComputeCeilingEmissionWeight(l.intensity));
                        break;
                }
            }
        }

        // One source of reflected colour, including restores, settings changes and the safe sequence.
        public void SyncKitchenSpill(float flux)
        {
            if (architecturalFillLights == null) return;
            if (kitchenLight == null) CacheRoomLights();
            Light kitchen = kitchenLight;
            bool lit = kitchen != null && kitchen.enabled && kitchen.intensity > 0f && flux > 0f;
            foreach (Light spill in architecturalFillLights)
            {
                if (spill == null) continue;
                if (kitchen != null) spill.color = kitchen.color;
                spill.intensity = lit ? flux : 0f;
                spill.enabled = lit;
            }
        }

        public void SetBroadcastCeilingDip(GameDay currentDay, bool isTransitioning, float progress)
        {
            if (currentDay != GameDay.Day2 || isTransitioning) return;
            if (livingRoomLight == null) CacheRoomLights();
            Light ceiling = livingRoomLight;
            if (ceiling == null || !ceiling.enabled) return;
            float load = Mathf.SmoothStep(DayTwoWarmIntensity * DayTwoLivingLoad, 0.18f, progress);
            ceiling.intensity = load * GetUserLampMultiplier();
            SyncLampFixtureVisual(ceiling, true, ceiling.color, ComputeCeilingEmissionWeight(ceiling.intensity));
        }

        private void ConfigureSecondaryAndFillLights(GameDay day, float ambMult, float lampMult, bool corridorRestored, bool day3SafeUnlocked)
        {
            if (day3RestoredCircuitLight != null)
            {
                bool deskLampLit = (day == GameDay.Day1) || (day == GameDay.Day3 && corridorRestored);
                day3RestoredCircuitLight.enabled = deskLampLit;
                day3RestoredCircuitLight.color = new Color(1.00f, 0.815f, 0.595f);
                day3RestoredCircuitLight.intensity = deskLampLit
                    ? (day == GameDay.Day1 ? DeskPower : day3SafeUnlocked ? 0.42f : RestoredDeskPower) * lampMult
                    : 0f;
                SyncBankerLampVisual(day3RestoredCircuitLight, deskLampLit, day == GameDay.Day1 ? 0.68f : (day3SafeUnlocked ? 0.38f : 0.92f));
            }

            if (secondaryMotivatedLights != null)
            {
                for (int i = 0; i < secondaryMotivatedLights.Length; i++)
                {
                    Light sec = secondaryMotivatedLights[i];
                    if (sec == null) continue;
                    SecondaryLightRole secRole = GetSecondaryLightRole(sec);

                    if (secRole == SecondaryLightRole.AbajurMargaret)
                    {
                        bool on = day == GameDay.Day1 || day == GameDay.Day2 || (day == GameDay.Day3 && corridorRestored);
                        float baseVal = day == GameDay.Day1 ? 0.62f : (day == GameDay.Day2 ? 0.44f : (day3SafeUnlocked ? 0.26f : 0.68f));
                        sec.enabled = on;
                        sec.color = MargaretLampTint;
                        sec.intensity = on ? baseVal * lampMult : 0f;
                        SyncSecondaryFixtureVisual(sec, on, sec.color, on ? (day == GameDay.Day3 && day3SafeUnlocked ? 0.30f : 0.90f) : 0f);
                    }
                    else if (secRole == SecondaryLightRole.LuminariaColunaSala)
                    {
                        bool on = day == GameDay.Day1 || day == GameDay.Day2;
                        float baseVal = day == GameDay.Day1 ? 0.54f : 0.40f;
                        sec.enabled = on;
                        sec.color = new Color(1.00f, 0.795f, 0.57f);
                        sec.intensity = on ? baseVal * lampMult : 0f;
                        SyncSecondaryFixtureVisual(sec, on, sec.color, on ? 0.85f : 0f);
                    }
                    else if (secRole == SecondaryLightRole.ArandelaBanheiro)
                    {
                        bool on = day == GameDay.Day1 || day == GameDay.Day2 || (day == GameDay.Day3 && corridorRestored);
                        float baseVal = day == GameDay.Day1 ? 0.96f : (day == GameDay.Day2 ? 0.88f : (day3SafeUnlocked ? 0.24f : 0.78f));
                        sec.enabled = on;
                        sec.color = new Color(0.92f, 0.94f, 0.96f);
                        sec.intensity = on ? baseVal * lampMult : 0f;
                        SyncSecondaryFixtureVisual(sec, on, sec.color, on ? (day == GameDay.Day3 && day3SafeUnlocked ? 0.28f : 0.80f) : 0f);
                    }
                    else
                    {
                        sec.enabled = false;
                        sec.intensity = 0f;
                        SyncSecondaryFixtureVisual(sec, false, Color.black, 0f);
                    }
                }
            }

            float spill = day switch
            {
                GameDay.Day1 => DayOneSpill,
                GameDay.Day2 => 0.11f,
                GameDay.Day3 when corridorRestored => day3SafeUnlocked ? 0.09f : 0.10f,
                _ => 0f
            };
            SyncKitchenSpill(spill * ambMult);
        }

        public void SetDay3CircuitLightsState(bool enabledState, float intensityScale, bool day3SafeUnlocked, bool isMainMenuShowcaseActive = false)
        {
            float lampMult = GetUserLampMultiplier();
            float ambMult = GetUserAmbientMultiplier();
            bool on = enabledState && intensityScale > 0.01f;
            float warmIntensity = 0.62f * lampMult;
            float coolIntensity = 0.76f * lampMult;

            if (houseInteriorLights != null)
            {
                for (int i = 0; i < houseInteriorLights.Length; i++)
                {
                    Light l = houseInteriorLights[i];
                    if (l == null) continue;
                    switch (GetRoomLightRole(l))
                    {
                        case RoomLightRole.CorredorOeste:
                            l.enabled = on;
                            l.color = new Color(0.95f, 0.76f, 0.54f);
                            l.intensity = on ? (day3SafeUnlocked ? 0.18f : 0.48f) * intensityScale * lampMult : 0f;
                            SyncLampFixtureVisual(l, on, l.color, ComputeCeilingEmissionWeight(l.intensity));
                            break;

                        case RoomLightRole.CorredorCentro:
                            float siegeScale = day3SafeUnlocked ? 0.42f : 1.0f;
                            l.enabled = on;
                            l.color = Color.Lerp(new Color(0.95f, 0.76f, 0.54f), new Color(0.98f, 0.90f, 0.78f), 0.44f);
                            l.intensity = on ? 0.56f * intensityScale * siegeScale * lampMult : 0f;
                            SyncLampFixtureVisual(l, on, l.color, ComputeCeilingEmissionWeight(l.intensity));
                            break;

                        case RoomLightRole.CorredorLeste:
                            l.enabled = on;
                            eastCorridorBaseColor = new Color(0.92f, 0.72f, 0.52f);
                            l.color = eastCorridorBaseColor;
                            eastCorridorBaseIntensity = on ? (0.46f * intensityScale * lampMult) : 0f;
                            l.intensity = eastCorridorBaseIntensity;
                            SyncLampFixtureVisual(l, on, l.color, ComputeCeilingEmissionWeight(l.intensity));
                            break;

                        case RoomLightRole.Escritorio:
                            l.enabled = on;
                            l.color = new Color(0.90f, 0.92f, 0.91f);
                            l.intensity = on ? (day3SafeUnlocked ? 0.14f : 0.34f) * intensityScale * lampMult : 0f;
                            SyncLampFixtureVisual(l, on, l.color, ComputeCeilingEmissionWeight(l.intensity));
                            break;

                        case RoomLightRole.Cozinha:
                            l.enabled = on;
                            l.color = new Color(0.88f, 0.91f, 0.89f);
                            l.intensity = on ? (day3SafeUnlocked ? coolIntensity * 0.28f : coolIntensity) * intensityScale : 0f;
                            SyncLampFixtureVisual(l, on, l.color, ComputeCeilingEmissionWeight(l.intensity));
                            break;

                        case RoomLightRole.Banheiro:
                            l.enabled = on;
                            l.color = new Color(0.79f, 0.906f, 0.98f);
                            l.intensity = on ? (day3SafeUnlocked ? coolIntensity * 0.22f : coolIntensity * 0.44f) * intensityScale : 0f;
                            SyncLampFixtureVisual(l, on, l.color, ComputeCeilingEmissionWeight(l.intensity));
                            break;

                        case RoomLightRole.QuartoCian:
                            l.enabled = on;
                            l.color = new Color(0.95f, 0.76f, 0.54f);
                            l.intensity = on ? (day3SafeUnlocked ? warmIntensity * 0.22f : warmIntensity * 0.34f) * intensityScale : 0f;
                            SyncLampFixtureVisual(l, on, l.color, ComputeCeilingEmissionWeight(l.intensity));
                            break;
                    }
                }
            }

            if (day3RestoredCircuitLight != null)
            {
                day3RestoredCircuitLight.enabled = on;
                day3RestoredCircuitLight.color = new Color(1.00f, 0.815f, 0.595f);
                day3RestoredCircuitLight.intensity = on ? (day3SafeUnlocked ? 0.42f : RestoredDeskPower) * intensityScale * lampMult : 0f;
                SyncBankerLampVisual(day3RestoredCircuitLight, on, Mathf.Clamp01(intensityScale * (day3SafeUnlocked ? 0.38f : 0.92f)));
            }

            if (secondaryMotivatedLights != null)
            {
                for (int i = 0; i < secondaryMotivatedLights.Length; i++)
                {
                    Light sec = secondaryMotivatedLights[i];
                    if (sec == null) continue;
                    SecondaryLightRole secRole = GetSecondaryLightRole(sec);
                    if (secRole == SecondaryLightRole.AbajurMargaret)
                    {
                        sec.enabled = on;
                        sec.color = MargaretLampTint;
                        sec.intensity = on ? (day3SafeUnlocked ? 0.26f : 0.68f) * intensityScale * lampMult : 0f;
                        SyncSecondaryFixtureVisual(sec, on, sec.color, on ? (day3SafeUnlocked ? 0.30f : 0.90f) * intensityScale : 0f);
                    }
                    else if (secRole == SecondaryLightRole.ArandelaBanheiro)
                    {
                        sec.enabled = on;
                        sec.color = new Color(0.92f, 0.94f, 0.96f);
                        sec.intensity = on ? (day3SafeUnlocked ? 0.24f : 0.78f) * intensityScale * lampMult : 0f;
                        SyncSecondaryFixtureVisual(sec, on, sec.color, on ? (day3SafeUnlocked ? 0.28f : 0.80f) * intensityScale : 0f);
                    }
                }
            }

            SyncKitchenSpill(on ? (day3SafeUnlocked ? 0.09f : 0.10f) * intensityScale * ambMult : 0f);
            SyncInteriorReflectionProbeIntensities(GameDay.Day3, circuitActive: on, blackoutOverride: false, day3SafeUnlocked: day3SafeUnlocked, isMainMenuShowcaseActive: isMainMenuShowcaseActive);
        }

        public IEnumerator RunDay3CorridorCircuitRestoreRoutine(
            Func<bool> shouldAbort,
            Func<bool> isDay3SafeUnlocked,
            Func<bool> isMainMenuShowcase,
            Action onStep1ArmWatchers,
            Action onComplete)
        {
            if (day3RestoredCircuitLight != null)
                day3RestoredCircuitLight.enabled = true;

            Vector3 buzzPos = westCorridorLight != null
                ? westCorridorLight.transform.position
                : (eastCorridorLight != null ? eastCorridorLight.transform.position : new Vector3(-0.42f, 2.55f, 1.28f));

            for (int step = 0; step < 3; step++)
            {
                if (shouldAbort != null && shouldAbort())
                {
                    onComplete?.Invoke();
                    yield break;
                }

                bool on = (step % 2 == 0);
                SetDay3CircuitLightsState(on, on ? 0.55f : 0f, isDay3SafeUnlocked != null && isDay3SafeUnlocked(), isMainMenuShowcase != null && isMainMenuShowcase());
                if (step == 0 && audioManager != null)
                    audioManager.SetPowerGridState(true);
                if (step == 1)
                    onStep1ArmWatchers?.Invoke();
                if (on && audioManager != null)
                    audioManager.PlayFoley3D(FoleySoundId.BulbFlickerBuzz, buzzPos, 0.75f);
                yield return NarrativeTime.Wait(0.11f);
            }

            if (shouldAbort == null || !shouldAbort())
            {
                SetDay3CircuitLightsState(true, 1f, isDay3SafeUnlocked != null && isDay3SafeUnlocked(), isMainMenuShowcase != null && isMainMenuShowcase());
                RefreshInteriorReflectionProbes();
            }
            onComplete?.Invoke();
        }

        public IEnumerator RunDay3SafeUnlockedSiegeRoutine(
            Func<bool> shouldAbort,
            DoorInteractable officeDoor,
            bool isMainMenuShowcase,
            Action onComplete)
        {
            yield return NarrativeTime.Wait(0.75f);
            if (shouldAbort != null && shouldAbort())
            {
                onComplete?.Invoke();
                yield break;
            }

            ApplyDay3SiegeStep1();
            if (audioManager != null)
                audioManager.PlayFoley3DPanned(FoleySoundId.LightSwitchClick, new Vector3(-4.20f, 1.40f, 1.28f), 0.85f, 1.0f, 18f, 0.90f);

            yield return NarrativeTime.Wait(0.55f);
            if (shouldAbort != null && shouldAbort())
            {
                onComplete?.Invoke();
                yield break;
            }

            ApplyDay3SiegeStep2();
            if (officeDoor != null && officeDoor.IsOpen)
                officeDoor.SetDoorOpen(false, playSound: true);

            SetDay3CircuitLightsState(true, 1f, day3SafeUnlocked: true, isMainMenuShowcaseActive: isMainMenuShowcase);
            if (audioManager != null)
                audioManager.PlayFoley3DPanned(FoleySoundId.PowerCutDown, new Vector3(2.00f, 1.80f, 0.46f), 0.82f, 1.2f, 18f, 0.92f);

            RefreshInteriorReflectionProbes();
            onComplete?.Invoke();
        }

        public void ApplyDay3SiegeStep1()
        {
            float lampMult = GetUserLampMultiplier();
            float ambMult = GetUserAmbientMultiplier();
            float coolIntensity = 0.76f * lampMult;

            if (houseInteriorLights != null)
            {
                for (int i = 0; i < houseInteriorLights.Length; i++)
                {
                    Light l = houseInteriorLights[i];
                    if (l == null) continue;
                    RoomLightRole role = GetRoomLightRole(l);
                    if (role == RoomLightRole.Cozinha)
                    {
                        l.enabled = true;
                        l.intensity = coolIntensity * 0.28f;
                        SyncLampFixtureVisual(l, true, l.color, ComputeCeilingEmissionWeight(l.intensity));
                    }
                    else if (role == RoomLightRole.Banheiro)
                    {
                        l.enabled = true;
                        l.intensity = coolIntensity * 0.22f;
                        SyncLampFixtureVisual(l, true, l.color, ComputeCeilingEmissionWeight(l.intensity));
                    }
                }
            }

            Light bathSconce = FindSecondaryLight(SecondaryLightRole.ArandelaBanheiro);
            if (bathSconce != null)
            {
                bathSconce.enabled = true;
                bathSconce.intensity = 0.24f * lampMult;
                SyncSecondaryFixtureVisual(bathSconce, true, bathSconce.color, 0.28f);
            }

            SyncKitchenSpill(0.09f * ambMult);
        }

        public void ApplyDay3SiegeStep2()
        {
            float lampMult = GetUserLampMultiplier();
            float warmIntensity = 0.62f * lampMult;

            if (houseInteriorLights != null)
            {
                for (int i = 0; i < houseInteriorLights.Length; i++)
                {
                    Light l = houseInteriorLights[i];
                    if (l == null) continue;
                    if (GetRoomLightRole(l) == RoomLightRole.QuartoCian)
                    {
                        l.enabled = true;
                        l.intensity = warmIntensity * 0.22f;
                        SyncLampFixtureVisual(l, true, l.color, ComputeCeilingEmissionWeight(l.intensity));
                    }
                }
            }

            Light abajur = FindSecondaryLight(SecondaryLightRole.AbajurMargaret);
            if (abajur != null)
            {
                abajur.enabled = true;
                abajur.intensity = 0.26f * lampMult;
                SyncSecondaryFixtureVisual(abajur, true, abajur.color, 0.30f);
            }
        }

        public void ApplyDay3DoorTrapRetreatDim()
        {
            float lampMult = GetUserLampMultiplier();
            if (centerCorridorLight != null)
            {
                centerCorridorLight.enabled = true;
                centerCorridorLight.intensity = 0.14f * lampMult;
                SyncLampFixtureVisual(centerCorridorLight, true, centerCorridorLight.color, ComputeCeilingEmissionWeight(centerCorridorLight.intensity));
            }
            if (westCorridorLight != null)
            {
                westCorridorLight.enabled = true;
                westCorridorLight.intensity = 0.12f * lampMult;
                SyncLampFixtureVisual(westCorridorLight, true, westCorridorLight.color, ComputeCeilingEmissionWeight(westCorridorLight.intensity));
            }
        }

        public void DimEastCorridorForDoorTrap()
        {
            if (eastCorridorLight != null && eastCorridorLight.enabled)
            {
                eastCorridorBaseIntensity = 0.22f * GetUserLampMultiplier();
                eastCorridorLight.intensity = eastCorridorBaseIntensity;
            }
        }

        public void RefreshDaughtersRoomTrapLight(float daughtersRoomTrapScale)
        {
            if (daughtersRoomLight == null)
            {
                CacheRoomLights();
            }

            if (daughtersRoomLight != null)
            {
                bool active = daughtersRoomTrapScale > 0.01f;
                Color trapColor = new Color(0.68f, 0.80f, 0.95f);
                daughtersRoomLight.enabled = active;
                daughtersRoomLight.color = trapColor;
                daughtersRoomLight.intensity = active ? (0.32f * daughtersRoomTrapScale * GetUserLampMultiplier()) : 0f;
                SyncLampFixtureVisual(daughtersRoomLight, active, trapColor, ComputeCeilingEmissionWeight(daughtersRoomLight.intensity));
            }
        }

        private static int InteriorCell(Vector3 p)
        {
            for (int i = 0; i < RoomBounds.Length; ++i)
            {
                Vector4 r = RoomBounds[i];
                if (p.x >= r.x && p.z >= r.y && p.x <= r.z && p.z <= r.w) return i;
            }
            return -1;
        }

        public static string InteriorRoom(Vector3 p)
        {
            int cell = InteriorCell(p);
            return cell < 0 ? null : RoomNames[cell];
        }

        // URP rendering layer 4 marks a diffuse return. Layers 1..3 encode its cell.
        // Leave layer 0 clear so regular URP Lit surfaces never receive an unbounded point light.
        public static uint CeilingReturnMask(Vector3 p)
        {
            int cell = InteriorCell(p);
            if (cell < 0) throw new ArgumentOutOfRangeException(nameof(p), p, "Plafon fora da residência.");
            return 16u | ((uint)cell << 1);
        }

#if UNITY_EDITOR
        [UnityEditor.InitializeOnLoadMethod]
#endif
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        internal static void UploadRoomBounds()
        {
            Shader.SetGlobalVectorArray("_CanalRoomBounds", RoomBounds);
            Shader.SetGlobalVectorArray("_CanalPortalBounds", PortalBounds);
            Shader.SetGlobalVectorArray("_CanalPortalMeta", PortalMeta);
            Shader.SetGlobalFloat("_CanalPortalCount", ActivePortalCount);
            Shader.SetGlobalFloat(DawnFactor, 0f);
        }

        // Default + a ceiling tag. Tile scatters a cooler return than wood.
        public static uint CeilingSourceMask(Vector3 p)
        {
            bool tile = InteriorRoom(p) is "Banheiro" or "Copa";
            return 1u | (1u << 5) | (tile ? (1u << 6) : 0u);
        }

        public static float ComputeCeilingEmissionWeight(float lightIntensity)
        {
            if (lightIntensity <= 0.01f) return 0f;
            return Mathf.Pow(Mathf.Clamp(lightIntensity / 1.65f, 0f, 1.20f), 0.52f);
        }

        public void SyncInteriorReflectionProbeIntensities(
            GameDay day,
            bool circuitActive,
            bool blackoutOverride,
            bool day3SafeUnlocked,
            bool isMainMenuShowcaseActive)
        {
            float baseInt;
            if (blackoutOverride)
            {
                baseInt = AfterCutProbeIntensity;
            }
            else
            {
                switch (day)
                {
                    case GameDay.Day1:
                        baseInt = isMainMenuShowcaseActive ? 0.56f : DayOneProbeIntensity;
                        break;
                    case GameDay.Day2:
                        baseInt = 0.64f;
                        break;
                    case GameDay.Day3:
                        baseInt = !circuitActive ? 0.36f : (day3SafeUnlocked ? 0.42f : 0.56f);
                        break;
                    case GameDay.Day4_Prelude:
                        baseInt = 0.70f;
                        break;
                    default:
                        baseInt = 0.72f;
                        break;
                }
                if (brightShadowsEnabled)
                {
                    baseInt = Mathf.Min(0.96f, baseInt + 0.18f);
                }
            }

            SetProbeFlux(baseInt);
        }

        public void SetProbeFlux(float baseInt)
        {
            // The CRT also reads this value. Its delayed reset must respect a power cut.
            currentReflectionProbeBaseIntensity = baseInt;
            if (interiorReflectionProbes == null) return;
            for (int i = 0; i < interiorReflectionProbes.Length; i++)
            {
                ReflectionProbe probe = interiorReflectionProbes[i];
                if (probe == null) continue;
                probe.intensity = baseInt;
                probe.shadowDistance = ProbeShadowDistance;
            }
        }

        public static void SyncBankerLampVisual(Light deskLight, bool isLit, float emissionWeight)
        {
            if (deskLight == null || deskLight.transform.parent == null) return;
            Transform desk = deskLight.transform.parent;

            Transform onState = desk.Find("Estado_Ligado_Luminaria");
            Transform offState = desk.Find("Estado_Desligado_Luminaria");
            if (onState != null) onState.gameObject.SetActive(isLit);
            if (offState != null) offState.gameObject.SetActive(!isLit);

            if (isLit && onState != null)
            {
                float drive = emissionWeight <= 0.001f ? 0f
                    : (deskLight.intensity > 0.01f
                        ? Mathf.Pow(Mathf.Clamp(deskLight.intensity / RestoredDeskPower, 0f, 1.15f), 0.52f)
                        : Mathf.Clamp01(emissionWeight));
                // Linear HDR radiance calibrated to URP Bloom threshold 1.28 gamma (1.76 linear / 0.88 knee):
                // emerald cased glass stays richly translucent below bloom while underside diffuser holds soft halation.
                ApplyEmissiveBlock(onState.Find("Luminaria_Cupula"), true, new Color(0.18f, 0.68f, 0.28f), drive * 1.85f, new Color(0.14f, 0.44f, 0.20f, 1f));
                ApplyEmissiveBlock(onState.Find("Luminaria_Vidro_Verde"), true, new Color(1.00f, 0.90f, 0.68f), drive * 2.15f, new Color(0.92f, 0.88f, 0.76f, 1f));
                ApplyEmissiveBlock(onState.Find("Bulbo_Luminaria_Escritorio"), true, new Color(1.00f, 0.92f, 0.72f), drive * 2.80f, new Color(1.00f, 0.95f, 0.84f, 1f));
            }
        }

        public static void SyncSecondaryFixtureVisual(Light sec, bool isLit, Color glowTint, float emissionWeight)
        {
            if (sec == null || sec.transform.parent == null) return;
            Transform parent = sec.transform.parent;

            Transform onState = parent.Find("Estado_Ligado");
            Transform offState = parent.Find("Estado_Desligado");
            if (onState != null) onState.gameObject.SetActive(isLit);
            if (offState != null) offState.gameObject.SetActive(!isLit);

            if (!isLit || onState == null) return;

            // Couple linear HDR glass/cloth radiance directly to actual Light intensity so linen shades
            // glow richly without wall/cloth bloom blowout while vanity glass and exposed bulbs carry crisp halation.
            bool isPointShade = sec.type == LightType.Point;
            float refFlux = isPointShade ? 0.58f : 1.00f;
            float drive = emissionWeight <= 0.001f ? 0f
                : (sec.intensity > 0.01f
                    ? Mathf.Pow(Mathf.Clamp(sec.intensity / refFlux, 0f, 1.15f), 0.52f)
                    : Mathf.Clamp01(emissionWeight));

            for (int i = 0; i < onState.childCount; i++)
            {
                Transform child = onState.GetChild(i);
                string cn = child.name;
                if (cn.Contains("Bulbo_") || cn.Contains("Tubo_"))
                {
                    ApplyEmissiveBlock(child, true, glowTint, drive * (isPointShade ? 2.60f : 2.75f), new Color(1.00f, 0.95f, 0.86f, 1f));
                }
                else
                {
                    float shadeGain = isPointShade ? 1.40f : 2.35f;
                    ApplyEmissiveBlock(child, true, glowTint, drive * shadeGain, new Color(0.92f, 0.89f, 0.82f, 1f));
                }
            }
        }

        // Use world bounds so static batching cannot change the optical centre.
        private static void SetDiffuserBounds(Renderer fixture, Material mat, MaterialPropertyBlock preview)
        {
            if (mat == null || !mat.HasProperty(DiffuserMode) || mat.GetFloat(DiffuserMode) < 0.5f) return;
            Bounds bounds = fixture.bounds;
            Vector3 e = bounds.extents;
            var inv = new Vector4(1f / Mathf.Max(e.x, 0.001f), 1f / Mathf.Max(e.y, 0.001f), 1f / Mathf.Max(e.z, 0.001f), 0f);
            if (preview != null)
            {
                preview.SetVector(DiffuserCenter, bounds.center);
                preview.SetVector(DiffuserScale, inv);
                return;
            }
            mat.SetVector(DiffuserCenter, bounds.center);
            mat.SetVector(DiffuserScale, inv);
        }

        internal static void SetFixtureColors(Renderer fixture, Color surface, Color emission)
        {
            if (fixture == null) return;
            // Always upload HDR _EmissionColor via SetVector as raw linear RGB so EditMode (MaterialPropertyBlock)
            // and PlayMode (Material) deliver 100% identical radiance without SetColor gamma/clamping divergence.
            Vector4 linearEmission = new Vector4(emission.r, emission.g, emission.b, 1f);
            if (!Application.isPlaying || Instance == null)
            {
                // Non-persistent light preview. Never dirty the material asset in the editor.
                sharedEmissiveBlock ??= new MaterialPropertyBlock();
                fixture.GetPropertyBlock(sharedEmissiveBlock);
                SetDiffuserBounds(fixture, fixture.sharedMaterial, sharedEmissiveBlock);
                sharedEmissiveBlock.SetColor(PropBaseColor, surface);
                sharedEmissiveBlock.SetColor(PropColor, surface);
                sharedEmissiveBlock.SetVector(PropEmissionColor, linearEmission);
                fixture.SetPropertyBlock(sharedEmissiveBlock);
                return;
            }

            var cache = Instance.fixtureMaterials;
            if (!cache.TryGetValue(fixture, out var materials))
            {
                Material source = fixture.sharedMaterial;
                if (source == null) return;
                var live = new Material(source) { hideFlags = HideFlags.DontSave };
                if (live.HasProperty(PropEmissionColor)) live.EnableKeyword("_EMISSION");
                SetDiffuserBounds(fixture, live, null);
                cache.Add(fixture, materials = (source, live));
                fixture.SetPropertyBlock(null);
                fixture.sharedMaterial = live;
            }
            // A haunting can temporarily take ownership of the answering machine LED.
            // Update its normal state in the background without replacing the override.
            Material mat = materials.live;
            if (mat.HasProperty(PropBaseColor)) mat.SetColor(PropBaseColor, surface);
            else if (mat.HasProperty(PropColor)) mat.SetColor(PropColor, surface);
            if (mat.HasProperty(PropEmissionColor)) mat.SetVector(PropEmissionColor, linearEmission);
        }

        private static void ApplyEmissiveBlock(Transform target, bool isLit, Color glowTint, float linearRadiance, Color baseAlbedo)
        {
            if (target == null || !target.TryGetComponent<Renderer>(out Renderer r)) return;
            ApplyEmissiveBlock(r, isLit, glowTint, linearRadiance, baseAlbedo);
        }

        private static void ApplyEmissiveBlock(Renderer r, bool isLit, Color glowTint, float linearRadiance, Color baseAlbedo)
        {
            if (r == null) return;
            Color surfaceColor = isLit ? Color.Lerp(baseAlbedo, glowTint, 0.45f) : baseAlbedo;
            Color emissive = isLit ? glowTint.linear * Mathf.Max(0f, linearRadiance) : Color.black;
            SetFixtureColors(r, surfaceColor, emissive);
        }

        public static void SyncFixtureEmissive(Light l, float normalizedIntensity)
        {
            if (l == null) return;
            bool lit = l.enabled && l.intensity > 0.02f && normalizedIntensity > 0.01f;
            float weight = lit ? ComputeCeilingEmissionWeight(l.intensity) : 0f;
            SyncLampFixtureVisual(l, lit, l.color, weight);
        }

        public static void SyncLampFixtureVisual(Light l, bool isLit, Color glowTint, float emissionWeight)
        {
            if (l == null || l.transform.parent == null) return;
            Transform fixtureRoot = l.transform.parent;
            // Anchor ceiling diffuser linear HDR radiance strictly to the real Light intensity so EditMode,
            // Day transitions, brownouts, and corridor sputters share one physically coherent curve.
            float effectiveDrive = 0f;
            if (isLit && emissionWeight > 0.001f)
            {
                effectiveDrive = l.intensity > 0.01f ? ComputeCeilingEmissionWeight(l.intensity) : Mathf.Clamp01(emissionWeight);
            }

            if (!Application.isPlaying)
            {
                Transform editOn = fixtureRoot.Find("Estado_Ligado");
                Transform editOff = fixtureRoot.Find("Estado_Desligado");
                if (editOn != null && editOn.gameObject.activeSelf != isLit) editOn.gameObject.SetActive(isLit);
                if (editOff != null && editOff.gameObject.activeSelf != !isLit) editOff.gameObject.SetActive(!isLit);

                if (editOn != null)
                {
                    Light editHalo = editOn.GetComponentInChildren<Light>(true);
                    if (editHalo != null && editHalo != l)
                    {
                        editHalo.enabled = isLit && l.intensity > 0.02f;
                        editHalo.color = glowTint;
                        editHalo.intensity = editHalo.enabled ? l.intensity * CeilingReturn : 0f;
                    }

                    if (isLit)
                    {
                        ApplyEmissiveBlock(editOn.Find("Plafon_Teto"), true, glowTint, effectiveDrive * 0.72f, new Color(0.95f, 0.92f, 0.85f, 1f));
                        ApplyEmissiveBlock(editOn.Find("Cupula_Fosca"), true, glowTint, effectiveDrive * 2.55f, new Color(0.90f, 0.88f, 0.82f, 1f));
                        ApplyEmissiveBlock(editOn.Find("Bulbo_Interno"), true, glowTint, effectiveDrive * 3.10f, new Color(1.00f, 0.96f, 0.88f, 1f));
                    }
                }
                return;
            }

            EntityId key = l.GetEntityId();
            if (!lampVisualCache.TryGetValue(key, out LampVisualCache cached) || cached.fixtureRoot != fixtureRoot)
            {
                Transform onStateFound = fixtureRoot.Find("Estado_Ligado");
                Transform offStateFound = fixtureRoot.Find("Estado_Desligado");
                cached = new LampVisualCache
                {
                    fixtureRoot = fixtureRoot,
                    onState = onStateFound,
                    offState = offStateFound,
                    halo = onStateFound != null ? onStateFound.GetComponentInChildren<Light>(true) : null,
                    plafonRenderer = onStateFound != null && onStateFound.Find("Plafon_Teto") != null ? onStateFound.Find("Plafon_Teto").GetComponent<Renderer>() : null,
                    cupulaRenderer = onStateFound != null && onStateFound.Find("Cupula_Fosca") != null ? onStateFound.Find("Cupula_Fosca").GetComponent<Renderer>() : null,
                    bulboRenderer = onStateFound != null && onStateFound.Find("Bulbo_Interno") != null ? onStateFound.Find("Bulbo_Interno").GetComponent<Renderer>() : null,
                    hasEmissive = false
                };
                lampVisualCache[key] = cached;
            }

            if (cached.onState != null && cached.onState.gameObject.activeSelf != isLit)
                cached.onState.gameObject.SetActive(isLit);
            if (cached.offState != null && cached.offState.gameObject.activeSelf != !isLit)
                cached.offState.gameObject.SetActive(!isLit);

            if (cached.onState != null)
            {
                Light halo = cached.halo;
                if (halo != null && halo != l)
                {
                    bool haloShouldEnable = isLit && l.intensity > 0.02f;
                    float haloTargetIntensity = haloShouldEnable ? l.intensity * CeilingReturn : 0f;
                    if (halo.enabled != haloShouldEnable) halo.enabled = haloShouldEnable;
                    if (halo.color != glowTint) halo.color = glowTint;
                    if (!haloShouldEnable || Mathf.Abs(halo.intensity - haloTargetIntensity) > 0.0005f) halo.intensity = haloTargetIntensity;
                }

                if (isLit)
                {
                    float dr = glowTint.r - cached.lastTint.r;
                    float dg = glowTint.g - cached.lastTint.g;
                    float db = glowTint.b - cached.lastTint.b;
                    float colorDeltaSq = dr * dr + dg * dg + db * db;
                    if (!cached.hasEmissive
                        || !cached.lastLit
                        || Mathf.Abs(effectiveDrive - cached.lastWeight) > 0.012f
                        || colorDeltaSq > 0.0001f)
                    {
                        ApplyEmissiveBlock(cached.plafonRenderer, true, glowTint, effectiveDrive * 0.72f, new Color(0.95f, 0.92f, 0.85f, 1f));
                        ApplyEmissiveBlock(cached.cupulaRenderer, true, glowTint, effectiveDrive * 2.55f, new Color(0.90f, 0.88f, 0.82f, 1f));
                        ApplyEmissiveBlock(cached.bulboRenderer, true, glowTint, effectiveDrive * 3.10f, new Color(1.00f, 0.96f, 0.88f, 1f));
                        cached.hasEmissive = true;
                        cached.lastWeight = effectiveDrive;
                        cached.lastTint = glowTint;
                    }
                    cached.lastLit = true;
                }
                else
                {
                    cached.lastLit = false;
                }
            }
        }

        internal static Transform FindDescendant(Transform root, string exactName)
        {
            if (root == null || string.IsNullOrEmpty(exactName)) return null;
            Transform direct = root.Find(exactName);
            if (direct != null) return direct;

            for (int i = 0; i < root.childCount; i++)
            {
                Transform child = root.GetChild(i);
                if (child.name == exactName) return child;
                Transform found = FindDescendant(child, exactName);
                if (found != null) return found;
            }
            return null;
        }

        internal static Transform FindDescendantChild(Transform root, string parentName, string childName)
        {
            Transform parent = FindDescendant(root, parentName);
            return parent != null ? parent.Find(childName) : null;
        }

        public void SyncAppliancePowerIndicators(GameDay day, bool blackoutOverride)
        {
            if (casaBase == null) return;

            bool livingRoomPowered = !blackoutOverride && (day == GameDay.Day1 || day == GameDay.Day2);

            Transform tvLed = FindDescendantChild(casaBase.transform, "TV_Sala", "LED_Standby_TV");
            ApplyEmissiveBlock(tvLed, livingRoomPowered, new Color(0.95f, 0.10f, 0.08f), 1.55f, new Color(0.14f, 0.05f, 0.05f, 1f));

            Transform vcrVisor = FindDescendantChild(casaBase.transform, "Rack_TV", "Visor_VCR");
            ApplyEmissiveBlock(vcrVisor, livingRoomPowered, new Color(0.18f, 0.55f, 0.22f), 1.65f, new Color(0.05f, 0.07f, 0.06f, 1f));

            Transform alarm = FindDescendant(casaBase.transform, "Despertador_CriadoMudo");
            if (alarm != null && blackoutOverride && alarm.TryGetComponent<AnalogClockController>(out AnalogClockController alarmClock))
            {
                alarmClock.SetRunning(false);
            }
        }

        public void RefreshInteriorReflectionProbes()
        {
            if (interiorReflectionProbes == null) return;
            if (!Application.isPlaying)
            {
#if UNITY_EDITOR
                QueueSerializedEditModeProbeRefresh();
#endif
                return;
            }

            if (!isActiveAndEnabled || lastProbeRefreshFrame == Time.frameCount) return;
            lastProbeRefreshFrame = Time.frameCount;
            if (doorProbeRefreshCoroutine != null)
            {
                StopCoroutine(doorProbeRefreshCoroutine);
                doorProbeRefreshCoroutine = null;
            }
            if (probeRefreshCoroutine != null)
            {
                // Finish all rooms before refreshing ones rendered with earlier lighting.
                probeRefreshPending = true;
                return;
            }
            probeRefreshCoroutine = StartCoroutine(RefreshProbePasses());
        }

        public void CancelRuntimeProbeRefresh()
        {
            if (probeRefreshCoroutine != null) StopCoroutine(probeRefreshCoroutine);
            probeRefreshCoroutine = null;
            if (doorProbeRefreshCoroutine != null) StopCoroutine(doorProbeRefreshCoroutine);
            doorProbeRefreshCoroutine = null;
            probeRefreshPending = false;
            lastProbeRefreshFrame = -1;
        }

        public void NotifyInteriorDoorSettled(
            Vector3 doorWorldPos,
            bool isTransitioning,
            bool isDay4Prelude,
            bool isDoorTrapActive)
        {
            if (!Application.isPlaying || !isActiveAndEnabled || interiorReflectionProbes == null) return;
            if (isTransitioning || isDay4Prelude || isDoorTrapActive) return;
            if (probeRefreshCoroutine != null || doorProbeRefreshCoroutine != null) return;
            if (Time.unscaledTime < nextDoorProbeRefreshTime) return;
            if (IsInteriorProbeInFlight || ProceduralCRTFeed.IsAnyProbeRenderInFlight) return;

            nextDoorProbeRefreshTime = Time.unscaledTime + 0.90f;
            doorProbeRefreshCoroutine = StartCoroutine(RefreshDoorAdjacentProbesRoutine(doorWorldPos, isTransitioning, isDoorTrapActive));
        }

        private IEnumerator RefreshDoorAdjacentProbesRoutine(Vector3 doorWorldPos, bool isTransitioning, bool isDoorTrapActive)
        {
            yield return null;
            if (probeRefreshCoroutine != null || isTransitioning || isDoorTrapActive)
            {
                doorProbeRefreshCoroutine = null;
                yield break;
            }

            while (IsInteriorProbeInFlight || ProceduralCRTFeed.IsAnyProbeRenderInFlight)
                yield return null;

            inFlightProbe = null;
            inFlightProbeRenderId = -1;
            int refreshed = 0;
            for (int i = 0; i < interiorReflectionProbes.Length && refreshed < 2; i++)
            {
                ReflectionProbe probe = interiorReflectionProbes[i];
                if (probe == null || !probe.isActiveAndEnabled) continue;
                Bounds padded = probe.bounds;
                padded.Expand(0.55f);
                if (!padded.Contains(doorWorldPos)) continue;

                if (probe.shadowDistance < ProbeShadowDistance - 0.1f) probe.shadowDistance = ProbeShadowDistance;
                inFlightProbeRenderId = probe.RenderProbe();
                inFlightProbe = probe;
                refreshed++;
                while (IsInteriorProbeInFlight)
                    yield return null;

                inFlightProbe = null;
                inFlightProbeRenderId = -1;
                yield return null;
            }
            doorProbeRefreshCoroutine = null;
        }

        private IEnumerator RefreshProbePasses()
        {
            // Coalesce requests made while the scene settles in this frame.
            yield return null;
            do
            {
                probeRefreshPending = false;
                yield return StaggeredReflectionProbeRefreshRoutine();
            } while (probeRefreshPending);
            probeRefreshCoroutine = null;
        }

#if UNITY_EDITOR
        private void QueueSerializedEditModeProbeRefresh()
        {
            if (Application.isBatchMode || interiorReflectionProbes == null || interiorReflectionProbes.Length == 0)
                return;

            if (editModeProbeRefreshSubscribed)
            {
                editModeProbeRefreshPending = editModeProbeNextIndex > 0;
                return;
            }
            editModeProbeRefreshSubscribed = true;
            UnityEditor.EditorApplication.update += StepEditModeSerializedProbeRefresh;
        }

        private void CancelEditModeProbeRefresh()
        {
            if (editModeProbeRefreshSubscribed)
            {
                editModeProbeRefreshSubscribed = false;
                UnityEditor.EditorApplication.update -= StepEditModeSerializedProbeRefresh;
            }
            editModeActiveProbe = null;
            editModeActiveProbeRenderId = -1;
            editModeProbeStartTime = 0.0;
            editModeNextLaunchTime = 0.0;
            editModeProbeNextIndex = 0;
            editModeProbeRefreshPending = false;
        }

        private void StepEditModeSerializedProbeRefresh()
        {
            if (this == null || Application.isPlaying || Application.isBatchMode || interiorReflectionProbes == null)
            {
                CancelEditModeProbeRefresh();
                return;
            }

            const double MaxEditWaitSeconds = 2.5;
            const double EditBreathSeconds = 0.15;
            double now = UnityEditor.EditorApplication.timeSinceStartup;

            if (editModeActiveProbe != null && editModeActiveProbeRenderId >= 0)
            {
                if (editModeActiveProbe.gameObject.activeInHierarchy &&
                    !editModeActiveProbe.IsFinishedRendering(editModeActiveProbeRenderId) &&
                    (now - editModeProbeStartTime) < MaxEditWaitSeconds)
                {
                    return;
                }
                editModeActiveProbe = null;
                editModeActiveProbeRenderId = -1;
                editModeNextLaunchTime = now + EditBreathSeconds;
                return;
            }

            if (now < editModeNextLaunchTime)
                return;

            while (editModeProbeNextIndex < interiorReflectionProbes.Length)
            {
                ReflectionProbe probe = interiorReflectionProbes[editModeProbeNextIndex++];
                if (probe != null && probe.gameObject.activeInHierarchy && probe.enabled)
                {
                    if (probe.shadowDistance < ProbeShadowDistance - 0.1f) probe.shadowDistance = ProbeShadowDistance;
                    editModeActiveProbe = probe;
                    editModeActiveProbeRenderId = probe.RenderProbe();
                    editModeProbeStartTime = now;
                    return;
                }
            }

            if (editModeProbeRefreshPending)
            {
                editModeProbeRefreshPending = false;
                editModeProbeNextIndex = 0;
                return;
            }
            CancelEditModeProbeRefresh();
        }
#endif

        private IEnumerator StaggeredReflectionProbeRefreshRoutine()
        {
            if (interiorReflectionProbes == null) yield break;

            // A cancelled coroutine cannot cancel a GPU render. Keep the ticket until
            // Unity reports completion, even if the player paused for more than 45 frames.
            while (IsInteriorProbeInFlight || ProceduralCRTFeed.IsAnyProbeRenderInFlight)
                yield return null;

            inFlightProbe = null;
            inFlightProbeRenderId = -1;
            foreach (ReflectionProbe probe in interiorReflectionProbes)
            {
                if (probe == null || !probe.isActiveAndEnabled) continue;
                if (probe.shadowDistance < ProbeShadowDistance - 0.1f) probe.shadowDistance = ProbeShadowDistance;
                inFlightProbeRenderId = probe.RenderProbe();
                inFlightProbe = probe;
                while (IsInteriorProbeInFlight)
                    yield return null;

                inFlightProbe = null;
                inFlightProbeRenderId = -1;
                yield return null;
            }
        }

        public void SetJumpscareBlackoutLighting(GameDay currentDay, bool day3SafeUnlocked, bool isMainMenuShowcaseActive, bool preserveFlashlight = false)
        {
            if (!preserveFlashlight && flashlightController != null)
            {
                flashlightController.ForceBlackout(true);
            }
            SetDay3CircuitLightsState(false, 0f, day3SafeUnlocked, isMainMenuShowcaseActive);
            if (houseInteriorLights != null)
            {
                for (int i = 0; i < houseInteriorLights.Length; i++)
                {
                    Light l = houseInteriorLights[i];
                    if (l == null) continue;
                    l.enabled = false;
                    l.intensity = 0f;
                    SyncLampFixtureVisual(l, false, Color.black, 0f);
                }
            }

            if (secondaryMotivatedLights != null)
            {
                for (int i = 0; i < secondaryMotivatedLights.Length; i++)
                {
                    Light sec = secondaryMotivatedLights[i];
                    if (sec != null)
                    {
                        sec.enabled = false;
                        sec.intensity = 0f;
                        SyncSecondaryFixtureVisual(sec, false, Color.black, 0f);
                    }
                }
            }

            if (architecturalFillLights != null)
            {
                for (int i = 0; i < architecturalFillLights.Length; i++)
                {
                    if (architecturalFillLights[i] != null)
                    {
                        architecturalFillLights[i].enabled = false;
                        architecturalFillLights[i].intensity = 0f;
                    }
                }
            }

            SyncAppliancePowerIndicators(currentDay, blackoutOverride: true);
            if (propsDia3 != null)
            {
                var safe = propsDia3.GetComponentInChildren<SafeBoxPuzzle>(true);
                if (safe != null) safe.CutDisplayPower();
            }
            if (Application.isPlaying && audioManager != null)
            {
                audioManager.SetPowerGridState(false);
            }
            RestoreJumpscareBlackoutAmbient(currentDay, isMainMenuShowcaseActive);
        }

        public void SetPitchBlackTrapDarkness()
        {
            Shader.SetGlobalFloat(TrapBlackout, 1f);
            SetProbeFlux(0f);
            RenderSettings.ambientSkyColor = Color.black;
            RenderSettings.ambientEquatorColor = Color.black;
            RenderSettings.ambientGroundColor = Color.black;
            RenderSettings.reflectionIntensity = 0f;
        }

        public void RestoreJumpscareBlackoutAmbient(GameDay currentDay, bool isMainMenuShowcaseActive)
        {
            Shader.SetGlobalFloat(TrapBlackout, 0f);
            SyncInteriorReflectionProbeIntensities(currentDay, circuitActive: false, blackoutOverride: true, day3SafeUnlocked: false, isMainMenuShowcaseActive: isMainMenuShowcaseActive);
            RenderSettings.reflectionIntensity = brightShadowsEnabled ? 0.52f : 0.28f;
            if (brightShadowsEnabled)
            {
                RenderSettings.ambientSkyColor = new Color(0.056f, 0.056f, 0.058f);
                RenderSettings.ambientEquatorColor = new Color(0.076f, 0.076f, 0.078f);
                RenderSettings.ambientGroundColor = new Color(0.042f, 0.042f, 0.044f);
            }
            else
            {
                RenderSettings.ambientSkyColor = new Color(0.016f, 0.016f, 0.017f);
                RenderSettings.ambientEquatorColor = new Color(0.024f, 0.024f, 0.025f);
                RenderSettings.ambientGroundColor = new Color(0.010f, 0.010f, 0.010f);
            }
        }

        public void EnsureMargaretChiaroscuroLights()
        {
            if (margaretJumpscareObject == null) return;

            if (margaretFlashLight == null)
            {
                Transform existingRim = margaretJumpscareObject.transform.Find("Luz_Estrobo_Margaret");
                if (existingRim == null) existingRim = margaretJumpscareObject.transform.Find("Luz_Contraluz_Margaret");
                if (existingRim != null)
                {
                    margaretFlashLight = existingRim.GetComponent<Light>();
                }
                else
                {
                    GameObject rimGo = new GameObject("Luz_Contraluz_Margaret");
                    rimGo.transform.SetParent(margaretJumpscareObject.transform, false);
                    margaretFlashLight = rimGo.AddComponent<Light>();
                }
            }

            // Position behind her head/shoulders (-Z local) with real shadows so her silhouette blocks the backlight cleanly
            margaretFlashLight.transform.localPosition = new Vector3(0f, 1.58f, -0.44f);
            margaretFlashLight.type = LightType.Point;
            margaretFlashLight.color = new Color(0.50f, 0.60f, 0.76f);
            margaretFlashLight.range = 2.0f;
            margaretFlashLight.shadows = softShadowsEnabledByQuality ? LightShadows.Soft : LightShadows.Hard;
            margaretFlashLight.shadowNearPlane = 0.12f;
            if (Application.isPlaying)
            {
                UniversalAdditionalLightData mUrp = margaretFlashLight.GetComponent<UniversalAdditionalLightData>()
                    ?? margaretFlashLight.gameObject.AddComponent<UniversalAdditionalLightData>();
                mUrp.additionalLightsShadowResolutionTier = currentQualityTierForShadows <= 1 ? 0 : 1;
            }
            margaretFlashLight.enabled = false;

            if (margaretFaceGrazeLight == null)
            {
                Transform existingGraze = margaretJumpscareObject.transform.Find("Luz_Penumbra_Rosto_Margaret");
                if (existingGraze != null)
                {
                    margaretFaceGrazeLight = existingGraze.GetComponent<Light>();
                }
                else
                {
                    GameObject grazeGo = new GameObject("Luz_Penumbra_Rosto_Margaret");
                    grazeGo.transform.SetParent(margaretJumpscareObject.transform, false);
                    margaretFaceGrazeLight = grazeGo.AddComponent<Light>();
                }
            }

            // Subtle steep grazing light below the chin to catch only the hollow eye sockets and pinprick reflections
            margaretFaceGrazeLight.transform.localPosition = new Vector3(0f, 1.18f, 0.24f);
            margaretFaceGrazeLight.type = LightType.Point;
            margaretFaceGrazeLight.color = new Color(0.58f, 0.63f, 0.70f);
            margaretFaceGrazeLight.range = 0.78f;
            margaretFaceGrazeLight.shadows = LightShadows.None;
            margaretFaceGrazeLight.enabled = false;
        }

        public void SetMargaretChiaroscuroLightsActive(bool active, float intensityScale)
        {
            if (margaretFlashLight != null)
            {
                margaretFlashLight.enabled = active;
                margaretFlashLight.intensity = active ? 1.35f * intensityScale : 0f;
            }
            if (margaretFaceGrazeLight != null)
            {
                margaretFaceGrazeLight.enabled = active;
                margaretFaceGrazeLight.intensity = active ? 0.035f * intensityScale : 0f;
            }
        }
    }
}
