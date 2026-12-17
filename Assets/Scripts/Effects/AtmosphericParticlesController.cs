using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Canal420.Core;
using Canal420.Interaction;
using Canal420.Player;

namespace Canal420.Effects
{
    /// <summary>
    /// Manages room dust, depth-clipped scattering from individual practical lights
    /// (desk lamp, CRT TV, flashlight), bathroom faucet steam, and Day 1/2 ashtray cold smoke curl.
    /// Each light uses a bounded volume. No additional Light or full-screen pass is needed.
    /// </summary>
    public class AtmosphericParticlesController : MonoBehaviour
    {
        [Header("Scene References (Wired by Builder + Runtime Fallback)")]
        [SerializeField] private DayManager dayManager;
        [SerializeField] private TVController tvController;
        [SerializeField] private FaucetWaterController faucetController;
        [SerializeField] private Light deskLampLight;
        [SerializeField] private Light tvGlowLight;
        [SerializeField] private Transform ashtrayTransform;
        [SerializeField] private Light[] managedRoomLights;
        [SerializeField] private Light[] secondaryLights;
        [SerializeField] private Shader volumetricConeShader;
        [SerializeField] private Shader particleUnlitShader;

        private struct RoomDustZone
        {
            public string id;
            public Vector3 center;
            public Vector3 size;
            public ParticleSystem ps;
            public Light[] lights;
            public bool isQuartoFilhas;
        }

        // The mirror and cubemap cameras do not have the player's depth texture.
        public const int ScatteringLayer = 30;
        public const int ReflectionMask = ~((1 << ScatteringLayer) | (1 << 31));

        private sealed class ScatterVolume
        {
            public Light source;
            public MeshRenderer renderer;
            public Material material;
            public float strength;
            public bool handheld;
            public string roomName;
            public float lastIntensity = -1f;
            public float lastDayScale = -1f;
            public Color lastColor;
        }

        private const float ConeMaxCullDistance = 10f;
        private const float ConeMaxCullDistanceSqr = ConeMaxCullDistance * ConeMaxCullDistance;

        private bool roomDoorsCached;
        private DoorInteractable bathroomDoor;
        private DoorInteractable masterBedroomDoor;
        private DoorInteractable officeDoor;
        private DoorInteractable daughtersDoor;

        private FlashlightController cachedFlashlight;
        private Light cachedFlashlightSpot;
        private Camera cachedMainCamera;
        private Transform ashtrayTipTransform;
        private bool flashlightLookupDone;

        private Material particleMaterial;
        private Texture2D softParticleTex;

        private readonly List<ScatterVolume> volumes = new List<ScatterVolume>(15);
        private Mesh boundsMesh;
        private ScatterVolume flashlightVolume;
        private float previousBeamAngle = -1f;
        private float previousFocusBlend = -1f;

        private readonly List<RoomDustZone> roomZones = new List<RoomDustZone>(8);
        private ParticleSystem flashlightDustPs;
        private ParticleSystem faucetSteamPs;
        private ParticleSystem ashtraySmokePs;

        private float roomPollTimer;
        private bool initialized;

        private static readonly int PropColor = Shader.PropertyToID("_Color");
        private static readonly int PropProfile = Shader.PropertyToID("_Profile");
        private static readonly int PropFixture = Shader.PropertyToID("_Fixture");
        // Lower/upper transmission of the two textile shades, also used for their cubemaps.
        public static readonly Vector2 BedsideTransmission = new Vector2(0.30f, 0.45f);
        public static readonly Vector2 FloorTransmission = new Vector2(0.57f, 0.50f);
        private static readonly int PropScatterParams = Shader.PropertyToID("_ScatterParams");
        private static readonly int PropBaseMap = Shader.PropertyToID("_BaseMap");
        private static readonly int PropMainTex = Shader.PropertyToID("_MainTex");
        private static readonly int PropSurface = Shader.PropertyToID("_Surface");
        private static readonly int PropBlend = Shader.PropertyToID("_Blend");
        private static readonly int PropSrcBlend = Shader.PropertyToID("_SrcBlend");
        private static readonly int PropDstBlend = Shader.PropertyToID("_DstBlend");
        private static readonly int PropZWrite = Shader.PropertyToID("_ZWrite");

        public void ConfigureSceneReferences(
            DayManager dm,
            TVController tv,
            FaucetWaterController faucet,
            Light deskLight,
            Light tvLight,
            Transform ashtray,
            Light[] roomLights,
            Light[] secLights,
            Shader coneShader,
            Shader partShader = null)
        {
            dayManager = dm;
            tvController = tv;
            faucetController = faucet;
            deskLampLight = deskLight;
            tvGlowLight = tvLight;
            ashtrayTransform = ashtray;
            managedRoomLights = roomLights;
            secondaryLights = secLights;
            if (coneShader != null)
            {
                volumetricConeShader = coneShader;
            }
            if (partShader != null)
            {
                particleUnlitShader = partShader;
            }
        }

        private void Awake()
        {
            if (!Application.isPlaying) return;
            InitializeSubsystems();
        }

        private void Start()
        {
            if (!Application.isPlaying) return;
            if (!initialized) InitializeSubsystems();
            EnsureFlashlightRigAttached();
        }

        private void OnDisable()
        {
            DisableAllOutputs();
        }

        private void OnDestroy()
        {
            foreach (ScatterVolume volume in volumes)
            {
                if (volume.renderer != null) DestroyRuntimeObj(volume.renderer.gameObject);
                DestroyRuntimeObj(volume.material);
            }
            volumes.Clear();

            DestroyRuntimeObj(particleMaterial);
            particleMaterial = null;
            DestroyRuntimeObj(softParticleTex);
            softParticleTex = null;
        }

        private static void DestroyRuntimeObj(Object obj)
        {
            if (obj == null) return;
            if (Application.isPlaying) Destroy(obj);
            else DestroyImmediate(obj);
        }

        private void InitializeSubsystems()
        {
            if (initialized) return;
            initialized = true;

            ResolveMissingReferences();
            BuildSharedAssets();
            BuildScatteringVolumes();
            BuildRoomDustZones();
            BuildFaucetSteamSystem();
            BuildAshtraySmokeSystem();
            EnsureFlashlightRigAttached();
        }

        private void ResolveMissingReferences()
        {
            if (dayManager == null) dayManager = DayManager.Instance ?? FindAnyObjectByType<DayManager>();
            if (tvController == null) tvController = FindAnyObjectByType<TVController>();
            if (faucetController == null) faucetController = FindAnyObjectByType<FaucetWaterController>();

            if (tvGlowLight == null && tvController != null)
            {
                tvGlowLight = tvController.GetComponentInChildren<Light>(true);
            }

            if (deskLampLight == null)
            {
                GameObject deskLightObj = GameObject.Find("Luz_Mesa_Escritorio_Circuito");
                if (deskLightObj != null) deskLampLight = deskLightObj.GetComponent<Light>();
            }

            if (ashtrayTransform == null)
            {
                GameObject ashtrayObj = GameObject.Find("Cinzeiro_MesaCentro");
                if (ashtrayObj != null) ashtrayTransform = ashtrayObj.transform;
            }

            if (ashtrayTransform != null)
            {
                ashtrayTipTransform = ashtrayTransform.Find("Bituca_Cigarro/Ponta_Apagada")
                                   ?? ashtrayTransform.Find("Bituca_Cigarro");
            }

            if (volumetricConeShader == null)
            {
                volumetricConeShader = Shader.Find("Canal420/VolumetricLightCone");
            }

            cachedMainCamera = Camera.main;
        }

        private void BuildSharedAssets()
        {
            softParticleTex = CreateSoftParticleTexture(32);

            Shader partShader = particleUnlitShader
                             ?? Shader.Find("Universal Render Pipeline/Particles/Unlit")
                             ?? Shader.Find("Sprites/Default");
            if (partShader != null)
            {
                particleMaterial = new Material(partShader)
                {
                    name = "Mat_AtmosphericParticle_Runtime"
                };
                if (particleMaterial.HasProperty(PropBaseMap))
                    particleMaterial.SetTexture(PropBaseMap, softParticleTex);
                if (particleMaterial.HasProperty(PropMainTex))
                    particleMaterial.SetTexture(PropMainTex, softParticleTex);
                if (particleMaterial.HasProperty(PropSurface))
                    particleMaterial.SetFloat(PropSurface, 1f);
                if (particleMaterial.HasProperty(PropBlend))
                    particleMaterial.SetFloat(PropBlend, 0f);
                if (particleMaterial.HasProperty(PropSrcBlend))
                    particleMaterial.SetFloat(PropSrcBlend, (float)BlendMode.SrcAlpha);
                if (particleMaterial.HasProperty(PropDstBlend))
                    particleMaterial.SetFloat(PropDstBlend, (float)BlendMode.OneMinusSrcAlpha);
                if (particleMaterial.HasProperty(PropZWrite))
                    particleMaterial.SetFloat(PropZWrite, 0f);
                particleMaterial.SetOverrideTag("RenderType", "Transparent");
                particleMaterial.renderQueue = 3000;
                particleMaterial.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            }
        }

        private void BuildScatteringVolumes()
        {
            if (volumetricConeShader == null) return;
            boundsMesh = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            if (managedRoomLights != null)
            {
                foreach (Light source in managedRoomLights)
                {
                    if (source == null) continue;
                    // Ceiling flush opal plafons disperse broadly in the upper air with top aperture
                    // aligned to the 0.16m opal dome and bounds kept strictly inside room walls.
                    string id = source.name;
                    bool hall = id.Contains("Corredor");
                    bool wet = id.Contains("Banheiro") || id.Contains("Cozinha");
                    bool daughters = id.Contains("QuartoFilhas");
                    bool masterBedroom = id.Contains("Quarto_Cian");
                    float radius = hall ? 0.68f : masterBedroom ? 1.06f : wet ? 1.12f : 1.16f;
                    float length = hall ? 0.92f : daughters ? 1.06f : masterBedroom ? 0.96f : 1.00f;
                    float density = daughters ? 0.0084f : hall ? 0.0076f : wet ? 0.0064f : masterBedroom ? 0.0056f : 0.0062f;
                    float aperture = 0.16f / radius;
                    float halo = hall ? 0.28f : wet ? 0.28f : masterBedroom ? 0.26f : 0.30f;
                    float dustMod = daughters ? 0.22f : hall ? 0.18f : 0.16f;
                    AddVolume(source, radius, radius, length, density, aperture, halo,
                        mieG: daughters ? 0.40f : hall ? 0.38f : 0.36f, dustMod: dustMod, nearFade: 0.30f, opal: true);
                }
            }
            if (secondaryLights != null)
            {
                foreach (Light source in secondaryLights)
                {
                    if (source == null) continue;
                    if (source.type == LightType.Point)
                    {
                        // Circular fabric shades use radially symmetric bounds staying strictly clear of
                        // neighboring room faces (Abajur Z_max=6.13 < 6.20; Coluna X_max=1.42 < 1.48 Office).
                        if (source.name.Contains("Abajur"))
                            AddVolume(source, 0.26f, 0.26f, 0.82f, 0.048f, 0.17f, 0.36f,
                                transmission: BedsideTransmission, supportY: SupportTop(source, "Tampo_Criado", 0.56f),
                                mieG: 0.34f, dustMod: 0.16f, nearFade: 0.24f, axialPower: 1.48f);
                        else
                            AddVolume(source, 0.36f, 0.36f, 1.58f, 0.032f, 0.21f, 0.32f,
                                transmission: FloorTransmission,
                                mieG: 0.36f, dustMod: 0.16f, nearFade: 0.28f, axialPower: 1.50f);
                    }
                    else
                    {
                        AddVolume(source, 0.50f, 0.22f, 1.08f, 0.018f, 0.26f, 0.24f,
                            mieG: 0.44f, dustMod: 0.18f, nearFade: 0.24f, axialPower: 1.45f);
                    }
                }
            }
            AddVolume(deskLampLight, 0.22f, 0.14f, 0.26f, 0.046f, 0.26f, 0.22f,
                supportY: SupportTop(deskLampLight, "Tampo_Mesa", 0.78f),
                mieG: 0.48f, dustMod: 0.16f, nearFade: 0.22f, axialPower: 1.30f);
            AddVolume(tvGlowLight, 0.80f, 0.54f, 1.52f, 0.011f, 0.36f, 0.10f, offset: 0.10f,
                mieG: 0.26f, dustMod: 0.20f, nearFade: 0.32f, axialPower: 1.45f);
        }

        // Resolve once at volume creation, including the original renderers of batched furniture.
        internal static float SupportTop(Light source, string topName, float fallback)
        {
            if (source == null) return fallback;
            for (Transform root = source.transform.parent; root != null; root = root.parent)
            {
                Transform top = root.Find(topName);
                if (top != null && top.TryGetComponent(out Renderer surface))
                    return surface.bounds.max.y;
            }
            return fallback;
        }

        private ScatterVolume AddVolume(Light source, float width, float height, float length,
            float strength, float aperture, float halo, bool handheld = false,
            float mieG = 0.38f, float dustMod = 0.16f, float nearFade = 0.28f, float axialPower = 1.50f,
            Vector2 transmission = default, float supportY = -1f, float offset = 0f, bool opal = false)
        {
            if (source == null || boundsMesh == null) return null;
            bool twin = source.type == LightType.Point;
            var go = new GameObject("Dispersao_" + source.name) { layer = ScatteringLayer };
            go.transform.SetParent(source.transform, false);
            go.transform.localRotation = twin ? Quaternion.Euler(-90f, 0f, 0f) : Quaternion.identity;
            // Only the reflector is aimed at the work surface. The glass dome is horizontal.
            if (opal) go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            go.transform.position = twin ? source.transform.position
                : source.transform.position + go.transform.forward * (offset + length * 0.5f);
            go.transform.localScale = new Vector3(width * 2f, height * 2f, length);
            go.AddComponent<MeshFilter>().sharedMesh = boundsMesh;
            var mr = go.AddComponent<MeshRenderer>();
            var mat = new Material(volumetricConeShader) { name = go.name, hideFlags = HideFlags.DontSave };
            mat.SetVector(PropProfile, new Vector4(aperture, halo, twin ? 1f : 0f, handheld ? 1f : 0f));
            mat.SetVector(PropScatterParams, new Vector4(mieG, dustMod, nearFade, axialPower));
            Vector2 lobes = transmission * (2f / Mathf.Max(0.001f, transmission.x + transmission.y));
            mat.SetVector(PropFixture, new Vector4(lobes.x, lobes.y, supportY, opal ? 1f : 0f));
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            mr.lightProbeUsage = LightProbeUsage.Off;
            mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
            mr.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
            mr.enabled = false;
            var volume = new ScatterVolume
            {
                source = source,
                renderer = mr,
                material = mat,
                strength = strength,
                handheld = handheld,
                roomName = handheld ? null : InteriorLightingController.InteriorRoom(source.transform.position)
            };
            volumes.Add(volume);
            return volume;
        }

        private void EnsureFlashlightRigAttached()
        {
            if (flashlightLookupDone && cachedFlashlightSpot != null) return;

            if (cachedFlashlight == null)
            {
                cachedFlashlight = FindAnyObjectByType<FlashlightController>();
            }
            if (cachedFlashlight == null) return;

            flashlightLookupDone = true;
            cachedFlashlightSpot = cachedFlashlight.FlashlightSpotLight;
            if (cachedFlashlightSpot == null) return;

            if (volumetricConeShader != null && flashlightVolume == null)
                flashlightVolume = AddVolume(cachedFlashlightSpot, 1f, 1f, WideBeamLength, WideBeamStrength, 0.052f, 0f,
                    handheld: true, mieG: 0.52f, dustMod: 0.26f, nearFade: 0.46f, axialPower: 1.25f);

            if (flashlightDustPs == null)
            {
                GameObject psGo = new GameObject("Particulas_Poeira_Lanterna");
                psGo.transform.SetParent(cachedFlashlightSpot.transform, false);
                psGo.transform.localPosition = new Vector3(0f, 0f, 0.20f);
                psGo.transform.localRotation = Quaternion.identity;

                flashlightDustPs = psGo.AddComponent<ParticleSystem>();
                ConfigureBaseParticleSystem(
                    flashlightDustPs,
                    maxParticles: 28,
                    lifetimeMin: 1.8f,
                    lifetimeMax: 3.0f,
                    sizeMin: 0.005f,
                    sizeMax: 0.011f,
                    speedMin: 0.004f,
                    speedMax: 0.016f,
                    worldSpace: true);

                var shape = flashlightDustPs.shape;
                shape.enabled = true;
                shape.shapeType = ParticleSystemShapeType.ConeVolume;
                shape.angle = 20f;
                shape.radius = 0.05f;
                shape.length = 2.8f;

                var noise = flashlightDustPs.noise;
                noise.enabled = true;
                noise.strength = 0.025f;
                noise.frequency = 0.45f;
                noise.scrollSpeed = 0.12f;

                var flashlightDustEmission = flashlightDustPs.emission;
                flashlightDustEmission.rateOverTime = 5f;
                flashlightDustEmission.enabled = false;
                flashlightDustPs.Play();
            }
        }

        private void BuildRoomDustZones()
        {
            AddRoomDustZone("Quarto_Cian", new Vector3(-1.24f, 1.37f, 4.11f), new Vector3(4.00f, 2.40f, 3.60f), 32, false, "quarto_cian", "abajur");
            AddRoomDustZone("Banheiro", new Vector3(-5.03f, 1.37f, 4.11f), new Vector3(2.80f, 2.40f, 3.60f), 18, false, "banheiro", "arandela");
            AddRoomDustZone("Corredor_Principal", new Vector3(-2.01f, 1.37f, 1.28f), new Vector3(8.60f, 2.40f, 1.30f), 22, false, "corredor_oeste", "corredor_centro");
            AddRoomDustZone("Corredor_AlaNorte", new Vector3(1.78f, 1.37f, 4.03f), new Vector3(1.30f, 2.40f, 3.80f), 18, false, "corredor_leste");
            AddRoomDustZone("Cozinha", new Vector3(-4.74f, 1.37f, -2.73f), new Vector3(3.40f, 2.40f, 5.80f), 32, false, "cozinha");
            AddRoomDustZone("Sala", new Vector3(-0.73f, 1.37f, -2.73f), new Vector3(3.90f, 2.40f, 5.80f), 34, false, "sala", "luminaria_coluna_sala", "tv");
            AddRoomDustZone("Escritorio", new Vector3(3.91f, 1.37f, -2.73f), new Vector3(4.50f, 2.40f, 5.80f), 32, false, "escritorio", "mesa_escritorio");
            AddRoomDustZone("Quarto_Filhas", new Vector3(4.51f, 1.37f, 3.29f), new Vector3(3.40f, 2.40f, 5.10f), 26, true, "quartofilhas");
        }

        private void AddRoomDustZone(string id, Vector3 center, Vector3 size, int maxParticles, bool isQuartoFilhas, params string[] lightTokens)
        {
            GameObject go = new GameObject($"Poeira_Ambiente_{id}");
            go.transform.SetParent(transform, false);
            go.transform.position = center;

            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ConfigureBaseParticleSystem(
                ps,
                maxParticles: maxParticles,
                lifetimeMin: 5.5f,
                lifetimeMax: 8.0f,
                sizeMin: 0.006f,
                sizeMax: 0.014f,
                speedMin: 0.002f,
                speedMax: 0.008f,
                worldSpace: true);

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = size;

            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.022f;
            noise.frequency = 0.35f;
            noise.scrollSpeed = 0.08f;

            var em = ps.emission;
            em.rateOverTime = 2.0f;
            em.enabled = false;

            ps.Play();

            List<Light> matched = new List<Light>(3);
            CollectMatchingLights(managedRoomLights, lightTokens, matched);
            CollectMatchingLights(secondaryLights, lightTokens, matched);
            TryAddSingleLight(deskLampLight, lightTokens, matched);
            TryAddSingleLight(tvGlowLight, lightTokens, matched);

            roomZones.Add(new RoomDustZone
            {
                id = id,
                center = center,
                size = size,
                ps = ps,
                lights = matched.ToArray(),
                isQuartoFilhas = isQuartoFilhas
            });
        }

        private static void CollectMatchingLights(Light[] source, string[] tokens, List<Light> target)
        {
            if (source == null) return;
            for (int i = 0; i < source.Length; i++)
            {
                TryAddSingleLight(source[i], tokens, target);
            }
        }

        private static void TryAddSingleLight(Light l, string[] tokens, List<Light> target)
        {
            if (l == null || target.Contains(l)) return;
            string lower = l.name.ToLowerInvariant();
            for (int t = 0; t < tokens.Length; t++)
            {
                if (lower.Contains(tokens[t]))
                {
                    target.Add(l);
                    return;
                }
            }
        }

        private void BuildFaucetSteamSystem()
        {
            Vector3 steamWorldPos = faucetController != null
                ? faucetController.transform.TransformPoint(new Vector3(0f, -0.17f, -0.028f))
                : new Vector3(-4.02f, 0.80f, 5.76f);
            steamWorldPos.y = Mathf.Max(0.79f, steamWorldPos.y);

            GameObject go = new GameObject("Particulas_Vapor_Pia");
            go.transform.SetParent(transform, false);
            go.transform.position = steamWorldPos;

            faucetSteamPs = go.AddComponent<ParticleSystem>();
            ConfigureBaseParticleSystem(
                faucetSteamPs,
                maxParticles: 28,
                lifetimeMin: 1.4f,
                lifetimeMax: 2.3f,
                sizeMin: 0.045f,
                sizeMax: 0.105f,
                speedMin: 0.05f,
                speedMax: 0.11f,
                worldSpace: true);

            var main = faucetSteamPs.main;
            main.gravityModifier = -0.035f;

            var shape = faucetSteamPs.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.055f;

            var sol = faucetSteamPs.sizeOverLifetime;
            sol.enabled = true;
            AnimationCurve sizeCurve = new AnimationCurve(
                new Keyframe(0f, 0.60f),
                new Keyframe(1f, 1.50f));
            sol.size = new ParticleSystem.MinMaxCurve(1f, sizeCurve);

            var noise = faucetSteamPs.noise;
            noise.enabled = true;
            noise.strength = 0.020f;
            noise.frequency = 0.55f;
            noise.scrollSpeed = 0.16f;

            var faucetSteamEmission = faucetSteamPs.emission;
            faucetSteamEmission.rateOverTime = 8f;
            faucetSteamEmission.enabled = false;
            faucetSteamPs.Play();
        }

        private void BuildAshtraySmokeSystem()
        {
            Vector3 smokePos = ashtrayTipTransform != null
                ? ashtrayTipTransform.position
                : (ashtrayTransform != null ? ashtrayTransform.position + new Vector3(0f, 0.025f, 0f) : new Vector3(-0.44f, 0.456f, -3.66f));

            GameObject go = new GameObject("Particulas_Fumaca_Cinzeiro");
            go.transform.SetParent(transform, false);
            go.transform.position = smokePos;
            go.transform.rotation = Quaternion.Euler(-90f, 0f, 0f);

            ashtraySmokePs = go.AddComponent<ParticleSystem>();
            ConfigureBaseParticleSystem(
                ashtraySmokePs,
                maxParticles: 24,
                lifetimeMin: 2.3f,
                lifetimeMax: 3.1f,
                sizeMin: 0.027f,
                sizeMax: 0.035f,
                speedMin: 0.065f,
                speedMax: 0.081f,
                worldSpace: true);

            var main = ashtraySmokePs.main;
            // Overlap fine wisps along the rising plume without a luminous string of beads.
            main.gravityModifier = -0.0026f;
            var smokeRenderer = go.GetComponent<ParticleSystemRenderer>();
            smokeRenderer.renderMode = ParticleSystemRenderMode.Stretch;
            smokeRenderer.lengthScale = 2.1f;
            smokeRenderer.velocityScale = 0f;
            smokeRenderer.cameraVelocityScale = 0f;

            var shape = ashtraySmokePs.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 6f;
            shape.radius = 0.005f;

            var sol = ashtraySmokePs.sizeOverLifetime;
            sol.enabled = true;
            AnimationCurve sizeCurve = new AnimationCurve(
                new Keyframe(0f, 1.0f),
                new Keyframe(1f, 2.8f));
            sol.size = new ParticleSystem.MinMaxCurve(1f, sizeCurve);

            var noise = ashtraySmokePs.noise;
            noise.enabled = true;
            noise.strength = 0.014f;
            noise.frequency = 0.65f;
            noise.scrollSpeed = 0.18f;

            var ashtraySmokeEmission = ashtraySmokePs.emission;
            ashtraySmokeEmission.rateOverTime = 7.5f;
            ashtraySmokeEmission.enabled = false;
            ashtraySmokePs.Play();
        }

        private void ConfigureBaseParticleSystem(
            ParticleSystem ps,
            int maxParticles,
            float lifetimeMin,
            float lifetimeMax,
            float sizeMin,
            float sizeMax,
            float speedMin,
            float speedMax,
            bool worldSpace)
        {
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.duration = 5f;
            main.loop = true;
            main.playOnAwake = false;
            main.maxParticles = maxParticles;
            main.startLifetime = new ParticleSystem.MinMaxCurve(lifetimeMin, lifetimeMax);
            main.startSize = new ParticleSystem.MinMaxCurve(sizeMin, sizeMax);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speedMin, speedMax);
            main.startColor = new Color(0.90f, 0.88f, 0.84f, 0.08f);
            main.simulationSpace = worldSpace ? ParticleSystemSimulationSpace.World : ParticleSystemSimulationSpace.Local;

            var col = ps.colorOverLifetime;
            col.enabled = true;
            Gradient grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[]
                {
                    new GradientAlphaKey(0f, 0f),
                    new GradientAlphaKey(1f, 0.22f),
                    new GradientAlphaKey(0.85f, 0.72f),
                    new GradientAlphaKey(0f, 1f)
                });
            col.color = new ParticleSystem.MinMaxGradient(grad);

            ParticleSystemRenderer pr = ps.GetComponent<ParticleSystemRenderer>();
            if (pr != null)
            {
                pr.sharedMaterial = particleMaterial;
                pr.shadowCastingMode = ShadowCastingMode.Off;
                pr.receiveShadows = false;
                pr.renderMode = ParticleSystemRenderMode.Billboard;
            }
        }

        private void Update()
        {
            if (!Application.isPlaying || !initialized) return;

            EnsureFlashlightRigAttached();
            UpdateFaucetSteam();
            roomPollTimer -= Time.deltaTime;
            if (roomPollTimer <= 0f)
            {
                roomPollTimer = 0.15f;
                UpdateRoomDustZones();
                UpdateAshtraySmoke();
            }
        }

        private const float WideBeamLength = 3.4f;
        private const float NarrowBeamLength = 5.2f;
        private const float WideBeamStrength = 0.0050f;
        private const float NarrowBeamStrength = 0.0042f;

        private float GetDayAtmosphericScatterScale()
        {
            if (dayManager == null) return 1.0f;
            if (dayManager.IsMainMenuShowcaseActive) return 1.00f;
            return dayManager.CurrentDay switch
            {
                GameDay.Day1 => 0.86f,
                GameDay.Day2 => 1.12f,
                GameDay.Day3 => 1.28f,
                GameDay.Day4_Prelude => 0.92f,
                _ => 1.0f
            };
        }

        private void LateUpdate()
        {
            if (!Application.isPlaying || !initialized) return;
            UpdateFlashlightDust();
            UpdateScatterVolumes(cachedMainCamera != null && cachedMainCamera.isActiveAndEnabled
                ? cachedMainCamera
                : (cachedMainCamera = Camera.main));
        }

        internal void ForceUpdateScatterCullingForTests(Camera overrideCam = null)
        {
            if (!initialized) InitializeSubsystems();
            UpdateScatterVolumes(overrideCam != null ? overrideCam : Camera.main);
        }

        internal int CountVisibleScatterVolumesForTests()
        {
            int count = 0;
            for (int i = 0; i < volumes.Count; i++)
            {
                if (volumes[i].renderer != null && volumes[i].renderer.enabled) count++;
            }
            return count;
        }

        internal bool IsVolumeVisibleForTests(string lightNameContains)
        {
            for (int i = 0; i < volumes.Count; i++)
            {
                ScatterVolume v = volumes[i];
                if (v.source != null && v.source.name.Contains(lightNameContains))
                {
                    return v.renderer != null && v.renderer.enabled;
                }
            }
            return false;
        }

        private void EnsureRoomDoorsCached()
        {
            if (roomDoorsCached) return;
            roomDoorsCached = true;
            DoorInteractable[] doors = FindObjectsByType<DoorInteractable>(FindObjectsInactive.Include);
            for (int i = 0; i < doors.Length; i++)
            {
                DoorInteractable d = doors[i];
                if (d == null) continue;
                switch (d.name)
                {
                    case "Porta_Banheiro_Pivot": bathroomDoor = d; break;
                    case "Porta_Quarto_Cian_Pivot": masterBedroomDoor = d; break;
                    case "Porta_Escritorio_Pivot": officeDoor = d; break;
                    case "Porta_Quarto_Pivot": daughtersDoor = d; break;
                }
            }
        }

        private bool IsRoomGatedAndClosed(string roomName)
        {
            if (string.IsNullOrEmpty(roomName)) return false;
            EnsureRoomDoorsCached();
            DoorInteractable door = roomName switch
            {
                "Banheiro" => bathroomDoor,
                "Casal" => masterBedroomDoor,
                "Escritorio" => officeDoor,
                "Filhas" => daughtersDoor,
                _ => null
            };
            return door != null && !door.IsOpen && door.CurrentOpenDegrees < 2.5f;
        }

        private void UpdateScatterVolumes(Camera activeCam)
        {
            // Sample the real light after scripted flicker, cut-outs and TV frames, and cull cones
            // occluded inside closed rooms or beyond 10m to prevent ZTest Always overdraw.
            float dayScatterScale = GetDayAtmosphericScatterScale();
            bool hasCam = activeCam != null;
            Vector3 camPos = hasCam ? activeCam.transform.position : Vector3.zero;
            string camRoom = hasCam ? InteriorLightingController.InteriorRoom(camPos) : null;
            bool camInClosedRoom = hasCam && IsRoomGatedAndClosed(camRoom);

            foreach (ScatterVolume volume in volumes)
            {
                Light light = volume.source;
                if (volume.renderer == null) continue;
                bool visible = light != null && light.isActiveAndEnabled && light.intensity > 0.02f;
                if (visible && !volume.handheld && hasCam)
                {
                    if ((volume.renderer.transform.position - camPos).sqrMagnitude > ConeMaxCullDistanceSqr)
                    {
                        visible = false;
                    }
                    else if (camInClosedRoom && volume.roomName != camRoom)
                    {
                        visible = false;
                    }
                    else if (!string.IsNullOrEmpty(volume.roomName)
                             && volume.roomName != camRoom
                             && IsRoomGatedAndClosed(volume.roomName))
                    {
                        visible = false;
                    }
                }
                if (volume.renderer.enabled != visible) volume.renderer.enabled = visible;
                if (!visible) continue;
                float intensity = light.intensity;
                Color tint = light.color;
                float effectiveScale = dayScatterScale * volume.strength;
                if (Mathf.Abs(volume.lastIntensity - intensity) < 0.001f
                    && Mathf.Abs(volume.lastDayScale - effectiveScale) < 0.00005f
                    && volume.lastColor == tint) continue;
                volume.lastIntensity = intensity;
                volume.lastDayScale = effectiveScale;
                volume.lastColor = tint;
                Color radiance = tint.linear * (intensity * effectiveScale);
                volume.material.SetVector(PropColor, new Vector4(radiance.r, radiance.g, radiance.b, 1f));
            }
        }

        private void UpdateFlashlightDust()
        {
            if (flashlightDustPs == null || cachedFlashlightSpot == null) return;
            bool on = cachedFlashlightSpot.enabled && cachedFlashlightSpot.gameObject.activeInHierarchy && cachedFlashlightSpot.intensity > 0.10f;
            var em = flashlightDustPs.emission;
            if (em.enabled != on) em.enabled = on;
            if (!on)
            {
                if (flashlightDustPs.particleCount > 0) flashlightDustPs.Clear();
                return;
            }
            float angle = cachedFlashlightSpot.spotAngle;
            float focusBlend = cachedFlashlight != null ? cachedFlashlight.FocusBeamBlend01 : 0f;
            if (Mathf.Abs(angle - previousBeamAngle) > 0.05f || Mathf.Abs(focusBlend - previousFocusBlend) > 0.01f)
            {
                previousBeamAngle = angle;
                previousFocusBlend = focusBlend;
                float beamLen = Mathf.Lerp(WideBeamLength, NarrowBeamLength, focusBlend);
                var shape = flashlightDustPs.shape;
                shape.angle = 0.39f * angle;
                shape.length = Mathf.Lerp(2.8f, 4.1f, focusBlend);
                float diameter = 2f * beamLen * Mathf.Tan(0.5f * Mathf.Deg2Rad * angle);
                if (flashlightVolume?.renderer != null)
                {
                    flashlightVolume.renderer.transform.localPosition = Vector3.forward * (beamLen * 0.5f);
                    flashlightVolume.renderer.transform.localScale = new Vector3(diameter, diameter, beamLen);
                    flashlightVolume.strength = Mathf.Lerp(WideBeamStrength, NarrowBeamStrength, focusBlend);
                    float aperture = Mathf.Lerp(0.052f, 0.048f, focusBlend);
                    flashlightVolume.material.SetVector(PropProfile, new Vector4(aperture, 0f, 0f, 1f));
                }
            }
            Color c = cachedFlashlightSpot.color;
            c.a = Mathf.Clamp((cachedFlashlightSpot.intensity / 2.40f) * Mathf.Lerp(0.078f, 0.105f, focusBlend), 0.025f, 0.11f);
            var main = flashlightDustPs.main;
            main.startColor = c;
        }

        private void UpdateFaucetSteam()
        {
            if (faucetSteamPs == null) return;
            bool running = faucetController != null && faucetController.IsRunning && faucetController.gameObject.activeInHierarchy;
            var em = faucetSteamPs.emission;
            if (em.enabled != running) em.enabled = running;
            if (running)
            {
                float bathLight01 = EstimateRoomLight01(1, out _);
                float flBoost = (cachedFlashlightSpot != null && cachedFlashlightSpot.enabled) ? 0.35f : 0f;
                float alpha = Mathf.Lerp(0.03f, 0.11f, Mathf.Clamp01(bathLight01 + flBoost));
                var main = faucetSteamPs.main;
                main.startColor = new Color(0.86f, 0.90f, 0.92f, alpha);
            }
        }

        private void UpdateAshtraySmoke()
        {
            if (ashtraySmokePs == null) return;
            bool activeDay = dayManager != null
                          && (dayManager.IsMainMenuShowcaseActive
                              || dayManager.CurrentDay == GameDay.Day1
                              || dayManager.CurrentDay == GameDay.Day2)
                          && !dayManager.IsTransitioning
                          && !dayManager.IsDemoEnded;

            var em = ashtraySmokePs.emission;
            if (!activeDay)
            {
                if (em.enabled || ashtraySmokePs.particleCount > 0)
                {
                    em.enabled = false;
                    ashtraySmokePs.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                }
                return;
            }

            if (!ashtraySmokePs.isPlaying)
            {
                ashtraySmokePs.Play();
            }

            if (ashtrayTipTransform != null)
            {
                ashtraySmokePs.transform.position = ashtrayTipTransform.position;
            }

            if (!em.enabled) em.enabled = true;
            float salaLight01 = EstimateRoomLight01(5, out Color tint);
            Color wisp = Color.Lerp(new Color(0.64f, 0.65f, 0.68f), tint, 0.24f);
            wisp.a = 0.013f * salaLight01;
            var main = ashtraySmokePs.main;
            main.startColor = wisp;
        }

        private void UpdateRoomDustZones()
        {
            if (cachedMainCamera == null) cachedMainCamera = Camera.main;
            Vector3 camPos = cachedMainCamera != null ? cachedMainCamera.transform.position : Vector3.zero;
            bool hasCam = cachedMainCamera != null;
            float dayDustScale = dayManager != null ? dayManager.CurrentDay switch
            {
                GameDay.Day1 => 0.80f,
                GameDay.Day2 => 0.96f,
                GameDay.Day3 => 1.12f,
                GameDay.Day4_Prelude => 1.05f,
                _ => 1.0f
            } : 1.0f;

            for (int i = 0; i < roomZones.Count; i++)
            {
                RoomDustZone zone = roomZones[i];
                if (zone.ps == null) continue;

                float dist = hasCam ? Vector3.Distance(camPos, zone.center) : 0f;
                float light01 = EstimateRoomLight01(i, out Color dominantTint);
                bool allowActive = light01 > 0.03f && dist <= 11.5f;

                if (zone.isQuartoFilhas && dayManager != null && dayManager.CurrentDay != GameDay.Day4_Prelude && light01 <= 0.03f)
                {
                    allowActive = false;
                }

                var em = zone.ps.emission;
                if (!allowActive)
                {
                    if (em.enabled)
                    {
                        em.enabled = false;
                        // Dust uses an unlit material. Remove the old lit particles on a power cut.
                        if (light01 <= 0.03f) zone.ps.Clear();
                    }
                    if (zone.ps.isPlaying && dist > 13.5f)
                    {
                        zone.ps.Pause();
                    }
                    continue;
                }

                if (zone.ps.isPaused)
                {
                    zone.ps.Play();
                }
                if (!em.enabled) em.enabled = true;
                em.rateOverTime = Mathf.Lerp(1.2f, 3.8f, light01) * dayDustScale;
                dominantTint.a = Mathf.Clamp(Mathf.Lerp(0.035f, 0.092f, light01) * dayDustScale, 0.025f, 0.105f);
                var main = zone.ps.main;
                main.startColor = dominantTint;
            }
        }

        private float EstimateRoomLight01(int zoneIndex, out Color dominantColor)
        {
            dominantColor = new Color(0.96f, 0.88f, 0.74f, 1f);
            if (zoneIndex < 0 || zoneIndex >= roomZones.Count) return 0f;

            Light[] lights = roomZones[zoneIndex].lights;
            if (lights == null || lights.Length == 0) return 0f;

            float sum = 0f;
            float best = 0f;
            for (int i = 0; i < lights.Length; i++)
            {
                Light l = lights[i];
                if (l == null || !l.enabled || !l.gameObject.activeInHierarchy || l.intensity <= 0.01f) continue;
                sum += l.intensity;
                if (l.intensity > best)
                {
                    best = l.intensity;
                    dominantColor = l.color;
                }
            }
            return Mathf.Clamp01(sum / 1.5f);
        }

        private void DisableAllOutputs()
        {
            foreach (ScatterVolume volume in volumes)
                if (volume.renderer != null) volume.renderer.enabled = false;
            if (flashlightDustPs != null)
            {
                var em = flashlightDustPs.emission;
                em.enabled = false;
            }
            if (faucetSteamPs != null)
            {
                var em = faucetSteamPs.emission;
                em.enabled = false;
            }
            if (ashtraySmokePs != null)
            {
                var em = ashtraySmokePs.emission;
                em.enabled = false;
            }

            for (int i = 0; i < roomZones.Count; i++)
            {
                if (roomZones[i].ps != null)
                {
                    var em = roomZones[i].ps.emission;
                    em.enabled = false;
                }
            }
        }

        private static Texture2D CreateSoftParticleTexture(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "Tex_SoftParticle_Runtime",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            Color32[] px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                float ny = ((y + 0.5f) / size) * 2f - 1f;
                for (int x = 0; x < size; x++)
                {
                    float nx = ((x + 0.5f) / size) * 2f - 1f;
                    float r2 = nx * nx + ny * ny;
                    float g = Mathf.Exp(-r2 * 4.2f) * Mathf.Clamp01(1f - Mathf.Sqrt(r2));
                    byte a = (byte)Mathf.Clamp(Mathf.RoundToInt(g * 255f), 0, 255);
                    px[y * size + x] = new Color32(255, 255, 255, a);
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return tex;
        }
    }
}
