using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Canal420.Audio;
using Canal420.Core;
using Canal420.Interaction;
using Canal420.Player;
using Canal420.Puzzles;

namespace Canal420.UI
{
    public class InventoryInspectorUI : MonoBehaviour
    {
        public static InventoryInspectorUI Instance { get; private set; }
        public static bool SuppressAutoBootstrapForTests { get; set; }

        public static bool IsAnyOpen => Instance != null && Instance.isOpen;
        public bool IsOpen => isOpen;
        internal RenderTexture PreviewRenderTextureForTests => previewRenderTexture;
        internal Camera PreviewCameraForTests => previewCamera;

        private const int PreviewLayer = 31;
        private static readonly Vector3 PreviewOrigin = new Vector3(0f, -500f, 0f);

        private GameObject canvasRoot;
        private GameObject modalOverlayObj;
        private CanvasGroup modalCanvasGroup;
        private RectTransform modalCardRect;

        private Transform listContentRoot;
        private Text headerTitleText;
        private Text itemCountText;
        private Text emptyListText;
        private Text dragHintText;
        private Text resetViewBtnText;

        private RawImage previewRawImage;
        private RectTransform previewViewportRect;
        private Text detailTitleText;
        private Text detailBadgeText;
        private Text detailDescText;
        private Font uiFont;

        // Isolated 3D Rig
        private GameObject previewRigRoot;
        private Transform previewPivot;
        private Camera previewCamera;
        private Light keyLight;
        private Light rimLight;
        private RenderTexture previewRenderTexture;
        private GameObject currentPreviewClone;

        [Serializable]
        public struct PreviewTargetEntry
        {
            public string targetName;
            public GameObject targetObject;
        }

        [Header("Alvos de Preview 3D (Câmera Isolada)")]
        [SerializeField] private List<PreviewTargetEntry> serializedPreviewTargets = new List<PreviewTargetEntry>();

        private readonly Dictionary<string, GameObject> sourcePrefabCache = new Dictionary<string, GameObject>(StringComparer.Ordinal);
        private readonly List<GameObject> spawnedRowObjects = new List<GameObject>();

        internal GameObject CurrentPreviewCloneRef => currentPreviewClone;
        internal List<PreviewTargetEntry> SerializedPreviewTargetsRef => serializedPreviewTargets;
        internal void SelectItemForTests(string itemId) => SelectItem(itemId);
        private readonly List<InventoryItemDef> currentOwnedItems = new List<InventoryItemDef>();

        private bool isOpen = false;
        private int openedAtFrame = -10;
        private string selectedItemId = string.Empty;

        private float yawDeg = -28f;
        private float pitchDeg = 18f;
        private float baseCameraDistance = 0.55f;
        private float zoomScale = 1.0f;
        private bool isDraggingPreview = false;

        private PlayerController cachedPlayer;

        private readonly Dictionary<(Material source, bool tag), Material> previewTints = new();
        private static readonly int BaseColorProp = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorProp = Shader.PropertyToID("_Color");
        private static bool hasBootstrappedSceneHandle = false;
        private static SceneHandle lastBootstrappedSceneHandle;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            Instance = null;
            SuppressAutoBootstrapForTests = false;
            hasBootstrappedSceneHandle = false;
            lastBootstrappedSceneHandle = default;
        }

        internal static void BootstrapForScene(Scene scene)
        {
            if (!Application.isPlaying || Application.isBatchMode || SuppressAutoBootstrapForTests || MainMenuUI.SuppressAutoBootstrapForTests)
                return;

            if (DayManager.Instance == null)
                return;

            Scene targetScene = scene.IsValid() ? scene : SceneManager.GetActiveScene();
            SceneHandle sceneHandle = targetScene.handle;
            if (Instance != null || (hasBootstrappedSceneHandle && lastBootstrappedSceneHandle.Equals(sceneHandle)))
                return;

            hasBootstrappedSceneHandle = true;
            lastBootstrappedSceneHandle = sceneHandle;
            EnsureExists();
        }

        public static InventoryInspectorUI EnsureExists()
        {
            if (Instance != null)
                return Instance;

            InventoryInspectorUI existing = FindAnyObjectByType<InventoryInspectorUI>();
            if (existing != null)
            {
                Instance = existing;
                return existing;
            }

            GameObject go = new GameObject("InventoryInspectorUI_Auto");
            if (DayManager.Instance != null)
            {
                go.transform.SetParent(DayManager.Instance.transform, false);
            }
            return go.AddComponent<InventoryInspectorUI>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
            SeedCacheFromSerializedTargets();
            EnsureEventSystemExists();
            BuildUIIfNeeded();
            LocalizationService.OnLanguageChanged += HandleLanguageChanged;
        }

        public void ConfigurePreviewTargets(IList<PreviewTargetEntry> targets)
        {
            serializedPreviewTargets.Clear();
            if (targets != null)
            {
                for (int i = 0; i < targets.Count; i++)
                {
                    if (!string.IsNullOrWhiteSpace(targets[i].targetName) && targets[i].targetObject != null)
                    {
                        serializedPreviewTargets.Add(targets[i]);
                    }
                }
            }
            SeedCacheFromSerializedTargets();
        }

        private void SeedCacheFromSerializedTargets()
        {
            for (int i = 0; i < serializedPreviewTargets.Count; i++)
            {
                PreviewTargetEntry entry = serializedPreviewTargets[i];
                if (!string.IsNullOrWhiteSpace(entry.targetName) && entry.targetObject != null)
                {
                    sourcePrefabCache[entry.targetName] = entry.targetObject;
                }
            }
        }

        private void OnDisable()
        {
            if (isOpen)
            {
                CloseInspector(restorePlayerControls: ObjectiveHUD.CanReturnToGameplay());
            }
        }

        private void OnDestroy()
        {
            LocalizationService.OnLanguageChanged -= HandleLanguageChanged;
            if (isOpen)
            {
                isOpen = false;
                ModalCoordinator.PopModal(ModalId.InventoryInspector, cachedPlayer, restoreControls: false);
            }

            if (Instance == this)
            {
                Instance = null;
                hasBootstrappedSceneHandle = false;
                lastBootstrappedSceneHandle = default(SceneHandle);
            }

            DestroyCurrentPreviewClone();
            foreach (Material tint in previewTints.Values) DestroyImmediateSafe(tint);
            previewTints.Clear();

            if (previewCamera != null)
            {
                previewCamera.targetTexture = null;
            }

            if (previewRenderTexture != null)
            {
                previewRenderTexture.Release();
                if (Application.isPlaying) Destroy(previewRenderTexture);
                else DestroyImmediate(previewRenderTexture);
                previewRenderTexture = null;
            }

            if (previewRigRoot != null)
            {
                if (Application.isPlaying) Destroy(previewRigRoot);
                else DestroyImmediate(previewRigRoot);
                previewRigRoot = null;
            }

            if (canvasRoot != null)
            {
                if (Application.isPlaying) Destroy(canvasRoot);
                else DestroyImmediate(canvasRoot);
                canvasRoot = null;
            }
        }

        private void Update()
        {
            if (isOpen &&
                DayManager.Instance != null &&
                (DayManager.Instance.IsTransitioning ||
                 DayManager.Instance.IsDemoEnded ||
                 DayManager.Instance.CurrentDay == GameDay.Day4_Prelude))
            {
                CloseInspector(restorePlayerControls: false);
                return;
            }

            HandleHotkeyInput();

            if (!isOpen)
                return;

            AnimateModal();
            HandlePreviewRotationAndZoom();
        }

        private void HandleHotkeyInput()
        {
            if (InputFacade.IsRebinding)
                return;

            Keyboard kb = Keyboard.current;
            if (isOpen)
            {
                if (Time.frameCount <= openedAtFrame + 1)
                    return;

                bool closePressed = InputFacade.WasPressedThisFrame(GameVerb.Inventory) ||
                                    (kb != null && kb.escapeKey.wasPressedThisFrame);
                if (!closePressed && !isDraggingPreview && Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame)
                {
                    closePressed = true;
                }
                if (!closePressed && Gamepad.current != null && Gamepad.current.buttonEast.wasPressedThisFrame)
                {
                    closePressed = true;
                }

                if (closePressed)
                {
                    CloseInspector(restorePlayerControls: true);
                }
                return;
            }

            if (!InputFacade.WasPressedThisFrame(GameVerb.Inventory))
                return;

            if (ObjectiveHUD.WasModalClosedRecently(2)) return;
            OpenInspector();
        }

        public void OpenInspector(string focusItemId = null)
        {
            if (isOpen)
            {
                if (!string.IsNullOrWhiteSpace(focusItemId))
                {
                    SelectItem(focusItemId);
                }
                return;
            }

            if (!isActiveAndEnabled || !ObjectiveHUD.CanOpenGameplayModal()) return;

            EnsureEventSystemExists();
            BuildUIIfNeeded();
            BuildPreviewRigIfNeeded();

            cachedPlayer = PlayerController.Instance ?? FindAnyObjectByType<PlayerController>();
            isOpen = true;
            openedAtFrame = Time.frameCount;
            isDraggingPreview = false;
            ModalCoordinator.PushModal(ModalId.InventoryInspector, cachedPlayer);

            RefreshItemList(focusItemId);
            SetPreviewRigActive(currentPreviewClone != null);

            if (modalOverlayObj != null) modalOverlayObj.SetActive(true);
            if (modalCanvasGroup != null) modalCanvasGroup.alpha = 0f;
            if (modalCardRect != null) modalCardRect.localScale = new Vector3(0.96f, 0.96f, 1f);

            if (Canal420AudioManager.Instance != null)
            {
                Canal420AudioManager.Instance.PlayMenuClick(0.32f, 1.04f);
            }
        }

        public void CloseInspector(bool restorePlayerControls = true)
        {
            if (!isOpen)
                return;

            isOpen = false;
            isDraggingPreview = false;

            SetPreviewRigActive(false);
            DestroyCurrentPreviewClone();

            if (modalOverlayObj != null) modalOverlayObj.SetActive(false);
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);

            if (cachedPlayer == null) cachedPlayer = PlayerController.Instance ?? FindAnyObjectByType<PlayerController>();
            ModalCoordinator.PopModal(
                ModalId.InventoryInspector,
                cachedPlayer,
                restoreControls: restorePlayerControls,
                suppressInteractionSeconds: 0.24f);

            if (restorePlayerControls)
            {
                if (Canal420AudioManager.Instance != null)
                {
                    Canal420AudioManager.Instance.PlayMenuClick(0.26f, 0.90f);
                }
            }
        }

        private void AnimateModal()
        {
            if (modalCanvasGroup == null) return;
            modalCanvasGroup.alpha = Mathf.MoveTowards(modalCanvasGroup.alpha, 1f, Time.unscaledDeltaTime * 7.5f);
            if (modalCardRect != null)
            {
                float s = Mathf.Lerp(0.96f, 1f, modalCanvasGroup.alpha);
                modalCardRect.localScale = new Vector3(s, s, 1f);
            }
        }

        private void HandlePreviewRotationAndZoom()
        {
            if (previewPivot == null || previewCamera == null)
                return;

            float dt = Time.unscaledDeltaTime;
            Mouse mouse = Mouse.current;
            Keyboard kb = Keyboard.current;
            Gamepad pad = Gamepad.current;

            if (mouse != null)
            {
                if (mouse.leftButton.wasPressedThisFrame && IsPointerOverPreviewViewport(mouse.position.ReadValue()))
                {
                    isDraggingPreview = true;
                }
                if (!mouse.leftButton.isPressed)
                {
                    isDraggingPreview = false;
                }

                if (isDraggingPreview)
                {
                    Vector2 delta = mouse.delta.ReadValue();
                    yawDeg -= delta.x * 0.42f;
                    pitchDeg = Mathf.Clamp(pitchDeg + delta.y * 0.36f, -72f, 72f);
                }
                else
                {
                    yawDeg += dt * 14f;
                }

                float scrollY = mouse.scroll.ReadValue().y;
                if (Mathf.Abs(scrollY) > 0.01f && IsPointerOverPreviewViewport(mouse.position.ReadValue()))
                {
                    zoomScale = Mathf.Clamp(zoomScale - Mathf.Sign(scrollY) * 0.08f, 0.62f, 1.65f);
                }
            }
            else
            {
                yawDeg += dt * 14f;
            }

            if (kb != null)
            {
                float keyYaw = 0f;
                float keyPitch = 0f;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) keyYaw += 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) keyYaw -= 1f;
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) keyPitch += 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) keyPitch -= 1f;
                yawDeg += keyYaw * 110f * dt;
                pitchDeg = Mathf.Clamp(pitchDeg + keyPitch * 90f * dt, -72f, 72f);
            }

            if (pad != null)
            {
                Vector2 stick = pad.rightStick.ReadValue();
                if (stick.sqrMagnitude > 0.02f)
                {
                    yawDeg -= stick.x * 130f * dt;
                    pitchDeg = Mathf.Clamp(pitchDeg + stick.y * 100f * dt, -72f, 72f);
                }
            }

            previewPivot.localRotation = Quaternion.Euler(pitchDeg, yawDeg, 0f);
            UpdatePreviewCameraDistance();
        }

        private bool IsPointerOverPreviewViewport(Vector2 screenPos)
        {
            if (previewViewportRect == null) return false;
            return RectTransformUtility.RectangleContainsScreenPoint(previewViewportRect, screenPos, null);
        }

        private void ResetView()
        {
            yawDeg = -28f;
            pitchDeg = 18f;
            zoomScale = 1.0f;
            if (previewPivot != null)
            {
                previewPivot.localRotation = Quaternion.Euler(pitchDeg, yawDeg, 0f);
            }
            UpdatePreviewCameraDistance();
            if (Canal420AudioManager.Instance != null)
            {
                Canal420AudioManager.Instance.PlayMenuClick(0.25f, 1.05f);
            }
        }

        private void AdjustZoom(float delta)
        {
            zoomScale = Mathf.Clamp(zoomScale + delta, 0.62f, 1.65f);
            UpdatePreviewCameraDistance();
            if (Canal420AudioManager.Instance != null)
            {
                Canal420AudioManager.Instance.PlayMenuClick(0.22f, delta < 0 ? 1.08f : 0.94f);
            }
        }

        private void RefreshItemList(string preferredItemId)
        {
            for (int i = 0; i < spawnedRowObjects.Count; i++)
            {
                if (spawnedRowObjects[i] != null) Destroy(spawnedRowObjects[i]);
            }
            spawnedRowObjects.Clear();
            currentOwnedItems.Clear();

            List<InventoryItemDef> owned = InventoryState.GetOwnedItems(includeStateFlags: false);
            if (owned != null)
            {
                currentOwnedItems.AddRange(owned);
            }

            if (itemCountText != null)
            {
                itemCountText.text = currentOwnedItems.Count == 1
                    ? LocalizationService.Format("inv.count_one", "{0} item", currentOwnedItems.Count)
                    : LocalizationService.Format("inv.count_many", "{0} itens", currentOwnedItems.Count);
            }

            if (currentOwnedItems.Count == 0)
            {
                selectedItemId = string.Empty;
                if (emptyListText != null) emptyListText.gameObject.SetActive(true);
                ShowEmptyDetails();
                return;
            }

            if (emptyListText != null) emptyListText.gameObject.SetActive(false);

            string targetId = preferredItemId;
            if (string.IsNullOrWhiteSpace(targetId) || !currentOwnedItems.Exists(d => d.id == targetId))
            {
                targetId = (!string.IsNullOrWhiteSpace(selectedItemId) && currentOwnedItems.Exists(d => d.id == selectedItemId))
                    ? selectedItemId
                    : currentOwnedItems[currentOwnedItems.Count - 1].id;
            }

            for (int i = 0; i < currentOwnedItems.Count; i++)
            {
                InventoryItemDef def = currentOwnedItems[i];
                CreateItemRow(def, def.id == targetId);
            }

            SelectItem(targetId);
        }

        private void SelectItem(string itemId)
        {
            InventoryItemDef def = currentOwnedItems.Find(d => d.id == itemId);
            if (def == null)
            {
                ShowEmptyDetails();
                return;
            }

            selectedItemId = def.id;

            // Update row highlights
            for (int i = 0; i < spawnedRowObjects.Count && i < currentOwnedItems.Count; i++)
            {
                bool active = currentOwnedItems[i].id == selectedItemId;
                Button rowBtn = spawnedRowObjects[i].GetComponent<Button>();
                Transform barTr = spawnedRowObjects[i].transform.Find("Active_Bar");
                Image bar = barTr != null ? barTr.GetComponent<Image>() : null;
                Text lbl = spawnedRowObjects[i].GetComponentInChildren<Text>();
                if (rowBtn != null)
                {
                    RetroUIStyle.SetSelectableStateColors(
                        rowBtn,
                        active ? new Color(0.918f, 0.902f, 0.863f, 0.065f) : new Color(0.918f, 0.902f, 0.863f, 0.008f),
                        new Color(0.918f, 0.902f, 0.863f, 0.095f),
                        new Color(0.918f, 0.902f, 0.863f, 0.14f)
                    );
                }
                if (bar != null) bar.color = active ? RetroUIStyle.AmberHighlight : Color.clear;
                if (lbl != null)
                {
                    lbl.color = active ? RetroUIStyle.OffWhiteText : RetroUIStyle.MutedSlateText;
                    lbl.fontStyle = active ? FontStyle.Bold : FontStyle.Normal;
                }
            }

            if (detailTitleText != null) detailTitleText.text = def.displayName;
            if (detailBadgeText != null) detailBadgeText.text = LocalizationService.Format("hud.day_prefix", "DIA {0}", Mathf.Max(1, def.dayAcquired));
            if (detailDescText != null) detailDescText.text = !string.IsNullOrWhiteSpace(def.description) ? def.description : (def.subtitleHint ?? string.Empty);

            SpawnPreviewModelForItem(def);
        }

        private void ShowEmptyDetails()
        {
            DestroyCurrentPreviewClone();
            if (detailTitleText != null) detailTitleText.text = LocalizationService.Get("inv.empty_title", "Nenhum objeto.");
            if (detailBadgeText != null) detailBadgeText.text = string.Empty;
            if (detailDescText != null) detailDescText.text = LocalizationService.Get("inv.empty_body", "Objetos recolhidos pela casa aparecerão aqui para inspeção.");
        }

        private void SpawnPreviewModelForItem(InventoryItemDef def)
        {
            DestroyCurrentPreviewClone();

            if (previewPivot == null || def == null || string.IsNullOrWhiteSpace(def.inspectTargetName))
                return;

            GameObject source = FindSceneObjectByName(def.inspectTargetName);
            bool usedChaveiroFallback = false;

            if (source == null && string.Equals(def.inspectTargetName, "Chaveiro_Portao", StringComparison.Ordinal))
            {
                source = FindSceneObjectByName("Chave_Escritorio_Mesh");
                usedChaveiroFallback = source != null;
            }

            if (source == null)
                return;

            currentPreviewClone = Instantiate(source, previewPivot, false);
            currentPreviewClone.name = $"Preview_{def.id}";
            PrepareClonedHierarchyForPreview(currentPreviewClone);

            if (HasStaticBatchedOrInvalidMesh(currentPreviewClone))
            {
                DestroyCurrentPreviewClone();
                if (string.Equals(def.inspectTargetName, "Chaveiro_Portao", StringComparison.Ordinal))
                {
                    GameObject keyFallback = FindSceneObjectByName("Chave_Escritorio_Mesh");
                    if (keyFallback != null)
                    {
                        currentPreviewClone = Instantiate(keyFallback, previewPivot, false);
                        currentPreviewClone.name = $"Preview_{def.id}_Fallback";
                        PrepareClonedHierarchyForPreview(currentPreviewClone);
                        usedChaveiroFallback = true;
                    }
                }
            }

            if (currentPreviewClone == null)
                return;

            if (usedChaveiroFallback)
            {
                ApplySilverKeyFallbackTint(currentPreviewClone);
            }

            currentPreviewClone.transform.localPosition = Vector3.zero;
            currentPreviewClone.transform.localRotation = Quaternion.identity;
            SetPreviewRigActive(true);
            currentPreviewClone.transform.localScale = Vector3.one;

            yawDeg = -28f;
            pitchDeg = 18f;
            zoomScale = 1.0f;
            previewPivot.localRotation = Quaternion.identity;

            if (TryComputeMeshWorldBounds(currentPreviewClone, out Bounds bounds))
            {
                Vector3 centerOffset = bounds.center - previewPivot.position;
                currentPreviewClone.transform.localPosition = -previewPivot.InverseTransformVector(centerOffset);

                float radius = Mathf.Max(0.03f, bounds.extents.magnitude);
                float halfFovRad = (previewCamera != null ? previewCamera.fieldOfView : 34f) * 0.5f * Mathf.Deg2Rad;
                baseCameraDistance = Mathf.Clamp((radius / Mathf.Sin(halfFovRad)) * 1.38f, 0.16f, 2.5f);
            }
            else
            {
                baseCameraDistance = 0.45f;
            }

            previewPivot.localRotation = Quaternion.Euler(pitchDeg, yawDeg, 0f);
            UpdatePreviewCameraDistance();
        }

        private GameObject FindSceneObjectByName(string targetName)
        {
            if (string.IsNullOrWhiteSpace(targetName))
                return null;

            if (sourcePrefabCache.TryGetValue(targetName, out GameObject cached) && cached != null)
                return cached;

            SeedCacheFromSerializedTargets();
            if (sourcePrefabCache.TryGetValue(targetName, out cached) && cached != null)
                return cached;

            Scene activeScene = SceneManager.GetActiveScene();
            if (!activeScene.IsValid())
                return null;

            GameObject[] roots = activeScene.GetRootGameObjects();
            for (int r = 0; r < roots.Length; r++)
            {
                GameObject root = roots[r];
                if (root == null) continue;
                if (previewRigRoot != null && root == previewRigRoot)
                    continue;

                Transform[] children = root.GetComponentsInChildren<Transform>(true);
                for (int i = 0; i < children.Length; i++)
                {
                    Transform tr = children[i];
                    if (tr == null) continue;
                    if (previewRigRoot != null && tr.IsChildOf(previewRigRoot.transform))
                        continue;

                    if (string.Equals(tr.name, targetName, StringComparison.Ordinal))
                    {
                        sourcePrefabCache[targetName] = tr.gameObject;
                        return tr.gameObject;
                    }
                }
            }

            return null;
        }

        private static void PrepareClonedHierarchyForPreview(GameObject root)
        {
            if (root == null) return;

            Transform[] transforms = root.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < transforms.Length; i++)
            {
                transforms[i].gameObject.SetActive(true);
                transforms[i].gameObject.layer = PreviewLayer;
            }

            Collider[] cols = root.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < cols.Length; i++) DestroyImmediateSafe(cols[i]);

            Rigidbody[] rbs = root.GetComponentsInChildren<Rigidbody>(true);
            for (int i = 0; i < rbs.Length; i++) DestroyImmediateSafe(rbs[i]);

            AudioSource[] auds = root.GetComponentsInChildren<AudioSource>(true);
            for (int i = 0; i < auds.Length; i++) DestroyImmediateSafe(auds[i]);

            Light[] lights = root.GetComponentsInChildren<Light>(true);
            for (int i = 0; i < lights.Length; i++) DestroyImmediateSafe(lights[i]);

            MonoBehaviour[] scripts = root.GetComponentsInChildren<MonoBehaviour>(true);
            for (int i = 0; i < scripts.Length; i++) DestroyImmediateSafe(scripts[i]);

            Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                renderers[i].enabled = true;
                renderers[i].shadowCastingMode = ShadowCastingMode.Off;
                renderers[i].receiveShadows = false;
            }
        }

        private static bool HasStaticBatchedOrInvalidMesh(GameObject root)
        {
            if (root == null) return true;
            MeshRenderer[] mrs = root.GetComponentsInChildren<MeshRenderer>(true);
            if (mrs.Length == 0) return true;

            for (int i = 0; i < mrs.Length; i++)
            {
                MeshRenderer mr = mrs[i];
                if (mr.isPartOfStaticBatch)
                    return true;

                MeshFilter mf = mr.GetComponent<MeshFilter>();
                if (mf == null || mf.sharedMesh == null)
                    return true;

                if (mf.sharedMesh.name.StartsWith("Combined Mesh", StringComparison.Ordinal))
                    return true;
            }
            return false;
        }

        private void ApplySilverKeyFallbackTint(GameObject root)
        {
            if (root == null) return;
            MeshRenderer[] mrs = root.GetComponentsInChildren<MeshRenderer>(true);
            Color steel = new Color(0.68f, 0.70f, 0.73f, 1f);
            Color darkTag = new Color(0.18f, 0.20f, 0.22f, 1f);

            for (int i = 0; i < mrs.Length; i++)
            {
                MeshRenderer mr = mrs[i];
                string n = mr.gameObject.name;
                bool isTag = n.Contains("Etiqueta");
                Material source = mr.sharedMaterial;
                if (source == null) continue;
                if (!previewTints.TryGetValue((source, isTag), out Material tint))
                {
                    tint = new Material(source) { hideFlags = HideFlags.DontSave };
                    Color c = isTag ? darkTag : steel;
                    if (tint.HasProperty(BaseColorProp)) tint.SetColor(BaseColorProp, c);
                    if (tint.HasProperty(ColorProp)) tint.SetColor(ColorProp, c);
                    previewTints.Add((source, isTag), tint);
                }
                mr.sharedMaterial = tint;
            }
        }

        private static bool TryComputeMeshWorldBounds(GameObject root, out Bounds worldBounds)
        {
            worldBounds = new Bounds();
            bool hasBounds = false;
            MeshFilter[] filters = root.GetComponentsInChildren<MeshFilter>(true);

            for (int i = 0; i < filters.Length; i++)
            {
                MeshFilter mf = filters[i];
                if (mf == null || mf.sharedMesh == null)
                    continue;

                Bounds localB = mf.sharedMesh.bounds;
                Vector3 c = localB.center;
                Vector3 e = localB.extents;
                Matrix4x4 m = mf.transform.localToWorldMatrix;

                for (int sx = -1; sx <= 1; sx += 2)
                {
                    for (int sy = -1; sy <= 1; sy += 2)
                    {
                        for (int sz = -1; sz <= 1; sz += 2)
                        {
                            Vector3 corner = m.MultiplyPoint3x4(new Vector3(c.x + e.x * sx, c.y + e.y * sy, c.z + e.z * sz));
                            if (!hasBounds)
                            {
                                worldBounds = new Bounds(corner, Vector3.zero);
                                hasBounds = true;
                            }
                            else
                            {
                                worldBounds.Encapsulate(corner);
                            }
                        }
                    }
                }
            }

            return hasBounds;
        }

        private void UpdatePreviewCameraDistance()
        {
            if (previewCamera == null || previewPivot == null)
                return;

            float dist = Mathf.Clamp(baseCameraDistance * zoomScale, 0.12f, 3.8f);
            previewCamera.transform.position = previewPivot.position - previewCamera.transform.forward * dist;
        }

        private void DestroyCurrentPreviewClone()
        {
            if (currentPreviewClone == null) return;
            DestroyImmediateSafe(currentPreviewClone);
            currentPreviewClone = null;
            SetPreviewRigActive(false);
        }

        private static void DestroyImmediateSafe(UnityEngine.Object obj)
        {
            if (obj == null) return;
            if (Application.isPlaying) Destroy(obj);
            else DestroyImmediate(obj);
        }

        private void BuildPreviewRigIfNeeded()
        {
            if (previewRigRoot != null)
                return;

            previewRigRoot = new GameObject("InventoryPreviewRig_Isolated");
            previewRigRoot.transform.position = PreviewOrigin;
            previewRigRoot.layer = PreviewLayer;

            GameObject pivotObj = new GameObject("Preview_Pivot");
            pivotObj.transform.SetParent(previewRigRoot.transform, false);
            pivotObj.transform.localPosition = Vector3.zero;
            pivotObj.layer = PreviewLayer;
            previewPivot = pivotObj.transform;

            if (previewRenderTexture == null)
            {
                previewRenderTexture = new RenderTexture(640, 640, 24, RenderTextureFormat.ARGB32)
                {
                    name = "InventoryPreview_RT",
                    antiAliasing = 1
                };
                previewRenderTexture.Create();
            }

            GameObject camObj = new GameObject("Preview_Camera");
            camObj.transform.SetParent(previewRigRoot.transform, false);
            camObj.transform.localPosition = new Vector3(0f, 0.04f, -0.55f);
            camObj.transform.LookAt(previewPivot.position);
            previewCamera = camObj.AddComponent<Camera>();
            previewCamera.cullingMask = 1 << PreviewLayer;
            previewCamera.clearFlags = CameraClearFlags.SolidColor;
            previewCamera.backgroundColor = new Color(0.024f, 0.028f, 0.034f, 0f);
            previewCamera.fieldOfView = 34f;
            previewCamera.nearClipPlane = 0.01f;
            previewCamera.farClipPlane = 10f;
            previewCamera.allowHDR = false;
            previewCamera.allowMSAA = false;
            previewCamera.useOcclusionCulling = false;
            previewCamera.targetTexture = previewRenderTexture;
            previewCamera.enabled = false;
            UniversalAdditionalCameraData previewUrpData = camObj.AddComponent<UniversalAdditionalCameraData>();
            previewUrpData.requiresColorOption = CameraOverrideOption.Off;
            previewUrpData.requiresDepthOption = CameraOverrideOption.Off;
            previewUrpData.renderPostProcessing = false;
            previewUrpData.renderShadows = false;
            previewUrpData.SetRenderer(Canal420AssetPaths.RendererIndexNoSsao);

            GameObject keyLightObj = new GameObject("Preview_KeyLight");
            keyLightObj.transform.SetParent(previewRigRoot.transform, false);
            keyLightObj.transform.localPosition = new Vector3(0.7f, 0.9f, -0.8f);
            keyLight = keyLightObj.AddComponent<Light>();
            keyLight.type = LightType.Point;
            keyLight.range = 6f;
            keyLight.intensity = 3.2f;
            keyLight.color = new Color(1.0f, 0.96f, 0.90f, 1f);
            keyLight.shadows = LightShadows.None;
            keyLight.cullingMask = 1 << PreviewLayer;
            keyLight.enabled = false;

            GameObject rimLightObj = new GameObject("Preview_RimLight");
            rimLightObj.transform.SetParent(previewRigRoot.transform, false);
            rimLightObj.transform.localPosition = new Vector3(-0.8f, -0.3f, 0.7f);
            rimLight = rimLightObj.AddComponent<Light>();
            rimLight.type = LightType.Point;
            rimLight.range = 6f;
            rimLight.intensity = 1.6f;
            rimLight.color = new Color(0.68f, 0.80f, 0.92f, 1f);
            rimLight.shadows = LightShadows.None;
            rimLight.cullingMask = 1 << PreviewLayer;
            rimLight.enabled = false;

            if (previewRawImage != null)
            {
                previewRawImage.texture = previewRenderTexture;
            }
        }

        private void SetPreviewRigActive(bool active)
        {
            if (previewCamera != null) previewCamera.enabled = active;
            if (keyLight != null) keyLight.enabled = active;
            if (rimLight != null) rimLight.enabled = active;
        }

        private static void EnsureEventSystemExists()
        {
            if (EventSystem.current != null)
                return;

            GameObject esObj = new GameObject("EventSystem_Auto");
            esObj.AddComponent<EventSystem>();
            esObj.AddComponent<InputSystemUIInputModule>();
        }

        private void BuildUIIfNeeded()
        {
            if (canvasRoot != null) return;

            uiFont = RetroUIStyle.GetLegacyFont();

            canvasRoot = new GameObject("HUD_Inventario3D_Auto");
            RetroUIStyle.ConfigureOverlayCanvas(canvasRoot, sortingOrder: 132, addRaycaster: true);

            modalOverlayObj = new GameObject("Inventory_Overlay");
            modalOverlayObj.transform.SetParent(canvasRoot.transform, false);
            Image dimBg = modalOverlayObj.AddComponent<Image>();
            dimBg.color = RetroUIStyle.ObsidianBackdrop;
            Button bgClose = modalOverlayObj.AddComponent<Button>();
            bgClose.transition = Selectable.Transition.None;
            bgClose.navigation = new Navigation { mode = Navigation.Mode.None };
            bgClose.onClick.AddListener(() =>
            {
                if (Time.frameCount > openedAtFrame + 1) CloseInspector(true);
            });
            StretchFull(dimBg.rectTransform, 0f, 0f, 0f, 0f);

            modalCanvasGroup = modalOverlayObj.AddComponent<CanvasGroup>();

            const float cardW = 1180f;
            const float cardH = 720f;
            const float pad = 32f;
            const float listW = 320f;

            GameObject cardObj = new GameObject("Inventory_Card");
            cardObj.transform.SetParent(modalOverlayObj.transform, false);
            Image cardImg = RetroUIStyle.ApplyPanelSurface(cardObj, RetroUIStyle.ObsidianPanel, RetroUIStyle.HairlineSlate);
            modalCardRect = cardImg.rectTransform;
            modalCardRect.anchorMin = new Vector2(0.5f, 0.5f);
            modalCardRect.anchorMax = new Vector2(0.5f, 0.5f);
            modalCardRect.pivot = new Vector2(0.5f, 0.5f);
            modalCardRect.anchoredPosition = Vector2.zero;
            modalCardRect.sizeDelta = new Vector2(cardW, cardH);

            Button swallow = cardObj.AddComponent<Button>();
            swallow.transition = Selectable.Transition.None;
            swallow.navigation = new Navigation { mode = Navigation.Mode.None };

            // Clean Header
            headerTitleText = CreateLabel(cardObj.transform, "Header_Title", LocalizationService.Get("inv.title", "ITENS"), RetroUIStyle.TypeHeading, FontStyle.Bold, RetroUIStyle.OffWhiteText, TextAnchor.MiddleLeft);
            PositionTopBox(headerTitleText.rectTransform, pad, -26f, 200f, 34f);

            itemCountText = CreateLabel(cardObj.transform, "Item_Count", LocalizationService.Format("inv.count_many", "{0} itens", 0), RetroUIStyle.TypeCaption, FontStyle.Normal, RetroUIStyle.DimCaptionText, TextAnchor.MiddleRight);
            PositionTopBox(itemCountText.rectTransform, cardW - 224f, -26f, 152f, 34f);

            CreateCloseButton(cardObj.transform, "Btn_Close", new Vector2(cardW - 60f, -24f), () => CloseInspector(true));

            GameObject rule = new GameObject("Header_Rule");
            rule.transform.SetParent(cardObj.transform, false);
            Image ruleImg = rule.AddComponent<Image>();
            ruleImg.color = RetroUIStyle.DividerLine;
            ruleImg.raycastTarget = false;
            PositionTopBox(ruleImg.rectTransform, pad, -76f, cardW - pad * 2f, 1f);

            // Left Item Rail (RectMask2D)
            GameObject listBox = new GameObject("Item_List_Viewport");
            listBox.transform.SetParent(cardObj.transform, false);
            Image listBg = RetroUIStyle.ApplyPanelSurface(listBox, RetroUIStyle.ObsidianSidebar, RetroUIStyle.HairlineSlate);
            PositionTopBox(listBg.rectTransform, pad, -96f, listW, cardH - 128f);
            listBox.AddComponent<RectMask2D>();

            GameObject contentObj = new GameObject("Content");
            contentObj.transform.SetParent(listBox.transform, false);
            RectTransform contentRt = contentObj.AddComponent<RectTransform>();
            contentRt.anchorMin = new Vector2(0f, 1f);
            contentRt.anchorMax = new Vector2(1f, 1f);
            contentRt.pivot = new Vector2(0.5f, 1f);
            contentRt.offsetMin = Vector2.zero;
            contentRt.offsetMax = Vector2.zero;
            VerticalLayoutGroup vlg = contentObj.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(8, 8, 8, 8);
            vlg.spacing = 6f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;
            contentObj.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            listContentRoot = contentObj.transform;

            ScrollRect listScroll = listBox.AddComponent<ScrollRect>();
            listScroll.viewport = listBg.rectTransform;
            listScroll.content = contentRt;
            listScroll.horizontal = false;
            listScroll.vertical = true;
            listScroll.scrollSensitivity = 26f;

            emptyListText = CreateLabel(listBox.transform, "Empty_Hint", LocalizationService.Get("inv.empty_title", "Nenhum objeto."), RetroUIStyle.TypeCaption, FontStyle.Normal, RetroUIStyle.DimCaptionText, TextAnchor.MiddleCenter);
            StretchFull(emptyListText.rectTransform, 20f, 20f, 20f, 20f);

            // Right 3D Stage + Borderless Item Details
            float rightX = pad + listW + 28f;
            float rightW = cardW - rightX - pad;
            const float previewH = 424f;

            GameObject previewBox = new GameObject("Preview_3D_Box");
            previewBox.transform.SetParent(cardObj.transform, false);
            Image prevFrame = RetroUIStyle.ApplyPanelSurface(previewBox, new Color(0.038f, 0.038f, 0.036f, 0.98f), RetroUIStyle.HairlineSlate);
            previewViewportRect = prevFrame.rectTransform;
            PositionTopBox(previewViewportRect, rightX, -96f, rightW, previewH);

            GameObject rawObj = new GameObject("Preview_RawImage");
            rawObj.transform.SetParent(previewBox.transform, false);
            previewRawImage = rawObj.AddComponent<RawImage>();
            previewRawImage.raycastTarget = false;
            if (previewRenderTexture != null) previewRawImage.texture = previewRenderTexture;
            StretchFull(previewRawImage.rectTransform, 2f, 2f, 2f, 2f);

            dragHintText = CreateLabel(previewBox.transform, "Drag_Hint", LocalizationService.Get("inv.controls_hint", "Arrastar girar  ·  Scroll aproximar"), RetroUIStyle.TypeCaption, FontStyle.Normal, RetroUIStyle.DimCaptionText, TextAnchor.MiddleLeft);
            PositionTopBox(dragHintText.rectTransform, 18f, -(previewH - 42f), 360f, 28f);

            CreateSmallButton(previewBox.transform, "Btn_ZoomIn", "+", new Vector2(rightW - 178f, -(previewH - 44f)), new Vector2(34f, 30f), () => AdjustZoom(-0.14f));
            CreateSmallButton(previewBox.transform, "Btn_ZoomOut", "−", new Vector2(rightW - 138f, -(previewH - 44f)), new Vector2(34f, 30f), () => AdjustZoom(0.14f));
            Button resetBtn = CreateSmallButton(previewBox.transform, "Btn_ResetView", LocalizationService.Get("inv.reset", "Resetar"), new Vector2(rightW - 98f, -(previewH - 44f)), new Vector2(82f, 30f), ResetView);
            resetViewBtnText = resetBtn.GetComponentInChildren<Text>();

            // Clean Details Area (separated by whitespace, no redundant box frame)
            float infoTopY = -96f - previewH - 22f;

            detailBadgeText = CreateLabel(cardObj.transform, "Detail_Badge", "", RetroUIStyle.TypeCaption, FontStyle.Bold, RetroUIStyle.AmberHighlight, TextAnchor.MiddleLeft);
            PositionTopBox(detailBadgeText.rectTransform, rightX, infoTopY, 200f, 20f);

            detailTitleText = CreateLabel(cardObj.transform, "Detail_Title", "", 22, FontStyle.Bold, RetroUIStyle.OffWhiteText, TextAnchor.MiddleLeft);
            PositionTopBox(detailTitleText.rectTransform, rightX, infoTopY - 24f, rightW, 30f);

            detailDescText = CreateLabel(cardObj.transform, "Detail_Desc", "", RetroUIStyle.TypeBody, FontStyle.Normal, RetroUIStyle.MutedSlateText, TextAnchor.UpperLeft);
            detailDescText.lineSpacing = 1.38f;
            PositionTopBox(detailDescText.rectTransform, rightX, infoTopY - 62f, rightW, 92f);

            modalOverlayObj.SetActive(false);
        }

        private void CreateItemRow(InventoryItemDef def, bool selected)
        {
            if (listContentRoot == null) return;

            GameObject rowObj = new GameObject($"ItemRow_{def.id}");
            rowObj.transform.SetParent(listContentRoot, false);
            rowObj.AddComponent<LayoutElement>().preferredHeight = 52f;

            Image bg = rowObj.AddComponent<Image>();
            bg.color = Color.white;

            Button btn = rowObj.AddComponent<Button>();
            btn.navigation = new Navigation { mode = Navigation.Mode.None };
            btn.targetGraphic = bg;
            RetroUIStyle.SetSelectableStateColors(
                btn,
                selected ? new Color(0.918f, 0.902f, 0.863f, 0.065f) : new Color(0.918f, 0.902f, 0.863f, 0.008f),
                new Color(0.918f, 0.902f, 0.863f, 0.095f),
                new Color(0.918f, 0.902f, 0.863f, 0.14f)
            );
            string capturedId = def.id;
            btn.onClick.AddListener(() =>
            {
                SelectItem(capturedId);
                if (Canal420AudioManager.Instance != null)
                {
                    Canal420AudioManager.Instance.PlayMenuClick(0.28f, 1.02f);
                }
            });

            GameObject barObj = new GameObject("Active_Bar");
            barObj.transform.SetParent(rowObj.transform, false);
            Image barImg = barObj.AddComponent<Image>();
            barImg.color = selected ? RetroUIStyle.AmberHighlight : Color.clear;
            barImg.raycastTarget = false;
            RectTransform barRt = barImg.rectTransform;
            barRt.anchorMin = new Vector2(0f, 0.5f);
            barRt.anchorMax = new Vector2(0f, 0.5f);
            barRt.pivot = new Vector2(0f, 0.5f);
            barRt.anchoredPosition = Vector2.zero;
            barRt.sizeDelta = new Vector2(2f, 26f);

            Text lbl = CreateLabel(
                rowObj.transform,
                "Label",
                def.displayName,
                RetroUIStyle.TypeBody,
                selected ? FontStyle.Bold : FontStyle.Normal,
                selected ? RetroUIStyle.OffWhiteText : RetroUIStyle.MutedSlateText,
                TextAnchor.MiddleLeft
            );
            StretchFull(lbl.rectTransform, 16f, 14f, 0f, 0f);

            spawnedRowObjects.Add(rowObj);
        }

        private void CreateCloseButton(Transform parent, string name, Vector2 topLeftPos, UnityEngine.Events.UnityAction onClick)
        {
            GameObject btnObj = new GameObject(name);
            btnObj.transform.SetParent(parent, false);
            Image bg = btnObj.AddComponent<Image>();
            bg.color = Color.white;
            PositionTopBox(bg.rectTransform, topLeftPos.x, topLeftPos.y, 36f, 36f);

            Button btn = btnObj.AddComponent<Button>();
            btn.navigation = new Navigation { mode = Navigation.Mode.None };
            btn.targetGraphic = bg;
            RetroUIStyle.SetSelectableStateColors(
                btn,
                new Color(0.918f, 0.902f, 0.863f, 0.004f),
                new Color(0.918f, 0.902f, 0.863f, 0.10f),
                new Color(0.918f, 0.902f, 0.863f, 0.16f)
            );
            btn.onClick.AddListener(onClick);

            Text lbl = CreateLabel(btnObj.transform, "Label", "×", 22, FontStyle.Normal, RetroUIStyle.MutedSlateText, TextAnchor.MiddleCenter);
            StretchFull(lbl.rectTransform, 0f, 0f, 0f, 0f);
        }

        private Button CreateSmallButton(Transform parent, string name, string label, Vector2 topLeftPos, Vector2 size, UnityEngine.Events.UnityAction onClick)
        {
            GameObject btnObj = new GameObject(name);
            btnObj.transform.SetParent(parent, false);
            Image bg = RetroUIStyle.ApplyPanelSurface(btnObj, Color.white, RetroUIStyle.HairlineSlate);
            PositionTopBox(bg.rectTransform, topLeftPos.x, topLeftPos.y, size.x, size.y);

            Button btn = btnObj.AddComponent<Button>();
            btn.navigation = new Navigation { mode = Navigation.Mode.None };
            btn.targetGraphic = bg;
            RetroUIStyle.SetSelectableStateColors(btn, RetroUIStyle.ButtonIdleBg, RetroUIStyle.ButtonHoverBg, RetroUIStyle.ButtonPressedBg);
            btn.onClick.AddListener(onClick);

            Text lbl = CreateLabel(btnObj.transform, "Label", label, RetroUIStyle.TypeCaption, FontStyle.Normal, RetroUIStyle.OffWhiteText, TextAnchor.MiddleCenter);
            StretchFull(lbl.rectTransform, 4f, 4f, 0f, 0f);
            return btn;
        }

        private Text CreateLabel(Transform parent, string name, string content, int fontSize, FontStyle style, Color color, TextAnchor anchor)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Text txt = go.AddComponent<Text>();
            txt.font = uiFont;
            txt.text = content;
            txt.fontSize = fontSize;
            txt.fontStyle = style;
            txt.color = color;
            txt.alignment = anchor;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            txt.raycastTarget = false;
            return txt;
        }

        private static void PositionTopBox(RectTransform rt, float leftX, float topY, float width, float height)
        {
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(leftX, topY);
            rt.sizeDelta = new Vector2(width, height);
        }

        private static void StretchFull(RectTransform rt, float left, float right, float bottom, float top)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
        }

        private void HandleLanguageChanged(string _)
        {
            if (headerTitleText != null)
                headerTitleText.text = LocalizationService.Get("inv.title", "ITENS");
            if (dragHintText != null)
                dragHintText.text = LocalizationService.Get("inv.controls_hint", "Arrastar girar  ·  Scroll aproximar");
            if (resetViewBtnText != null)
                resetViewBtnText.text = LocalizationService.Get("inv.reset", "Resetar");
            if (emptyListText != null)
                emptyListText.text = LocalizationService.Get("inv.empty_title", "Nenhum objeto.");
            if (itemCountText != null)
            {
                itemCountText.text = currentOwnedItems.Count == 1
                    ? LocalizationService.Format("inv.count_one", "{0} item", currentOwnedItems.Count)
                    : LocalizationService.Format("inv.count_many", "{0} itens", currentOwnedItems.Count);
            }
            if (currentOwnedItems.Count == 0)
            {
                ShowEmptyDetails();
            }
            else if (!string.IsNullOrEmpty(selectedItemId))
            {
                var def = currentOwnedItems.Find(d => d.id == selectedItemId);
                if (def != null && detailBadgeText != null)
                {
                    detailBadgeText.text = LocalizationService.Format("hud.day_prefix", "DIA {0}", Mathf.Max(1, def.dayAcquired));
                }
            }
        }
    }
}
