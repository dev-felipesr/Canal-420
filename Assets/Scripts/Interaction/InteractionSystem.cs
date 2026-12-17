using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using Canal420.Audio;
using Canal420.Core;
using Canal420.Effects;
using Canal420.Player;
using Canal420.Puzzles;
using Canal420.UI;

namespace Canal420.Interaction
{
    public enum DocumentStyle
    {
        HandwrittenNote = 0,
        CorporateMemo = 1,
        MedicalPrescription = 2,
        NewspaperClipping = 3
    }

    public class InteractionSystem : MonoBehaviour
    {
        public static InteractionSystem Instance { get; private set; }

        [Header("Alcance e Magnetismo de Mira")]
        [SerializeField] private Transform raycastOrigin;
        [SerializeField] private float interactionDistance = 3.25f;
        [SerializeField] private float assistSphereRadius = 0.15f;
        [SerializeField] private float maxAssistAngle = 14f;
        [SerializeField] private float targetRetentionGrace = 0.12f;
        [SerializeField] private LayerMask interactableLayers = ~0;
        [SerializeField] private bool allowLeftMouseClick = true;

        [Header("Velocidade de Digitação da Fala")]
        [SerializeField] private float subtitleCharsPerSecond = 40f;

        [Header("HUD Opcional (Criado automaticamente em Runtime)")]
        [SerializeField] private bool autoCreateGreyboxHUD = true;
        [SerializeField] private Image crosshairImage;
        [SerializeField] private Text promptText;
        [SerializeField] private Text subtitleText;
        [SerializeField] private CanvasGroup subtitleCanvasGroup;
        private PlayerController playerController;
        private TVController cachedTvController;
        private IInteractable currentInteractable;
        private Collider currentInteractableCollider;
        private float lastValidHitTime = -10f;
        private GameObject runtimeCanvasObject;
        private CanvasGroup promptCanvasGroup;
        private RectTransform promptTextRect;
        private string lastFormattedPrompt = string.Empty;
        private string cachedRawPromptLabel = null;
        private string cachedFormattedPromptString = "[E] Examinar";
        private readonly Dictionary<EntityId, bool> wallOrDoorClassifierCache = new Dictionary<EntityId, bool>(128);
        private float lastAppliedPromptAlpha = -1f;
        private Vector2 lastAppliedCrosshairSize = new Vector2(-1f, -1f);
        private Color lastAppliedCrosshairColor = new Color(-1f, -1f, -1f, -1f);
        private float lastAppliedSubtitleAlpha = -1f;
        private float lastAppliedToastAlpha = -1f;
        private float lastAppliedToastPosX = float.NaN;

        internal IInteractable CurrentInteractableRef => currentInteractable;
        internal void PerformSmartInteractionSearchForTests() => PerformSmartInteractionSearch();

        private readonly RaycastHit[] directHitBuffer = new RaycastHit[32];
        private readonly RaycastHit[] sphereHitBuffer = new RaycastHit[48];
        private readonly RaycastHit[] wallHitBuffer = new RaycastHit[24];
        private readonly RaycastHit[] losHitBuffer = new RaycastHit[24];

        private sealed class RaycastHitDistanceComparer : IComparer<RaycastHit>
        {
            public int Compare(RaycastHit a, RaycastHit b) => a.distance.CompareTo(b.distance);
        }

        private static readonly RaycastHitDistanceComparer HitDistanceComparer = new RaycastHitDistanceComparer();

        private string overridePromptMessage = string.Empty;

        private float suppressInteractUntilUnscaledTime = -1f;
        private int suppressInteractFrame = -1;

        private enum ReticleState
        {
            Dot = 0,
            Eye = 1,
            Hand = 2,
            Page = 3,
            KeyLock = 4
        }

        private readonly Texture2D[] reticleTextures = new Texture2D[5];
        private readonly Sprite[] reticleSprites = new Sprite[5];
        private ReticleState currentReticleState = ReticleState.Dot;
        private bool reticleSpritesBuilt = false;

        private struct SubtitleQueueEntry
        {
            public string message;
            public float duration;
            public bool instantFull;
            public Color textColor;
            public FontStyle fontStyle;
            public bool hasVoiceOverride;
            public SpeechVoiceType voiceOverride;
        }

        private readonly Queue<SubtitleQueueEntry> subtitleQueue = new Queue<SubtitleQueueEntry>(8);
        private const int MaxSubtitleQueueCount = 12;

        private RectTransform subtitleContainerRect;
        private Image subtitleBackdropImage;
        private LayoutElement subtitleTextLayoutElement;
        private string fullSubtitleMessage = string.Empty;
        private string currentSpeakerRichPrefix = string.Empty;
        private string currentSpeakerPlainPrefix = string.Empty;
        private string currentPlainSubtitleBody = string.Empty;
        private int revealedCharCount = 0;
        private float charRevealAccumulator = 0f;
        private SpeechVoiceType currentSubtitleVoice = SpeechVoiceType.CianThought;
        private float postRevealHoldTimer = 0f;
        private float subtitleCurrentAlpha = 0f;
        private bool isShowingSubtitle = false;
        private Coroutine dissociationSubtitleCoroutine;
        private float subtitleScale = 1.0f;
        private bool instantSubtitles = false;
        private const int BaseSubtitleFontSize = 24;

        private static readonly Color DefaultSubtitleColor = new Color(0.918f, 0.902f, 0.863f, 1f);
        private static readonly Color DissociationTruthColor = new Color(0.92f, 0.78f, 0.74f, 1f);

        // Corner VHS Pickup Toast
        private readonly Queue<InventoryItemDef> pickupToastQueue = new Queue<InventoryItemDef>(6);
        private CanvasGroup toastCanvasGroup;
        private RectTransform toastRect;
        private Text toastTitleText;
        private Text toastHintText;
        private bool isShowingToast = false;
        private float toastTimer = 0f;
        private float toastAlpha = 0f;

        private GameObject documentPanelObj;
        private CanvasGroup documentCanvasGroup;
        private Image paperSheetImage;
        private Image paperRuleImage;
        private Text documentHeaderStampText;
        private Text documentTitleText;
        private Text documentBodyText;
        private Text documentCloseBtnText;
        private ScrollRect documentScrollRect;
        private bool isDocumentOpen = false;
        private int documentOpenedFrame = -1;
        private float documentOpenUnscaledTime = 0f;
        private Action onDocumentClosedCallback;

        public bool IsDocumentOpen => isDocumentOpen;
        public bool IsShowingSubtitle => isShowingSubtitle || subtitleQueue.Count > 0;
        public bool IsInteractionSuppressed => Time.frameCount <= suppressInteractFrame || Time.unscaledTime < suppressInteractUntilUnscaledTime;

        public bool HasAnyModalOpen => ObjectiveHUD.IsAnyBlockingModalActive();
        internal bool IsTuningTV => IsTvCutsceneActive() && cachedTvController.IsTuningDay1;
        internal bool IsPlayingDay2News => IsTvCutsceneActive() && cachedTvController.IsPlayingDay2News;
        internal bool IsGameplayCameraAvailable =>
            (playerController == null || (playerController.CanLook && !playerController.IsRestrictedLook))
            && !IsTvCutsceneActive();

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
            playerController = GetComponent<PlayerController>();

            if (raycastOrigin == null)
            {
                if (playerController != null && playerController.CameraTransform != null)
                {
                    raycastOrigin = playerController.CameraTransform;
                }
                else
                {
                    Camera cam = GetComponentInChildren<Camera>();
                    if (cam != null) raycastOrigin = cam.transform;
                }
            }

            if (interactionDistance < 3.1f)
            {
                interactionDistance = 3.25f;
            }

            int excludedMask = (1 << 2);
            int playerLayer = LayerMask.NameToLayer("Player");
            if (playerLayer >= 0) excludedMask |= (1 << playerLayer);
            int volumetricLayer = LayerMask.NameToLayer("VolumetricFX");
            if (volumetricLayer >= 0) excludedMask |= (1 << volumetricLayer);
            int previewLayer = LayerMask.NameToLayer("InventoryPreview3D");
            if (previewLayer >= 0) excludedMask |= (1 << previewLayer);
            interactableLayers &= ~excludedMask;

            subtitleScale = SettingsStore.GetSubtitleScale();
            instantSubtitles = SettingsStore.GetInstantSubtitles();

            if (autoCreateGreyboxHUD && (promptText == null || subtitleText == null))
            {
                EnsureEventSystemExists();
                BuildRuntimeGreyboxHUD();
            }

            EnsureReticleSprites();
            ApplySubtitlePreferencesToText();
            InventoryState.OnItemAdded += HandleInventoryItemAdded;
            LocalizationService.OnLanguageChanged += RefreshLocalizedTexts;
            InputFacade.OnBindingsChanged += RefreshLocalizedTexts;
        }

        private void OnDisable()
        {
            if (!isDocumentOpen) return;
            onDocumentClosedCallback = null;
            CloseDocument(restorePlayerControls: ObjectiveHUD.CanReturnToGameplay());
        }

        private void OnDestroy()
        {
            InventoryState.OnItemAdded -= HandleInventoryItemAdded;
            LocalizationService.OnLanguageChanged -= RefreshLocalizedTexts;
            InputFacade.OnBindingsChanged -= RefreshLocalizedTexts;

            if (isDocumentOpen)
            {
                isDocumentOpen = false;
                ModalCoordinator.PopModal(ModalId.DocumentReader, playerController, restoreControls: false);
            }
            if (Instance == this) Instance = null;

            for (int i = 0; i < reticleSprites.Length; i++)
            {
                if (reticleSprites[i] != null)
                {
                    Destroy(reticleSprites[i]);
                    reticleSprites[i] = null;
                }
            }
            for (int i = 0; i < reticleTextures.Length; i++)
            {
                if (reticleTextures[i] != null)
                {
                    Destroy(reticleTextures[i]);
                    reticleTextures[i] = null;
                }
            }

            if (runtimeCanvasObject != null) Destroy(runtimeCanvasObject);
            wallOrDoorClassifierCache.Clear();
        }

        public void SetSubtitlePreferences(float scale, bool instant)
        {
            subtitleScale = Mathf.Clamp(scale, 0.85f, 1.35f);
            instantSubtitles = instant;
            ApplySubtitlePreferencesToText();
        }

        private void ApplySubtitlePreferencesToText()
        {
            if (subtitleText == null)
                return;

            subtitleText.fontSize = Mathf.RoundToInt(BaseSubtitleFontSize * subtitleScale);
            subtitleText.supportRichText = true;
            if (isShowingSubtitle && !string.IsNullOrEmpty(currentPlainSubtitleBody))
            {
                PreconfigureSubtitleBoxWidthForFullMessage(BuildPlainMeasureText());
                if (revealedCharCount >= currentPlainSubtitleBody.Length)
                {
                    subtitleText.text = BuildFormattedVisibleSubtitle(currentPlainSubtitleBody.Length);
                }
            }
        }

        public void SuppressInteractionBriefly(float durationSeconds = 0.24f)
        {
            suppressInteractFrame = Time.frameCount;
            suppressInteractUntilUnscaledTime = Mathf.Max(suppressInteractUntilUnscaledTime, Time.unscaledTime + durationSeconds);
        }

        private void Update()
        {
            UpdateSubtitleTypewriterAndFade();
            UpdatePickupToast();

            if (isDocumentOpen)
            {
                ClearCurrentInteractableImmediate();
                SetCrosshairVisible(false);
                UpdateDocumentViewer();
                return;
            }

            if (!CanUseInteractionRay())
            {
                ClearCurrentInteractableImmediate();
                SetCrosshairVisible(false);
                return;
            }

            bool inTvCutscene = IsTvCutsceneActive();

            if (!string.IsNullOrEmpty(overridePromptMessage))
            {
                SetCrosshairVisible(!inTvCutscene);
                currentInteractable = null;
                ShowPromptSmooth(overridePromptMessage, highlightedCrosshair: false, reticleState: ReticleState.Dot);
                return;
            }

            if (inTvCutscene)
            {
                ClearCurrentInteractableImmediate();
                SetCrosshairVisible(false);
                return;
            }

            SetCrosshairVisible(true);
            PerformSmartInteractionSearch();
            HandleInteractInput();
        }

        private bool IsTvCutsceneActive()
        {
            if (cachedTvController == null)
            {
                cachedTvController = FindAnyObjectByType<TVController>();
            }
            return cachedTvController != null && cachedTvController.IsCutsceneActive;
        }

        private bool CanUseInteractionRay()
        {
            if (raycastOrigin == null) return false;
            if (ObjectiveHUD.IsGameplayInputSuppressed) return false;
            if (DayManager.Instance != null &&
                (DayManager.Instance.IsTransitioning ||
                 DayManager.Instance.IsDemoEnded ||
                 DayManager.Instance.CurrentDay == GameDay.Day4_Prelude))
            {
                return false;
            }
            if (Cursor.lockState != CursorLockMode.Locked) return false;
            if (playerController != null && !playerController.CanLook) return false;
            return true;
        }

        private void PerformSmartInteractionSearch()
        {
            Vector3 origin = raycastOrigin.position;
            Vector3 forward = raycastOrigin.forward;
            Ray centerRay = new Ray(origin, forward);

            int directHitCount = Physics.RaycastNonAlloc(
                centerRay,
                directHitBuffer,
                interactionDistance,
                interactableLayers,
                QueryTriggerInteraction.Ignore
            );

            if (directHitCount > 1)
            {
                Array.Sort(directHitBuffer, 0, directHitCount, HitDistanceComparer);
            }

            IInteractable deferredOpenContainer = null;
            Collider deferredContainerCol = null;

            for (int i = 0; i < directHitCount; i++)
            {
                Collider hitCol = directHitBuffer[i].collider;
                if (hitCol == null || hitCol.transform.IsChildOf(transform))
                    continue;

                IInteractable directInteractable = hitCol.GetComponentInParent<IInteractable>();
                if (directInteractable == null || !directInteractable.CanInteract)
                {
                    if (deferredOpenContainer != null)
                    {
                        break;
                    }
                    break;
                }

                if (directInteractable is InspectableObject directInsp &&
                    !directInsp.IsWithinInteractionConstraints(origin, forward, directHitBuffer[i].point))
                {
                    continue;
                }

                if (IsBlockedByWallOrObstacle(origin, hitCol, directInteractable))
                {
                    continue;
                }

                if (directInteractable is AnimatedContainerInteractable openContainer && openContainer.HasActiveInteriorItem)
                {
                    if (deferredOpenContainer == null)
                    {
                        deferredOpenContainer = directInteractable;
                        deferredContainerCol = hitCol;
                    }
                    continue;
                }

                SelectInteractable(directInteractable, hitCol);
                return;
            }

            if (deferredOpenContainer != null)
            {
                SelectInteractable(deferredOpenContainer, deferredContainerCol);
                return;
            }

            int sphereHitCount = Physics.SphereCastNonAlloc(
                origin,
                assistSphereRadius,
                forward,
                sphereHitBuffer,
                interactionDistance,
                interactableLayers,
                QueryTriggerInteraction.Ignore
            );

            IInteractable bestCandidate = null;
            Collider bestCollider = null;
            float bestScore = float.MaxValue;

            for (int i = 0; i < sphereHitCount; i++)
            {
                Collider col = sphereHitBuffer[i].collider;
                if (col == null || col.transform.IsChildOf(transform))
                    continue;

                IInteractable candidate = col.GetComponentInParent<IInteractable>();
                if (candidate == null || !candidate.CanInteract)
                    continue;

                Vector3 targetPoint = col.ClosestPoint(origin + forward * Mathf.Max(0.35f, sphereHitBuffer[i].distance));
                Vector3 toTarget = targetPoint - origin;
                float dist = toTarget.magnitude;
                if (dist > interactionDistance + 0.12f || dist < 0.02f)
                    continue;

                float angle = Vector3.Angle(forward, toTarget / dist);
                if (angle > maxAssistAngle)
                    continue;

                if (candidate is InspectableObject candInsp &&
                    !candInsp.IsWithinInteractionConstraints(origin, forward, targetPoint))
                {
                    continue;
                }

                if (IsBlockedByWallOrObstacle(origin, col, candidate))
                    continue;

                float score = angle + (dist * 1.6f);

                if (candidate is AnimatedContainerInteractable openContainer && openContainer.HasActiveInteriorItem)
                {
                    score += 5.0f;
                }

                if (score < bestScore)
                {
                    bestScore = score;
                    bestCandidate = candidate;
                    bestCollider = col;
                }
            }

            if (bestCandidate != null)
            {
                SelectInteractable(bestCandidate, bestCollider);
                return;
            }

            if (currentInteractable != null &&
                currentInteractable.CanInteract &&
                (Time.time - lastValidHitTime) <= targetRetentionGrace &&
                (currentInteractableCollider == null || !IsBlockedByWallOrObstacle(origin, currentInteractableCollider, currentInteractable)))
            {
                RefreshHoveredVisuals(currentInteractable);
                return;
            }

            ClearCurrentInteractableImmediate();
        }

        private bool IsArchitecturalWallOrRoomDoorCached(Collider col)
        {
            if (col == null) return false;
            EntityId id = col.GetEntityId();
            if (wallOrDoorClassifierCache.TryGetValue(id, out bool cached))
                return cached;
            bool result = IsArchitecturalWallOrRoomDoor(col);
            wallOrDoorClassifierCache[id] = result;
            return result;
        }

        private static bool IsArchitecturalWallOrRoomDoor(Collider col)
        {
            if (col == null) return false;
            string n = col.gameObject.name;
            if (n.StartsWith("Parede_", StringComparison.Ordinal) ||
                n.StartsWith("Teto_", StringComparison.Ordinal) ||
                n == "Base1")
            {
                return true;
            }

            if (col.GetComponentInParent<DoorInteractable>() != null)
            {
                return true;
            }

            return false;
        }

        private bool IsBlockedByWallOrObstacle(Vector3 origin, Collider targetCollider, IInteractable targetInteractable)
        {
            if (targetCollider == null)
                return true;

            Bounds bounds = targetCollider.bounds;
            Vector3 center = bounds.center;

            Vector3 toCenter = center - origin;
            float distToCenter = toCenter.magnitude;
            if (distToCenter > 0.025f)
            {
                int wallHitCount = Physics.RaycastNonAlloc(
                    origin,
                    toCenter / distToCenter,
                    wallHitBuffer,
                    distToCenter - 0.008f,
                    interactableLayers,
                    QueryTriggerInteraction.Ignore
                );

                for (int i = 0; i < wallHitCount; i++)
                {
                    Collider c = wallHitBuffer[i].collider;
                    if (c == null || c == targetCollider || c.transform.IsChildOf(transform))
                        continue;

                    IInteractable hitInter = c.GetComponentInParent<IInteractable>();
                    if (ReferenceEquals(hitInter, targetInteractable))
                        continue;

                    if (IsArchitecturalWallOrRoomDoorCached(c))
                        return true;
                }
            }

            Vector3 closestInward = Vector3.MoveTowards(targetCollider.ClosestPoint(origin), center, 0.04f);
            Vector3 upperSample = center + Vector3.up * Mathf.Min(0.14f, bounds.extents.y * 0.45f);

            if (HasUnobstructedRayToTargetSurface(origin, center, targetCollider, targetInteractable))
                return false;

            if (HasUnobstructedRayToTargetSurface(origin, closestInward, targetCollider, targetInteractable))
                return false;

            if (HasUnobstructedRayToTargetSurface(origin, upperSample, targetCollider, targetInteractable))
                return false;

            return true;
        }

        private bool HasUnobstructedRayToTargetSurface(
            Vector3 origin,
            Vector3 samplePoint,
            Collider targetCollider,
            IInteractable targetInteractable)
        {
            Vector3 vec = samplePoint - origin;
            float sampleDist = vec.magnitude;
            if (sampleDist < 0.03f)
                return true;

            Vector3 dir = vec / sampleDist;
            Ray sampleRay = new Ray(origin, dir);

            float entryDist = targetCollider.Raycast(sampleRay, out RaycastHit selfHit, sampleDist + 0.30f)
                ? selfHit.distance
                : sampleDist;

            if (entryDist <= 0.012f)
                return true;

            int losHitCount = Physics.RaycastNonAlloc(
                origin,
                dir,
                losHitBuffer,
                entryDist - 0.006f,
                interactableLayers,
                QueryTriggerInteraction.Ignore
            );

            for (int i = 0; i < losHitCount; i++)
            {
                Collider c = losHitBuffer[i].collider;
                if (c == null || c == targetCollider || c.transform.IsChildOf(transform))
                    continue;

                IInteractable hitInter = c.GetComponentInParent<IInteractable>();
                if (ReferenceEquals(hitInter, targetInteractable))
                    continue;

                if (targetInteractable is InspectableObject &&
                    hitInter is AnimatedContainerInteractable openContainer &&
                    openContainer.IsContentsAccessible)
                {
                    continue;
                }

                return false;
            }

            return true;
        }

        private void SelectInteractable(IInteractable interactable, Collider hitCollider)
        {
            currentInteractable = interactable;
            currentInteractableCollider = hitCollider;
            lastValidHitTime = Time.time;
            RefreshHoveredVisuals(interactable);
        }

        private void RefreshHoveredVisuals(IInteractable interactable)
        {
            string label = interactable.GetInteractionPrompt();
            string formatted;
            if (string.IsNullOrEmpty(label))
            {
                formatted = "[E] Examinar";
            }
            else if (string.Equals(label, cachedRawPromptLabel, StringComparison.Ordinal))
            {
                formatted = cachedFormattedPromptString;
            }
            else
            {
                cachedRawPromptLabel = label;
                cachedFormattedPromptString = $"[E] {label}";
                formatted = cachedFormattedPromptString;
            }

            ReticleState rState = ClassifyReticleState(interactable, label);
            ShowPromptSmooth(formatted, highlightedCrosshair: true, reticleState: rState);
        }

        private static ReticleState ClassifyReticleState(IInteractable interactable, string prompt)
        {
            string p = prompt ?? string.Empty;

            if (interactable is DoorInteractable door)
            {
                return door.IsLocked ? ReticleState.KeyLock : ReticleState.Hand;
            }

            if (interactable is SafeBoxPuzzle)
            {
                if (p.StartsWith("Olhar", StringComparison.OrdinalIgnoreCase))
                    return ReticleState.Eye;
                if (p.StartsWith("Girar", StringComparison.OrdinalIgnoreCase) ||
                    p.StartsWith("Pegar", StringComparison.OrdinalIgnoreCase))
                    return ReticleState.Hand;
                return ReticleState.KeyLock;
            }

            if (interactable is AnimatedContainerInteractable)
            {
                if (p.StartsWith("Tentar abrir", StringComparison.OrdinalIgnoreCase) ||
                    p.StartsWith("Destrancar", StringComparison.OrdinalIgnoreCase))
                    return ReticleState.KeyLock;
                return ReticleState.Hand;
            }

            if (interactable is FallingPictureFrame || interactable is SofaTVProxy)
            {
                return ReticleState.Hand;
            }

            if (interactable is TVController tv)
            {
                if (tv.IsWaitingToSitDay1 || p.StartsWith("Tocar", StringComparison.OrdinalIgnoreCase))
                    return ReticleState.Hand;
                return ReticleState.Eye;
            }

            if (interactable is InspectableObject insp)
            {
                if (!insp.HasInteracted && !string.Equals(p, insp.InteractionPrompt ?? string.Empty, StringComparison.Ordinal))
                {
                    return ReticleState.KeyLock;
                }

                string taskId = insp.NormalizedTaskId;
                if (p.StartsWith("Reler:", StringComparison.OrdinalIgnoreCase) ||
                    p.StartsWith("Ler ", StringComparison.OrdinalIgnoreCase) ||
                    p.StartsWith("Abrir o bilhete", StringComparison.OrdinalIgnoreCase) ||
                    taskId == "geladeira_bilhetes_opc" ||
                    taskId == "gaveta_escrivaninha_doc_opc" ||
                    taskId == "gaveta_afastamento_opc" ||
                    taskId == "olhar_papeis" ||
                    taskId == "frascos_calmantes_dia2" ||
                    taskId == "estimulante_frasco_dia3_opc" ||
                    taskId == "agenda_margaret_dia3_opc" ||
                    taskId == "bilhete_margaret_dia3_opc" ||
                    taskId == "calendario_folha_anterior_opc" ||
                    taskId == "arquivo_metalico_opc")
                {
                    return ReticleState.Page;
                }

                if (p.StartsWith("Pegar ", StringComparison.OrdinalIgnoreCase) ||
                    p.StartsWith("Vasculhar ", StringComparison.OrdinalIgnoreCase) ||
                    p.StartsWith("Lavar ", StringComparison.OrdinalIgnoreCase) ||
                    p.StartsWith("Engolir ", StringComparison.OrdinalIgnoreCase) ||
                    p.StartsWith("Colocar ", StringComparison.OrdinalIgnoreCase) ||
                    p.StartsWith("Trocar ", StringComparison.OrdinalIgnoreCase) ||
                    p.StartsWith("Parar ", StringComparison.OrdinalIgnoreCase) ||
                    p.StartsWith("Reouvir ", StringComparison.OrdinalIgnoreCase) ||
                    p.StartsWith("Mexer ", StringComparison.OrdinalIgnoreCase) ||
                    p.StartsWith("Folhear ", StringComparison.OrdinalIgnoreCase) ||
                    taskId == "pegar_chave_escritorio" ||
                    taskId == "pilhas_controle_task" ||
                    taskId == "pegar_fita_banheiro_dia2" ||
                    taskId == "pegar_lanterna_dia3" ||
                    taskId == "pegar_fusivel_dia3" ||
                    taskId == "chave_arquivo_pessoal_dia3" ||
                    taskId == "lavar_rosto" ||
                    taskId == "engolir_capsula_dia3" ||
                    taskId == "checar_secretaria" ||
                    taskId == "secretaria_fita_dia2" ||
                    taskId == "restaurar_energia_dia3" ||
                    taskId == "gaveta_criado_mudo_opc" ||
                    taskId == "estante_escritorio_opc")
                {
                    return ReticleState.Hand;
                }

                return ReticleState.Eye;
            }

            return ReticleState.Eye;
        }

        private void SetPromptCanvasAlpha(float alpha)
        {
            if (promptCanvasGroup == null)
                return;

            float clamped = Mathf.Clamp01(alpha);
            if (clamped <= 0.0005f) clamped = 0f;
            else if (clamped >= 0.9995f) clamped = 1f;

            if (lastAppliedPromptAlpha < 0f ||
                Mathf.Abs(lastAppliedPromptAlpha - clamped) > 0.0005f ||
                Mathf.Abs(promptCanvasGroup.alpha - clamped) > 0.0005f)
            {
                lastAppliedPromptAlpha = clamped;
                promptCanvasGroup.alpha = clamped;
            }
        }

        private void ShowPromptSmooth(string text, bool highlightedCrosshair, ReticleState reticleState)
        {
            string raw = text ?? string.Empty;

            if (promptText != null)
            {
                if (!promptText.enabled)
                {
                    promptText.enabled = true;
                }
                if (lastFormattedPrompt != raw)
                {
                    lastFormattedPrompt = raw;
                    ApplyPromptFormatted(raw);
                }
            }

            if (promptCanvasGroup != null)
            {
                if (lastAppliedPromptAlpha < 0.9995f || Mathf.Abs(promptCanvasGroup.alpha - 1f) > 0.0005f)
                {
                    float nextAlpha = Mathf.MoveTowards(promptCanvasGroup.alpha, 1f, Time.unscaledDeltaTime * 11f);
                    SetPromptCanvasAlpha(nextAlpha);
                }
            }

            ApplyCrosshairVisual(highlightedCrosshair ? reticleState : ReticleState.Dot, highlightedCrosshair);
        }

        private void ApplyCrosshairVisual(ReticleState targetState, bool highlighted)
        {
            if (crosshairImage == null)
                return;

            EnsureReticleSprites();

            if (currentReticleState != targetState)
            {
                currentReticleState = targetState;
                Sprite s = reticleSprites[(int)targetState];
                if (s != null)
                {
                    crosshairImage.sprite = s;
                }
            }

            Vector2 targetSize = targetState == ReticleState.Dot
                ? (highlighted ? new Vector2(8f, 8f) : new Vector2(6f, 6f))
                : new Vector2(22f, 22f);

            Color targetColor;
            if (!highlighted || targetState == ReticleState.Dot)
            {
                targetColor = highlighted ? new Color(1f, 1f, 1f, 0.96f) : new Color(1f, 1f, 1f, 0.56f);
            }
            else if (targetState == ReticleState.KeyLock)
            {
                targetColor = new Color(0.84f, 0.68f, 0.38f, 0.96f);
            }
            else
            {
                targetColor = new Color(0.92f, 0.91f, 0.87f, 0.96f);
            }

            Vector2 currentSize = crosshairImage.rectTransform.sizeDelta;
            Vector2 nextSize = (Mathf.Abs(currentSize.x - targetSize.x) > 0.01f || Mathf.Abs(currentSize.y - targetSize.y) > 0.01f)
                ? Vector2.Lerp(currentSize, targetSize, Time.unscaledDeltaTime * 18f)
                : targetSize;
            if (Mathf.Abs(nextSize.x - targetSize.x) <= 0.01f && Mathf.Abs(nextSize.y - targetSize.y) <= 0.01f)
            {
                nextSize = targetSize;
            }
            if (lastAppliedCrosshairSize.x < 0f ||
                Mathf.Abs(lastAppliedCrosshairSize.x - nextSize.x) > 0.005f ||
                Mathf.Abs(lastAppliedCrosshairSize.y - nextSize.y) > 0.005f)
            {
                lastAppliedCrosshairSize = nextSize;
                crosshairImage.rectTransform.sizeDelta = nextSize;
            }

            Color currentColor = crosshairImage.color;
            bool colorConverged =
                Mathf.Abs(currentColor.r - targetColor.r) <= 0.002f &&
                Mathf.Abs(currentColor.g - targetColor.g) <= 0.002f &&
                Mathf.Abs(currentColor.b - targetColor.b) <= 0.002f &&
                Mathf.Abs(currentColor.a - targetColor.a) <= 0.002f;
            Color nextColor = colorConverged
                ? targetColor
                : Color.Lerp(currentColor, targetColor, Time.unscaledDeltaTime * 18f);
            if (!colorConverged &&
                Mathf.Abs(nextColor.r - targetColor.r) <= 0.002f &&
                Mathf.Abs(nextColor.g - targetColor.g) <= 0.002f &&
                Mathf.Abs(nextColor.b - targetColor.b) <= 0.002f &&
                Mathf.Abs(nextColor.a - targetColor.a) <= 0.002f)
            {
                nextColor = targetColor;
            }
            if (lastAppliedCrosshairColor.a < 0f ||
                Mathf.Abs(lastAppliedCrosshairColor.r - nextColor.r) > 0.0005f ||
                Mathf.Abs(lastAppliedCrosshairColor.g - nextColor.g) > 0.0005f ||
                Mathf.Abs(lastAppliedCrosshairColor.b - nextColor.b) > 0.0005f ||
                Mathf.Abs(lastAppliedCrosshairColor.a - nextColor.a) > 0.0005f)
            {
                lastAppliedCrosshairColor = nextColor;
                crosshairImage.color = nextColor;
            }
        }

        private void ApplyPromptFormatted(string raw)
        {
            if (promptText == null)
                return;

            promptText.text = raw.Trim();
            if (promptTextRect != null)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(promptTextRect);
            }
        }

        private void ClearCurrentInteractableImmediate()
        {
            currentInteractable = null;
            currentInteractableCollider = null;

            bool forceClearInstant = HasAnyModalOpen || Time.timeScale <= 0.01f;

            if (promptCanvasGroup != null)
            {
                if (forceClearInstant)
                {
                    SetPromptCanvasAlpha(0f);
                }
                else if (lastAppliedPromptAlpha < 0f || lastAppliedPromptAlpha > 0.0005f || promptCanvasGroup.alpha > 0.0005f)
                {
                    float nextAlpha = Mathf.MoveTowards(promptCanvasGroup.alpha, 0f, Time.unscaledDeltaTime * 14f);
                    SetPromptCanvasAlpha(nextAlpha);
                }

                if (promptCanvasGroup.alpha <= 0.01f && promptText != null &&
                    (promptText.enabled || !string.IsNullOrEmpty(lastFormattedPrompt) || !string.IsNullOrEmpty(promptText.text)))
                {
                    promptText.text = string.Empty;
                    promptText.enabled = false;
                    lastFormattedPrompt = string.Empty;
                }
            }
            else if (promptText != null &&
                (promptText.enabled || !string.IsNullOrEmpty(lastFormattedPrompt) || !string.IsNullOrEmpty(promptText.text)))
            {
                promptText.text = string.Empty;
                promptText.enabled = false;
                lastFormattedPrompt = string.Empty;
            }

            ApplyCrosshairVisual(ReticleState.Dot, highlighted: false);
        }

        private void HandleInteractInput()
        {
            if (Time.frameCount <= suppressInteractFrame || Time.unscaledTime < suppressInteractUntilUnscaledTime)
                return;

            if (currentInteractable == null || !currentInteractable.CanInteract)
                return;

            if (WasInteractPressedThisFrame())
            {
                IInteractable target = currentInteractable;
                lastValidHitTime = -10f;
                SuppressInteractionBriefly(0.16f);
                target.Interact(gameObject);
            }
        }

        private bool WasInteractPressedThisFrame()
        {
            if (InputFacade.IsRebinding)
                return false;
            if (InputFacade.WasPressedThisFrame(GameVerb.Interact))
                return true;
            if (allowLeftMouseClick && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
                return true;
            return false;
        }

        private void SetCrosshairVisible(bool visible)
        {
            if (crosshairImage != null && crosshairImage.enabled != visible)
            {
                crosshairImage.enabled = visible;
            }
        }

        public void SetOverridePrompt(string message)
        {
            overridePromptMessage = message ?? string.Empty;
            if (string.IsNullOrEmpty(overridePromptMessage))
            {
                ClearCurrentInteractableImmediate();
            }
        }

        public void ClearOverridePrompt()
        {
            SetOverridePrompt(string.Empty);
        }

        public void ClearSubtitleImmediate()
        {
            if (dissociationSubtitleCoroutine != null)
            {
                StopCoroutine(dissociationSubtitleCoroutine);
                dissociationSubtitleCoroutine = null;
            }
            subtitleQueue.Clear();
            isShowingSubtitle = false;
            subtitleCurrentAlpha = 0f;
            fullSubtitleMessage = string.Empty;
            currentSpeakerRichPrefix = string.Empty;
            currentSpeakerPlainPrefix = string.Empty;
            currentPlainSubtitleBody = string.Empty;
            revealedCharCount = 0;
            postRevealHoldTimer = 0f;
            if (subtitleText != null) subtitleText.text = string.Empty;
            if (subtitleCanvasGroup != null) subtitleCanvasGroup.alpha = 0f;
        }

        public void ShowSubtitle(string message, float duration = 5.6f)
        {
            if (string.IsNullOrWhiteSpace(message))
                return;

            EnqueueOrDisplaySubtitle(new SubtitleQueueEntry
            {
                message = message,
                duration = duration,
                instantFull = false,
                textColor = DefaultSubtitleColor,
                fontStyle = FontStyle.Normal,
                hasVoiceOverride = false,
                voiceOverride = SpeechVoiceType.CianThought
            });
        }

        public void ShowSubtitle(string message, float duration, SpeechVoiceType voiceOverride)
        {
            if (string.IsNullOrWhiteSpace(message))
                return;

            EnqueueOrDisplaySubtitle(new SubtitleQueueEntry
            {
                message = message,
                duration = duration,
                instantFull = false,
                textColor = DefaultSubtitleColor,
                fontStyle = FontStyle.Normal,
                hasVoiceOverride = true,
                voiceOverride = voiceOverride
            });
        }

        private void EnqueueOrDisplaySubtitle(SubtitleQueueEntry entry)
        {
            if (dissociationSubtitleCoroutine != null || isShowingSubtitle)
            {
                if (subtitleQueue.Count < MaxSubtitleQueueCount)
                {
                    subtitleQueue.Enqueue(entry);
                }
                return;
            }

            ApplySubtitleEntry(entry);
        }

        public void ShowDissociationGlitchSubtitle(string suppressedTruth, string denialLine, float duration = 5.6f, float truthFlashDuration = 0.48f, bool playAudioBurst = true)
        {
            if (subtitleText == null)
                return;

            if (string.IsNullOrWhiteSpace(suppressedTruth))
            {
                ShowSubtitle(denialLine, duration);
                return;
            }

            if (dissociationSubtitleCoroutine != null)
            {
                StopCoroutine(dissociationSubtitleCoroutine);
            }

            dissociationSubtitleCoroutine = StartCoroutine(DissociationGlitchSubtitleRoutine(suppressedTruth, denialLine, duration, truthFlashDuration, playAudioBurst));
        }

        private IEnumerator DissociationGlitchSubtitleRoutine(string suppressedTruth, string denialLine, float duration, float truthFlashDuration, bool playAudioBurst)
        {
            while (ObjectiveHUD.IsGameplayInputSuppressed)
                yield return null;

            ApplySubtitleImmediateOrTyped(suppressedTruth.Trim().ToUpperInvariant(), 1.2f, instantFull: true, DissociationTruthColor, FontStyle.Bold, false, SpeechVoiceType.None);

            if (playAudioBurst && Canal420AudioManager.Instance != null)
            {
                Canal420AudioManager.Instance.PlayBinauralCue(FoleySoundId.TVSubliminalBurst, 0f, 0.28f, 1.32f);
            }
            if (SanityEffects.Instance != null)
            {
                SanityEffects.Instance.TriggerHallucinationSpike(0.42f, 0.28f, allowSubliminalFlash: false);
            }

            float waitTarget = Mathf.Clamp(truthFlashDuration, 0.30f, 0.72f);
            float elapsed = 0f;
            int visibleFrames = 0;
            while (elapsed < waitTarget || visibleFrames < 8)
            {
                if (!IsSubtitleSuppressedByModal())
                {
                    elapsed += Mathf.Min(Time.deltaTime, 0.05f);
                    visibleFrames++;
                }
                yield return null;
            }

            dissociationSubtitleCoroutine = null;
            ApplySubtitleImmediateOrTyped(denialLine, duration, instantFull: false, DefaultSubtitleColor, FontStyle.Normal, false, SpeechVoiceType.CianThought);
        }

        private void ApplySubtitleEntry(SubtitleQueueEntry entry)
        {
            ApplySubtitleImmediateOrTyped(
                entry.message,
                entry.duration,
                entry.instantFull,
                entry.textColor,
                entry.fontStyle,
                entry.hasVoiceOverride,
                entry.voiceOverride
            );
        }

        private void ApplySubtitleImmediateOrTyped(
            string message,
            float duration,
            bool instantFull,
            Color textColor,
            FontStyle fontStyle,
            bool hasVoiceOverride,
            SpeechVoiceType voiceOverride)
        {
            if (string.IsNullOrWhiteSpace(message) || subtitleText == null)
                return;

            fullSubtitleMessage = message.Trim();
            currentSubtitleVoice = hasVoiceOverride ? voiceOverride : InferVoiceFromText(fullSubtitleMessage);
            ParseSpeakerTags(fullSubtitleMessage, out currentSpeakerRichPrefix, out currentSpeakerPlainPrefix, out currentPlainSubtitleBody);

            postRevealHoldTimer = Mathf.Max(3.4f, duration * 0.72f);
            subtitleText.supportRichText = true;
            subtitleText.fontSize = Mathf.RoundToInt(BaseSubtitleFontSize * subtitleScale);
            subtitleText.color = textColor;
            subtitleText.fontStyle = fontStyle;
            subtitleText.enabled = true;
            isShowingSubtitle = true;

            bool revealImmediately = instantFull || instantSubtitles;
            if (revealImmediately)
            {
                revealedCharCount = currentPlainSubtitleBody.Length;
                charRevealAccumulator = revealedCharCount;
                subtitleCurrentAlpha = 1f;
                PreconfigureSubtitleBoxWidthForFullMessage(BuildPlainMeasureText());
                subtitleText.text = BuildFormattedVisibleSubtitle(revealedCharCount);
                if (subtitleCanvasGroup != null)
                {
                    subtitleCanvasGroup.alpha = IsSubtitleSuppressedByModal() ? 0f : 1f;
                }
            }
            else
            {
                revealedCharCount = 0;
                charRevealAccumulator = 0f;
                subtitleCurrentAlpha = 0f;
                PreconfigureSubtitleBoxWidthForFullMessage(BuildPlainMeasureText());
                subtitleText.text = currentSpeakerRichPrefix;
                if (subtitleCanvasGroup != null) subtitleCanvasGroup.alpha = 0f;
            }
        }

        private string BuildPlainMeasureText()
        {
            return string.IsNullOrEmpty(currentSpeakerPlainPrefix)
                ? currentPlainSubtitleBody
                : currentSpeakerPlainPrefix + currentPlainSubtitleBody;
        }

        private string BuildFormattedVisibleSubtitle(int bodyCharCount)
        {
            int clamped = Mathf.Clamp(bodyCharCount, 0, currentPlainSubtitleBody.Length);
            string bodyPart = clamped == currentPlainSubtitleBody.Length
                ? currentPlainSubtitleBody
                : currentPlainSubtitleBody.Substring(0, clamped);
            return string.IsNullOrEmpty(currentSpeakerRichPrefix)
                ? bodyPart
                : currentSpeakerRichPrefix + bodyPart;
        }

        private static void ParseSpeakerTags(
            string raw,
            out string richPrefix,
            out string plainPrefix,
            out string plainBody)
        {
            richPrefix = string.Empty;
            plainPrefix = string.Empty;
            plainBody = raw ?? string.Empty;

            if (string.IsNullOrEmpty(plainBody) || plainBody[0] != '[')
                return;

            int closeIdx = plainBody.IndexOf(']');
            if (closeIdx <= 1 || closeIdx > 28)
                return;

            string primaryTag = plainBody.Substring(0, closeIdx + 1);
            string innerLabel = primaryTag.Substring(1, primaryTag.Length - 2).Trim();
            string rest = plainBody.Substring(closeIdx + 1).TrimStart();
            if (rest.StartsWith(":", StringComparison.Ordinal))
            {
                rest = rest.Substring(1).TrimStart();
            }

            string badgeHex = ResolveTagColorHex(primaryTag);
            richPrefix = $"<color={badgeHex}><b>{innerLabel}</b></color>   ";
            plainPrefix = innerLabel + "   ";

            // Handle nested [BIP] tag cleanly without bracket clutter
            if (rest.StartsWith("[BIP]", StringComparison.OrdinalIgnoreCase))
            {
                rest = rest.Substring(5).TrimStart();
                richPrefix += "<color=#9D9A91><i>(bip)</i></color>  ";
                plainPrefix += "(bip)  ";
            }

            plainBody = rest;
        }

        private static string ResolveTagColorHex(string tag)
        {
            if (tag.StartsWith("[TAVARES", StringComparison.OrdinalIgnoreCase) ||
                tag.StartsWith("[GRAVAÇÃO", StringComparison.OrdinalIgnoreCase) ||
                tag.StartsWith("[SECRETÁRIA", StringComparison.OrdinalIgnoreCase) ||
                tag.StartsWith("[BIP", StringComparison.OrdinalIgnoreCase))
            {
                return "#D1A86A";
            }

            if (tag.StartsWith("[PLANTÃO", StringComparison.OrdinalIgnoreCase) ||
                tag.StartsWith("[CANAL", StringComparison.OrdinalIgnoreCase) ||
                tag.StartsWith("[ARQUIVO", StringComparison.OrdinalIgnoreCase) ||
                tag.StartsWith("[SINAL", StringComparison.OrdinalIgnoreCase) ||
                tag.StartsWith("[TV", StringComparison.OrdinalIgnoreCase))
            {
                return "#B5BEB8";
            }

            return "#D1A86A";
        }

        private void PreconfigureSubtitleBoxWidthForFullMessage(string plainFullMessage)
        {
            if (subtitleText == null)
                return;

            if (string.IsNullOrEmpty(plainFullMessage))
            {
                UpdateSubtitleBoxSizeForVisibleText(string.Empty);
                return;
            }

            bool prevRich = subtitleText.supportRichText;
            subtitleText.supportRichText = false;
            subtitleText.horizontalOverflow = HorizontalWrapMode.Overflow;
            subtitleText.text = plainFullMessage;
            float rawWidth = subtitleText.preferredWidth;
            subtitleText.horizontalOverflow = HorizontalWrapMode.Wrap;
            subtitleText.text = string.Empty;
            subtitleText.supportRichText = prevRich;

            float innerWidth = Mathf.Clamp(rawWidth + 14f, 24f, 880f);
            float boxWidth = innerWidth + 36f;

            if (subtitleTextLayoutElement != null)
            {
                subtitleTextLayoutElement.preferredWidth = innerWidth;
                subtitleTextLayoutElement.preferredHeight = -1f;
                subtitleTextLayoutElement.minHeight = -1f;
            }

            if (subtitleContainerRect != null)
            {
                subtitleContainerRect.sizeDelta = new Vector2(boxWidth, 0f);
                LayoutRebuilder.ForceRebuildLayoutImmediate(subtitleContainerRect);
            }
        }

        private void UpdateSubtitleBoxSizeForVisibleText(string visibleText)
        {
            if (subtitleText == null)
                return;

            if (string.IsNullOrEmpty(visibleText))
            {
                subtitleText.text = string.Empty;
                if (subtitleTextLayoutElement != null)
                {
                    subtitleTextLayoutElement.preferredWidth = 0f;
                    subtitleTextLayoutElement.preferredHeight = 0f;
                    subtitleTextLayoutElement.minHeight = 0f;
                }
                if (subtitleContainerRect != null)
                {
                    subtitleContainerRect.sizeDelta = Vector2.zero;
                    LayoutRebuilder.ForceRebuildLayoutImmediate(subtitleContainerRect);
                }
                return;
            }

            subtitleText.horizontalOverflow = HorizontalWrapMode.Overflow;
            subtitleText.text = visibleText;
            float rawWidth = subtitleText.preferredWidth;
            subtitleText.horizontalOverflow = HorizontalWrapMode.Wrap;

            float innerWidth = Mathf.Clamp(rawWidth + 14f, 24f, 880f);
            float boxWidth = innerWidth + 36f;

            if (subtitleTextLayoutElement != null)
            {
                subtitleTextLayoutElement.preferredWidth = innerWidth;
                subtitleTextLayoutElement.preferredHeight = -1f;
                subtitleTextLayoutElement.minHeight = -1f;
            }

            if (subtitleContainerRect != null)
            {
                subtitleContainerRect.sizeDelta = new Vector2(boxWidth, 0f);
                LayoutRebuilder.ForceRebuildLayoutImmediate(subtitleContainerRect);
            }
        }

        private bool IsSubtitleSuppressedByModal()
        {
            return ObjectiveHUD.IsGameplayInputSuppressed;
        }

        private static SpeechVoiceType InferVoiceFromText(string msg)
        {
            if (msg.StartsWith("[CANAL", StringComparison.OrdinalIgnoreCase) ||
                msg.StartsWith("[PLANTÃO", StringComparison.OrdinalIgnoreCase) ||
                msg.StartsWith("[ARQUIVO", StringComparison.OrdinalIgnoreCase) ||
                msg.StartsWith("[SINAL", StringComparison.OrdinalIgnoreCase) ||
                msg.StartsWith("[TV", StringComparison.OrdinalIgnoreCase))
            {
                return SpeechVoiceType.BroadcastTV;
            }

            if (msg.StartsWith("[BIP]", StringComparison.OrdinalIgnoreCase) ||
                msg.StartsWith("[TAVARES", StringComparison.OrdinalIgnoreCase) ||
                msg.StartsWith("[GRAVAÇÃO", StringComparison.OrdinalIgnoreCase) ||
                msg.StartsWith("[SECRETÁRIA", StringComparison.OrdinalIgnoreCase))
            {
                return SpeechVoiceType.AnsweringMachine;
            }

            if (msg.StartsWith("[", StringComparison.Ordinal))
            {
                return SpeechVoiceType.None;
            }

            return SpeechVoiceType.CianThought;
        }

        private void SetSubtitleCanvasAlpha(float alpha)
        {
            if (subtitleCanvasGroup == null)
                return;

            float clamped = Mathf.Clamp01(alpha);
            if (clamped <= 0.0005f) clamped = 0f;
            else if (clamped >= 0.9995f) clamped = 1f;

            if (lastAppliedSubtitleAlpha < 0f ||
                Mathf.Abs(lastAppliedSubtitleAlpha - clamped) > 0.0005f ||
                Mathf.Abs(subtitleCanvasGroup.alpha - clamped) > 0.0005f)
            {
                lastAppliedSubtitleAlpha = clamped;
                subtitleCanvasGroup.alpha = clamped;
            }
        }

        private void SetToastCanvasAlpha(float alpha)
        {
            if (toastCanvasGroup == null)
                return;

            float clamped = Mathf.Clamp01(alpha);
            if (clamped <= 0.0005f) clamped = 0f;
            else if (clamped >= 0.9995f) clamped = 1f;

            if (lastAppliedToastAlpha < 0f ||
                Mathf.Abs(lastAppliedToastAlpha - clamped) > 0.0005f ||
                Mathf.Abs(toastCanvasGroup.alpha - clamped) > 0.0005f)
            {
                lastAppliedToastAlpha = clamped;
                toastCanvasGroup.alpha = clamped;
            }
        }

        private void UpdateSubtitleTypewriterAndFade()
        {
            if (subtitleCanvasGroup == null)
                return;

            if (IsSubtitleSuppressedByModal())
            {
                SetSubtitleCanvasAlpha(0f);
                return;
            }

            if (!isShowingSubtitle)
            {
                if (subtitleQueue.Count > 0 && dissociationSubtitleCoroutine == null)
                {
                    ApplySubtitleEntry(subtitleQueue.Dequeue());
                }
                else
                {
                    SetSubtitleCanvasAlpha(0f);
                    return;
                }
            }

            if (revealedCharCount < currentPlainSubtitleBody.Length)
            {
                charRevealAccumulator += Time.deltaTime * Mathf.Max(22f, subtitleCharsPerSecond);
                int targetCount = Mathf.Min(currentPlainSubtitleBody.Length, Mathf.FloorToInt(charRevealAccumulator));

                if (targetCount > revealedCharCount)
                {
                    bool shouldBlip = false;
                    for (int c = revealedCharCount; c < targetCount; c++)
                    {
                        char ch = currentPlainSubtitleBody[c];
                        if (char.IsLetterOrDigit(ch) && (c % 3 == 0))
                        {
                            shouldBlip = true;
                        }
                    }

                    revealedCharCount = targetCount;
                    if (subtitleText != null)
                    {
                        subtitleText.text = BuildFormattedVisibleSubtitle(revealedCharCount);
                    }

                    if (shouldBlip && Canal420AudioManager.Instance != null)
                    {
                        Canal420AudioManager.Instance.PlaySpeechBlip(currentSubtitleVoice);
                    }
                }

                if (revealedCharCount > 0 || !string.IsNullOrEmpty(currentSpeakerRichPrefix))
                {
                    subtitleCurrentAlpha = Mathf.MoveTowards(subtitleCurrentAlpha, 1f, Time.deltaTime * 6.5f);
                    SetSubtitleCanvasAlpha(subtitleCurrentAlpha);
                }
                else
                {
                    SetSubtitleCanvasAlpha(0f);
                }
            }
            else if (postRevealHoldTimer > 0f || dissociationSubtitleCoroutine != null)
            {
                subtitleCurrentAlpha = Mathf.MoveTowards(subtitleCurrentAlpha, 1f, Time.deltaTime * 6.5f);
                SetSubtitleCanvasAlpha(subtitleCurrentAlpha);
                if (dissociationSubtitleCoroutine == null)
                {
                    postRevealHoldTimer -= Time.deltaTime;
                }
            }
            else
            {
                float fadeSpeed = subtitleQueue.Count > 0 ? 3.2f : 1.4f;
                subtitleCurrentAlpha = Mathf.MoveTowards(subtitleCurrentAlpha, 0f, Time.deltaTime * fadeSpeed);
                SetSubtitleCanvasAlpha(subtitleCurrentAlpha);

                if (subtitleCurrentAlpha <= 0.01f)
                {
                    subtitleCurrentAlpha = 0f;
                    SetSubtitleCanvasAlpha(0f);
                    UpdateSubtitleBoxSizeForVisibleText(string.Empty);
                    isShowingSubtitle = false;

                    if (subtitleQueue.Count > 0 && dissociationSubtitleCoroutine == null)
                    {
                        ApplySubtitleEntry(subtitleQueue.Dequeue());
                    }
                }
            }
        }

        private void HandleInventoryItemAdded(string itemId)
        {
            if (DayManager.Instance != null &&
                (DayManager.Instance.IsTransitioning || DayManager.Instance.IsDemoEnded))
            {
                return;
            }
            if (MainMenuUI.IsAnyOpen)
                return;

            InventoryItemDef def = InventoryState.GetItemDefinition(itemId);
            if (def == null || !def.isKeyItem)
                return;

            if (pickupToastQueue.Count < 6)
            {
                pickupToastQueue.Enqueue(def);
            }
        }

        private void UpdatePickupToast()
        {
            if (toastCanvasGroup == null)
                return;

            bool suppressToast = HasAnyModalOpen ||
                (DayManager.Instance != null &&
                 (DayManager.Instance.IsTransitioning ||
                  DayManager.Instance.IsDemoEnded ||
                  DayManager.Instance.CurrentDay == GameDay.Day4_Prelude));

            if (suppressToast)
            {
                SetToastCanvasAlpha(0f);
                return;
            }

            if (!isShowingToast && pickupToastQueue.Count > 0)
            {
                InventoryItemDef next = pickupToastQueue.Dequeue();
                if (toastTitleText != null) toastTitleText.text = next.displayName;
                if (toastHintText != null)
                {
                    toastHintText.text = LocalizationService.Format(
                        "toast.inspect_hint",
                        "{0}  Inspecionar",
                        InputFacade.GetBindingDisplayString(GameVerb.Inventory));
                }
                isShowingToast = true;
                toastTimer = 3.2f;
                toastAlpha = 0f;
            }

            if (!isShowingToast)
            {
                SetToastCanvasAlpha(0f);
                return;
            }

            if (toastTimer > 0f)
            {
                toastTimer -= Time.unscaledDeltaTime;
                toastAlpha = Mathf.MoveTowards(toastAlpha, 1f, Time.unscaledDeltaTime * 7f);
            }
            else
            {
                toastAlpha = Mathf.MoveTowards(toastAlpha, 0f, Time.unscaledDeltaTime * 3.5f);
                if (toastAlpha <= 0.01f)
                {
                    toastAlpha = 0f;
                    isShowingToast = false;
                }
            }

            SetToastCanvasAlpha(toastAlpha);
            if (toastRect != null)
            {
                float x = Mathf.Lerp(-18f, -RetroUIStyle.HudSafeMargin, toastAlpha);
                if (float.IsNaN(lastAppliedToastPosX) || Mathf.Abs(lastAppliedToastPosX - x) > 0.01f)
                {
                    lastAppliedToastPosX = x;
                    toastRect.anchoredPosition = new Vector2(x, -RetroUIStyle.HudSafeMargin);
                }
            }
        }

        public void ShowDocument(
            string title,
            string body,
            Action onClosed = null,
            DocumentStyle style = DocumentStyle.HandwrittenNote)
        {
            if (!isActiveAndEnabled || !ObjectiveHUD.CanOpenGameplayModal()) return;

            EnsureEventSystemExists();
            if (documentPanelObj == null)
            {
                BuildRuntimeGreyboxHUD();
            }

            if (documentPanelObj == null)
                return;

            DocumentJournalUI.EnsureExists()?.RecordDocument(title, body, style);

            isDocumentOpen = true;
            documentOpenedFrame = Time.frameCount;
            documentOpenUnscaledTime = Time.unscaledTime;
            onDocumentClosedCallback = onClosed;

            ApplyDocumentVisualStyle(style);

            if (documentTitleText != null) documentTitleText.text = title ?? string.Empty;
            if (documentBodyText != null) documentBodyText.text = body ?? string.Empty;

            documentPanelObj.SetActive(true);
            documentCanvasGroup.alpha = 0f;
            if (paperSheetImage != null)
            {
                paperSheetImage.rectTransform.localScale = new Vector3(0.95f, 0.95f, 1f);
            }

            if (documentBodyText != null)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(documentBodyText.rectTransform);
            }
            if (documentScrollRect != null)
            {
                documentScrollRect.verticalNormalizedPosition = 1f;
            }

            if (Canal420AudioManager.Instance != null)
            {
                Canal420AudioManager.Instance.PlayFoley2D(FoleySoundId.PaperRustle, 0.85f);
            }

            if (playerController == null) playerController = GetComponent<PlayerController>();
            ModalCoordinator.PushModal(ModalId.DocumentReader, playerController);
        }

        private void ApplyDocumentVisualStyle(DocumentStyle style)
        {
            if (paperSheetImage == null) return;

            switch (style)
            {
                case DocumentStyle.HandwrittenNote:
                    paperSheetImage.color = new Color(0.89f, 0.86f, 0.77f, 0.99f);
                    if (paperRuleImage != null) paperRuleImage.color = new Color(0.36f, 0.30f, 0.24f, 0.35f);
                    if (documentHeaderStampText != null) documentHeaderStampText.text = LocalizationService.Get("doc.stamp.note", "ANOTAÇÃO PESSOAL");
                    if (documentBodyText != null) documentBodyText.fontStyle = FontStyle.Italic;
                    break;

                case DocumentStyle.CorporateMemo:
                    paperSheetImage.color = new Color(0.92f, 0.93f, 0.94f, 0.99f);
                    if (paperRuleImage != null) paperRuleImage.color = new Color(0.18f, 0.24f, 0.32f, 0.55f);
                    if (documentHeaderStampText != null) documentHeaderStampText.text = LocalizationService.Get("doc.stamp.memo", "COMUNICAÇÃO INTERNA");
                    if (documentBodyText != null) documentBodyText.fontStyle = FontStyle.Normal;
                    break;

                case DocumentStyle.MedicalPrescription:
                    paperSheetImage.color = new Color(0.90f, 0.94f, 0.93f, 0.99f);
                    if (paperRuleImage != null) paperRuleImage.color = new Color(0.58f, 0.16f, 0.16f, 0.55f);
                    if (documentHeaderStampText != null) documentHeaderStampText.text = LocalizationService.Get("doc.stamp.prescription", "RECEITUÁRIO DE CONTROLE ESPECIAL");
                    if (documentBodyText != null) documentBodyText.fontStyle = FontStyle.Normal;
                    break;

                case DocumentStyle.NewspaperClipping:
                    paperSheetImage.color = new Color(0.82f, 0.80f, 0.75f, 0.99f);
                    if (paperRuleImage != null) paperRuleImage.color = new Color(0.15f, 0.15f, 0.15f, 0.65f);
                    if (documentHeaderStampText != null) documentHeaderStampText.text = LocalizationService.Get("doc.stamp.newspaper", "RECORTE DE JORNAL");
                    if (documentBodyText != null) documentBodyText.fontStyle = FontStyle.Normal;
                    break;
            }
        }

        public void CloseDocument(bool restorePlayerControls = true)
        {
            if (!isDocumentOpen)
                return;

            isDocumentOpen = false;

            if (documentPanelObj != null)
            {
                documentPanelObj.SetActive(false);
            }

            if (restorePlayerControls && Canal420AudioManager.Instance != null)
            {
                Canal420AudioManager.Instance.PlayFoley2D(FoleySoundId.PaperPutAway, 0.70f);
            }

            if (playerController == null) playerController = GetComponent<PlayerController>();
            ModalCoordinator.PopModal(
                ModalId.DocumentReader,
                playerController,
                restoreControls: restorePlayerControls,
                suppressInteractionSeconds: 0.26f,
                isTvCutsceneActive: IsTvCutsceneActive());

            Action cb = onDocumentClosedCallback;
            onDocumentClosedCallback = null;
            if (restorePlayerControls) cb?.Invoke();
        }

        private bool CanCloseDocumentByUserInput()
        {
            return isDocumentOpen
                && Time.frameCount > documentOpenedFrame + 2
                && (Time.unscaledTime - documentOpenUnscaledTime) >= 0.25f;
        }

        private void UpdateDocumentViewer()
        {
            if (!isDocumentOpen || documentCanvasGroup == null)
                return;

            documentCanvasGroup.alpha = Mathf.MoveTowards(documentCanvasGroup.alpha, 1f, Time.unscaledDeltaTime * 6.5f);
            if (paperSheetImage != null)
            {
                float s = Mathf.Lerp(0.95f, 1.0f, documentCanvasGroup.alpha);
                paperSheetImage.rectTransform.localScale = new Vector3(s, s, 1f);
            }

            if (!CanCloseDocumentByUserInput())
                return;

            bool closePressed = InputFacade.WasPressedThisFrame(GameVerb.Interact);
            Keyboard kb = Keyboard.current;
            if (!closePressed && kb != null &&
                (kb.eKey.wasPressedThisFrame ||
                 kb.qKey.wasPressedThisFrame ||
                 kb.spaceKey.wasPressedThisFrame ||
                 kb.enterKey.wasPressedThisFrame ||
                 kb.escapeKey.wasPressedThisFrame))
            {
                closePressed = true;
            }
            else if (Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame)
            {
                closePressed = true;
            }
            else if (Gamepad.current != null &&
                     (Gamepad.current.buttonEast.wasPressedThisFrame || Gamepad.current.buttonSouth.wasPressedThisFrame))
            {
                closePressed = true;
            }

            if (closePressed)
            {
                CloseDocument(restorePlayerControls: true);
            }
        }

        private void EnsureReticleSprites()
        {
            if (reticleSpritesBuilt)
                return;

            reticleSpritesBuilt = true;
            BuildReticleSprite(ReticleState.Dot, DrawDotIcon);
            BuildReticleSprite(ReticleState.Eye, DrawEyeIcon);
            BuildReticleSprite(ReticleState.Hand, DrawHandIcon);
            BuildReticleSprite(ReticleState.Page, DrawPageIcon);
            BuildReticleSprite(ReticleState.KeyLock, DrawKeyLockIcon);

            if (crosshairImage != null && reticleSprites[0] != null)
            {
                crosshairImage.sprite = reticleSprites[0];
            }
        }

        private void BuildReticleSprite(ReticleState state, Action<Color32[], int> drawer)
        {
            const int size = 24;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = $"Reticle_{state}",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            Color32[] pixels = new Color32[size * size];
            drawer(pixels, size);
            tex.SetPixels32(pixels);
            tex.Apply(false, true);

            Sprite spr = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            spr.name = $"ReticleSprite_{state}";

            reticleTextures[(int)state] = tex;
            reticleSprites[(int)state] = spr;
        }

        private static void Plot(Color32[] px, int size, int x, int y, byte a = 255)
        {
            if (x < 0 || y < 0 || x >= size || y >= size) return;
            px[y * size + x] = new Color32(255, 255, 255, a);
        }

        private static void DrawDotIcon(Color32[] px, int size)
        {
            int c = size / 2;
            for (int y = c - 3; y <= c + 3; y++)
            {
                for (int x = c - 3; x <= c + 3; x++)
                {
                    int d2 = (x - c) * (x - c) + (y - c) * (y - c);
                    if (d2 <= 9) Plot(px, size, x, y, 255);
                }
            }
        }

        private static void DrawEyeIcon(Color32[] px, int size)
        {
            int cx = size / 2;
            int cy = size / 2;
            for (int x = 3; x <= size - 4; x++)
            {
                float nx = (x - cx) / 8.5f;
                int dy = Mathf.RoundToInt((1f - nx * nx) * 5.2f);
                if (dy >= 0)
                {
                    Plot(px, size, x, cy + dy);
                    Plot(px, size, x, cy - dy);
                    Plot(px, size, x, cy + Mathf.Max(0, dy - 1));
                    Plot(px, size, x, cy - Mathf.Max(0, dy - 1));
                }
            }
            for (int y = cy - 2; y <= cy + 2; y++)
            {
                for (int x = cx - 2; x <= cx + 2; x++)
                {
                    if ((x - cx) * (x - cx) + (y - cy) * (y - cy) <= 5)
                    {
                        Plot(px, size, x, y);
                    }
                }
            }
        }

        private static void DrawHandIcon(Color32[] px, int size)
        {
            // Minimalist crisp glove/hand silhouette
            for (int y = 4; y <= 11; y++)
                for (int x = 8; x <= 15; x++)
                    Plot(px, size, x, y);

            // 4 fingers
            for (int y = 12; y <= 18; y++) Plot(px, size, 8, y);
            for (int y = 12; y <= 20; y++) Plot(px, size, 10, y);
            for (int y = 12; y <= 20; y++) Plot(px, size, 12, y);
            for (int y = 12; y <= 18; y++) Plot(px, size, 14, y);
            for (int y = 12; y <= 19; y++) Plot(px, size, 11, y);
            for (int y = 12; y <= 18; y++) Plot(px, size, 13, y);
            for (int y = 12; y <= 17; y++) Plot(px, size, 9, y);
            for (int y = 12; y <= 17; y++) Plot(px, size, 15, y);

            // Thumb
            Plot(px, size, 6, 9);
            Plot(px, size, 6, 10);
            Plot(px, size, 7, 10);
            Plot(px, size, 7, 11);
        }

        private static void DrawPageIcon(Color32[] px, int size)
        {
            for (int y = 4; y <= 19; y++)
            {
                Plot(px, size, 6, y);
                Plot(px, size, 17, y);
            }
            for (int x = 6; x <= 17; x++)
            {
                Plot(px, size, x, 4);
                Plot(px, size, x, 19);
            }
            for (int x = 9; x <= 14; x++)
            {
                Plot(px, size, x, 15);
                Plot(px, size, x, 12);
                Plot(px, size, x, 9);
            }
        }

        private static void DrawKeyLockIcon(Color32[] px, int size)
        {
            // Padlock body
            for (int y = 4; y <= 12; y++)
            {
                for (int x = 7; x <= 16; x++)
                {
                    bool edge = x == 7 || x == 16 || y == 4 || y == 12;
                    bool keyhole = (x == 11 || x == 12) && (y >= 7 && y <= 9);
                    if (edge || !keyhole) Plot(px, size, x, y);
                }
            }
            // Shackle arc
            for (int y = 13; y <= 18; y++)
            {
                Plot(px, size, 9, y);
                Plot(px, size, 14, y);
            }
            for (int x = 9; x <= 14; x++)
            {
                Plot(px, size, x, 19);
                Plot(px, size, x, 18);
            }
        }

        private static void EnsureEventSystemExists()
        {
            if (EventSystem.current != null)
                return;

            GameObject esObj = new GameObject("EventSystem_Auto");
            esObj.AddComponent<EventSystem>();
            esObj.AddComponent<InputSystemUIInputModule>();
        }

        private void BuildRuntimeGreyboxHUD()
        {
            Font builtinFont = RetroUIStyle.GetLegacyFont();

            runtimeCanvasObject = new GameObject("HUD_Interacao_Auto");
            RetroUIStyle.ConfigureOverlayCanvas(runtimeCanvasObject, sortingOrder: 25, addRaycaster: true);

            if (crosshairImage == null)
            {
                GameObject dotObj = new GameObject("Crosshair_Dot");
                dotObj.transform.SetParent(runtimeCanvasObject.transform, false);
                dotObj.AddComponent<Canvas>();
                crosshairImage = dotObj.AddComponent<Image>();
                crosshairImage.raycastTarget = false;
                crosshairImage.color = new Color(1f, 1f, 1f, 0.56f);

                Shadow dotShadow = dotObj.AddComponent<Shadow>();
                dotShadow.effectColor = new Color(0f, 0f, 0f, 0.78f);
                dotShadow.effectDistance = new Vector2(1f, -1f);

                RectTransform dotRect = crosshairImage.rectTransform;
                dotRect.anchorMin = new Vector2(0.5f, 0.5f);
                dotRect.anchorMax = new Vector2(0.5f, 0.5f);
                dotRect.anchoredPosition = Vector2.zero;
                dotRect.sizeDelta = new Vector2(6f, 6f);
            }

            if (promptText == null)
            {
                GameObject promptObj = new GameObject("Prompt_Text");
                promptObj.transform.SetParent(runtimeCanvasObject.transform, false);
                promptObj.AddComponent<Canvas>();
                promptCanvasGroup = promptObj.AddComponent<CanvasGroup>();
                promptCanvasGroup.alpha = 0f;
                promptCanvasGroup.blocksRaycasts = false;

                promptText = promptObj.AddComponent<Text>();
                promptText.font = builtinFont;
                promptText.fontSize = 16;
                promptText.alignment = TextAnchor.MiddleCenter;
                promptText.horizontalOverflow = HorizontalWrapMode.Overflow;
                promptText.verticalOverflow = VerticalWrapMode.Overflow;
                promptText.color = RetroUIStyle.OffWhiteText;
                promptText.raycastTarget = false;
                promptText.enabled = false;

                Outline promptOutline = promptObj.AddComponent<Outline>();
                promptOutline.effectColor = new Color(0f, 0f, 0f, 0.80f);
                promptOutline.effectDistance = new Vector2(1f, -1f);

                promptTextRect = promptText.rectTransform;
                promptTextRect.anchorMin = new Vector2(0.5f, 0.5f);
                promptTextRect.anchorMax = new Vector2(0.5f, 0.5f);
                promptTextRect.pivot = new Vector2(0.5f, 0.5f);
                promptTextRect.anchoredPosition = new Vector2(0f, -44f);
                promptTextRect.sizeDelta = new Vector2(480f, 28f);
            }

            if (subtitleText == null)
            {
                GameObject subContainer = new GameObject("Subtitle_Container");
                subContainer.transform.SetParent(runtimeCanvasObject.transform, false);
                subContainer.AddComponent<Canvas>();
                subtitleCanvasGroup = subContainer.AddComponent<CanvasGroup>();
                subtitleCanvasGroup.alpha = 0f;
                subtitleCanvasGroup.blocksRaycasts = false;

                subtitleBackdropImage = subContainer.AddComponent<Image>();
                subtitleBackdropImage.color = new Color(0.035f, 0.035f, 0.033f, 0.74f);
                subtitleBackdropImage.raycastTarget = false;

                VerticalLayoutGroup subLayout = subContainer.AddComponent<VerticalLayoutGroup>();
                subLayout.padding = new RectOffset(24, 24, 10, 12);
                subLayout.spacing = 0f;
                subLayout.childAlignment = TextAnchor.MiddleCenter;
                subLayout.childControlWidth = true;
                subLayout.childControlHeight = true;
                subLayout.childForceExpandWidth = false;
                subLayout.childForceExpandHeight = false;

                ContentSizeFitter subFitter = subContainer.AddComponent<ContentSizeFitter>();
                subFitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
                subFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

                subtitleContainerRect = subtitleBackdropImage.rectTransform;
                subtitleContainerRect.anchorMin = new Vector2(0.5f, 0.062f);
                subtitleContainerRect.anchorMax = new Vector2(0.5f, 0.062f);
                subtitleContainerRect.pivot = new Vector2(0.5f, 0f);
                subtitleContainerRect.anchoredPosition = Vector2.zero;
                subtitleContainerRect.sizeDelta = Vector2.zero;

                GameObject subObj = new GameObject("Subtitle_Text");
                subObj.transform.SetParent(subContainer.transform, false);
                subtitleText = subObj.AddComponent<Text>();
                subtitleText.font = builtinFont;
                subtitleText.fontSize = Mathf.RoundToInt(BaseSubtitleFontSize * subtitleScale);
                subtitleText.supportRichText = true;
                subtitleText.lineSpacing = 1.26f;
                subtitleText.alignment = TextAnchor.MiddleCenter;
                subtitleText.horizontalOverflow = HorizontalWrapMode.Wrap;
                subtitleText.verticalOverflow = VerticalWrapMode.Overflow;
                subtitleText.color = DefaultSubtitleColor;
                subtitleText.raycastTarget = false;

                subtitleTextLayoutElement = subObj.AddComponent<LayoutElement>();
                subtitleTextLayoutElement.minHeight = 0f;

                Shadow subShadow = subObj.AddComponent<Shadow>();
                subShadow.effectColor = new Color(0f, 0f, 0f, 0.78f);
                subShadow.effectDistance = new Vector2(0f, -1.5f);
            }

            // Minimalist top-right pickup notification (no decorative REC / VHS slop)
            GameObject toastObj = new GameObject("VHS_Pickup_Toast");
            toastObj.transform.SetParent(runtimeCanvasObject.transform, false);
            toastObj.AddComponent<Canvas>();
            toastCanvasGroup = toastObj.AddComponent<CanvasGroup>();
            toastCanvasGroup.alpha = 0f;
            toastCanvasGroup.blocksRaycasts = false;
            toastCanvasGroup.interactable = false;

            Image toastBg = toastObj.AddComponent<Image>();
            toastBg.color = new Color(0.055f, 0.055f, 0.052f, 0.86f);
            toastBg.raycastTarget = false;
            toastRect = toastBg.rectTransform;
            toastRect.anchorMin = new Vector2(1f, 1f);
            toastRect.anchorMax = new Vector2(1f, 1f);
            toastRect.pivot = new Vector2(1f, 1f);
            toastRect.anchoredPosition = new Vector2(-RetroUIStyle.HudSafeMargin, -RetroUIStyle.HudSafeMargin);
            toastRect.sizeDelta = new Vector2(316f, 68f);

            GameObject toastAccent = new GameObject("Toast_Accent");
            toastAccent.transform.SetParent(toastObj.transform, false);
            Image taImg = toastAccent.AddComponent<Image>();
            taImg.color = RetroUIStyle.AmberHighlight;
            taImg.raycastTarget = false;
            RectTransform taRt = taImg.rectTransform;
            taRt.anchorMin = new Vector2(1f, 0f);
            taRt.anchorMax = new Vector2(1f, 1f);
            taRt.pivot = new Vector2(1f, 0.5f);
            taRt.offsetMin = new Vector2(-2f, 0f);
            taRt.offsetMax = Vector2.zero;

            GameObject tTitleObj = new GameObject("Toast_Title");
            tTitleObj.transform.SetParent(toastObj.transform, false);
            toastTitleText = tTitleObj.AddComponent<Text>();
            toastTitleText.font = builtinFont;
            toastTitleText.fontSize = RetroUIStyle.TypeBody;
            toastTitleText.fontStyle = FontStyle.Bold;
            toastTitleText.alignment = TextAnchor.MiddleRight;
            toastTitleText.color = RetroUIStyle.OffWhiteText;
            toastTitleText.raycastTarget = false;
            RectTransform tTitleRt = toastTitleText.rectTransform;
            tTitleRt.anchorMin = new Vector2(0f, 1f);
            tTitleRt.anchorMax = new Vector2(1f, 1f);
            tTitleRt.pivot = new Vector2(0.5f, 1f);
            tTitleRt.offsetMin = new Vector2(16f, -36f);
            tTitleRt.offsetMax = new Vector2(-18f, -12f);

            GameObject tHintObj = new GameObject("Toast_Hint");
            tHintObj.transform.SetParent(toastObj.transform, false);
            toastHintText = tHintObj.AddComponent<Text>();
            toastHintText.font = builtinFont;
            toastHintText.fontSize = RetroUIStyle.TypeCaption;
            toastHintText.alignment = TextAnchor.MiddleRight;
            toastHintText.color = RetroUIStyle.MutedSlateText;
            toastHintText.horizontalOverflow = HorizontalWrapMode.Wrap;
            toastHintText.verticalOverflow = VerticalWrapMode.Truncate;
            toastHintText.raycastTarget = false;
            RectTransform tHintRt = toastHintText.rectTransform;
            tHintRt.anchorMin = new Vector2(0f, 0f);
            tHintRt.anchorMax = new Vector2(1f, 1f);
            tHintRt.offsetMin = new Vector2(16f, 10f);
            tHintRt.offsetMax = new Vector2(-18f, -38f);

            // Tactile Document Reader Modal
            documentPanelObj = new GameObject("Document_Overlay");
            documentPanelObj.transform.SetParent(runtimeCanvasObject.transform, false);
            documentCanvasGroup = documentPanelObj.AddComponent<CanvasGroup>();
            documentCanvasGroup.alpha = 0f;
            documentCanvasGroup.blocksRaycasts = true;
            documentCanvasGroup.interactable = true;

            Image dimImg = documentPanelObj.AddComponent<Image>();
            dimImg.color = new Color(0.025f, 0.025f, 0.024f, 0.86f);
            dimImg.raycastTarget = true;

            Button bgCloseBtn = documentPanelObj.AddComponent<Button>();
            bgCloseBtn.transition = Selectable.Transition.None;
            bgCloseBtn.navigation = new Navigation { mode = Navigation.Mode.None };
            bgCloseBtn.onClick.AddListener(() =>
            {
                if (CanCloseDocumentByUserInput())
                {
                    CloseDocument(restorePlayerControls: true);
                }
            });

            RectTransform dimRect = dimImg.rectTransform;
            dimRect.anchorMin = Vector2.zero;
            dimRect.anchorMax = Vector2.one;
            dimRect.offsetMin = Vector2.zero;
            dimRect.offsetMax = Vector2.zero;

            GameObject paperObj = new GameObject("Paper_Sheet");
            paperObj.transform.SetParent(documentPanelObj.transform, false);
            paperSheetImage = paperObj.AddComponent<Image>();
            paperSheetImage.color = new Color(0.89f, 0.86f, 0.77f, 0.99f);
            paperSheetImage.raycastTarget = true;

            Button swallowPaperClick = paperObj.AddComponent<Button>();
            swallowPaperClick.transition = Selectable.Transition.None;
            swallowPaperClick.navigation = new Navigation { mode = Navigation.Mode.None };

            Shadow paperShadow = paperObj.AddComponent<Shadow>();
            paperShadow.effectColor = new Color(0f, 0f, 0f, 0.58f);
            paperShadow.effectDistance = new Vector2(0f, -10f);

            RectTransform paperRect = paperSheetImage.rectTransform;
            paperRect.anchorMin = new Vector2(0.5f, 0.5f);
            paperRect.anchorMax = new Vector2(0.5f, 0.5f);
            paperRect.pivot = new Vector2(0.5f, 0.5f);
            paperRect.anchoredPosition = new Vector2(0f, 22f);
            paperRect.sizeDelta = new Vector2(780f, 780f);

            GameObject stampObj = new GameObject("Doc_CategoryStamp");
            stampObj.transform.SetParent(paperObj.transform, false);
            documentHeaderStampText = stampObj.AddComponent<Text>();
            documentHeaderStampText.font = builtinFont;
            documentHeaderStampText.fontSize = RetroUIStyle.TypeCaption;
            documentHeaderStampText.fontStyle = FontStyle.Bold;
            documentHeaderStampText.alignment = TextAnchor.MiddleLeft;
            documentHeaderStampText.color = new Color(0.36f, 0.34f, 0.30f, 0.88f);
            documentHeaderStampText.raycastTarget = false;
            RectTransform stRect = documentHeaderStampText.rectTransform;
            stRect.anchorMin = new Vector2(0f, 1f);
            stRect.anchorMax = new Vector2(1f, 1f);
            stRect.pivot = new Vector2(0.5f, 1f);
            stRect.offsetMin = new Vector2(56f, -54f);
            stRect.offsetMax = new Vector2(-56f, -30f);

            GameObject docTitleObj = new GameObject("Doc_Title");
            docTitleObj.transform.SetParent(paperObj.transform, false);
            documentTitleText = docTitleObj.AddComponent<Text>();
            documentTitleText.font = builtinFont;
            documentTitleText.fontSize = 26;
            documentTitleText.fontStyle = FontStyle.Bold;
            documentTitleText.alignment = TextAnchor.MiddleLeft;
            documentTitleText.horizontalOverflow = HorizontalWrapMode.Wrap;
            documentTitleText.verticalOverflow = VerticalWrapMode.Overflow;
            documentTitleText.color = new Color(0.13f, 0.12f, 0.11f, 1f);
            documentTitleText.raycastTarget = false;
            RectTransform dtRect = documentTitleText.rectTransform;
            dtRect.anchorMin = new Vector2(0f, 1f);
            dtRect.anchorMax = new Vector2(1f, 1f);
            dtRect.pivot = new Vector2(0.5f, 1f);
            dtRect.offsetMin = new Vector2(56f, -120f);
            dtRect.offsetMax = new Vector2(-56f, -58f);

            GameObject lineObj = new GameObject("Doc_Line");
            lineObj.transform.SetParent(paperObj.transform, false);
            paperRuleImage = lineObj.AddComponent<Image>();
            paperRuleImage.color = new Color(0.25f, 0.22f, 0.20f, 0.40f);
            paperRuleImage.raycastTarget = false;
            RectTransform lnRect = paperRuleImage.rectTransform;
            lnRect.anchorMin = new Vector2(0f, 1f);
            lnRect.anchorMax = new Vector2(1f, 1f);
            lnRect.pivot = new Vector2(0.5f, 1f);
            lnRect.offsetMin = new Vector2(56f, -134f);
            lnRect.offsetMax = new Vector2(-56f, -133f);

            GameObject scrollViewport = new GameObject("Body_Viewport");
            scrollViewport.transform.SetParent(paperObj.transform, false);
            Image vpImg = scrollViewport.AddComponent<Image>();
            vpImg.color = new Color(0f, 0f, 0f, 0f);
            scrollViewport.AddComponent<RectMask2D>();

            RectTransform vpRect = scrollViewport.GetComponent<RectTransform>();
            vpRect.anchorMin = new Vector2(0f, 0f);
            vpRect.anchorMax = new Vector2(1f, 1f);
            vpRect.offsetMin = new Vector2(56f, 44f);
            vpRect.offsetMax = new Vector2(-56f, -154f);

            GameObject contentObj = new GameObject("Doc_Body_Content");
            contentObj.transform.SetParent(scrollViewport.transform, false);
            documentBodyText = contentObj.AddComponent<Text>();
            documentBodyText.font = builtinFont;
            documentBodyText.fontSize = 20;
            documentBodyText.lineSpacing = 1.44f;
            documentBodyText.alignment = TextAnchor.UpperLeft;
            documentBodyText.horizontalOverflow = HorizontalWrapMode.Wrap;
            documentBodyText.verticalOverflow = VerticalWrapMode.Overflow;
            documentBodyText.color = new Color(0.16f, 0.15f, 0.14f, 0.98f);
            documentBodyText.raycastTarget = false;

            ContentSizeFitter bodyFitter = contentObj.AddComponent<ContentSizeFitter>();
            bodyFitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            bodyFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            RectTransform contentRect = documentBodyText.rectTransform;
            contentRect.anchorMin = new Vector2(0f, 1f);
            contentRect.anchorMax = new Vector2(1f, 1f);
            contentRect.pivot = new Vector2(0.5f, 1f);
            contentRect.offsetMin = Vector2.zero;
            contentRect.offsetMax = Vector2.zero;

            documentScrollRect = scrollViewport.AddComponent<ScrollRect>();
            documentScrollRect.viewport = vpRect;
            documentScrollRect.content = contentRect;
            documentScrollRect.horizontal = false;
            documentScrollRect.vertical = true;
            documentScrollRect.scrollSensitivity = 28f;
            documentScrollRect.movementType = ScrollRect.MovementType.Clamped;

            // Quiet close control cleanly beneath the paper sheet (keeps the document visually authentic)
            GameObject closeBtnObj = new GameObject("Btn_GuardarDocumento");
            closeBtnObj.transform.SetParent(documentPanelObj.transform, false);
            Image closeBtnImg = RetroUIStyle.ApplyPanelSurface(closeBtnObj, Color.white, RetroUIStyle.HairlineSlate);

            Button closeBtn = closeBtnObj.AddComponent<Button>();
            closeBtn.navigation = new Navigation { mode = Navigation.Mode.None };
            closeBtn.targetGraphic = closeBtnImg;
            RetroUIStyle.SetSelectableStateColors(closeBtn, RetroUIStyle.ButtonIdleBg, RetroUIStyle.ButtonHoverBg, RetroUIStyle.ButtonPressedBg);
            closeBtn.onClick.AddListener(() =>
            {
                if (CanCloseDocumentByUserInput())
                {
                    CloseDocument(restorePlayerControls: true);
                }
            });

            RectTransform cbRect = closeBtnImg.rectTransform;
            cbRect.anchorMin = new Vector2(0.5f, 0.5f);
            cbRect.anchorMax = new Vector2(0.5f, 0.5f);
            cbRect.pivot = new Vector2(0.5f, 0.5f);
            cbRect.anchoredPosition = new Vector2(0f, -402f);
            cbRect.sizeDelta = new Vector2(236f, 40f);

            GameObject btnLblObj = new GameObject("Btn_Label");
            btnLblObj.transform.SetParent(closeBtnObj.transform, false);
            Text btnLbl = btnLblObj.AddComponent<Text>();
            documentCloseBtnText = btnLbl;
            btnLbl.font = builtinFont;
            btnLbl.fontSize = RetroUIStyle.TypeCaption;
            btnLbl.supportRichText = true;
            btnLbl.fontStyle = FontStyle.Normal;
            btnLbl.alignment = TextAnchor.MiddleCenter;
            btnLbl.color = RetroUIStyle.OffWhiteText;
            btnLbl.text = FormatCloseHintRichText();
            btnLbl.raycastTarget = false;
            RectTransform blRect = btnLbl.rectTransform;
            blRect.anchorMin = Vector2.zero;
            blRect.anchorMax = Vector2.one;
            blRect.offsetMin = Vector2.zero;
            blRect.offsetMax = Vector2.zero;

            documentPanelObj.SetActive(false);
        }

        private void RefreshLocalizedTexts(string _)
        {
            RefreshLocalizedTexts();
        }

        private void RefreshLocalizedTexts()
        {
            if (documentCloseBtnText != null)
            {
                documentCloseBtnText.text = FormatCloseHintRichText();
            }
            if (toastHintText != null && isShowingToast)
            {
                toastHintText.text = LocalizationService.Format(
                    "toast.inspect_hint",
                    "{0}  Inspecionar",
                    InputFacade.GetBindingDisplayString(GameVerb.Inventory));
            }
        }

        private static string FormatCloseHintRichText()
        {
            string raw = LocalizationService.Get("doc.close_hint", "E / ESC   Fechar");
            int split = raw.IndexOf("   ", StringComparison.Ordinal);
            if (split > 0)
            {
                string keys = raw.Substring(0, split);
                string rest = raw.Substring(split);
                return $"<color=#D1A86A><b>{keys}</b></color>{rest}";
            }
            return raw;
        }

        private void OnDrawGizmosSelected()
        {
            Transform origin = raycastOrigin != null ? raycastOrigin : transform;
            Gizmos.color = Color.cyan;
            Gizmos.DrawRay(origin.position, origin.forward * interactionDistance);
        }
    }
}
