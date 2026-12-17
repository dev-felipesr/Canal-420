using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Canal420.Audio;
using Canal420.Core;
using Canal420.Interaction;
using Canal420.UI;

namespace Canal420.Player
{
    public class FlashlightController : MonoBehaviour
    {
        [Header("Configuração do Feixe (Estética Retro Anos 90)")]
        [SerializeField] private Color beamColor = new Color(1.00f, 0.90f, 0.72f);
        [SerializeField] private float baseIntensity = 2.40f;
        [SerializeField] private float beamRange = 10.5f;
        [SerializeField] private float spotAngle = 46f;
        [SerializeField] private float innerSpotAngle = 17f;
        [SerializeField] private Vector3 handLocalOffset = new Vector3(0.18f, -0.17f, 0.22f);

        [Header("Atraso e Balanço Manual")]
        [SerializeField] private float aimFollowSpeed = 13.5f;
        [SerializeField] private float idleSwayAmplitudeDeg = 0.45f;
        [SerializeField] private float idleSwayFrequency = 1.45f;

        [Header("Feixe Focado ([V] / Zoom)")]
        [SerializeField] private float narrowSpotAngle = 24f;
        [SerializeField] private float narrowInnerSpotAngle = 10f;
        [SerializeField] private float narrowBeamRange = 14.5f;
        public const float FocusedGain = 1.75f;
        [SerializeField] private float narrowIntensityMultiplier = FocusedGain;
        [SerializeField] private float focusLerpSpeed = 9.0f;

        [Header("Recuo em Paredes e Rebote Indireto Dinâmico")]
        [SerializeField] private float wallClearanceRadius = 0.065f;
        [SerializeField] private float wallForwardClearance = 0.10f;
        [SerializeField] private float bounceBaseGain = 0.36f;
        [SerializeField] private float bounceRange = 2.65f;

        private PlayerController player;
        private Transform cameraTransform;
        private Transform pivotTransform;
        private Light spotLight;
        private Light bounceLight;
        private Vector3 smoothedLocalHandPos;
        private bool hasInitializedHandPos = false;
        private Vector3 smoothedBouncePos;
        private Vector3 smoothedBounceNormal = Vector3.up;
        private float smoothedBounceIntensity = 0f;
        private Color smoothedBounceColor = new Color(1.00f, 0.90f, 0.72f);
        private bool hasInitializedBouncePos = false;
        private readonly RaycastHit[] pullbackHits = new RaycastHit[8];
        private readonly RaycastHit[] bounceHits = new RaycastHit[8];
        private static readonly int PropBaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int PropColor = Shader.PropertyToID("_Color");
        private static readonly WaitForSeconds WaitFlicker065 = new WaitForSeconds(0.065f);
        private static readonly WaitForSeconds WaitFlicker075 = new WaitForSeconds(0.075f);
        private static readonly WaitForSeconds WaitFlicker135 = new WaitForSeconds(0.135f);
        private static readonly WaitForSeconds WaitFlicker055 = new WaitForSeconds(0.055f);
        private static readonly WaitForSeconds WaitFlicker060 = new WaitForSeconds(0.060f);
        private static readonly WaitForSeconds WaitFlicker050 = new WaitForSeconds(0.050f);

        private bool hasFlashlight = false;
        private bool isLightOn = false;
        private bool forceBlackedOut = false;
        private bool inClimaxOverride = false;
        private bool softShadows = true;
        private float currentFlickerMult = 1f;
        private int preferredShadowResolutionTier = 2;
        private Quaternion smoothedWorldRot = Quaternion.identity;
        private bool hasInitializedRotation = false;
        private Coroutine flickerCoroutine;
        private Coroutine climaxTrembleCoroutine;

        private bool isFocusBeamToggleOn = false;
        private float focusBeamBlend01 = 0f;

        private float externalAnomaly01 = 0f;
        private float currentAnomaly01 = 0f;
        private float anomalyIntensityMult = 1f;
        private float anomalySampleTimer = 0f;
        private float anomalyBuzzCooldown = 0f;
        private bool anomalyTargetsCached = false;
        private Transform cachedWatcherD3Figure;
        private Transform cachedWatcherD2Figure;
        private Transform cachedTvSala;
        private TVController cachedTvController;
        private Transform cachedLockedCorridorDoor;
        private DoorInteractable cachedCorridorDoorScript;

        internal float BeamRangeRef => beamRange;
        internal float SpotAngleRef => spotAngle;
        internal float ExternalAnomaly01Ref => externalAnomaly01;
        internal float AnomalyIntensityMultRef => anomalyIntensityMult;

        // First-pickup instruction pill positioned right in front of the flashlight side ("[F] Ligar/Desligar")
        private GameObject hintCanvasObj;
        private CanvasGroup hintCanvasGroup;
        private Text hintText;
        private bool hasShownFirstPickupHint = false;
        private float hintRemainingTimer = 0f;
        private float hintCurrentAlpha = 0f;

        public bool HasFlashlight => hasFlashlight;
        public bool IsLightOn => hasFlashlight && isLightOn && !forceBlackedOut;
        public bool IsClimaxOverrideActive => inClimaxOverride;
        public bool IsFocusBeamActive => focusBeamBlend01 > 0.15f;
        public float FocusBeamBlend01 => focusBeamBlend01;
        public float CurrentAnomalyIntensity => currentAnomaly01;
        public Light FlashlightSpotLight => spotLight;

        private void Awake()
        {
            player = GetComponent<PlayerController>();
            ResolveCameraAndEnsureRig();
            ApplyLightStateImmediate();
            InputFacade.OnBindingsChanged += RefreshHintText;
            LocalizationService.OnLanguageChanged += RefreshHintText;
        }

        private void OnDisable()
        {
            if (flickerCoroutine != null)
            {
                StopCoroutine(flickerCoroutine);
                flickerCoroutine = null;
            }
            if (climaxTrembleCoroutine != null)
            {
                StopCoroutine(climaxTrembleCoroutine);
                climaxTrembleCoroutine = null;
            }
            inClimaxOverride = false;
            currentFlickerMult = 1f;
            ResetFocusAndAnomalyState();
            HideHintImmediate();
            DisableBounceLightImmediate();
        }

        private void OnDestroy()
        {
            InputFacade.OnBindingsChanged -= RefreshHintText;
            LocalizationService.OnLanguageChanged -= RefreshHintText;
            if (bounceLight != null)
            {
                if (Application.isPlaying) Destroy(bounceLight.gameObject);
                else DestroyImmediate(bounceLight.gameObject);
                bounceLight = null;
            }
            if (hintCanvasObj != null)
            {
                if (Application.isPlaying) Destroy(hintCanvasObj);
                else DestroyImmediate(hintCanvasObj);
                hintCanvasObj = null;
            }
        }

        public void ResolveCameraAndEnsureRig()
        {
            if (player == null)
            {
                player = GetComponent<PlayerController>();
            }

            if (cameraTransform == null)
            {
                if (player != null && player.CameraTransform != null)
                {
                    cameraTransform = player.CameraTransform;
                }
                else
                {
                    Camera childCam = GetComponentInChildren<Camera>(true);
                    if (childCam != null) cameraTransform = childCam.transform;
                }
            }

            if (cameraTransform == null) return;

            Transform existingPivot = cameraTransform.Find("Lanterna_Mao_Pivot");
            if (existingPivot != null)
            {
                pivotTransform = existingPivot;
            }
            else
            {
                GameObject pivotGo = new GameObject("Lanterna_Mao_Pivot");
                pivotTransform = pivotGo.transform;
                pivotTransform.SetParent(cameraTransform, false);
            }

            pivotTransform.localPosition = handLocalOffset;
            pivotTransform.localRotation = Quaternion.identity;
            pivotTransform.localScale = Vector3.one;

            spotLight = pivotTransform.GetComponent<Light>();
            if (spotLight == null)
            {
                spotLight = pivotTransform.gameObject.AddComponent<Light>();
            }

            spotLight.type = LightType.Spot;
            spotLight.color = beamColor;
            spotLight.range = beamRange;
            spotLight.spotAngle = spotAngle;
            spotLight.innerSpotAngle = innerSpotAngle;
            spotLight.shadows = softShadows ? LightShadows.Soft : LightShadows.Hard;
            spotLight.shadowNearPlane = 0.06f;
            spotLight.shadowBias = 0.04f;
            spotLight.shadowNormalBias = 0.12f;
            UniversalAdditionalLightData urpLightData = spotLight.GetComponent<UniversalAdditionalLightData>();
            if (urpLightData == null) urpLightData = spotLight.gameObject.AddComponent<UniversalAdditionalLightData>();
            urpLightData.usePipelineSettings = false;
            if (Application.isPlaying)
            {
                urpLightData.additionalLightsShadowResolutionTier = preferredShadowResolutionTier;
            }
            spotLight.intensity = 0f;
            spotLight.enabled = false;
            smoothedLocalHandPos = handLocalOffset;
            hasInitializedHandPos = true;
        }

        public void SetEquipped(bool equipped, bool turnOnImmediately = false, bool playSound = false)
        {
            ResolveCameraAndEnsureRig();

            if (flickerCoroutine != null)
            {
                StopCoroutine(flickerCoroutine);
                flickerCoroutine = null;
            }
            if (climaxTrembleCoroutine != null)
            {
                StopCoroutine(climaxTrembleCoroutine);
                climaxTrembleCoroutine = null;
            }

            bool newlyEquipped = equipped && !hasFlashlight;
            hasFlashlight = equipped;
            forceBlackedOut = false;
            inClimaxOverride = false;
            currentFlickerMult = 1f;
            isLightOn = equipped && turnOnImmediately;

            if (!equipped)
            {
                ResetFocusAndAnomalyState();
                hasShownFirstPickupHint = false;
                HideHintImmediate();
            }
            else if (newlyEquipped && !hasShownFirstPickupHint && Application.isPlaying)
            {
                hasShownFirstPickupHint = true;
                ShowFirstPickupHint();
            }

            if (cameraTransform != null)
            {
                smoothedWorldRot = cameraTransform.rotation;
                hasInitializedRotation = true;
            }

            ApplyLightStateImmediate();

            if (playSound && Canal420AudioManager.Instance != null)
            {
                Canal420AudioManager.Instance.PlayFoley2D(FoleySoundId.FlashlightClick, 0.85f, isLightOn ? 1.04f : 0.92f);
            }
        }

        public void SetLightOn(bool on, bool playSound = true)
        {
            if (!hasFlashlight || forceBlackedOut) return;

            ResolveCameraAndEnsureRig();
            bool changed = isLightOn != on;
            isLightOn = on;
            ApplyLightStateImmediate();

            if (changed && hintRemainingTimer > 1.2f)
            {
                hintRemainingTimer = 1.2f;
            }

            if (changed && playSound && Canal420AudioManager.Instance != null)
            {
                Canal420AudioManager.Instance.PlayFoley2D(FoleySoundId.FlashlightClick, 0.82f, isLightOn ? 1.04f : 0.90f);
            }
        }

        public void SetShadowQuality(bool useSoftShadows)
        {
            softShadows = useSoftShadows;
            if (spotLight != null)
            {
                spotLight.shadows = softShadows ? LightShadows.Soft : LightShadows.Hard;
            }
        }

        public void SetShadowResolutionTier(int tier)
        {
            preferredShadowResolutionTier = Mathf.Clamp(tier, 0, 2);
            if (Application.isPlaying && spotLight != null && spotLight.TryGetComponent(out UniversalAdditionalLightData urpLightData))
            {
                urpLightData.additionalLightsShadowResolutionTier = preferredShadowResolutionTier;
            }
        }

        public void ForceBlackout(bool blackedOut)
        {
            forceBlackedOut = blackedOut;
            if (blackedOut)
            {
                if (flickerCoroutine != null)
                {
                    StopCoroutine(flickerCoroutine);
                    flickerCoroutine = null;
                }
                if (climaxTrembleCoroutine != null)
                {
                    StopCoroutine(climaxTrembleCoroutine);
                    climaxTrembleCoroutine = null;
                }
                ResetFocusAndAnomalyState();
                HideHintImmediate();
            }
            else
            {
                currentFlickerMult = 1f;
            }
            ApplyLightStateImmediate();
        }

        public void TriggerFlickerBurst(float duration = 0.65f, bool endOff = false)
        {
            if (!hasFlashlight || !isActiveAndEnabled) return;
            if (flickerCoroutine != null)
            {
                StopCoroutine(flickerCoroutine);
            }
            flickerCoroutine = StartCoroutine(FlickerBurstRoutine(duration, endOff));
        }

        private IEnumerator FlickerBurstRoutine(float duration, bool endOff)
        {
            float elapsed = 0f;
            float total = Mathf.Max(0.12f, duration);
            while (elapsed < total)
            {
                elapsed += Time.deltaTime;
                float roll = Mathf.PerlinNoise(elapsed * 26f, 1.37f);
                currentFlickerMult = roll > 0.42f ? Mathf.Lerp(0.18f, 1.05f, roll) : 0f;
                ApplyLightStateImmediate();
                yield return null;
            }

            currentFlickerMult = 1f;
            if (endOff)
            {
                isLightOn = false;
            }
            ApplyLightStateImmediate();
            flickerCoroutine = null;
        }

        /// <summary>
        /// Phase 3 climax choreography: flashlight sputters twice with realistic filament drop-outs
        /// and then dies into total blackout for blackoutDuration seconds (default 0.80s).
        /// </summary>
        public IEnumerator RunClimaxDoubleFlickerAndBlackoutRoutine(float blackoutDuration = 0.80f)
        {
            ResolveCameraAndEnsureRig();
            if (flickerCoroutine != null)
            {
                StopCoroutine(flickerCoroutine);
                flickerCoroutine = null;
            }
            if (climaxTrembleCoroutine != null)
            {
                StopCoroutine(climaxTrembleCoroutine);
                climaxTrembleCoroutine = null;
            }

            inClimaxOverride = true;
            ResetFocusAndAnomalyState();
            HideHintImmediate();

            if (!hasFlashlight)
            {
                forceBlackedOut = true;
                ApplyLightStateImmediate();
                yield return new WaitForSeconds(Mathf.Max(0.10f, blackoutDuration));
                yield break;
            }

            forceBlackedOut = false;
            isLightOn = true;

            // Flicker 1: sudden dip -> drop -> partial recovery
            currentFlickerMult = 0.16f;
            ApplyLightStateImmediate();
            if (Canal420AudioManager.Instance != null)
            {
                Canal420AudioManager.Instance.PlayFoley2D(FoleySoundId.BulbFlickerBuzz, 0.36f, 1.18f);
            }
            yield return WaitFlicker065;

            currentFlickerMult = 0f;
            ApplyLightStateImmediate();
            yield return WaitFlicker075;

            currentFlickerMult = 0.84f;
            ApplyLightStateImmediate();
            yield return WaitFlicker135;

            // Flicker 2: double sputter -> total cut
            currentFlickerMult = 0.22f;
            ApplyLightStateImmediate();
            if (Canal420AudioManager.Instance != null)
            {
                Canal420AudioManager.Instance.PlayFoley2D(FoleySoundId.FlashlightClick, 0.42f, 0.82f);
            }
            yield return WaitFlicker055;

            currentFlickerMult = 0f;
            ApplyLightStateImmediate();
            yield return WaitFlicker060;

            currentFlickerMult = 0.48f;
            ApplyLightStateImmediate();
            yield return WaitFlicker050;

            // Total flashlight blackout for blackoutDuration (0.80s)
            currentFlickerMult = 0f;
            forceBlackedOut = true;
            ApplyLightStateImmediate();
            yield return new WaitForSeconds(Mathf.Max(0.10f, blackoutDuration));
        }

        /// <summary>
        /// Brings the flashlight back in a weak, trembling dying beam during the climax suspense hold.
        /// </summary>
        public void StartClimaxWeakTremble(float minMult = 0.24f, float maxMult = 0.56f)
        {
            ResolveCameraAndEnsureRig();
            if (flickerCoroutine != null)
            {
                StopCoroutine(flickerCoroutine);
                flickerCoroutine = null;
            }
            if (climaxTrembleCoroutine != null)
            {
                StopCoroutine(climaxTrembleCoroutine);
                climaxTrembleCoroutine = null;
            }

            inClimaxOverride = true;
            ResetFocusAndAnomalyState();
            HideHintImmediate();

            if (!hasFlashlight)
            {
                forceBlackedOut = true;
                ApplyLightStateImmediate();
                return;
            }

            forceBlackedOut = false;
            isLightOn = true;
            currentFlickerMult = Mathf.Lerp(minMult, maxMult, 0.65f);
            ApplyLightStateImmediate();
            if (Canal420AudioManager.Instance != null)
            {
                Canal420AudioManager.Instance.PlayFoley2D(FoleySoundId.FlashlightClick, 0.48f, 0.94f);
            }

            if (Application.isPlaying && isActiveAndEnabled)
            {
                climaxTrembleCoroutine = StartCoroutine(ClimaxWeakTrembleRoutine(minMult, maxMult));
            }
        }

        private IEnumerator ClimaxWeakTrembleRoutine(float minMult, float maxMult)
        {
            float lo = Mathf.Clamp(minMult, 0.08f, 0.90f);
            float hi = Mathf.Clamp(maxMult, lo + 0.05f, 1.0f);
            float t = 0f;
            while (inClimaxOverride && hasFlashlight && !forceBlackedOut)
            {
                t += Time.deltaTime;
                bool reducedFlashing = SettingsStore.GetReducedFlashing();
                float effectiveLo = reducedFlashing ? Mathf.Max(lo, 0.65f) : lo;
                float n = Mathf.PerlinNoise(t * (reducedFlashing ? 6.0f : 17.5f), 4.21f);
                float dip = (!reducedFlashing && Mathf.PerlinNoise(t * 29.0f, 9.73f) < 0.14f) ? 0.12f : 1.0f;
                currentFlickerMult = Mathf.Lerp(effectiveLo, hi, n) * dip;
                ApplyLightStateImmediate();
                yield return null;
            }
            climaxTrembleCoroutine = null;
        }

        public void StopClimaxEffectsAndBlackout()
        {
            if (flickerCoroutine != null)
            {
                StopCoroutine(flickerCoroutine);
                flickerCoroutine = null;
            }
            if (climaxTrembleCoroutine != null)
            {
                StopCoroutine(climaxTrembleCoroutine);
                climaxTrembleCoroutine = null;
            }
            inClimaxOverride = false;
            currentFlickerMult = 1f;
            forceBlackedOut = true;
            ResetFocusAndAnomalyState();
            HideHintImmediate();
            ApplyLightStateImmediate();
        }

        public void SetAnomalyIntensity(float intensity01)
        {
            externalAnomaly01 = Mathf.Clamp01(intensity01);
        }

        private void ResetFocusAndAnomalyState()
        {
            isFocusBeamToggleOn = false;
            focusBeamBlend01 = 0f;
            externalAnomaly01 = 0f;
            currentAnomaly01 = 0f;
            anomalyIntensityMult = 1f;
        }

        private void Update()
        {
            if (MainMenuUI.IsAnyOpen)
                return;

            UpdateFirstPickupHintUI();

            if (!hasFlashlight) return;

            HandleToggleInput();
            UpdateFocusAndAnomaly();
            UpdateHandAimSway();
            UpdateDynamicBounceLight();
        }

        private void HandleToggleInput()
        {
            if (forceBlackedOut || inClimaxOverride || ObjectiveHUD.IsGameplayInputSuppressed ||
                (Cursor.lockState != CursorLockMode.Locked && !PlayerController.BypassCursorLockForTests))
                return;

            if (DayManager.Instance != null && (DayManager.Instance.IsTransitioning || DayManager.Instance.IsDemoEnded))
                return;

            if (player != null && !player.CanLook)
                return;

            bool togglePressed = InputFacade.WasPressedThisFrame(GameVerb.Flashlight);
            if (togglePressed)
            {
                SetLightOn(!isLightOn, playSound: true);
            }

            if (InputFacade.WasPressedThisFrame(GameVerb.FocusFlashlight))
            {
                isFocusBeamToggleOn = !isFocusBeamToggleOn;
                if (IsLightOn && Canal420AudioManager.Instance != null)
                {
                    Canal420AudioManager.Instance.PlayFoley2D(FoleySoundId.FlashlightClick, 0.42f, isFocusBeamToggleOn ? 1.18f : 1.08f);
                }
            }
        }

        private void UpdateFocusAndAnomaly()
        {
            if (inClimaxOverride || forceBlackedOut)
                return;

            bool wantFocus = IsLightOn && (isFocusBeamToggleOn || (player != null && player.IsZooming));
            float prevFocus = focusBeamBlend01;
            focusBeamBlend01 = Mathf.MoveTowards(focusBeamBlend01, wantFocus ? 1f : 0f, Time.deltaTime * focusLerpSpeed);

            anomalyBuzzCooldown = Mathf.Max(0f, anomalyBuzzCooldown - Time.deltaTime);

            float autoAnomaly01 = 0f;
            if (IsLightOn)
            {
                anomalySampleTimer -= Time.deltaTime;
                if (anomalySampleTimer <= 0f)
                {
                    anomalySampleTimer = 0.08f;
                    CacheAnomalyTargetsIfNeeded();
                }

                autoAnomaly01 = EvaluateAutoAnomalyProximity();
            }

            float targetAnomaly = IsLightOn ? Mathf.Max(externalAnomaly01, autoAnomaly01) : 0f;
            currentAnomaly01 = Mathf.MoveTowards(currentAnomaly01, targetAnomaly, Time.deltaTime * 3.5f);

            if (currentAnomaly01 > 0.04f && IsLightOn && flickerCoroutine == null)
            {
                float t = Time.time;
                bool reducedFlashing = SettingsStore.GetReducedFlashing();
                float n = Mathf.PerlinNoise(t * Mathf.Lerp(reducedFlashing ? 4f : 9f, reducedFlashing ? 9f : 22f, currentAnomaly01), 3.71f);
                float microDrop = (!reducedFlashing && Mathf.PerlinNoise(t * 27f, 8.19f) < Mathf.Lerp(0.04f, 0.24f, currentAnomaly01))
                    ? Mathf.Lerp(0.65f, 0.14f, currentAnomaly01)
                    : 1f;
                float minGain = reducedFlashing
                    ? Mathf.Lerp(0.92f, 0.72f, currentAnomaly01)
                    : Mathf.Lerp(0.85f, 0.16f, currentAnomaly01);
                anomalyIntensityMult = Mathf.Lerp(minGain, 1.02f, n) * microDrop;

                if (anomalyBuzzCooldown <= 0f && !ObjectiveHUD.IsBlockingModalOpen && Canal420AudioManager.Instance != null)
                {
                    anomalyBuzzCooldown = Mathf.Lerp(2.6f, 1.6f, currentAnomaly01);
                    Canal420AudioManager.Instance.PlayFoley2D(
                        FoleySoundId.BulbFlickerBuzz,
                        Mathf.Lerp(0.08f, 0.24f, currentAnomaly01),
                        Mathf.Lerp(1.05f, 1.32f, currentAnomaly01)
                    );
                }
            }
            else
            {
                anomalyIntensityMult = Mathf.MoveTowards(anomalyIntensityMult, 1f, Time.deltaTime * 8f);
            }

            if (flickerCoroutine == null && (IsLightOn || Mathf.Abs(prevFocus - focusBeamBlend01) > 0.0001f))
            {
                ApplyLightStateImmediate();
            }
        }

        private void CacheAnomalyTargetsIfNeeded()
        {
            if (anomalyTargetsCached)
                return;

            anomalyTargetsCached = true;
            Scene activeScene = SceneManager.GetActiveScene();
            if (!activeScene.IsValid())
                return;

            GameObject[] roots = activeScene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                GameObject root = roots[i];
                if (root == null) continue;

                if (cachedWatcherD3Figure == null && root.name == "Props_Dia3")
                {
                    cachedWatcherD3Figure = FindDescendantByName(root.transform, "Watcher_Figura_D3");
                }
                else if (cachedWatcherD2Figure == null && root.name == "Props_Dia2")
                {
                    cachedWatcherD2Figure = FindDescendantByName(root.transform, "Watcher_Figura_D2");
                }
                else if (root.name == "Casa_Base")
                {
                    if (cachedTvSala == null)
                    {
                        cachedTvSala = FindDescendantByName(root.transform, "TV_Sala");
                        if (cachedTvSala != null) cachedTvController = cachedTvSala.GetComponent<TVController>();
                    }
                    if (cachedLockedCorridorDoor == null)
                    {
                        cachedLockedCorridorDoor = FindDescendantByName(root.transform, "Porta_Quarto_Pivot");
                        if (cachedLockedCorridorDoor != null) cachedCorridorDoorScript = cachedLockedCorridorDoor.GetComponent<DoorInteractable>();
                    }
                }
            }
        }

        private static Transform FindDescendantByName(Transform parent, string targetName)
        {
            if (parent == null) return null;
            if (parent.name == targetName) return parent;
            for (int i = 0; i < parent.childCount; i++)
            {
                Transform found = FindDescendantByName(parent.GetChild(i), targetName);
                if (found != null) return found;
            }
            return null;
        }

        private float EvaluateAutoAnomalyProximity()
        {
            if (cameraTransform == null)
                return 0f;

            Vector3 origin = cameraTransform.position;
            Vector3 fwd = cameraTransform.forward;
            float maxVal = 0f;

            maxVal = Mathf.Max(maxVal, ScoreWatcherFigure(cachedWatcherD3Figure, origin, fwd));
            maxVal = Mathf.Max(maxVal, ScoreWatcherFigure(cachedWatcherD2Figure, origin, fwd));

            bool isDay3 = DayManager.Instance != null && DayManager.Instance.CurrentDay == GameDay.Day3;
            if (cachedTvSala != null && (isDay3 || (cachedTvController != null && cachedTvController.IsCutsceneActive)))
            {
                Vector3 toTv = cachedTvSala.position + Vector3.up * 0.4f - origin;
                float dist = toTv.magnitude;
                if (dist > 0.1f && dist <= 4.2f)
                {
                    float dot = Vector3.Dot(fwd, toTv / dist);
                    if (dot >= 0.72f)
                    {
                        float distScore = Mathf.InverseLerp(4.2f, 1.2f, dist);
                        float gazeScore = Mathf.InverseLerp(0.72f, 0.96f, dot);
                        maxVal = Mathf.Max(maxVal, Mathf.Lerp(0.25f, 0.60f, distScore * gazeScore));
                    }
                }
            }

            if (isDay3 && cachedLockedCorridorDoor != null && cachedCorridorDoorScript != null && cachedCorridorDoorScript.IsLocked)
            {
                Vector3 doorPos = cachedCorridorDoorScript.GetClosedDoorCenterWorld() + Vector3.up * 1.1f;
                Vector3 toDoor = doorPos - origin;
                float dist = toDoor.magnitude;
                if (dist > 0.1f && dist <= 4.0f)
                {
                    float dot = Vector3.Dot(fwd, toDoor / dist);
                    if (dot >= 0.68f)
                    {
                        float distScore = Mathf.InverseLerp(4.0f, 1.0f, dist);
                        float gazeScore = Mathf.InverseLerp(0.68f, 0.95f, dot);
                        maxVal = Mathf.Max(maxVal, Mathf.Lerp(0.25f, 0.55f, distScore * gazeScore));
                    }
                }
            }

            return maxVal;
        }

        private static float ScoreWatcherFigure(Transform figure, Vector3 origin, Vector3 fwd)
        {
            if (figure == null || !figure.gameObject.activeInHierarchy)
                return 0f;

            Vector3 targetPos = figure.position + Vector3.up * 0.95f;
            Vector3 toTarget = targetPos - origin;
            float dist = toTarget.magnitude;
            if (dist <= 0.1f || dist > 7.5f)
                return 0f;

            float dot = Vector3.Dot(fwd, toTarget / dist);
            if (dot < 0.55f)
                return 0f;

            float distScore = Mathf.InverseLerp(7.5f, 1.6f, dist);
            float gazeScore = Mathf.InverseLerp(0.55f, 0.94f, dot);
            return Mathf.Lerp(0.45f, 1.0f, Mathf.Clamp01(distScore * 0.65f + gazeScore * 0.35f));
        }

        private void UpdateHandAimSway()
        {
            if (cameraTransform == null || pivotTransform == null) return;

            if (!hasInitializedRotation)
            {
                smoothedWorldRot = cameraTransform.rotation;
                hasInitializedRotation = true;
            }
            if (!hasInitializedHandPos)
            {
                smoothedLocalHandPos = handLocalOffset;
                hasInitializedHandPos = true;
            }

            float followT = 1f - Mathf.Exp(-aimFollowSpeed * Time.deltaTime);
            smoothedWorldRot = Quaternion.Slerp(smoothedWorldRot, cameraTransform.rotation, followT);

            float t = Time.time * idleSwayFrequency;
            float swayYaw = Mathf.Sin(t * 0.85f) * idleSwayAmplitudeDeg;
            float swayPitch = Mathf.Cos(t * 1.15f) * (idleSwayAmplitudeDeg * 0.72f);

            Quaternion targetWorldRot = smoothedWorldRot * Quaternion.Euler(swayPitch, swayYaw, 0f);
            pivotTransform.rotation = targetWorldRot;

            // Pull the hand pivot back cleanly when facing walls, doors, or counters so the spot light
            // and its shadowNearPlane never penetrate thin surfaces or leak light into adjacent rooms.
            Vector3 targetLocalPos = handLocalOffset;
            if (Application.isPlaying)
            {
                Vector3 eyePos = cameraTransform.position;
                Vector3 desiredWorldPos = cameraTransform.TransformPoint(handLocalOffset);
                Vector3 toHand = desiredWorldPos - eyePos;
                float handDist = toHand.magnitude;
                if (handDist > 0.001f)
                {
                    float closestDist = handDist + wallForwardClearance;
                    int hitCount = Physics.SphereCastNonAlloc(
                        eyePos, wallClearanceRadius, toHand / handDist, pullbackHits,
                        closestDist, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                    for (int i = 0; i < hitCount; i++)
                    {
                        Collider c = pullbackHits[i].collider;
                        if (c == null || c.transform.IsChildOf(transform)) continue;
                        if (pullbackHits[i].distance < closestDist) closestDist = pullbackHits[i].distance;
                    }
                    float safeFraction = Mathf.Clamp01((closestDist - wallForwardClearance) / handDist);
                    targetLocalPos = Vector3.Lerp(new Vector3(handLocalOffset.x * 0.35f, handLocalOffset.y * 0.65f, 0.04f), handLocalOffset, safeFraction);
                }

                Vector3 resolvedWorldPos = cameraTransform.TransformPoint(targetLocalPos);
                Vector3 beamFwd = targetWorldRot * Vector3.forward;
                float fwdClear = wallForwardClearance + 0.06f;
                int fwdHits = Physics.SphereCastNonAlloc(
                    resolvedWorldPos - beamFwd * 0.04f, wallClearanceRadius * 0.85f, beamFwd, pullbackHits,
                    fwdClear + 0.04f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                float minFwdDist = fwdClear + 0.04f;
                for (int i = 0; i < fwdHits; i++)
                {
                    Collider c = pullbackHits[i].collider;
                    if (c == null || c.transform.IsChildOf(transform)) continue;
                    if (pullbackHits[i].distance < minFwdDist) minFwdDist = pullbackHits[i].distance;
                }
                float excess = (fwdClear + 0.04f) - minFwdDist;
                if (excess > 0f)
                {
                    targetLocalPos.z = Mathf.Max(0.02f, targetLocalPos.z - excess);
                }
            }

            float posFollowT = 1f - Mathf.Exp(-22f * Time.deltaTime);
            smoothedLocalHandPos = Vector3.Lerp(smoothedLocalHandPos, targetLocalPos, posFollowT);
            pivotTransform.localPosition = smoothedLocalHandPos;
        }

        private void EnsureBounceLightCreated()
        {
            if (!Application.isPlaying || bounceLight != null) return;
            GameObject go = new GameObject("Lanterna_Rebote_Indireto") { hideFlags = HideFlags.DontSave };
            bounceLight = go.AddComponent<Light>();
            // Hemispherical diffuse bounce oriented strictly along the hit surface normal back into the room,
            // so reflected light naturally fills the room without ever leaking behind the hit wall or door.
            bounceLight.type = LightType.Spot;
            bounceLight.spotAngle = 148f;
            bounceLight.innerSpotAngle = 60f;
            bounceLight.range = bounceRange;
            bounceLight.shadows = LightShadows.None;
            bounceLight.color = beamColor;
            bounceLight.intensity = 0f;
            bounceLight.enabled = false;
        }

        private void DisableBounceLightImmediate()
        {
            smoothedBounceIntensity = 0f;
            hasInitializedBouncePos = false;
            if (bounceLight != null)
            {
                bounceLight.intensity = 0f;
                bounceLight.enabled = false;
            }
        }

        private void UpdateDynamicBounceLight()
        {
            if (!Application.isPlaying) return;
            if (spotLight == null || !spotLight.enabled || spotLight.intensity <= 0.02f || forceBlackedOut || pivotTransform == null)
            {
                DisableBounceLightImmediate();
                return;
            }

            EnsureBounceLightCreated();
            if (bounceLight == null) return;

            float maxProbeDist = Mathf.Min(spotLight.range, 7.5f);
            int hits = Physics.RaycastNonAlloc(
                pivotTransform.position, pivotTransform.forward, bounceHits,
                maxProbeDist, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);

            bool foundHit = false;
            RaycastHit closest = default;
            float bestDist = float.MaxValue;
            for (int i = 0; i < hits; i++)
            {
                Collider c = bounceHits[i].collider;
                if (c == null || c.transform.IsChildOf(transform)) continue;
                if (bounceHits[i].distance < bestDist && bounceHits[i].distance > 0.08f)
                {
                    bestDist = bounceHits[i].distance;
                    closest = bounceHits[i];
                    foundHit = true;
                }
            }

            float targetIntensity = 0f;
            Color targetColor = spotLight.color;
            Vector3 targetPos = smoothedBouncePos;
            Vector3 targetNormal = smoothedBounceNormal;

            if (foundHit)
            {
                targetNormal = closest.normal.sqrMagnitude > 0.001f ? closest.normal.normalized : -pivotTransform.forward;
                targetPos = closest.point + targetNormal * 0.08f;
                Color surfColor = new Color(0.55f, 0.52f, 0.48f, 1f);
                Renderer rend = closest.collider.GetComponent<Renderer>() ?? closest.collider.GetComponentInParent<Renderer>();
                if (rend != null && rend.sharedMaterial != null)
                {
                    Material mat = rend.sharedMaterial;
                    if (mat.HasProperty(PropBaseColor)) surfColor = mat.GetColor(PropBaseColor);
                    else if (mat.HasProperty(PropColor)) surfColor = mat.GetColor(PropColor);
                }

                float albedoLum = Mathf.Clamp(surfColor.grayscale, 0.14f, 0.85f);
                Color bounced = Color.Lerp(spotLight.color, spotLight.color * surfColor, 0.45f);
                Color.RGBToHSV(bounced, out float h, out float s, out float v);
                targetColor = Color.HSVToRGB(h, Mathf.Min(s, 0.40f), Mathf.Max(v, 0.40f));

                float powerRatio = spotLight.intensity / Mathf.Max(0.1f, baseIntensity);
                float distFalloff = 1f / (1f + 0.48f * bestDist * bestDist);
                targetIntensity = bounceBaseGain * albedoLum * distFalloff * powerRatio;
            }

            if (!hasInitializedBouncePos && foundHit)
            {
                smoothedBouncePos = targetPos;
                smoothedBounceNormal = targetNormal;
                smoothedBounceColor = targetColor;
                hasInitializedBouncePos = true;
            }
            else if (foundHit)
            {
                float posT = 1f - Mathf.Exp(-18f * Time.deltaTime);
                smoothedBouncePos = Vector3.Lerp(smoothedBouncePos, targetPos, posT);
                Vector3 nextNorm = Vector3.Slerp(smoothedBounceNormal, targetNormal, posT);
                smoothedBounceNormal = nextNorm.sqrMagnitude > 0.001f ? nextNorm.normalized : targetNormal;
                smoothedBounceColor = Color.Lerp(smoothedBounceColor, targetColor, 1f - Mathf.Exp(-12f * Time.deltaTime));
            }

            float intT = 1f - Mathf.Exp(-(targetIntensity < smoothedBounceIntensity ? 26f : 14f) * Time.deltaTime);
            smoothedBounceIntensity = Mathf.Lerp(smoothedBounceIntensity, targetIntensity, intT);

            bool active = smoothedBounceIntensity > 0.002f;
            bounceLight.enabled = active;
            if (active)
            {
                bounceLight.transform.SetPositionAndRotation(smoothedBouncePos, Quaternion.LookRotation(smoothedBounceNormal));
                bounceLight.color = smoothedBounceColor;
                bounceLight.intensity = smoothedBounceIntensity;
                bounceLight.range = bounceRange;
            }
            else
            {
                bounceLight.intensity = 0f;
            }
        }

        private void ApplyLightStateImmediate()
        {
            if (spotLight == null) return;

            float effectiveFocus = inClimaxOverride ? 0f : focusBeamBlend01;
            float effectiveAnomaly = inClimaxOverride ? 0f : currentAnomaly01;
            float effectiveAnomalyMult = inClimaxOverride ? 1f : anomalyIntensityMult;

            spotLight.spotAngle = Mathf.Lerp(spotAngle, narrowSpotAngle, effectiveFocus);
            spotLight.innerSpotAngle = Mathf.Lerp(innerSpotAngle, narrowInnerSpotAngle, effectiveFocus);
            spotLight.range = Mathf.Lerp(beamRange, narrowBeamRange, effectiveFocus);

            float focusIntMult = Mathf.Lerp(1f, narrowIntensityMultiplier, effectiveFocus);
            bool shouldEnable = hasFlashlight && isLightOn && !forceBlackedOut && currentFlickerMult > 0.02f;
            spotLight.enabled = shouldEnable;
            // Sustained paranormal proximity chills the beam slightly; sudden voltage dips shift
            // the incandescent filament physically warmer (all endpoints remain strictly sat <= 0.44).
            Color activeTint = Color.Lerp(beamColor, new Color(0.86f, 0.91f, 0.96f), effectiveAnomaly * 0.18f);
            float combinedDip = currentFlickerMult * effectiveAnomalyMult;
            if (combinedDip < 0.78f)
            {
                float filamentCool = Mathf.InverseLerp(0.78f, 0.18f, combinedDip);
                activeTint = Color.Lerp(activeTint, new Color(1.00f, 0.74f, 0.56f), filamentCool * 0.55f);
            }
            spotLight.color = activeTint;
            spotLight.intensity = shouldEnable ? (baseIntensity * focusIntMult * combinedDip) : 0f;
            if (!shouldEnable || spotLight.intensity <= 0.02f)
            {
                DisableBounceLightImmediate();
            }
            else if (bounceLight != null && bounceLight.enabled && combinedDip < 0.78f)
            {
                // Snap indirect bounce down instantly during climax double-flickers and paranormal dips
                bounceLight.intensity = Mathf.Min(bounceLight.intensity, smoothedBounceIntensity * combinedDip);
            }
        }

        private void ShowFirstPickupHint()
        {
            EnsureHintUI();
            hintRemainingTimer = 8.0f;
            if (hintCanvasObj != null)
            {
                hintCanvasObj.SetActive(true);
            }
        }

        private void HideHintImmediate()
        {
            hintRemainingTimer = 0f;
            hintCurrentAlpha = 0f;
            if (hintCanvasGroup != null) hintCanvasGroup.alpha = 0f;
            if (hintCanvasObj != null) hintCanvasObj.SetActive(false);
        }

        private void UpdateFirstPickupHintUI()
        {
            if (hintCanvasObj == null || !hintCanvasObj.activeSelf || hintCanvasGroup == null)
                return;

            bool blocked = forceBlackedOut
                || ObjectiveHUD.IsGameplayInputSuppressed
                || (DayManager.Instance != null && (DayManager.Instance.IsTransitioning || DayManager.Instance.IsDemoEnded));

            if (!blocked && hintRemainingTimer > 0f)
            {
                hintRemainingTimer = Mathf.Max(0f, hintRemainingTimer - Time.unscaledDeltaTime);
            }

            float targetAlpha = (!blocked && hintRemainingTimer > 0f) ? 1f : 0f;
            hintCurrentAlpha = Mathf.MoveTowards(hintCurrentAlpha, targetAlpha, Time.unscaledDeltaTime * (targetAlpha > 0f ? 4.5f : 2.2f));
            hintCanvasGroup.alpha = hintCurrentAlpha;

            if (hintRemainingTimer <= 0f && hintCurrentAlpha <= 0.01f)
            {
                hintCanvasObj.SetActive(false);
            }
        }

        private void EnsureHintUI()
        {
            if (hintCanvasObj != null) return;

            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            hintCanvasObj = new GameObject("HUD_Lanterna_Instrucao");
            Canvas canvas = hintCanvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 48;

            CanvasScaler scaler = hintCanvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            // Positioned in front of the right-hand flashlight quadrant (lower-right front view)
            GameObject pillObj = new GameObject("Lanterna_Hint_Pill");
            pillObj.transform.SetParent(hintCanvasObj.transform, false);
            RectTransform pillRect = pillObj.AddComponent<RectTransform>();
            pillRect.anchorMin = new Vector2(0.5f, 0.5f);
            pillRect.anchorMax = new Vector2(0.5f, 0.5f);
            pillRect.pivot = new Vector2(0.5f, 0.5f);
            pillRect.anchoredPosition = new Vector2(280f, -150f);
            pillRect.sizeDelta = new Vector2(280f, 44f);

            Image bg = pillObj.AddComponent<Image>();
            bg.color = new Color(0.04f, 0.04f, 0.045f, 0.72f);
            bg.raycastTarget = false;

            hintCanvasGroup = pillObj.AddComponent<CanvasGroup>();
            hintCanvasGroup.alpha = 0f;
            hintCanvasGroup.blocksRaycasts = false;
            hintCanvasGroup.interactable = false;

            GameObject textObj = new GameObject("Lanterna_Hint_Text");
            textObj.transform.SetParent(pillObj.transform, false);
            RectTransform textRect = textObj.AddComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(12f, 4f);
            textRect.offsetMax = new Vector2(-12f, -4f);

            Text txt = textObj.AddComponent<Text>();
            hintText = txt;
            txt.font = font;
            txt.fontSize = 18;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.color = new Color(0.95f, 0.93f, 0.86f, 0.96f);
            RefreshHintText();
            txt.raycastTarget = false;

            Outline outline = textObj.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.85f);
            outline.effectDistance = new Vector2(1f, -1f);

            hintCanvasObj.SetActive(false);
        }

        private void RefreshHintText(string _) => RefreshHintText();

        private void RefreshHintText()
        {
            if (hintText != null)
            {
                hintText.text = LocalizationService.Format(
                    "hud.flashlight_hint",
                    "[{0}] Ligar/Desligar",
                    InputFacade.GetBindingDisplayString(GameVerb.Flashlight));
            }
        }
    }
}
