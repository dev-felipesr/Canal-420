using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using Canal420.Audio;
using Canal420.Core;
using Canal420.Effects;
using Canal420.Interaction;
using Canal420.Player;
using Canal420.UI;

namespace Canal420.Puzzles
{
    public class SafeBoxPuzzle : MonoBehaviour, IInteractable
    {
        public static event Action OnSafeNoPowerExamined;
        public static event Action OnSafeUnlockedGlobal;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            activeOpenSafe = null;
            OnSafeNoPowerExamined = null;
            OnSafeUnlockedGlobal = null;
        }

        [Header("Configuração da Senha e Energia")]
        [SerializeField] private string correctCode = "1009";
        [SerializeField] private bool isRevealed = false;
        [SerializeField] private bool requiresCircuitPower = true;
        [SerializeField] private string requiredPowerStateItemId = "energia_corredor_ativa";

        [Header("Textos e Feedback")]
        [SerializeField] private string noPowerPrompt = "Olhar o cofre";
        [SerializeField] private string interactPrompt = "Digitar senha no cofre";
        [TextArea(2, 4)]
        [SerializeField] private string noPowerSubtitle = "Não acende... tá sem energia nessa parede.";
        [TextArea(2, 4)]
        [SerializeField] private string unlockedSubtitle = "A chave... é a da porta do fundo.";
        [SerializeField] private float subtitleDuration = 6.0f;

        [Header("Referências Físicas")]
        [SerializeField] private Transform safeDoorPivot;
        [SerializeField] private Transform safeHandlePivot;
        [SerializeField] private Renderer digitalVisorRenderer;
        [SerializeField] private Light digitalVisorLight;
        [SerializeField] private GameObject brassKeyVisualInside;
        [SerializeField] private float safeDoorOpenAngle = -100f;
        [SerializeField] private UnityEvent onSafeUnlocked;

        private enum SafeStage
        {
            LockedKeypad = 0,
            CodeAcceptedWaitingLatch = 1,
            LatchAndDoorAnimating = 2,
            DoorOpenWaitingKeyPickup = 3,
            Completed = 4
        }

        private SafeStage stage = SafeStage.LockedKeypad;
        private bool isUnlocked = false;
        private bool isKeypadOpen = false;
        private bool isValidating = false;
        private bool errorLedFlashActive = false;
        private string currentInput = "";
        private Coroutine validateCoroutine;
        private Coroutine framingCoroutine;
        private Coroutine doorOpenCoroutine;

        private int keypadOpenedFrame = -1;
        private float keypadOpenUnscaledTime = 0f;

        private PlayerController activePlayer;
        private GameObject keypadCanvasRoot;
        private CanvasGroup keypadCanvasGroup;
        private RectTransform keypadBoxRect;
        private Text keypadHeaderText;
        private Text displayCodeText;
        private Text statusHintText;
        private Text clearButtonText;
        private Text exitButtonText;

        private bool keypad3DCached = false;
        private readonly Transform[] keyTransforms3D = new Transform[12];
        private readonly Vector3[] keyRestLocalPositions3D = new Vector3[12];
        private readonly float[] keyPressTimers3D = new float[12];
        private Renderer redStatusLedRenderer;
        private Renderer greenStatusLedRenderer;

        internal string CorrectCodeRef => correctCode;
        internal bool RequiresCircuitPowerRef => requiresCircuitPower;
        internal Light DigitalVisorLightRef => digitalVisorLight;
        internal bool IsKeypadOpenRef { get => isKeypadOpen; set => isKeypadOpen = value; }
        internal GameObject KeypadCanvasRootRef => keypadCanvasRoot;
        internal Button[] KeypadButtonsRef => keypadButtons;
        internal void Refresh3DVisorGlowForTests() => Refresh3DVisorGlow();
        internal void BuildKeypadUIIfNeededForTests() => BuildKeypadUIIfNeeded();

        private static SafeBoxPuzzle activeOpenSafe;

        public bool CanInteract =>
            isRevealed &&
            !isUnlocked &&
            !isKeypadOpen &&
            stage != SafeStage.LatchAndDoorAnimating &&
            stage != SafeStage.Completed;

        public bool IsUnlocked => isUnlocked;
        public bool IsOpen => isKeypadOpen;
        public bool IsModalOpen => isKeypadOpen;
        public static bool IsAnyModalOpen => activeOpenSafe != null && activeOpenSafe.isKeypadOpen;

        private static readonly WaitForSeconds WaitValidateCodeDelay = new WaitForSeconds(0.28f);
        private static readonly WaitForSeconds WaitCodeAcceptedDelay = new WaitForSeconds(0.42f);
        private static readonly WaitForSeconds WaitCodeErrorResetDelay = new WaitForSeconds(0.75f);

        private bool HasCircuitPower => !requiresCircuitPower ||
            (requiredPowerStateItemId == InventoryState.Day3CorridorPowerItemId
                ? InventoryState.HasDay3CorridorPower
                : InventoryState.HasItem(requiredPowerStateItemId));

        public static void CloseAnyOpenKeypad()
        {
            if (activeOpenSafe != null && activeOpenSafe.isKeypadOpen)
            {
                activeOpenSafe.CloseKeypad(restoreControls: false);
            }
            activeOpenSafe = null;
        }

        private void Awake()
        {
            EnsureEventSystemExists();
            Cache3DKeypadRefs();
            BuildKeypadUIIfNeeded();
            if (keypadCanvasRoot != null)
            {
                keypadCanvasRoot.SetActive(false);
            }
        }

        private void OnEnable()
        {
            InventoryState.OnItemAdded += HandleItemStateChanged;
            ResetSafeState();
        }

        private void OnDisable()
        {
            InventoryState.OnItemAdded -= HandleItemStateChanged;
            if (framingCoroutine != null)
            {
                StopCoroutine(framingCoroutine);
                framingCoroutine = null;
            }
            if (doorOpenCoroutine != null)
            {
                StopCoroutine(doorOpenCoroutine);
                doorOpenCoroutine = null;
            }
            errorLedFlashActive = false;
            if (isKeypadOpen)
            {
                CloseKeypad(restoreControls: ObjectiveHUD.CanReturnToGameplay());
            }
        }

        private void OnDestroy()
        {
            if (activeOpenSafe == this)
            {
                activeOpenSafe = null;
            }
            if (keypadCanvasRoot != null)
            {
                Destroy(keypadCanvasRoot);
            }
        }

        private void HandleItemStateChanged(string itemId)
        {
            Refresh3DVisorGlow();
        }

        public void ResetSafeState()
        {
            displayPowerCut = false;
            StopAllCoroutines();
            validateCoroutine = null;
            framingCoroutine = null;
            doorOpenCoroutine = null;
            if (isKeypadOpen)
            {
                if (Application.isPlaying)
                {
                    CloseKeypad(restoreControls: ObjectiveHUD.CanReturnToGameplay());
                }
                else
                {
                    ModalCoordinator.PopModal(ModalId.SafeKeypad, activePlayer, restoreControls: false);
                    ObjectiveHUD.IsBlockingModalOpen = false;
                }
            }
            if (activeOpenSafe == this) activeOpenSafe = null;
            stage = SafeStage.LockedKeypad;
            isUnlocked = false;
            isKeypadOpen = false;
            isValidating = false;
            errorLedFlashActive = false;
            currentInput = "";
            activePlayer = null;

            if (keypadCanvasRoot != null)
            {
                keypadCanvasRoot.SetActive(false);
            }

            Reset3DKeysImmediate();

            if (safeDoorPivot != null)
            {
                safeDoorPivot.localRotation = Quaternion.identity;
            }
            if (safeHandlePivot != null)
            {
                safeHandlePivot.localRotation = Quaternion.identity;
            }

            if (brassKeyVisualInside != null)
            {
                brassKeyVisualInside.SetActive(true);
            }

            Refresh3DVisorGlow();
        }

        private void Cache3DKeypadRefs()
        {
            if (keypad3DCached)
                return;

            Transform searchRoot = safeDoorPivot != null ? safeDoorPivot : transform;
            if (searchRoot == null)
                return;

            for (int kr = 0; kr < 4; kr++)
            {
                for (int kc = 0; kc < 3; kc++)
                {
                    int idx = kr * 3 + kc;
                    Transform keyTr = searchRoot.Find($"Tecla_Cofre_{kr}_{kc}");
                    keyTransforms3D[idx] = keyTr;
                    if (keyTr != null)
                    {
                        keyRestLocalPositions3D[idx] = keyTr.localPosition;
                    }
                }
            }

            Transform redTr = searchRoot.Find("LED_Cofre_Status_Red");
            if (redTr != null) redStatusLedRenderer = redTr.GetComponent<Renderer>();

            Transform greenTr = searchRoot.Find("LED_Cofre_Status_Green");
            if (greenTr != null) greenStatusLedRenderer = greenTr.GetComponent<Renderer>();

            keypad3DCached = true;
        }

        private void Trigger3DKeyPress(int buttonIndex)
        {
            Cache3DKeypadRefs();
            if (buttonIndex >= 0 && buttonIndex < keyPressTimers3D.Length)
            {
                keyPressTimers3D[buttonIndex] = 0.11f;
            }
        }

        private void Update3DKeysAnimation()
        {
            if (!keypad3DCached)
                return;

            for (int i = 0; i < keyTransforms3D.Length; i++)
            {
                Transform keyTr = keyTransforms3D[i];
                if (keyTr == null)
                    continue;

                if (keyPressTimers3D[i] > 0f)
                {
                    keyPressTimers3D[i] = Mathf.Max(0f, keyPressTimers3D[i] - Time.unscaledDeltaTime);
                    float u = keyPressTimers3D[i] / 0.11f;
                    float depth = Mathf.Sin(u * Mathf.PI) * 0.0028f;
                    keyTr.localPosition = keyRestLocalPositions3D[i] + new Vector3(0f, 0f, -depth);
                }
                else if (keyTr.localPosition != keyRestLocalPositions3D[i])
                {
                    keyTr.localPosition = keyRestLocalPositions3D[i];
                }
            }
        }

        private void Reset3DKeysImmediate()
        {
            if (!keypad3DCached)
                return;

            for (int i = 0; i < keyTransforms3D.Length; i++)
            {
                keyPressTimers3D[i] = 0f;
                if (keyTransforms3D[i] != null)
                {
                    keyTransforms3D[i].localPosition = keyRestLocalPositions3D[i];
                }
            }
        }

        private bool displayPowerCut;
        private const float VisorRange = 0.185f;

        public void CutDisplayPower()
        {
            displayPowerCut = true;
            Refresh3DVisorGlow();
        }

        public static void ConfigureVisorLight(Light visor)
        {
            // Light grazes the keys below the recessed display. The emitter is at
            // least 19.9 cm from the far wall throughout the door's 100 degree swing.
            visor.transform.localRotation = Quaternion.LookRotation(new Vector3(0f, -1f, -0.14f), Vector3.forward);
            visor.type = LightType.Spot;
            visor.spotAngle = 96f;
            visor.innerSpotAngle = 60f;
            visor.range = VisorRange;
            visor.shadows = LightShadows.None;
        }

        private void Refresh3DVisorGlow()
        {
            Cache3DKeypadRefs();
            bool lit = !displayPowerCut && isRevealed && HasCircuitPower;
            bool codeAccepted = stage != SafeStage.LockedKeypad;

            if (digitalVisorLight != null)
            {
                ConfigureVisorLight(digitalVisorLight);
                digitalVisorLight.color = errorLedFlashActive
                    ? new Color(0.88f, 0.54f, 0.49f)
                    : new Color(0.44f, 0.78f, 0.55f);
                digitalVisorLight.intensity = lit ? (codeAccepted ? 0.046f : 0.032f) : 0f;
                digitalVisorLight.enabled = lit;
            }

            if (digitalVisorRenderer != null)
            {
                Color c = !lit
                    ? new Color(0.02f, 0.03f, 0.03f, 1f)
                    : (errorLedFlashActive
                        ? new Color(0.54f, 0.12f, 0.10f, 1f)
                        : (codeAccepted
                            ? new Color(0.20f, 0.62f, 0.30f, 1f)
                            : new Color(0.14f, 0.44f, 0.22f, 1f)));
                Color emis = lit ? c.linear * (codeAccepted ? 2.4f : 1.85f) : Color.black;

                DayManager.SetFixtureColors(digitalVisorRenderer, c, emis);
            }

            ApplyStatusLedColor(
                redStatusLedRenderer,
                !lit
                    ? new Color(0.04f, 0.02f, 0.02f, 1f)
                    : (errorLedFlashActive
                        ? new Color(1.0f, 0.14f, 0.10f, 1f)
                        : (codeAccepted ? new Color(0.04f, 0.02f, 0.02f, 1f) : new Color(0.75f, 0.10f, 0.08f, 1f))),
                lit && !codeAccepted ? (errorLedFlashActive ? 2.2f : 0.9f) : 0f
            );

            ApplyStatusLedColor(
                greenStatusLedRenderer,
                !lit
                    ? new Color(0.02f, 0.04f, 0.02f, 1f)
                    : (codeAccepted ? new Color(0.14f, 0.95f, 0.32f, 1f) : new Color(0.05f, 0.16f, 0.07f, 1f)),
                lit && codeAccepted ? 2.2f : 0f
            );
        }

        private void ApplyStatusLedColor(Renderer ledRenderer, Color baseCol, float emissionGain)
        {
            if (ledRenderer == null)
                return;

            DayManager.SetFixtureColors(ledRenderer, baseCol, emissionGain > 0.01f ? baseCol.linear * emissionGain : Color.black);
        }

        private void Update()
        {
            Update3DKeysAnimation();

            if (!isKeypadOpen)
                return;

            if (keypadCanvasGroup != null)
            {
                keypadCanvasGroup.alpha = Mathf.MoveTowards(keypadCanvasGroup.alpha, 1f, Time.unscaledDeltaTime * 7.0f);
                if (keypadBoxRect != null)
                {
                    float s = Mathf.Lerp(0.82f, 0.86f, keypadCanvasGroup.alpha);
                    keypadBoxRect.localScale = new Vector3(s, s, 1f);
                }
            }

            if (Time.frameCount <= keypadOpenedFrame + 2 || (Time.unscaledTime - keypadOpenUnscaledTime) < 0.22f)
                return;

            HandleKeyboardShortcuts();
        }

        public string GetInteractionPrompt()
        {
            if (stage == SafeStage.CodeAcceptedWaitingLatch)
                return "Girar trava";

            if (stage == SafeStage.DoorOpenWaitingKeyPickup)
                return "Pegar chave";

            return HasCircuitPower ? interactPrompt : noPowerPrompt;
        }

        public void Interact(GameObject interactor)
        {
            if (!isActiveAndEnabled || !CanInteract || !ObjectiveHUD.CanOpenGameplayModal())
                return;

            if (stage == SafeStage.CodeAcceptedWaitingLatch)
            {
                stage = SafeStage.LatchAndDoorAnimating;
                if (doorOpenCoroutine != null)
                {
                    StopCoroutine(doorOpenCoroutine);
                }
                doorOpenCoroutine = StartCoroutine(OpenSafeDoorSequenceRoutine());
                return;
            }

            if (stage == SafeStage.DoorOpenWaitingKeyPickup)
            {
                CompleteSafeKeyPickup();
                return;
            }

            if (!HasCircuitPower)
            {
                if (Canal420AudioManager.Instance != null)
                {
                    Canal420AudioManager.Instance.PlayFoley2D(FoleySoundId.MetalInspect, 0.75f);
                }
                if (InteractionSystem.Instance != null && !string.IsNullOrWhiteSpace(noPowerSubtitle))
                {
                    InteractionSystem.Instance.ShowSubtitle(noPowerSubtitle, subtitleDuration);
                }
                OnSafeNoPowerExamined?.Invoke();
                return;
            }

            activePlayer = interactor != null
                ? interactor.GetComponent<PlayerController>()
                : (PlayerController.Instance ?? FindAnyObjectByType<PlayerController>());

            OpenKeypad();
        }

        public void SetRevealed(bool revealed)
        {
            isRevealed = revealed;
            Refresh3DVisorGlow();
        }

        private static readonly Color DisplayNormalColor = new Color(0.918f, 0.902f, 0.863f);
        private static readonly Color DisplayErrorColor = new Color(0.820f, 0.420f, 0.390f);
        private static readonly Color DisplayOpenColor = new Color(0.820f, 0.659f, 0.416f);
        private static readonly Color MutedHintColor = new Color(0.616f, 0.604f, 0.569f);

        private static string GetDefaultStatusHint()
        {
            return LocalizationService.Get("safe.footer_default", "0–9 Digitar  ·  Backspace Apagar  ·  ESC Voltar");
        }

        private void RefreshLocalizedKeypadTexts()
        {
            if (keypadHeaderText != null)
                keypadHeaderText.text = LocalizationService.Get("safe.header", "COFRE CR-90");
            if (clearButtonText != null)
                clearButtonText.text = LocalizationService.Get("safe.clear", "LIMPAR");
            if (exitButtonText != null)
                exitButtonText.text = LocalizationService.Get("safe.exit", "SAIR");
        }

        private void ResetStatusHintToDefault()
        {
            if (statusHintText != null)
            {
                statusHintText.color = MutedHintColor;
                statusHintText.text = GetDefaultStatusHint();
            }
        }

        private Vector3 GetSafeLookTargetWorld()
        {
            if (safeDoorPivot != null)
            {
                return safeDoorPivot.TransformPoint(new Vector3(0.20f, 0.01f, 0.02f));
            }
            return transform.position;
        }

        private void OpenKeypad()
        {
            EnsureEventSystemExists();
            Cache3DKeypadRefs();
            BuildKeypadUIIfNeeded();

            isKeypadOpen = true;
            activeOpenSafe = this;
            isValidating = false;
            errorLedFlashActive = false;
            currentInput = "";
            keypadOpenedFrame = Time.frameCount;
            keypadOpenUnscaledTime = Time.unscaledTime;
            ModalCoordinator.PushModal(ModalId.SafeKeypad, activePlayer);
            RefreshDisplayText(DisplayNormalColor);
            Refresh3DVisorGlow();

            if (Canal420AudioManager.Instance != null)
            {
                Canal420AudioManager.Instance.PlayFoley2D(FoleySoundId.MetalInspect, 0.70f);
            }

            RefreshLocalizedKeypadTexts();
            ResetStatusHintToDefault();

            if (keypadCanvasRoot != null)
            {
                keypadCanvasRoot.SetActive(true);
            }
            if (keypadCanvasGroup != null)
            {
                keypadCanvasGroup.alpha = 0f;
            }
            if (keypadBoxRect != null)
            {
                keypadBoxRect.localScale = new Vector3(0.82f, 0.82f, 1f);
            }

            if (activePlayer != null)
            {
                if (framingCoroutine != null)
                {
                    StopCoroutine(framingCoroutine);
                }
                framingCoroutine = StartCoroutine(activePlayer.SmoothLookAtRoutine(GetSafeLookTargetWorld(), 0.28f, targetFovDelta: -15f));
            }
        }

        public void CloseKeypad(bool restoreControls = true)
        {
            if (!isKeypadOpen) return;

            if (validateCoroutine != null)
            {
                StopCoroutine(validateCoroutine);
                validateCoroutine = null;
            }

            if (framingCoroutine != null)
            {
                StopCoroutine(framingCoroutine);
                framingCoroutine = null;
            }

            isKeypadOpen = false;
            isValidating = false;
            errorLedFlashActive = false;
            if (activeOpenSafe == this)
            {
                activeOpenSafe = null;
            }
            Refresh3DVisorGlow();

            if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(null);
            }

            if (keypadCanvasRoot != null)
            {
                keypadCanvasRoot.SetActive(false);
            }

            if (restoreControls)
            {
                if (activePlayer == null) activePlayer = PlayerController.Instance ?? FindAnyObjectByType<PlayerController>();
                if (activePlayer != null)
                {
                    activePlayer.SetPostureAndFovOffset(0f, 0f, 0f, snapFov: false);
                }
            }

            ModalCoordinator.PopModal(
                ModalId.SafeKeypad,
                activePlayer,
                restoreControls: restoreControls,
                suppressInteractionSeconds: 0.26f);
        }

        public void PressDigit(int digit)
        {
            if (!isKeypadOpen || isValidating || currentInput.Length >= correctCode.Length)
                return;

            int btnIdx = (digit >= 1 && digit <= 9) ? (digit - 1) : 10;
            Trigger3DKeyPress(btnIdx);

            if (Canal420AudioManager.Instance != null)
            {
                Canal420AudioManager.Instance.PlayFoley2D(FoleySoundId.KeypadBeep, 0.75f, 0.96f + (digit * 0.012f));
            }

            if (currentInput.Length == 0)
            {
                RefreshLocalizedKeypadTexts();
            ResetStatusHintToDefault();
            }

            currentInput += digit.ToString();
            RefreshDisplayText(DisplayNormalColor);

            if (currentInput.Length == correctCode.Length)
            {
                if (validateCoroutine != null)
                {
                    StopCoroutine(validateCoroutine);
                }
                validateCoroutine = StartCoroutine(ValidateCodeRoutine());
            }
        }

        public void ClearDigits()
        {
            if (!isKeypadOpen || isValidating)
                return;

            Trigger3DKeyPress(9);

            if (Canal420AudioManager.Instance != null)
            {
                Canal420AudioManager.Instance.PlayFoley2D(FoleySoundId.KeypadBeep, 0.65f, 0.82f);
            }

            currentInput = "";
            RefreshLocalizedKeypadTexts();
            ResetStatusHintToDefault();
            RefreshDisplayText(DisplayNormalColor);
        }

        private void BackspaceDigit()
        {
            if (!isKeypadOpen || isValidating || currentInput.Length == 0)
                return;

            Trigger3DKeyPress(9);

            if (Canal420AudioManager.Instance != null)
            {
                Canal420AudioManager.Instance.PlayFoley2D(FoleySoundId.KeypadBeep, 0.65f, 0.85f);
            }

            currentInput = currentInput.Substring(0, currentInput.Length - 1);
            RefreshDisplayText(DisplayNormalColor);
        }

        private IEnumerator ValidateCodeRoutine()
        {
            isValidating = true;
            string attempted = currentInput;
            yield return WaitValidateCodeDelay;

            if (attempted == correctCode.Trim())
            {
                stage = SafeStage.CodeAcceptedWaitingLatch;
                errorLedFlashActive = false;
                Refresh3DVisorGlow();

                if (Canal420AudioManager.Instance != null)
                {
                    Canal420AudioManager.Instance.PlayFoley2D(FoleySoundId.KeypadUnlock, 0.95f);
                }

                if (displayCodeText != null)
                {
                    displayCodeText.color = DisplayOpenColor;
                    displayCodeText.text = LocalizationService.Get("safe.open_display", "A B E R T O");
                }

                if (statusHintText != null)
                {
                    statusHintText.color = DisplayOpenColor;
                    statusHintText.text = LocalizationService.Get("safe.open_footer", "Trava liberada.");
                }

                yield return WaitCodeAcceptedDelay;

                validateCoroutine = null;
                CloseKeypad(restoreControls: true);
            }
            else
            {
                errorLedFlashActive = true;
                Refresh3DVisorGlow();

                if (Canal420AudioManager.Instance != null)
                {
                    Canal420AudioManager.Instance.PlayFoley2D(FoleySoundId.KeypadError, 0.85f);
                }

                if (SanityEffects.Instance != null)
                {
                    SanityEffects.Instance.TriggerHallucinationSpike(0.30f, 0.4f);
                }

                if (displayCodeText != null)
                {
                    displayCodeText.color = DisplayErrorColor;
                    displayCodeText.text = LocalizationService.Get("safe.error_display", "E R R O");
                }

                bool isYearAttempt = attempted == "1994" || attempted == "1995" || attempted == "1992";
                if (isYearAttempt)
                {
                    HorrorScreenOverlay overlay = HorrorScreenOverlay.EnsureExists();
                    if (overlay != null)
                    {
                        overlay.TriggerSubliminalFlash(SubliminalType.Date1009, 0.115f, 0.44f);
                    }
                }

                if (statusHintText != null)
                {
                    if (isYearAttempt)
                    {
                        statusHintText.color = new Color(0.95f, 0.95f, 0.95f);
                        statusHintText.text = LocalizationService.Get("safe.year_error_footer", "Não. De novo.");
                    }
                    else
                    {
                        statusHintText.color = MutedHintColor;
                        statusHintText.text = LocalizationService.Get("safe.error_footer", "Código incorreto.");
                    }
                }

                yield return WaitCodeErrorResetDelay;

                errorLedFlashActive = false;
                Refresh3DVisorGlow();
                currentInput = "";
                RefreshDisplayText(DisplayNormalColor);
                isValidating = false;
                validateCoroutine = null;
            }
        }

        private IEnumerator OpenSafeDoorSequenceRoutine()
        {
            if (safeHandlePivot != null)
            {
                if (Canal420AudioManager.Instance != null)
                {
                    Canal420AudioManager.Instance.PlayFoley3D(FoleySoundId.DoorUnlockKey, transform.position, 0.85f);
                }
                float handleDur = 0.26f;
                float hTime = 0f;
                while (hTime < handleDur)
                {
                    hTime += Time.deltaTime;
                    float hu = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(hTime / handleDur));
                    safeHandlePivot.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(0f, -90f, hu));
                    yield return null;
                }
                safeHandlePivot.localRotation = Quaternion.Euler(0f, 0f, -90f);
            }

            if (Canal420AudioManager.Instance != null)
            {
                Canal420AudioManager.Instance.PlayFoley3D(FoleySoundId.DoorOpen, transform.position, 0.55f);
            }

            float swingDur = 0.58f;
            float sTime = 0f;
            while (sTime < swingDur)
            {
                sTime += Time.deltaTime;
                float u = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(sTime / swingDur));
                if (safeDoorPivot != null)
                {
                    safeDoorPivot.localRotation = Quaternion.Euler(0f, Mathf.Lerp(0f, safeDoorOpenAngle, u), 0f);
                }
                yield return null;
            }

            if (safeDoorPivot != null)
            {
                safeDoorPivot.localRotation = Quaternion.Euler(0f, safeDoorOpenAngle, 0f);
            }

            stage = SafeStage.DoorOpenWaitingKeyPickup;
            doorOpenCoroutine = null;
        }

        private void CompleteSafeKeyPickup()
        {
            stage = SafeStage.Completed;
            isUnlocked = true;

            if (brassKeyVisualInside != null)
            {
                brassKeyVisualInside.SetActive(false);
            }

            if (Canal420AudioManager.Instance != null)
            {
                Canal420AudioManager.Instance.PlayFoley2D(FoleySoundId.KeyPickup, 0.82f);
            }

            DoorInteractable.PlayerHasSafeKey = true;
            Refresh3DVisorGlow();

            OnSafeUnlockedGlobal?.Invoke();
            onSafeUnlocked?.Invoke();

            if (InteractionSystem.Instance != null && !string.IsNullOrWhiteSpace(unlockedSubtitle))
            {
                InteractionSystem.Instance.ShowSubtitle(unlockedSubtitle, subtitleDuration);
            }
        }

        private void RefreshDisplayText(Color color)
        {
            if (displayCodeText == null)
                return;

            displayCodeText.color = color;

            int len = Mathf.Max(1, correctCode.Trim().Length);
            char[] slots = new char[len];
            for (int i = 0; i < slots.Length; i++)
            {
                slots[i] = i < currentInput.Length ? currentInput[i] : '-';
            }

            displayCodeText.text = string.Join(" ", slots);
        }

        private readonly Button[] keypadButtons = new Button[12];
        private int gamepadSelectedIndex = 0;
        private float lastGamepadNavTime = -10f;

        private void HandleKeyboardShortcuts()
        {
            if (isValidating) return;

            Gamepad pad = Gamepad.current;
            if (pad != null)
            {
                if (pad.buttonEast.wasPressedThisFrame)
                {
                    CloseKeypad(restoreControls: true);
                    return;
                }

                if (pad.buttonWest.wasPressedThisFrame)
                {
                    BackspaceDigit();
                    return;
                }

                Vector2 nav = pad.dpad.ReadValue();
                if (nav.sqrMagnitude < 0.25f)
                {
                    nav = pad.leftStick.ReadValue();
                }

                if (nav.sqrMagnitude >= 0.36f && (Time.unscaledTime - lastGamepadNavTime) >= 0.19f)
                {
                    int col = gamepadSelectedIndex % 3;
                    int row = gamepadSelectedIndex / 3;
                    if (Mathf.Abs(nav.x) > Mathf.Abs(nav.y))
                    {
                        col = (col + (nav.x > 0f ? 1 : 2)) % 3;
                    }
                    else
                    {
                        row = (row + (nav.y > 0f ? 3 : 1)) % 4;
                    }
                    gamepadSelectedIndex = row * 3 + col;
                    lastGamepadNavTime = Time.unscaledTime;
                    if (EventSystem.current != null && keypadButtons[gamepadSelectedIndex] != null)
                    {
                        EventSystem.current.SetSelectedGameObject(keypadButtons[gamepadSelectedIndex].gameObject);
                    }
                }

                if (pad.buttonSouth.wasPressedThisFrame)
                {
                    Button targetBtn = keypadButtons[Mathf.Clamp(gamepadSelectedIndex, 0, keypadButtons.Length - 1)];
                    if (targetBtn != null)
                    {
                        targetBtn.onClick.Invoke();
                    }
                    return;
                }
            }

            if (Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame)
            {
                CloseKeypad(restoreControls: true);
                return;
            }

            Keyboard kb = Keyboard.current;
            if (kb == null) return;

            if (kb.escapeKey.wasPressedThisFrame ||
                kb.eKey.wasPressedThisFrame ||
                kb.qKey.wasPressedThisFrame)
            {
                CloseKeypad(restoreControls: true);
                return;
            }

            if (kb.backspaceKey.wasPressedThisFrame)
            {
                BackspaceDigit();
                return;
            }

            if (kb.digit0Key.wasPressedThisFrame || kb.numpad0Key.wasPressedThisFrame) PressDigit(0);
            else if (kb.digit1Key.wasPressedThisFrame || kb.numpad1Key.wasPressedThisFrame) PressDigit(1);
            else if (kb.digit2Key.wasPressedThisFrame || kb.numpad2Key.wasPressedThisFrame) PressDigit(2);
            else if (kb.digit3Key.wasPressedThisFrame || kb.numpad3Key.wasPressedThisFrame) PressDigit(3);
            else if (kb.digit4Key.wasPressedThisFrame || kb.numpad4Key.wasPressedThisFrame) PressDigit(4);
            else if (kb.digit5Key.wasPressedThisFrame || kb.numpad5Key.wasPressedThisFrame) PressDigit(5);
            else if (kb.digit6Key.wasPressedThisFrame || kb.numpad6Key.wasPressedThisFrame) PressDigit(6);
            else if (kb.digit7Key.wasPressedThisFrame || kb.numpad7Key.wasPressedThisFrame) PressDigit(7);
            else if (kb.digit8Key.wasPressedThisFrame || kb.numpad8Key.wasPressedThisFrame) PressDigit(8);
            else if (kb.digit9Key.wasPressedThisFrame || kb.numpad9Key.wasPressedThisFrame) PressDigit(9);
        }

        private void EnsureEventSystemExists()
        {
            if (EventSystem.current != null)
                return;

            GameObject esObj = new GameObject("EventSystem_Auto");
            esObj.AddComponent<EventSystem>();
            esObj.AddComponent<InputSystemUIInputModule>();
        }

        private void BuildKeypadUIIfNeeded()
        {
            if (keypadCanvasRoot != null)
                return;

            Font font = RetroUIStyle.GetLegacyFont();

            keypadCanvasRoot = new GameObject("HUD_SafeBoxKeypad_Auto");
            RetroUIStyle.ConfigureOverlayCanvas(keypadCanvasRoot, sortingOrder: 45, addRaycaster: true);

            keypadCanvasGroup = keypadCanvasRoot.AddComponent<CanvasGroup>();

            GameObject dimBg = new GameObject("Dim_Background");
            dimBg.transform.SetParent(keypadCanvasRoot.transform, false);
            Image dimImg = dimBg.AddComponent<Image>();
            dimImg.color = Color.clear;
            dimImg.raycastTarget = false;
            RectTransform dimRect = dimImg.rectTransform;
            dimRect.anchorMin = Vector2.zero;
            dimRect.anchorMax = Vector2.one;
            dimRect.offsetMin = Vector2.zero;
            dimRect.offsetMax = Vector2.zero;

            GameObject boxPanel = new GameObject("Keypad_Body");
            boxPanel.transform.SetParent(dimBg.transform, false);
            Image boxImg = RetroUIStyle.ApplyPanelSurface(boxPanel, RetroUIStyle.ObsidianPanel, RetroUIStyle.HairlineSlate);

            keypadBoxRect = boxImg.rectTransform;
            keypadBoxRect.anchorMin = new Vector2(1f, 0.5f);
            keypadBoxRect.anchorMax = new Vector2(1f, 0.5f);
            keypadBoxRect.pivot = new Vector2(1f, 0.5f);
            keypadBoxRect.anchoredPosition = new Vector2(-48f, 0f);
            keypadBoxRect.sizeDelta = new Vector2(432f, 576f);

            keypadHeaderText = CreateLabel(boxPanel.transform, font, LocalizationService.Get("safe.header", "COFRE CR-90"), RetroUIStyle.TypeLabel, FontStyle.Bold,
                RetroUIStyle.MutedSlateText, new Vector2(0f, 240f), new Vector2(360f, 32f));

            GameObject screenObj = new GameObject("Digital_Screen");
            screenObj.transform.SetParent(boxPanel.transform, false);
            Image screenImg = RetroUIStyle.ApplyPanelSurface(screenObj, new Color(0.036f, 0.038f, 0.035f, 1f), RetroUIStyle.HairlineSlate);
            RectTransform screenRect = screenImg.rectTransform;
            screenRect.anchorMin = new Vector2(0.5f, 0.5f);
            screenRect.anchorMax = new Vector2(0.5f, 0.5f);
            screenRect.anchoredPosition = new Vector2(0f, 170f);
            screenRect.sizeDelta = new Vector2(344f, 76f);

            displayCodeText = CreateLabel(screenObj.transform, font, "- - - -", 40, FontStyle.Bold,
                DisplayNormalColor, Vector2.zero, new Vector2(320f, 68f));

            GameObject gridObj = new GameObject("Buttons_Grid");
            gridObj.transform.SetParent(boxPanel.transform, false);
            RectTransform gridRect = gridObj.AddComponent<RectTransform>();
            gridRect.anchorMin = new Vector2(0.5f, 0.5f);
            gridRect.anchorMax = new Vector2(0.5f, 0.5f);
            gridRect.anchoredPosition = new Vector2(0f, -48f);
            gridRect.sizeDelta = new Vector2(344f, 328f);

            GridLayoutGroup grid = gridObj.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(104f, 72f);
            grid.spacing = new Vector2(16f, 14f);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 3;
            grid.childAlignment = TextAnchor.MiddleCenter;

            for (int n = 1; n <= 9; n++)
            {
                int captured = n;
                keypadButtons[n - 1] = CreateKeypadButton(gridObj.transform, font, captured.ToString(), RetroUIStyle.ButtonIdleBg, () => PressDigit(captured));
            }

            keypadButtons[9] = CreateKeypadButton(gridObj.transform, font, LocalizationService.Get("safe.clear", "LIMPAR"), RetroUIStyle.ObsidianSubPanel, ClearDigits);
            clearButtonText = keypadButtons[9] != null ? keypadButtons[9].GetComponentInChildren<Text>() : null;
            keypadButtons[10] = CreateKeypadButton(gridObj.transform, font, "0", RetroUIStyle.ButtonIdleBg, () => PressDigit(0));
            keypadButtons[11] = CreateKeypadButton(gridObj.transform, font, LocalizationService.Get("safe.exit", "SAIR"), RetroUIStyle.ObsidianSubPanel, () =>
            {
                if (!isValidating)
                {
                    Trigger3DKeyPress(11);
                    CloseKeypad(true);
                }
            });
            exitButtonText = keypadButtons[11] != null ? keypadButtons[11].GetComponentInChildren<Text>() : null;

            statusHintText = CreateLabel(boxPanel.transform, font,
                GetDefaultStatusHint(),
                RetroUIStyle.TypeCaption, FontStyle.Normal, MutedHintColor, new Vector2(0f, -248f), new Vector2(384f, 38f));
        }

        private Text CreateLabel(Transform parent, Font font, string content, int size, FontStyle style, Color color, Vector2 pos, Vector2 sizeDelta)
        {
            GameObject obj = new GameObject("Label");
            obj.transform.SetParent(parent, false);
            Text txt = obj.AddComponent<Text>();
            txt.font = font;
            txt.text = content;
            txt.fontSize = size;
            txt.fontStyle = style;
            txt.color = color;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            txt.raycastTarget = false;

            RectTransform rect = txt.rectTransform;
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = pos;
            rect.sizeDelta = sizeDelta;
            return txt;
        }

        private Button CreateKeypadButton(Transform parent, Font font, string label, Color bgColor, UnityAction onClick)
        {
            GameObject btnObj = new GameObject($"Btn_{label}");
            btnObj.transform.SetParent(parent, false);

            Image bg = RetroUIStyle.ApplyPanelSurface(btnObj, Color.white, RetroUIStyle.HairlineSlate);

            Button btn = btnObj.AddComponent<Button>();
            btn.navigation = new Navigation { mode = Navigation.Mode.None };
            btn.targetGraphic = bg;
            Color hoverCol = new Color(
                Mathf.Clamp01(bgColor.r + 0.065f),
                Mathf.Clamp01(bgColor.g + 0.060f),
                Mathf.Clamp01(bgColor.b + 0.052f),
                0.98f
            );
            Color pressCol = new Color(bgColor.r * 0.76f, bgColor.g * 0.76f, bgColor.b * 0.76f, bgColor.a);
            RetroUIStyle.SetSelectableStateColors(btn, bgColor, hoverCol, pressCol);
            btn.onClick.AddListener(onClick);

            CreateLabel(btnObj.transform, font, label, label.Length > 1 ? RetroUIStyle.TypeCaption : 28, FontStyle.Bold,
                RetroUIStyle.OffWhiteText, Vector2.zero, new Vector2(100f, 68f));
            return btn;
        }

        public void ConfigureSafe(string code, Transform doorPivot, Renderer visorRenderer, bool needsPower = true, GameObject brassKeyVisual = null, Light visorLight = null, Transform handlePivot = null)
        {
            correctCode = code;
            isRevealed = false;
            safeDoorPivot = doorPivot;
            safeHandlePivot = handlePivot;
            digitalVisorRenderer = visorRenderer;
            digitalVisorLight = visorLight;
            requiresCircuitPower = needsPower;
            brassKeyVisualInside = brassKeyVisual;
        }
    }
}
