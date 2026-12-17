using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Canal420.Audio;
using Canal420.Core;
using Canal420.Core.Persistence;
using Canal420.Interaction;
using Canal420.Player;
using Canal420.Puzzles;

namespace Canal420.UI
{
    public class DocumentJournalUI : MonoBehaviour
    {
        public static DocumentJournalUI Instance { get; internal set; }
        public static bool SuppressAutoBootstrapForTests { get; set; }

        public static bool IsAnyOpen => Instance != null && Instance.isOpen;
        public bool IsOpen => isOpen;
        public int DocumentCount => documents.Count;
        public int ClueCount => clues.Count;

        private sealed class RecordedDocumentEntry
        {
            public string normalizedKey;
            public string title;
            public string body;
            public DocumentStyle style;
            public int dayDiscovered;
        }

        private sealed class RecordedClueEntry
        {
            public string id;
            public string title;
            public string detail;
            public int dayDiscovered;
        }

        private readonly List<RecordedDocumentEntry> documents = new List<RecordedDocumentEntry>();
        private readonly List<RecordedClueEntry> clues = new List<RecordedClueEntry>();
        private readonly List<GameObject> spawnedRows = new List<GameObject>();

        private GameObject canvasRoot;
        private GameObject modalOverlayObj;
        private CanvasGroup modalCanvasGroup;
        private RectTransform modalCardRect;

        private Button tabDocsBtn;
        private Image tabDocsAccent;
        private Text tabDocsText;
        private Button tabCluesBtn;
        private Image tabCluesAccent;
        private Text tabCluesText;
        private Transform listContentRoot;
        private Text emptyListText;

        private Image readerSheetImage;
        private Image readerRuleImage;
        private Text readerStampText;
        private Text readerTitleText;
        private Text readerBodyText;
        private ScrollRect readerScrollRect;
        private Font uiFont;

        private bool isOpen = false;
        private int openedAtFrame = -10;
        private int activeTab = 0; // 0 = Documents, 1 = Clues
        private int selectedDocIndex = 0;
        private int selectedClueIndex = 0;

        private PlayerController cachedPlayer;
        private static bool hasBootstrappedSceneHandle = false;
        private static SceneHandle lastBootstrappedSceneHandle;

        internal string GetClueIdAtForTests(int index) => clues[index].id;
        internal string GetClueDetailAtForTests(int index) => clues[index].detail;
        internal void HandleTaskCompletedForClueForTests(string taskId) => HandleTaskCompletedForClue(taskId);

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

        public static DocumentJournalUI EnsureExists()
        {
            if (Instance != null)
                return Instance;

            DocumentJournalUI existing = FindAnyObjectByType<DocumentJournalUI>();
            if (existing != null)
            {
                Instance = existing;
                return existing;
            }

            GameObject go = new GameObject("DocumentJournalUI_Auto");
            if (DayManager.Instance != null)
            {
                go.transform.SetParent(DayManager.Instance.transform, false);
            }
            return go.AddComponent<DocumentJournalUI>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
            EnsureEventSystemExists();
            BuildUIIfNeeded();

            InspectableObject.OnTaskCompleted += HandleTaskCompletedForClue;
            InventoryState.OnItemAdded += HandleItemAddedForClue;
        }

        private void OnDisable()
        {
            if (isOpen)
            {
                CloseJournal(restorePlayerControls: ObjectiveHUD.CanReturnToGameplay());
            }
        }

        private void OnDestroy()
        {
            InspectableObject.OnTaskCompleted -= HandleTaskCompletedForClue;
            InventoryState.OnItemAdded -= HandleItemAddedForClue;

            if (isOpen)
            {
                isOpen = false;
                ModalCoordinator.PopModal(ModalId.Journal, cachedPlayer, restoreControls: false);
            }

            if (Instance == this)
            {
                Instance = null;
                hasBootstrappedSceneHandle = false;
                lastBootstrappedSceneHandle = default(SceneHandle);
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
                CloseJournal(restorePlayerControls: false);
                return;
            }

            HandleHotkeyInput();
            if (isOpen)
            {
                AnimateModal();
            }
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

                bool closePressed = InputFacade.WasPressedThisFrame(GameVerb.Journal) ||
                                    (kb != null && kb.escapeKey.wasPressedThisFrame);
                if (!closePressed && Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame)
                {
                    closePressed = true;
                }
                if (!closePressed && Gamepad.current != null && Gamepad.current.buttonEast.wasPressedThisFrame)
                {
                    closePressed = true;
                }

                if (closePressed)
                {
                    CloseJournal(restorePlayerControls: true);
                    return;
                }

                if (kb != null && (kb.qKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame || kb.tabKey.wasPressedThisFrame))
                {
                    SelectTab(activeTab == 0 ? 1 : 0);
                    return;
                }

                int listCount = activeTab == 0 ? documents.Count : clues.Count;
                if (listCount > 1 && kb != null)
                {
                    int delta = 0;
                    if (kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame) delta = -1;
                    else if (kb.downArrowKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame) delta = 1;
                    if (delta != 0)
                    {
                        if (activeTab == 0)
                            selectedDocIndex = (selectedDocIndex + delta + listCount) % listCount;
                        else
                            selectedClueIndex = (selectedClueIndex + delta + listCount) % listCount;
                        RefreshListAndReader();
                        Canal420AudioManager.Instance?.PlayMenuClick(0.20f, delta < 0 ? 1.06f : 0.96f);
                    }
                }
                return;
            }

            if (!InputFacade.WasPressedThisFrame(GameVerb.Journal))
                return;

            if (ObjectiveHUD.WasModalClosedRecently(2)) return;
            OpenJournal();
        }

        public void RecordDocument(string title, string body, DocumentStyle style)
        {
            if (string.IsNullOrWhiteSpace(title) && string.IsNullOrWhiteSpace(body))
                return;

            string safeTitle = string.IsNullOrWhiteSpace(title) ? "Documento sem título" : title.Trim();
            string key = safeTitle.ToLowerInvariant();
            int day = DayManager.Instance != null ? Mathf.Max(1, (int)DayManager.Instance.CurrentDay) : 1;

            for (int i = 0; i < documents.Count; i++)
            {
                if (documents[i].normalizedKey == key)
                {
                    documents[i].body = body ?? string.Empty;
                    documents[i].style = style;
                    return;
                }
            }

            documents.Add(new RecordedDocumentEntry
            {
                normalizedKey = key,
                title = safeTitle,
                body = body ?? string.Empty,
                style = style,
                dayDiscovered = day
            });

            if (isOpen && activeTab == 0)
            {
                selectedDocIndex = documents.Count - 1;
                RefreshListAndReader();
            }

            if (Application.isPlaying && (Canal420.Core.Persistence.SaveStorageService.IsUsingTestSaveRoot || !Application.isBatchMode) && MainMenuUI.HasSavedDayCheckpoint())
            {
                MainMenuUI.PersistCurrentProgressToSlot();
            }
        }

        public void RecordClue(string id, string title, string detail)
        {
            if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(title))
                return;

            string normId = id.Trim().ToLowerInvariant();
            int day = DayManager.Instance != null ? Mathf.Max(1, (int)DayManager.Instance.CurrentDay) : 1;

            for (int i = 0; i < clues.Count; i++)
            {
                if (clues[i].id == normId)
                {
                    clues[i].title = title.Trim();
                    clues[i].detail = detail ?? string.Empty;
                    clues[i].dayDiscovered = day;
                    if (isOpen && activeTab == 1)
                    {
                        RefreshListAndReader();
                    }
                    if (Application.isPlaying && (Canal420.Core.Persistence.SaveStorageService.IsUsingTestSaveRoot || !Application.isBatchMode) && MainMenuUI.HasSavedDayCheckpoint())
                    {
                        MainMenuUI.PersistCurrentProgressToSlot();
                    }
                    return;
                }
            }

            clues.Add(new RecordedClueEntry
            {
                id = normId,
                title = title.Trim(),
                detail = detail ?? string.Empty,
                dayDiscovered = day
            });

            if (isOpen && activeTab == 1)
            {
                selectedClueIndex = clues.Count - 1;
                RefreshListAndReader();
            }

            if (Application.isPlaying && (Canal420.Core.Persistence.SaveStorageService.IsUsingTestSaveRoot || !Application.isBatchMode) && MainMenuUI.HasSavedDayCheckpoint())
            {
                MainMenuUI.PersistCurrentProgressToSlot();
            }
        }

        public List<SavedDocumentRecord> ExportDocumentRecords()
        {
            var list = new List<SavedDocumentRecord>(documents.Count);
            for (int i = 0; i < documents.Count; i++)
            {
                RecordedDocumentEntry d = documents[i];
                list.Add(new SavedDocumentRecord
                {
                    title = d.title,
                    body = d.body,
                    style = (int)d.style,
                    dayDiscovered = d.dayDiscovered
                });
            }
            return list;
        }

        public List<SavedClueRecord> ExportClueRecords()
        {
            var list = new List<SavedClueRecord>(clues.Count);
            for (int i = 0; i < clues.Count; i++)
            {
                RecordedClueEntry c = clues[i];
                list.Add(new SavedClueRecord
                {
                    id = c.id,
                    title = c.title,
                    detail = c.detail,
                    dayDiscovered = c.dayDiscovered
                });
            }
            return list;
        }

        public List<string> ExportDiscoveredDocumentIds()
        {
            var list = new List<string>(documents.Count);
            for (int i = 0; i < documents.Count; i++)
            {
                if (!string.IsNullOrEmpty(documents[i].normalizedKey))
                    list.Add(documents[i].normalizedKey);
            }
            return list;
        }

        public List<string> ExportDiscoveredClueIds()
        {
            var list = new List<string>(clues.Count);
            for (int i = 0; i < clues.Count; i++)
            {
                if (!string.IsNullOrEmpty(clues[i].id))
                    list.Add(clues[i].id);
            }
            return list;
        }

        public void HydrateFromSave(SaveSlotData slot)
        {
            documents.Clear();
            clues.Clear();
            selectedDocIndex = 0;
            selectedClueIndex = 0;

            if (slot != null)
            {
                if (slot.journalDocuments != null)
                {
                    for (int i = 0; i < slot.journalDocuments.Count; i++)
                    {
                        SavedDocumentRecord rec = slot.journalDocuments[i];
                        if (rec == null || (string.IsNullOrWhiteSpace(rec.title) && string.IsNullOrWhiteSpace(rec.body)))
                            continue;

                        string safeTitle = string.IsNullOrWhiteSpace(rec.title) ? "Documento sem título" : rec.title.Trim();
                        string key = safeTitle.ToLowerInvariant();
                        bool dup = false;
                        for (int j = 0; j < documents.Count; j++)
                        {
                            if (documents[j].normalizedKey == key)
                            {
                                dup = true;
                                break;
                            }
                        }
                        if (dup) continue;

                        DocumentStyle style = Enum.IsDefined(typeof(DocumentStyle), rec.style)
                            ? (DocumentStyle)rec.style
                            : DocumentStyle.HandwrittenNote;

                        documents.Add(new RecordedDocumentEntry
                        {
                            normalizedKey = key,
                            title = safeTitle,
                            body = rec.body ?? string.Empty,
                            style = style,
                            dayDiscovered = Mathf.Max(1, rec.dayDiscovered)
                        });
                    }
                }

                if (slot.journalClues != null)
                {
                    for (int i = 0; i < slot.journalClues.Count; i++)
                    {
                        SavedClueRecord rec = slot.journalClues[i];
                        if (rec == null || string.IsNullOrWhiteSpace(rec.id) || string.IsNullOrWhiteSpace(rec.title))
                            continue;

                        string normId = rec.id.Trim().ToLowerInvariant();
                        bool dup = false;
                        for (int j = 0; j < clues.Count; j++)
                        {
                            if (clues[j].id == normId)
                            {
                                dup = true;
                                break;
                            }
                        }
                        if (dup) continue;

                        clues.Add(new RecordedClueEntry
                        {
                            id = normId,
                            title = rec.title.Trim(),
                            detail = rec.detail ?? string.Empty,
                            dayDiscovered = Mathf.Max(1, rec.dayDiscovered)
                        });
                    }
                }
            }

            if (isOpen)
            {
                RefreshListAndReader();
            }
        }

        public void ClearRecords()
        {
            documents.Clear();
            clues.Clear();
            selectedDocIndex = 0;
            selectedClueIndex = 0;
            if (isOpen)
            {
                RefreshListAndReader();
            }
        }

        private void HandleTaskCompletedForClue(string taskId)
        {
            if (string.IsNullOrWhiteSpace(taskId))
                return;

            string norm = taskId.Trim().ToLowerInvariant();
            switch (norm)
            {
                case "checar_secretaria":
                    RecordClue(norm, "Recado de Tavares (Secretária)", "Tavares cobrou os balancetes revisados para segunda-feira às 8h.");
                    break;
                case "checar_calendario":
                    RecordClue(norm, "Calendário da Parede (Out/95)", "Dia 29 de outubro de 1995 circulado em vermelho no escritório.");
                    break;
                case "secretaria_fita_dia2":
                    RecordClue(norm, "Gravação da Secretária (22h47)", "Sábado, 22h47 — respiração pesada e choro abafado na microfita encontrada no banheiro.");
                    break;
                case "frascos_calmantes_dia2":
                    RecordClue(norm, "Receituário B1 — Clonazepam", "Receita datada de 24/10/1994 junto a frascos vazios sobre a mesa de centro.");
                    break;
                case "espelho_dia2_opc":
                    RecordClue(norm, "Reflexo no Espelho (Dia 2)", "Alucinação no banheiro apontando para 'A PORTA DO FUNDO'.");
                    break;
                case "calendario_d3_opc":
                case "calendario_folha_anterior_opc":
                    RecordClue("calendario_set94", "Folha Rasgada — Setembro / 94", "As marcações no calendário param na sexta-feira 09/09. Sábado, 10/09, permaneceu em branco.");
                    break;
                case "agenda_margaret_dia3_opc":
                    RecordClue(norm, "Agenda de Margaret (10/09)", "Anotação de Sábado, 10 de Setembro. A data 10/09 retorna em cada canto da casa.");
                    break;
                case "bilhete_margaret_dia3_opc":
                    RecordClue(norm, "Bilhete de Margaret", "Refeição deixada no forno, 23h30, meninas dormindo no quarto dos fundos.");
                    break;
                case "chave_arquivo_pessoal_dia3":
                    RecordClue("chave_arquivo_pessoal", "Chave Escondida no Casaco Cinza", "Chave prateada encontrada no forro do casaco de Margaret. Abre o arquivo metálico do escritório.");
                    break;
                case "arquivo_metalico_opc":
                    RecordClue(norm, "Jornal da Baixada (11/09/1994)", "Matéria sobre o sábado, 10 de setembro, às 22h30: quarto infantil trancado pelo lado de fora.");
                    break;
                case "despertador_quarto_opc":
                    if (DayManager.Instance != null && DayManager.Instance.CurrentDay == GameDay.Day3)
                    {
                        RecordClue(norm, "Despertador do Criado-Mudo (03h12)", "Os ponteiros pararam travados às 03h12 durante o apagão.");
                    }
                    else
                    {
                        RecordClue(norm, "Despertador do Criado-Mudo", "Relógio de cabeceira ainda em funcionamento ao lado da cama.");
                    }
                    break;
                case "relogio_estante_parado_opc":
                    if (DayManager.Instance != null && DayManager.Instance.CurrentDay == GameDay.Day3)
                    {
                        RecordClue("relogio_estante_parado", "Relógio Parado na Estante (23h40)", "Os ponteiros estacionaram em 23h40m18s — dois minutos antes do plantão de 10/09/94 (23h42).");
                    }
                    else
                    {
                        RecordClue("relogio_estante_parado", "Relógio Parado na Estante (23h40)", "Relógio de mesa na estante da sala com os ponteiros parados em 23h40m18s.");
                    }
                    break;
                case "geladeira_bilhetes_opc":
                    RecordClue(norm, "Bilhetes na Geladeira", "Lembretes domésticos e avisos com a letra redonda de Margaret.");
                    break;
                case "vhs_nao_apagar_94_opc":
                    RecordClue("vhs_nao_apagar_94", "Fita VHS (NÃO APAGAR / 94)", "Fita identificada como 'NÃO APAGAR / 94' guardada no rack sob a televisão.");
                    break;
                case "prato_forno_opc":
                    if (DayManager.Instance != null &&
                        DayManager.Instance.CurrentDay == GameDay.Day3 &&
                        DayManager.Instance.HasCompletedDay3Clue("bilhete_margaret_dia3_opc"))
                    {
                        RecordClue(norm, "Prato no Forno", "Prato tampado guardado intacto no forno desde a noite do bilhete de Margaret.");
                    }
                    else
                    {
                        RecordClue(norm, "Prato no Forno", "Prato tampado guardado intacto dentro do forno desligado.");
                    }
                    break;
            }
        }

        private void HandleItemAddedForClue(string itemId)
        {
            if (string.IsNullOrWhiteSpace(itemId))
                return;

            string norm = itemId.Trim().ToLowerInvariant();
            switch (norm)
            {
                case "fita_secretaria":
                    RecordClue("fita_1009", "Microfita (LADO A REC 10/09)", "A etiqueta úmida da fita encontrada na pia registra gravação de 10/09.");
                    break;
                case "chave_arquivo_pessoal":
                    RecordClue("chave_arquivo_pessoal", "Chave Escondida no Casaco Cinza", "Chave prateada encontrada no forro do casaco de Margaret. Abre o arquivo metálico do escritório.");
                    break;
                case InventoryState.SafeCorridorKeyId:
                    RecordClue("cofre_1009", "Cofre CR-90 Destrancado (1009)", "Combinação 1009 (10 de setembro) liberou a chave de latão do quarto trancado no corredor.");
                    break;
            }
        }

        public void OpenJournal()
        {
            if (!isActiveAndEnabled || isOpen || !ObjectiveHUD.CanOpenGameplayModal())
                return;

            EnsureEventSystemExists();
            BuildUIIfNeeded();

            cachedPlayer = PlayerController.Instance ?? FindAnyObjectByType<PlayerController>();
            isOpen = true;
            openedAtFrame = Time.frameCount;
            ModalCoordinator.PushModal(ModalId.Journal, cachedPlayer);

            if (activeTab == 0 && documents.Count == 0 && clues.Count > 0)
            {
                activeTab = 1;
            }

            RefreshListAndReader();

            if (modalOverlayObj != null) modalOverlayObj.SetActive(true);
            if (modalCanvasGroup != null) modalCanvasGroup.alpha = 0f;
            if (modalCardRect != null) modalCardRect.localScale = new Vector3(0.96f, 0.96f, 1f);

            if (Canal420AudioManager.Instance != null)
            {
                Canal420AudioManager.Instance.PlayMenuClick(0.32f, 1.02f);
            }
        }

        public void CloseJournal(bool restorePlayerControls = true)
        {
            if (!isOpen)
                return;

            isOpen = false;

            if (modalOverlayObj != null) modalOverlayObj.SetActive(false);
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);

            if (cachedPlayer == null) cachedPlayer = PlayerController.Instance ?? FindAnyObjectByType<PlayerController>();
            ModalCoordinator.PopModal(
                ModalId.Journal,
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

        private void SelectTab(int tab)
        {
            activeTab = tab == 1 ? 1 : 0;
            RefreshListAndReader();
            if (Canal420AudioManager.Instance != null)
            {
                Canal420AudioManager.Instance.PlayMenuClick(0.28f, 1.04f);
            }
        }

        private void RefreshListAndReader()
        {
            if (tabDocsText != null) tabDocsText.text = $"Documentos ({documents.Count})";
            if (tabCluesText != null) tabCluesText.text = $"Registros ({clues.Count})";

            Color tabActiveFill = new Color(0.918f, 0.902f, 0.863f, 0.065f);
            Color tabIdleFill = new Color(0.918f, 0.902f, 0.863f, 0.004f);
            Color tabHoverFill = new Color(0.918f, 0.902f, 0.863f, 0.085f);
            Color tabPressFill = new Color(0.918f, 0.902f, 0.863f, 0.13f);

            if (tabDocsBtn != null) RetroUIStyle.SetSelectableStateColors(tabDocsBtn, activeTab == 0 ? tabActiveFill : tabIdleFill, tabHoverFill, tabPressFill);
            if (tabDocsAccent != null) tabDocsAccent.color = activeTab == 0 ? RetroUIStyle.AmberHighlight : Color.clear;
            if (tabDocsText != null)
            {
                tabDocsText.color = activeTab == 0 ? RetroUIStyle.OffWhiteText : RetroUIStyle.MutedSlateText;
                tabDocsText.fontStyle = activeTab == 0 ? FontStyle.Bold : FontStyle.Normal;
            }

            if (tabCluesBtn != null) RetroUIStyle.SetSelectableStateColors(tabCluesBtn, activeTab == 1 ? tabActiveFill : tabIdleFill, tabHoverFill, tabPressFill);
            if (tabCluesAccent != null) tabCluesAccent.color = activeTab == 1 ? RetroUIStyle.AmberHighlight : Color.clear;
            if (tabCluesText != null)
            {
                tabCluesText.color = activeTab == 1 ? RetroUIStyle.OffWhiteText : RetroUIStyle.MutedSlateText;
                tabCluesText.fontStyle = activeTab == 1 ? FontStyle.Bold : FontStyle.Normal;
            }

            for (int i = 0; i < spawnedRows.Count; i++)
            {
                if (spawnedRows[i] != null) Destroy(spawnedRows[i]);
            }
            spawnedRows.Clear();

            if (activeTab == 0)
            {
                if (documents.Count == 0)
                {
                    if (emptyListText != null)
                    {
                        emptyListText.text = LocalizationService.Get("journal.empty_docs_list", "Nenhum documento lido.");
                        emptyListText.gameObject.SetActive(true);
                    }
                    ShowEmptyReader(
                        LocalizationService.Get("journal.empty_docs_stamp", "DOCUMENTOS"),
                        LocalizationService.Get("journal.empty_docs_body", "Papéis, bilhetes e recortes encontrados pela casa aparecerão aqui."));
                    return;
                }

                if (emptyListText != null) emptyListText.gameObject.SetActive(false);
                selectedDocIndex = Mathf.Clamp(selectedDocIndex, 0, documents.Count - 1);

                for (int i = 0; i < documents.Count; i++)
                {
                    int idx = i;
                    CreateEntryRow(
                        $"Doc_{i}",
                        $"Dia {documents[i].dayDiscovered}",
                        documents[i].title,
                        i == selectedDocIndex,
                        () =>
                        {
                            selectedDocIndex = idx;
                            RefreshListAndReader();
                            Canal420AudioManager.Instance?.PlayMenuClick(0.26f, 1.02f);
                        }
                    );
                }

                DisplayDocumentEntry(documents[selectedDocIndex]);
            }
            else
            {
                if (clues.Count == 0)
                {
                    if (emptyListText != null)
                    {
                        emptyListText.text = LocalizationService.Get("journal.empty_clues_list", "Nenhum registro ainda.");
                        emptyListText.gameObject.SetActive(true);
                    }
                    ShowEmptyReader(
                        LocalizationService.Get("journal.empty_clues_stamp", "REGISTROS"),
                        LocalizationService.Get("journal.empty_clues_body", "Datas, horários e observações relevantes aparecerão aqui."));
                    return;
                }

                if (emptyListText != null) emptyListText.gameObject.SetActive(false);
                selectedClueIndex = Mathf.Clamp(selectedClueIndex, 0, clues.Count - 1);

                for (int i = 0; i < clues.Count; i++)
                {
                    int idx = i;
                    CreateEntryRow(
                        $"Clue_{i}",
                        $"Dia {clues[i].dayDiscovered}",
                        clues[i].title,
                        i == selectedClueIndex,
                        () =>
                        {
                            selectedClueIndex = idx;
                            RefreshListAndReader();
                            Canal420AudioManager.Instance?.PlayMenuClick(0.26f, 1.02f);
                        }
                    );
                }

                DisplayClueEntry(clues[selectedClueIndex]);
            }
        }

        private void DisplayDocumentEntry(RecordedDocumentEntry entry)
        {
            ApplyDocumentVisualStyle(entry.style);
            if (readerTitleText != null) readerTitleText.text = entry.title;
            if (readerBodyText != null)
            {
                readerBodyText.text = entry.body;
                LayoutRebuilder.ForceRebuildLayoutImmediate(readerBodyText.rectTransform);
            }
            if (readerScrollRect != null) readerScrollRect.verticalNormalizedPosition = 1f;
        }

        private void DisplayClueEntry(RecordedClueEntry entry)
        {
            if (readerSheetImage != null) readerSheetImage.color = RetroUIStyle.ObsidianSubPanel;
            if (readerRuleImage != null) readerRuleImage.color = RetroUIStyle.DividerLine;
            if (readerStampText != null)
            {
                readerStampText.text = LocalizationService.Format("hud.day_prefix", "DIA {0}", entry.dayDiscovered);
                readerStampText.color = RetroUIStyle.AmberHighlight;
            }
            if (readerTitleText != null)
            {
                readerTitleText.text = entry.title;
                readerTitleText.color = RetroUIStyle.OffWhiteText;
            }
            if (readerBodyText != null)
            {
                readerBodyText.fontStyle = FontStyle.Normal;
                readerBodyText.color = RetroUIStyle.OffWhiteText;
                readerBodyText.text = entry.detail;
                LayoutRebuilder.ForceRebuildLayoutImmediate(readerBodyText.rectTransform);
            }
            if (readerScrollRect != null) readerScrollRect.verticalNormalizedPosition = 1f;
        }

        private void ShowEmptyReader(string stamp, string message)
        {
            if (readerSheetImage != null) readerSheetImage.color = RetroUIStyle.ObsidianSubPanel;
            if (readerRuleImage != null) readerRuleImage.color = RetroUIStyle.DividerLine;
            if (readerStampText != null)
            {
                readerStampText.text = stamp;
                readerStampText.color = RetroUIStyle.DimCaptionText;
            }
            if (readerTitleText != null)
            {
                readerTitleText.text = LocalizationService.Get(
                    activeTab == 0 ? "journal.empty_docs_title" : "journal.empty_clues_title",
                    "Sem registros");
                readerTitleText.color = RetroUIStyle.MutedSlateText;
            }
            if (readerBodyText != null)
            {
                readerBodyText.fontStyle = FontStyle.Normal;
                readerBodyText.color = RetroUIStyle.DimCaptionText;
                readerBodyText.text = message;
            }
        }

        private void ApplyDocumentVisualStyle(DocumentStyle style)
        {
            if (readerSheetImage == null) return;

            if (readerTitleText != null) readerTitleText.color = new Color(0.13f, 0.12f, 0.11f, 1f);
            if (readerBodyText != null) readerBodyText.color = new Color(0.16f, 0.15f, 0.14f, 0.98f);
            if (readerStampText != null) readerStampText.color = new Color(0.36f, 0.34f, 0.30f, 0.88f);

            switch (style)
            {
                case DocumentStyle.HandwrittenNote:
                    readerSheetImage.color = new Color(0.89f, 0.86f, 0.77f, 0.99f);
                    if (readerRuleImage != null) readerRuleImage.color = new Color(0.36f, 0.30f, 0.24f, 0.38f);
                    if (readerStampText != null) readerStampText.text = LocalizationService.Get("doc.stamp.note", "ANOTAÇÃO PESSOAL");
                    if (readerBodyText != null) readerBodyText.fontStyle = FontStyle.Italic;
                    break;
                case DocumentStyle.CorporateMemo:
                    readerSheetImage.color = new Color(0.92f, 0.93f, 0.94f, 0.99f);
                    if (readerRuleImage != null) readerRuleImage.color = new Color(0.18f, 0.24f, 0.32f, 0.55f);
                    if (readerStampText != null) readerStampText.text = LocalizationService.Get("doc.stamp.memo", "COMUNICAÇÃO INTERNA");
                    if (readerBodyText != null) readerBodyText.fontStyle = FontStyle.Normal;
                    break;
                case DocumentStyle.MedicalPrescription:
                    readerSheetImage.color = new Color(0.90f, 0.94f, 0.93f, 0.99f);
                    if (readerRuleImage != null) readerRuleImage.color = new Color(0.58f, 0.16f, 0.16f, 0.55f);
                    if (readerStampText != null) readerStampText.text = LocalizationService.Get("doc.stamp.prescription", "RECEITUÁRIO DE CONTROLE ESPECIAL");
                    if (readerBodyText != null) readerBodyText.fontStyle = FontStyle.Normal;
                    break;
                case DocumentStyle.NewspaperClipping:
                    readerSheetImage.color = new Color(0.82f, 0.80f, 0.75f, 0.99f);
                    if (readerRuleImage != null) readerRuleImage.color = new Color(0.15f, 0.15f, 0.15f, 0.65f);
                    if (readerStampText != null) readerStampText.text = LocalizationService.Get("doc.stamp.newspaper", "RECORTE DE JORNAL");
                    if (readerBodyText != null) readerBodyText.fontStyle = FontStyle.Normal;
                    break;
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

        private void BuildUIIfNeeded()
        {
            if (canvasRoot != null) return;

            uiFont = RetroUIStyle.GetLegacyFont();

            canvasRoot = new GameObject("HUD_DiarioDocumentos_Auto");
            RetroUIStyle.ConfigureOverlayCanvas(canvasRoot, sortingOrder: 130, addRaycaster: true);

            modalOverlayObj = new GameObject("Journal_Overlay");
            modalOverlayObj.transform.SetParent(canvasRoot.transform, false);
            Image dimBg = modalOverlayObj.AddComponent<Image>();
            dimBg.color = RetroUIStyle.ObsidianBackdrop;
            Button bgClose = modalOverlayObj.AddComponent<Button>();
            bgClose.transition = Selectable.Transition.None;
            bgClose.navigation = new Navigation { mode = Navigation.Mode.None };
            bgClose.onClick.AddListener(() =>
            {
                if (Time.frameCount > openedAtFrame + 1) CloseJournal(true);
            });
            StretchFull(dimBg.rectTransform, 0f, 0f, 0f, 0f);

            modalCanvasGroup = modalOverlayObj.AddComponent<CanvasGroup>();

            const float cardW = 1220f;
            const float cardH = 740f;
            const float pad = 32f;
            const float listW = 380f;

            GameObject cardObj = new GameObject("Journal_Card");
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

            // Clean Editorial Top Bar
            Text headerTxt = CreateLabel(cardObj.transform, "Header_Title", LocalizationService.Get("journal.title", "ANOTAÇÕES"), RetroUIStyle.TypeHeading, FontStyle.Bold, RetroUIStyle.OffWhiteText, TextAnchor.MiddleLeft);
            PositionTopBox(headerTxt.rectTransform, pad, -26f, 220f, 34f);

            CreateTabButton(cardObj.transform, "Btn_Tab_Docs", LocalizationService.Format("journal.tab_docs", "Documentos ({0})", 0), new Vector2(268f, -24f), new Vector2(180f, 38f), () => SelectTab(0), out tabDocsBtn, out tabDocsAccent, out tabDocsText);
            CreateTabButton(cardObj.transform, "Btn_Tab_Clues", LocalizationService.Format("journal.tab_clues", "Registros ({0})", 0), new Vector2(458f, -24f), new Vector2(168f, 38f), () => SelectTab(1), out tabCluesBtn, out tabCluesAccent, out tabCluesText);

            CreateCloseButton(cardObj.transform, "Btn_Close", new Vector2(cardW - 60f, -24f), () => CloseJournal(true));

            GameObject topDiv = new GameObject("Header_Divider");
            topDiv.transform.SetParent(cardObj.transform, false);
            Image topDivImg = topDiv.AddComponent<Image>();
            topDivImg.color = RetroUIStyle.DividerLine;
            topDivImg.raycastTarget = false;
            PositionTopBox(topDivImg.rectTransform, pad, -76f, cardW - pad * 2f, 1f);

            // Left Scrollable Entry List (RectMask2D)
            GameObject listBox = new GameObject("Journal_List_Viewport");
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

            emptyListText = CreateLabel(listBox.transform, "Empty_Hint", "Nenhum registro.", RetroUIStyle.TypeCaption, FontStyle.Normal, RetroUIStyle.DimCaptionText, TextAnchor.MiddleCenter);
            StretchFull(emptyListText.rectTransform, 20f, 20f, 20f, 20f);

            // Right Reader Sheet
            float readerX = pad + listW + 24f;
            float readerW = cardW - readerX - pad;

            GameObject sheetObj = new GameObject("Journal_Reader_Sheet");
            sheetObj.transform.SetParent(cardObj.transform, false);
            readerSheetImage = sheetObj.AddComponent<Image>();
            readerSheetImage.color = new Color(0.89f, 0.86f, 0.77f, 0.99f);
            PositionTopBox(readerSheetImage.rectTransform, readerX, -96f, readerW, cardH - 128f);
            RetroUIStyle.AddHairlineBorder(sheetObj.transform, RetroUIStyle.HairlineSlate);

            readerStampText = CreateLabel(sheetObj.transform, "Reader_Stamp", "DOCUMENTO", RetroUIStyle.TypeCaption, FontStyle.Bold, new Color(0.36f, 0.34f, 0.30f, 0.88f), TextAnchor.MiddleLeft);
            PositionTopBox(readerStampText.rectTransform, 40f, -26f, readerW - 80f, 22f);

            readerTitleText = CreateLabel(sheetObj.transform, "Reader_Title", "", RetroUIStyle.TypeHeading, FontStyle.Bold, new Color(0.13f, 0.12f, 0.11f, 1f), TextAnchor.MiddleLeft);
            PositionTopBox(readerTitleText.rectTransform, 40f, -52f, readerW - 80f, 58f);

            GameObject ruleObj = new GameObject("Reader_Rule");
            ruleObj.transform.SetParent(sheetObj.transform, false);
            readerRuleImage = ruleObj.AddComponent<Image>();
            readerRuleImage.color = new Color(0.25f, 0.22f, 0.20f, 0.40f);
            readerRuleImage.raycastTarget = false;
            PositionTopBox(readerRuleImage.rectTransform, 40f, -118f, readerW - 80f, 1f);

            GameObject vpObj = new GameObject("Reader_Viewport");
            vpObj.transform.SetParent(sheetObj.transform, false);
            Image vpImg = vpObj.AddComponent<Image>();
            vpImg.color = new Color(0f, 0f, 0f, 0f);
            vpObj.AddComponent<RectMask2D>();
            RectTransform vpRt = vpImg.rectTransform;
            vpRt.anchorMin = Vector2.zero;
            vpRt.anchorMax = Vector2.one;
            vpRt.offsetMin = new Vector2(40f, 32f);
            vpRt.offsetMax = new Vector2(-40f, -138f);

            GameObject bodyObj = new GameObject("Reader_Body");
            bodyObj.transform.SetParent(vpObj.transform, false);
            readerBodyText = bodyObj.AddComponent<Text>();
            readerBodyText.font = uiFont;
            readerBodyText.fontSize = RetroUIStyle.TypeLabel;
            readerBodyText.lineSpacing = 1.42f;
            readerBodyText.alignment = TextAnchor.UpperLeft;
            readerBodyText.horizontalOverflow = HorizontalWrapMode.Wrap;
            readerBodyText.verticalOverflow = VerticalWrapMode.Overflow;
            readerBodyText.color = new Color(0.16f, 0.15f, 0.14f, 0.98f);
            readerBodyText.raycastTarget = false;
            ContentSizeFitter bodyFitter = bodyObj.AddComponent<ContentSizeFitter>();
            bodyFitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            bodyFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            RectTransform bodyRt = readerBodyText.rectTransform;
            bodyRt.anchorMin = new Vector2(0f, 1f);
            bodyRt.anchorMax = new Vector2(1f, 1f);
            bodyRt.pivot = new Vector2(0.5f, 1f);
            bodyRt.offsetMin = Vector2.zero;
            bodyRt.offsetMax = Vector2.zero;

            readerScrollRect = vpObj.AddComponent<ScrollRect>();
            readerScrollRect.viewport = vpRt;
            readerScrollRect.content = bodyRt;
            readerScrollRect.horizontal = false;
            readerScrollRect.vertical = true;
            readerScrollRect.scrollSensitivity = 28f;

            modalOverlayObj.SetActive(false);
        }

        private void CreateEntryRow(string name, string dayTag, string title, bool selected, UnityEngine.Events.UnityAction onClick)
        {
            if (listContentRoot == null) return;

            GameObject rowObj = new GameObject(name);
            rowObj.transform.SetParent(listContentRoot, false);
            rowObj.AddComponent<LayoutElement>().preferredHeight = 58f;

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
            btn.onClick.AddListener(onClick);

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
            barRt.sizeDelta = new Vector2(2f, 30f);

            Text dayTxt = CreateLabel(
                rowObj.transform,
                "DayTag",
                dayTag,
                RetroUIStyle.TypeCaption,
                FontStyle.Normal,
                selected ? RetroUIStyle.AmberHighlight : RetroUIStyle.DimCaptionText,
                TextAnchor.UpperLeft
            );
            PositionTopBox(dayTxt.rectTransform, 14f, -8f, 330f, 18f);

            Text lbl = CreateLabel(
                rowObj.transform,
                "Label",
                title,
                RetroUIStyle.TypeBody,
                selected ? FontStyle.Bold : FontStyle.Normal,
                selected ? RetroUIStyle.OffWhiteText : RetroUIStyle.MutedSlateText,
                TextAnchor.LowerLeft
            );
            lbl.horizontalOverflow = HorizontalWrapMode.Wrap;
            lbl.verticalOverflow = VerticalWrapMode.Truncate;
            PositionTopBox(lbl.rectTransform, 14f, -28f, 336f, 24f);

            spawnedRows.Add(rowObj);
        }

        private void CreateTabButton(
            Transform parent,
            string name,
            string label,
            Vector2 topLeftPos,
            Vector2 size,
            UnityEngine.Events.UnityAction onClick,
            out Button tabButton,
            out Image accentImg,
            out Text lblTxt)
        {
            GameObject btnObj = new GameObject(name);
            btnObj.transform.SetParent(parent, false);
            Image bgImg = btnObj.AddComponent<Image>();
            bgImg.color = Color.white;
            PositionTopBox(bgImg.rectTransform, topLeftPos.x, topLeftPos.y, size.x, size.y);

            tabButton = btnObj.AddComponent<Button>();
            tabButton.navigation = new Navigation { mode = Navigation.Mode.None };
            tabButton.targetGraphic = bgImg;
            tabButton.onClick.AddListener(onClick);

            GameObject accObj = new GameObject("Tab_Underline");
            accObj.transform.SetParent(btnObj.transform, false);
            accentImg = accObj.AddComponent<Image>();
            accentImg.color = RetroUIStyle.AmberHighlight;
            accentImg.raycastTarget = false;
            RectTransform accRt = accentImg.rectTransform;
            accRt.anchorMin = new Vector2(0f, 0f);
            accRt.anchorMax = new Vector2(1f, 0f);
            accRt.pivot = new Vector2(0.5f, 0f);
            accRt.offsetMin = new Vector2(12f, 0f);
            accRt.offsetMax = new Vector2(-12f, 2f);

            lblTxt = CreateLabel(btnObj.transform, "Label", label, RetroUIStyle.TypeBody, FontStyle.Normal, RetroUIStyle.MutedSlateText, TextAnchor.MiddleCenter);
            StretchFull(lblTxt.rectTransform, 8f, 8f, 2f, 0f);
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
    }
}
