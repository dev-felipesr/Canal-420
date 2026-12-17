using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.Build.Profile;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Canal420.Audio;
using Canal420.Core;
using Canal420.Core.Platform;
using Canal420.Effects;
using Canal420.Events;
using Canal420.Interaction;
using Canal420.Player;
using Canal420.Puzzles;
using Canal420.UI;
using Canal420.Editor;
using Canal420.EditorTools;
using static Canal420.Tests.EditMode.Canal420TestHelpers;
using Object = UnityEngine.Object;

namespace Canal420.Tests.EditMode
{
    [TestFixture]
    public class UIModalInvariantTests : Canal420EditModeTestBase
    {
        [Test]
        public void ResolutionAndVSyncDefaultsAndNotchClamping()
        {
            Assert.IsTrue(GameSettingsUI.DefaultVSyncEnabledForTests, "VSync must default to enabled.");
            Assert.AreEqual(3, GameSettingsUI.DefaultResolutionPresetForTests, "Default resolution preset must be Native (3) on macOS and Windows (AUDIO-007).");

            Resolution[] macCandidates =
            {
                new Resolution { width = 1470, height = 956, refreshRateRatio = new RefreshRate { numerator = 60, denominator = 1 } },
                new Resolution { width = 2560, height = 1664, refreshRateRatio = new RefreshRate { numerator = 60, denominator = 1 } },
                new Resolution { width = 2940, height = 1846, refreshRateRatio = new RefreshRate { numerator = 60, denominator = 1 } }
            };

            GameSettingsUI.ResolveTargetResolutionFromCandidates(0, macCandidates, 2940, 1912, 2940, 1846, out int w0, out int h0);
            Assert.AreEqual(2560, w0);
            Assert.AreEqual(1664, h0);

            GameSettingsUI.ResolveTargetResolutionFromCandidates(3, macCandidates, 2940, 1912, 2940, 1846, out int wNat, out int hNat);
            Assert.AreEqual(2940, wNat);
            Assert.AreEqual(1846, hNat, "Nativa preset should pick usable Screen.resolutions height (2940x1846), not notched systemHeight (1912).");

            GameSettingsUI.ResolveTargetResolutionFromCandidates(3, Array.Empty<Resolution>(), 1920, 1080, 1280, 720, out int wFallback, out int hFallback);
            Assert.AreEqual(1920, wFallback);
            Assert.AreEqual(1080, hFallback);

            // Async SetResolution dedupe: Awake requests (2560,1664), Start runs while Screen is still (3420,2148)
            Assert.IsTrue(GameSettingsUI.ShouldCallSetResolution(
                3420, 2148, FullScreenMode.FullScreenWindow,
                2560, 1664, FullScreenMode.FullScreenWindow,
                false, 0, 0, FullScreenMode.FullScreenWindow, false));
            Assert.IsFalse(GameSettingsUI.ShouldCallSetResolution(
                3420, 2148, FullScreenMode.FullScreenWindow,
                2560, 1664, FullScreenMode.FullScreenWindow,
                true, 2560, 1664, FullScreenMode.FullScreenWindow, false));
            Assert.IsTrue(GameSettingsUI.ShouldCallSetResolution(
                3420, 2148, FullScreenMode.FullScreenWindow,
                2560, 1664, FullScreenMode.FullScreenWindow,
                true, 2560, 1664, FullScreenMode.FullScreenWindow, true));
            Assert.IsFalse(GameSettingsUI.ShouldCallSetResolution(
                2560, 1664, FullScreenMode.FullScreenWindow,
                2560, 1664, FullScreenMode.FullScreenWindow,
                true, 2560, 1664, FullScreenMode.FullScreenWindow, true));

            UniversalRenderPipelineAsset pcRp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(Canal420AssetPaths.PcRenderPipelineAssetPath);
            Assert.IsNotNull(pcRp, "PC_RPAsset.asset must exist.");
            Assert.AreEqual(1.0f, pcRp.renderScale, 0.0001f, "PC_RPAsset renderScale must remain 1.00.");
            Assert.AreEqual(18f, pcRp.shadowDistance, 0.001f, "PC_RPAsset shadowDistance must be 18m (B3-02).");
            Assert.AreEqual(4096, pcRp.additionalLightsShadowmapResolution, "PC_RPAsset additional light shadow atlas must remain 4096.");

            // Verify GameSettingsUI Ultra tier configures runtime pipeline clone to exact Ultra specs (0 visual loss)
            RenderPipelineAsset savedPipe = QualitySettings.renderPipeline;
            var testGo = new GameObject("TempSettingsTest");
            try
            {
                QualitySettings.renderPipeline = pcRp;
                var settings = testGo.AddComponent<GameSettingsUI>();
                settings.CurrentQualityTierForTests = 3;
                settings.ApplyQualitySettingForTests();

                var activeUrp = QualitySettings.renderPipeline as UniversalRenderPipelineAsset;
                Assert.IsNotNull(activeUrp, "Ultra quality must apply a UniversalRenderPipelineAsset.");
                Assert.AreEqual(1.0f, activeUrp.renderScale, 0.0001f, "Ultra renderScale must remain 1.00.");
                Assert.AreEqual(1, activeUrp.msaaSampleCount, "Ultra with default SMAA must decouple MSAA (1x).");
                Assert.AreEqual(18f, activeUrp.shadowDistance, 0.001f, "Ultra shadowDistance must be 18m (B3-02).");
                Assert.AreEqual(4096, activeUrp.additionalLightsShadowmapResolution, "Ultra additional light shadow atlas must remain 4096.");
            }
            finally
            {
                Object.DestroyImmediate(testGo);
                QualitySettings.renderPipeline = savedPipe;
            }
        }


        [Test]
        public void P0StabilityAudioPerformanceAndUiInvariants()
        {
            // 1. AudioManager connects all 22 real footstep .wav clips and leaves CassetteTapeHauntD2 unmapped to 0.6s fallback
            Canal420AudioManager audioMgr = Object.FindAnyObjectByType<Canal420AudioManager>();
            Assert.IsNotNull(audioMgr, "Canal420AudioManager missing in scene.");
            AudioClip[] woodSteps = audioMgr.CustomWoodStepsRef;
            AudioClip[] tileSteps = audioMgr.CustomTileStepsRef;
            AudioClip[] heavySteps = audioMgr.CustomHeavyStepsRef;
            Assert.IsNotNull(woodSteps);
            Assert.IsNotNull(tileSteps);
            Assert.IsNotNull(heavySteps);
            Assert.AreEqual(9, woodSteps.Length, "Expected all 9 recorded wood footstep clips connected.");
            Assert.AreEqual(9, tileSteps.Length, "Expected all 9 recorded tile footstep clips connected.");
            Assert.AreEqual(4, heavySteps.Length, "Expected all 4 recorded heavy footstep clips connected.");

            var overrides = audioMgr.FoleyOverridesRef;
            Assert.IsNotNull(overrides);
            for (int i = 0; i < overrides.Count; i++)
            {
                if (overrides[i].soundId == FoleySoundId.CassetteTapeHauntD2 && overrides[i].clip != null)
                {
                    Assert.AreNotEqual("answering_machine_play", overrides[i].clip.name,
                        "CassetteTapeHauntD2 must not fall back to the 0.60s answering_machine_play clip.");
                }
            }

            // 2. ObjectiveHUD restores activeTaskRowGroup alpha to 1f when a new task arrives after queue empties
            GameObject hudHost = new GameObject("__Test_ObjectiveHUD_P0Alpha");
            try
            {
                ObjectiveHUD hud = hudHost.AddComponent<ObjectiveHUD>();
                hud.ConfigureDayHeader("DIA 2", Color.white);
                hud.AddOrUpdateObjective("t1", "Primeira tarefa", completed: false, visible: true);
                CanvasGroup rowGroup = hud.ActiveTaskRowGroupRef;
                Assert.IsNotNull(rowGroup);
                rowGroup.alpha = 0f;
                hud.MarkCompleted("t1", silentCompletion: true);
                hud.AddOrUpdateObjective("t2", "Nova tarefa apos esvaziar", completed: false, visible: true);
                Assert.AreEqual(1f, rowGroup.alpha, 0.001f,
                    "ObjectiveHUD must restore activeTaskRowGroup.alpha to 1f when displaying a newly added task.");
            }
            finally
            {
                Object.DestroyImmediate(hudHost);
            }

            // 3. ProceduralCRTFeed caches black-cleared state so repeated SetMode(Off) does not re-upload every frame
            GameObject crtHost = new GameObject("__Test_CRT_P0OffCache");
            try
            {
                ProceduralCRTFeed crt = crtHost.AddComponent<ProceduralCRTFeed>();
                crt.SetMode(CRTFeedMode.Off);
                Assert.IsTrue(crt.IsClearedToBlackRef);
                crt.SetMode(CRTFeedMode.BroadcastChannel04);
                Assert.IsFalse(crt.IsClearedToBlackRef);
                crt.SetMode(CRTFeedMode.Off);
                Assert.IsTrue(crt.IsClearedToBlackRef);
            }
            finally
            {
                Object.DestroyImmediate(crtHost);
            }

            // 4. MirrorHauntController portal culling allows inside bathroom and culls living room / office / bedroom
            MirrorHauntController mirrorHaunt = Object.FindAnyObjectByType<MirrorHauntController>(FindObjectsInactive.Include);
            Assert.IsNotNull(mirrorHaunt, "MirrorHauntController missing.");
            Bounds mirrorBounds = new Bounds(new Vector3(-4.02f, 1.62f, 6.018f), new Vector3(0.764f, 0.824f, 0.02f));
            Assert.IsTrue(mirrorHaunt.CanCameraSeeMirrorThroughBathroomPortalForTests(new Vector3(-4.5f, 1.6f, 4.0f), mirrorBounds.center, mirrorBounds),
                "Mirror must render when camera is inside the bathroom.");
            Assert.IsFalse(mirrorHaunt.CanCameraSeeMirrorThroughBathroomPortalForTests(new Vector3(0.0f, 1.6f, -3.0f), mirrorBounds.center, mirrorBounds),
                "Mirror must be culled in the living room.");
            Assert.IsFalse(mirrorHaunt.CanCameraSeeMirrorThroughBathroomPortalForTests(new Vector3(4.0f, 1.6f, -2.0f), mirrorBounds.center, mirrorBounds),
                "Mirror must be culled in the office.");
            Assert.IsFalse(mirrorHaunt.CanCameraSeeMirrorThroughBathroomPortalForTests(new Vector3(-0.5f, 1.6f, 4.2f), mirrorBounds.center, mirrorBounds),
                "Mirror must be culled in the master bedroom.");

            // 5. GameSettingsUI modal includes Restart and Quit actions
            GameObject settingsHost = new GameObject("__Test_Settings_P0Buttons");
            try
            {
                GameSettingsUI settings = settingsHost.AddComponent<GameSettingsUI>();
                settings.BuildUIIfNeededForTests();
                GameObject canvasRoot = settings.CanvasRootRef;
                Assert.IsNotNull(canvasRoot);
                Assert.IsNotNull(FindChildRecursive(canvasRoot.transform, "Btn_RestartGame"), "GameSettingsUI must provide Btn_RestartGame.");
                Assert.IsNotNull(FindChildRecursive(canvasRoot.transform, "Btn_QuitGame"), "GameSettingsUI must provide Btn_QuitGame.");
                Assert.IsNull(FindChildRecursive(canvasRoot.transform, "HUD_Settings_Container"), "Persistent top-right [ESC] Opções HUD clutter must stay removed.");
                Assert.IsNull(FindChildRecursive(canvasRoot.transform, "Header_OSD_Tag"), "Unnecessary CH-420 // SISTEMA tag must stay removed.");

                UnityEngine.UI.Text[] settingsTexts = canvasRoot.GetComponentsInChildren<UnityEngine.UI.Text>(true);
                for (int si = 0; si < settingsTexts.Length; si++)
                {
                    Assert.GreaterOrEqual(settingsTexts[si].fontSize, 14,
                        $"GameSettingsUI text '{settingsTexts[si].name}' fontSize ({settingsTexts[si].fontSize}) is below minimum 1080p caption scale (14).");
                }
            }
            finally
            {
                Object.DestroyImmediate(settingsHost);
            }
        }


        [Test]
        public void P1PauseProjectorDoorAndAudioMixInvariants()
        {
            // 1. Projector resolution safety: preset 0 (2560x1664) clamps cleanly on 1080p / 720p displays
            Resolution[] projector1080p =
            {
                new Resolution { width = 1280, height = 720, refreshRateRatio = new RefreshRate { numerator = 60, denominator = 1 } },
                new Resolution { width = 1920, height = 1080, refreshRateRatio = new RefreshRate { numerator = 60, denominator = 1 } }
            };
            GameSettingsUI.ResolveTargetResolutionFromCandidates(0, projector1080p, 1920, 1080, 1920, 1080, out int pw, out int ph);
            Assert.AreEqual(1920, pw, "2560x1664 preset must clamp to 1920x1080 on a 1080p projector.");
            Assert.AreEqual(1080, ph, "2560x1664 preset must clamp to 1920x1080 on a 1080p projector.");

            // 2. Partially ajar door prompt must advertise opening (not closing)
            GameObject doorHost = new GameObject("__Test_AjarDoorPrompt");
            try
            {
                DoorInteractable door = doorHost.AddComponent<DoorInteractable>();
                door.OpenToPartialAngle(24f, playSound: false);
                Assert.AreEqual("Abrir porta", door.GetInteractionPrompt(),
                    "Partially ajar door must display openPrompt since Interact() opens it fully.");
            }
            finally
            {
                Object.DestroyImmediate(doorHost);
            }

            // 3. AudioManager does not map EerieLullabyHum to the duplicate TV drone clip
            Canal420AudioManager audioMgr = Object.FindAnyObjectByType<Canal420AudioManager>();
            Assert.IsNotNull(audioMgr);
            var overrides = audioMgr.FoleyOverridesRef;
            Assert.IsNotNull(overrides);
            for (int i = 0; i < overrides.Count; i++)
            {
                if (overrides[i].soundId == FoleySoundId.EerieLullabyHum && overrides[i].clip != null)
                {
                    Assert.AreNotEqual("eerie_lullaby_hum", overrides[i].clip.name,
                        "EerieLullabyHum must not use the duplicate tv_420_hypnotic.mp3 copy.");
                }
            }

            // 4. SafeBoxPuzzle builds all 12 keypad buttons for gamepad navigation
            GameObject safeHost = new GameObject("__Test_SafeGamepadButtons");
            try
            {
                SafeBoxPuzzle safe = safeHost.AddComponent<SafeBoxPuzzle>();
                safe.BuildKeypadUIIfNeededForTests();
                UnityEngine.UI.Button[] buttons = safe.KeypadButtonsRef;
                Assert.IsNotNull(buttons);
                Assert.AreEqual(12, buttons.Length);
                for (int i = 0; i < buttons.Length; i++)
                {
                    Assert.IsNotNull(buttons[i], $"SafeBoxPuzzle keypadButtons[{i}] must be wired for gamepad navigation.");
                }
            }
            finally
            {
                GameObject keypadRoot = safeHost.GetComponent<SafeBoxPuzzle>().KeypadCanvasRootRef;
                if (keypadRoot != null) Object.DestroyImmediate(keypadRoot);
                Object.DestroyImmediate(safeHost);
            }
        }


        [Test]
        public void M3VerbsInventoryModalsSettingsAndMainMenuInvariants()
        {
            // 1. InventoryState unified key contract with DoorInteractable.PlayerHasSafeKey
            InventoryState.ClearAll();
            try
            {
                Assert.IsFalse(DoorInteractable.PlayerHasSafeKey);
                DoorInteractable.PlayerHasSafeKey = true;
                Assert.IsTrue(InventoryState.HasItem(InventoryState.SafeCorridorKeyId),
                    "Setting DoorInteractable.PlayerHasSafeKey must grant InventoryState.SafeCorridorKeyId.");
                DoorInteractable.PlayerHasSafeKey = false;
                Assert.IsFalse(InventoryState.HasItem(InventoryState.SafeCorridorKeyId),
                    "Clearing DoorInteractable.PlayerHasSafeKey must remove InventoryState.SafeCorridorKeyId.");

                InventoryItemDef officeKeyDef = InventoryState.GetItemDefinition("chave_escritorio");
                Assert.IsNotNull(officeKeyDef);
                Assert.IsFalse(string.IsNullOrWhiteSpace(officeKeyDef.displayName));
                InventoryItemDef safeKeyDef = InventoryState.GetItemDefinition(InventoryState.SafeCorridorKeyId);
                Assert.IsNotNull(safeKeyDef);
                Assert.IsFalse(string.IsNullOrWhiteSpace(safeKeyDef.displayName));
            }
            finally
            {
                InventoryState.ClearAll();
            }

            // 2. DocumentJournalUI record & clear contract
            GameObject journalHost = new GameObject("__Test_Journal_M3");
            try
            {
                DocumentJournalUI journal = journalHost.AddComponent<DocumentJournalUI>();
                journal.ClearRecords();
                journal.RecordDocument("MEMORANDO TESTE", "Conteúdo teste.", DocumentStyle.CorporateMemo);
                journal.RecordClue("clue_test_1", "Pista Teste", "Descrição pista.");
                Assert.AreEqual(1, journal.DocumentCount, "DocumentJournalUI must record documents.");
                Assert.AreEqual(1, journal.ClueCount, "DocumentJournalUI must record clues.");
                journal.ClearRecords();
                Assert.AreEqual(0, journal.DocumentCount + journal.ClueCount, "DocumentJournalUI.ClearRecords must empty all entries.");
            }
            finally
            {
                Object.DestroyImmediate(journalHost);
            }

            // 3. MainMenuUI checkpoint persistence, skip-flag peek/consume, and live-3D scrim UI hierarchy
            GameObject menuHost = new GameObject("__Test_MainMenu_M3");
            using (PreferenceStore.OverrideForTests(new InMemoryPreferencesBackend()))
            {
                Assert.IsTrue(PreferenceStore.IsUsingTestBackend, "M3 must isolate checkpoints via InMemoryPreferencesBackend.");
                try
                {
                    MainMenuUI.ClearDayCheckpoint();
                    Assert.IsFalse(MainMenuUI.HasSavedDayCheckpoint());
                    MainMenuUI.SaveDayCheckpoint(GameDay.Day2);
                    Assert.IsTrue(MainMenuUI.HasSavedDayCheckpoint());
                    Assert.AreEqual(GameDay.Day2, MainMenuUI.GetSavedDayCheckpoint());

                    MainMenuUI.SkipMainMenuAndLogoOnNextLoad(skipMainMenu: true, skipStudioLogo: true);
                    Assert.IsTrue(MainMenuUI.PeekSkipMainMenuFlag(), "PeekSkipMainMenuFlag must not consume the flag.");
                    Assert.IsTrue(MainMenuUI.ConsumeSkipMainMenuFlag(), "ConsumeSkipMainMenuFlag must return true once.");
                    Assert.IsFalse(MainMenuUI.PeekSkipMainMenuFlag(), "ConsumeSkipMainMenuFlag must clear the flag.");
                    Assert.IsTrue(MainMenuUI.ConsumeSkipStudioLogoFlag());

                    MainMenuUI menu = menuHost.AddComponent<MainMenuUI>();
                    menu.BuildUIIfNeededForTests();
                    GameObject canvasRoot = menu.CanvasRootRef;
                    Assert.IsNotNull(canvasRoot, "MainMenuUI canvasRoot not created.");
                    Transform scrimTr = FindChildRecursive(canvasRoot.transform, "Overlay_LeftScrim");
                    Assert.IsNotNull(scrimTr, "Live 3D left gradient scrim missing.");
                    UnityEngine.UI.RawImage scrimRaw = scrimTr.GetComponent<UnityEngine.UI.RawImage>();
                    Texture2D scrimTex = scrimRaw != null ? scrimRaw.texture as Texture2D : null;
                    Assert.IsNotNull(scrimTex, "Overlay_LeftScrim texture missing.");
                    Color rightHalfSample = scrimTex.GetPixelBilinear(0.46f, 0.5f);
                    Assert.LessOrEqual(rightHalfSample.a, 0.02f,
                        $"Overlay_LeftScrim must be crystal clear over the right 3D living-room showcase (alpha at u=0.46 was {rightHalfSample.a:F2}).");
                    Assert.IsNotNull(FindChildRecursive(canvasRoot.transform, "Btn_Continue"), "Btn_Continue missing.");
                    Assert.IsNotNull(FindChildRecursive(canvasRoot.transform, "Btn_Play"), "Btn_Play missing.");
                    Assert.IsNotNull(FindChildRecursive(canvasRoot.transform, "Btn_Options"), "Btn_Options missing.");
                    Assert.IsNotNull(FindChildRecursive(canvasRoot.transform, "Btn_Quit"), "Btn_Quit missing.");
                    Assert.IsNull(FindChildRecursive(canvasRoot.transform, "Btn_Controls"), "Redundant Btn_Controls should stay inside Options.");
                    Assert.IsNull(FindChildRecursive(canvasRoot.transform, "OSD_RecStatus"), "Decorative REC telemetry must remain removed from Main Menu.");
                    Assert.IsNull(FindChildRecursive(canvasRoot.transform, "OSD_DateStamp"), "Decorative VHS date counter must remain removed from Main Menu.");
                    Assert.IsNull(FindChildRecursive(canvasRoot.transform, "Tag_Overline"), "Unnecessary overline tag must remain removed from Main Menu.");
                    Assert.IsNull(FindChildRecursive(canvasRoot.transform, "Subtitle_Tagline"), "Unnecessary marketing tagline must remain removed from Main Menu.");
                    Assert.IsNull(FindChildRecursive(canvasRoot.transform, "OSD_FooterTitle"), "Duplicate footer title must remain removed from Main Menu.");
                    Assert.IsNull(FindChildRecursive(canvasRoot.transform, "OSD_FlavorHint"), "Noisy bottom navigation bar must remain removed from Main Menu.");
                    Assert.IsNull(FindChildRecursive(canvasRoot.transform, "Overlay_Scanlines"), "Full-screen fake scanlines must remain removed from Main Menu.");
                    Assert.IsNull(FindChildRecursive(canvasRoot.transform, "Title_Echo"), "Chromatic glitch echo behind title must remain removed.");
                    Assert.IsNull(FindChildRecursive(canvasRoot.transform, "End_Tag"), "Unnecessary end-screen header tag must remain removed.");

                    UnityEngine.UI.Text[] menuTexts = canvasRoot.GetComponentsInChildren<UnityEngine.UI.Text>(true);
                    for (int ti = 0; ti < menuTexts.Length; ti++)
                    {
                        Assert.GreaterOrEqual(menuTexts[ti].fontSize, 14,
                            $"MainMenuUI text '{menuTexts[ti].name}' fontSize ({menuTexts[ti].fontSize}) is below minimum 1080p caption scale (14).");
                    }

                    // Unobstructed 3D sightline from Start Screen showcase camera to TV_Sala screen
                    GameObject tvObj = FindInActiveOrInactive("TV_Sala");
                    Assert.IsNotNull(tvObj, "TV_Sala missing.");
                    Vector3 camPos = MainMenuUI.ShowcaseCameraPosition;
                    Vector3 tvScreenAim = tvObj.transform.position + new Vector3(0f, 0.28f, 0.22f);
                    Vector3 toTv = tvScreenAim - camPos;
                    if (Physics.Raycast(camPos, toTv.normalized, out RaycastHit tvHit, toTv.magnitude - 0.05f, ~0, QueryTriggerInteraction.Ignore))
                    {
                        Assert.IsTrue(tvHit.transform == tvObj.transform || tvHit.transform.IsChildOf(tvObj.transform),
                            $"MainMenu showcase camera sightline to TV_Sala is occluded by '{tvHit.transform.name}' at dist {tvHit.distance:F2}m.");
                    }
                }
                finally
                {
                    Object.DestroyImmediate(menuHost);
                }
            }

            // 4. FlashlightController anomaly & focus APIs work without throwing
            GameObject flashHost = new GameObject("__Test_Flashlight_M3");
            try
            {
                FlashlightController fc = flashHost.AddComponent<FlashlightController>();
                fc.SetAnomalyIntensity(0.75f);
                Assert.AreEqual(0.75f, fc.ExternalAnomaly01Ref, 0.001f);
                fc.SetAnomalyIntensity(0f);
                Assert.AreEqual(0f, fc.ExternalAnomaly01Ref, 0.001f);
            }
            finally
            {
                Object.DestroyImmediate(flashHost);
            }

            // 5. GameSettingsUI must NOT overwrite Camera.main.fieldOfView while MainMenuUI.IsMainMenuOpen is true
            GameSettingsUI settingsScene = Object.FindAnyObjectByType<GameSettingsUI>();
            PlayerController pcScene = Object.FindAnyObjectByType<PlayerController>();
            Camera mainCamScene = Camera.main;
            Assert.IsNotNull(settingsScene, "GameSettingsUI missing.");
            Assert.IsNotNull(pcScene, "PlayerController missing.");
            Assert.IsNotNull(mainCamScene, "Main Camera missing.");

            GameObject fovMenuHost = new GameObject("__Test_MainMenu_FovGuard");
            MainMenuUI prevMenuInst = MainMenuUI.Instance;
            float savedCamFov = mainCamScene.fieldOfView;
            float savedPlayerFov = pcScene.BaseFOV;
            bool savedSettingsOpen = settingsScene.IsSettingsOpenRef;
            float savedSettingsFov = settingsScene.CurrentFovForTests;
            try
            {
                MainMenuUI tempMenu = fovMenuHost.AddComponent<MainMenuUI>();
                MainMenuUI.Instance = tempMenu;
                tempMenu.IsMainMenuOpenForTests = true;
                settingsScene.IsSettingsOpenRef = true;
                settingsScene.CurrentFovForTests = 78f;
                mainCamScene.fieldOfView = MainMenuUI.ShowcaseCameraFov;

                settingsScene.ApplyPlayerPreferencesForTests(true);
                Assert.AreEqual(MainMenuUI.ShowcaseCameraFov, mainCamScene.fieldOfView, 0.01f,
                    "GameSettingsUI must not overwrite Showcase Camera FOV while MainMenuUI is open.");
                Assert.AreEqual(78f, pcScene.BaseFOV, 0.01f,
                    "GameSettingsUI must still persist chosen FOV to PlayerController.BaseFOV while on Main Menu.");

                // Outside Main Menu (in-game pause), live FOV preview should still update Camera.main
                tempMenu.IsMainMenuOpenForTests = false;
                settingsScene.ApplyPlayerPreferencesForTests(true);
                Assert.AreEqual(78f, mainCamScene.fieldOfView, 0.01f,
                    "GameSettingsUI must still preview FOV on Camera.main when paused in gameplay.");
            }
            finally
            {
                settingsScene.IsSettingsOpenRef = savedSettingsOpen;
                settingsScene.CurrentFovForTests = savedSettingsFov;
                mainCamScene.fieldOfView = savedCamFov;
                pcScene.SetRuntimePreferences(1f, false, savedPlayerFov, 1f);
                Object.DestroyImmediate(fovMenuHost);
                MainMenuUI.Instance = prevMenuInst;
            }
        }


        [Test, Category("B0_03")]
        public void B0_03_PreferenceStoreInMemoryIsolationAndNestedScopeRestore()
        {
            var outer = new InMemoryPreferencesBackend();
            var inner = new InMemoryPreferencesBackend();

            using (PreferenceStore.OverrideForTests(outer))
            {
                Assert.IsTrue(PreferenceStore.IsUsingTestBackend);
                Assert.AreSame(outer, PreferenceStore.CurrentBackend);

                PreferenceStore.SetInt("k_int", 42);
                PreferenceStore.SetFloat("k_float", 3.5f);
                PreferenceStore.SetString("k_str", "santos_1994");
                PreferenceStore.Save();

                Assert.IsTrue(PreferenceStore.HasKey("k_int"));
                Assert.AreEqual(42, PreferenceStore.GetInt("k_int"));
                Assert.AreEqual(3.5f, PreferenceStore.GetFloat("k_float"), 0.0001f);
                Assert.AreEqual("santos_1994", PreferenceStore.GetString("k_str"));
                Assert.AreEqual(1, outer.SaveCount);
                Assert.AreEqual(3, outer.KeyCount);

                using (PreferenceStore.OverrideForTests(inner))
                {
                    Assert.AreSame(inner, PreferenceStore.CurrentBackend);
                    Assert.IsFalse(PreferenceStore.HasKey("k_int"));

                    MainMenuUI.SaveDayCheckpoint(GameDay.Day3);
                    Assert.IsTrue(MainMenuUI.HasSavedDayCheckpoint());
                    Assert.AreEqual(GameDay.Day3, MainMenuUI.GetSavedDayCheckpoint());
                    Assert.AreEqual(0, inner.SaveCount, "SaveDayCheckpoint must route to JSON SaveStorageService, not PreferenceStore.");
                    Assert.IsFalse(inner.HasKey("Canal420_SavedDay"));
                    Assert.IsFalse(outer.HasKey("Canal420_SavedDay"));
                    Assert.IsTrue(Canal420.Core.Persistence.SaveStorageService.HasSaveSlot());
                    Assert.IsTrue(System.IO.File.Exists(Canal420.Core.Persistence.SaveStorageService.PrimarySlotPath));

                    GameSettingsUI settings = Object.FindAnyObjectByType<GameSettingsUI>();
                    Assert.IsNotNull(settings);
                    float prevVol = settings.CurrentVolumeRef;
                    try
                    {
                        settings.ApplyAllSettingsImmediate(playAudioTick: false, savePrefs: true);
                        Assert.IsTrue(inner.HasKey(GameSettingsUI.PrefKeyVolume));
                        Assert.IsTrue(inner.HasKey(PlayerController.PrefKeyFov));
                        Assert.IsFalse(outer.HasKey(GameSettingsUI.PrefKeyVolume));
                    }
                    finally
                    {
                        Assert.AreEqual(prevVol, settings.CurrentVolumeRef, 0.0001f);
                    }
                }

                // Inner scope disposed cleanly -> outer restored
                Assert.AreSame(outer, PreferenceStore.CurrentBackend);
                Assert.AreEqual(42, PreferenceStore.GetInt("k_int"));

                PreferenceStore.DeleteKey("k_int");
                Assert.IsFalse(PreferenceStore.HasKey("k_int"));
                PreferenceStore.DeleteAll();
                Assert.AreEqual(0, outer.KeyCount);
            }

            // Note: outer [SetUp] scope is still active during this [Test]; verify nested dispose restored it
            Assert.IsTrue(PreferenceStore.IsUsingTestBackend);

            // Verify PlayMode SetUp/TearDown cleanup order restores UnityPlayerPrefsBackend unconditionally
            IPreferencesBackend savedSetUpBackend = PreferenceStore.CurrentBackend;
            try
            {
                PreferenceStore.ResetBackend();
                Assert.IsFalse(PreferenceStore.IsUsingTestBackend);

                IDisposable pmScope = PreferenceStore.OverrideForTests(new InMemoryPreferencesBackend());
                PreferenceStore.SetSessionInMemoryBackendForTests(true);
                Assert.IsTrue(PreferenceStore.IsUsingTestBackend);

                pmScope.Dispose();
                PreferenceStore.SetSessionInMemoryBackendForTests(false);
                PreferenceStore.ResetBackend();
                Assert.IsFalse(PreferenceStore.IsUsingTestBackend,
                    "PlayMode SetUp/TearDown cleanup order must restore UnityPlayerPrefsBackend unconditionally.");
            }
            finally
            {
                PreferenceStore.SetSessionInMemoryBackendForTests(false);
                testPrefsScope?.Dispose();
                testPrefsScope = PreferenceStore.OverrideForTests(savedSetUpBackend ?? new InMemoryPreferencesBackend());
            }
        }


        [Test, Category("B2_01")]
        public void B2_01_ModalCoordinatorStackBaselineRestoreDebounceAndClearAll()
        {
            var env = new FakeModalEnvironment
            {
                FrameCount = 50,
                TimeScale = 1f,
                AudioPaused = false,
                CanMove = true,
                CanLook = true,
                CursorLocked = true
            };

            using (ModalCoordinator.OverrideEnvironmentForTests(env))
            {
                Assert.AreEqual(0, ModalCoordinator.StackDepth);
                Assert.IsFalse(ModalCoordinator.IsBlockingModalOpen);

                // 0 -> 1: DocumentReader captures baseline and disables controls without pausing world time.
                ModalCoordinator.PushModal(ModalId.DocumentReader);
                Assert.AreEqual(1, ModalCoordinator.StackDepth);
                Assert.IsTrue(ModalCoordinator.IsBlockingModalOpen);
                Assert.IsFalse(env.CanMove);
                Assert.IsFalse(env.CanLook);
                Assert.IsFalse(env.CursorLocked);
                Assert.AreEqual(1f, env.TimeScale, 0.001f);
                Assert.IsFalse(env.AudioPaused);

                // 1 -> 2: Nested Settings modal pauses world time & audio without overwriting 0->1 baseline.
                ModalCoordinator.PushModal(ModalId.Settings, pauseWorld: true);
                Assert.AreEqual(2, ModalCoordinator.StackDepth);
                Assert.AreEqual(0f, env.TimeScale, 0.001f);
                Assert.IsTrue(env.AudioPaused);

                // 2 -> 1: Popping Settings restores outer modal's unpaused environment while keeping controls locked.
                env.FrameCount = 60;
                Assert.IsTrue(ModalCoordinator.PopModal(ModalId.Settings, restoreControls: true, suppressInteractionSeconds: 0.20f));
                Assert.AreEqual(1, ModalCoordinator.StackDepth);
                Assert.IsTrue(ModalCoordinator.IsBlockingModalOpen);
                Assert.AreEqual(1f, env.TimeScale, 0.001f);
                Assert.IsFalse(env.AudioPaused);
                Assert.IsFalse(env.CanMove);
                Assert.IsFalse(env.CanLook);
                Assert.IsTrue(ModalCoordinator.WasModalClosedRecently(2));
                Assert.AreEqual(0.20f, env.LastSuppressSeconds, 0.001f);

                // 1 -> 0: Popping outer modal restores baseline controls & clears blocking flag.
                env.FrameCount = 70;
                Assert.IsTrue(ModalCoordinator.PopModal(ModalId.DocumentReader, restoreControls: true, suppressInteractionSeconds: 0.26f));
                Assert.AreEqual(0, ModalCoordinator.StackDepth);
                Assert.IsFalse(ModalCoordinator.IsBlockingModalOpen);
                Assert.IsTrue(env.CanMove);
                Assert.IsTrue(env.CanLook);
                Assert.IsTrue(env.CursorLocked);
                Assert.AreEqual(0.26f, env.LastSuppressSeconds, 0.001f);

                // 2-frame post-close debounce window check
                Assert.IsTrue(ModalCoordinator.WasModalClosedRecently(2));
                env.FrameCount = 72;
                Assert.IsTrue(ModalCoordinator.WasModalClosedRecently(2));
                env.FrameCount = 73;
                Assert.IsFalse(ModalCoordinator.WasModalClosedRecently(2));

                // Restricted-look safety on restore & atomic ClearAllModals()
                env.IsRestrictedLook = true;
                ModalCoordinator.PushModal(ModalId.MainMenu, forceTimeScaleOneWhenTop: true);
                ModalCoordinator.PushModal(ModalId.Settings, pauseWorld: false);
                Assert.AreEqual(2, ModalCoordinator.StackDepth);
                ModalCoordinator.ClearAllModals(restoreControls: true);
                Assert.AreEqual(0, ModalCoordinator.StackDepth);
                Assert.IsFalse(ModalCoordinator.IsBlockingModalOpen);
                Assert.AreEqual(1f, env.TimeScale, 0.001f);
                Assert.IsFalse(env.AudioPaused);
                Assert.IsFalse(env.CanMove, "IsRestrictedLook must keep movement disabled on restore.");
                Assert.IsTrue(env.CanLook);
            }
        }


        [Test, Category("B2_02")]
        public void B2_02_DayManagerLeanDecompositionSettingsStoreAndZeroResourcesFindAll()
        {
            // 1. DayManager < 4,000 LOC & zero UnityEngine.UI dependency
            string dayMgrPath = Canal420AssetPaths.ResolveProjectPath(Canal420AssetPaths.ScriptsFolder + "/Core/DayManager.cs");
            string dayMgrSrc = File.ReadAllText(dayMgrPath);
            int dayMgrLines = dayMgrSrc.Split('\n').Length;
            Assert.Less(dayMgrLines, 4000, $"DayManager.cs must be < 4,000 LOC post-B2-02 (found {dayMgrLines}).");
            StringAssert.DoesNotContain("using UnityEngine.UI;", dayMgrSrc, "DayManager.cs must have zero UnityEngine.UI dependency.");

            // 2. GameManager has extracted controllers + InventoryInspectorUI wired with 7 preview targets
            GameObject gm = GameObject.Find("GameManager");
            Assert.IsNotNull(gm, "GameManager missing.");
            DayManager dm = gm.GetComponent<DayManager>();
            Day3ConditionController cond = gm.GetComponent<Day3ConditionController>();
            DayTransitionOverlay overlay = gm.GetComponent<DayTransitionOverlay>();
            InventoryInspectorUI inv = gm.GetComponent<InventoryInspectorUI>();
            Assert.IsNotNull(dm);
            Assert.IsNotNull(cond, "Day3ConditionController missing on GameManager.");
            Assert.IsNotNull(overlay, "DayTransitionOverlay missing on GameManager.");
            Assert.IsNotNull(inv, "InventoryInspectorUI missing on GameManager.");
            Assert.IsNotNull(overlay.StudioLogoTexture, "DayTransitionOverlay.StudioLogoTexture must be wired.");

            Assert.AreSame(cond, dm.ConditionControllerRef, "DayManager.conditionController must reference GameManager's Day3ConditionController.");
            Assert.AreSame(overlay, dm.TransitionOverlayRef, "DayManager.transitionOverlay must reference GameManager's DayTransitionOverlay.");

            var targetsList = inv.SerializedPreviewTargetsRef;
            Assert.IsNotNull(targetsList);
            Assert.AreEqual(7, targetsList.Count, "InventoryInspectorUI must serialize all 7 preview targets.");
            for (int i = 0; i < targetsList.Count; i++)
            {
                Assert.IsFalse(string.IsNullOrEmpty(targetsList[i].targetName));
                Assert.IsNotNull(targetsList[i].targetObject, $"Preview target '{targetsList[i].targetName}' must not be null.");
            }

            // 3. Zero Resources.FindObjectsOfTypeAll & single RuntimeBootstrap AfterSceneLoad across runtime scripts
            string scriptsRoot = Canal420AssetPaths.ResolveProjectPath(Canal420AssetPaths.ScriptsFolder);
            string[] runtimeFiles = Directory.GetFiles(scriptsRoot, "*.cs", SearchOption.AllDirectories);
            int afterSceneLoadCount = 0;
            for (int i = 0; i < runtimeFiles.Length; i++)
            {
                string normPath = runtimeFiles[i].Replace('\\', '/');
                if (normPath.Contains("/Editor/")) continue;
                string src = File.ReadAllText(runtimeFiles[i]);
                StringAssert.DoesNotContain("Resources.FindObjectsOfTypeAll", src, $"Resources.FindObjectsOfTypeAll must not appear in {Path.GetFileName(normPath)}.");
                if (src.Contains("RuntimeInitializeLoadType.AfterSceneLoad"))
                {
                    afterSceneLoadCount++;
                    StringAssert.EndsWith("/RuntimeBootstrap.cs", normPath, "Only RuntimeBootstrap.cs may declare AfterSceneLoad.");
                }
            }
            Assert.AreEqual(1, afterSceneLoadCount, "Exactly 1 deterministic AfterSceneLoad bootstrap must exist.");

            // 4. SettingsStore typed clamp/round-trip parity across all 16 settings keys via PreferenceStore
            SettingsStore.SetVolume(1.5f);
            Assert.AreEqual(1f, SettingsStore.GetVolume(), 0.0001f);
            SettingsStore.SetBrightness(0.75f);
            Assert.AreEqual(0.75f, SettingsStore.GetBrightness(), 0.0001f);
            SettingsStore.SetQualityTier(9);
            Assert.AreEqual(3, SettingsStore.GetQualityTier());
            SettingsStore.SetResolutionPreset(2);
            Assert.AreEqual(2, SettingsStore.GetResolutionPreset());
            SettingsStore.SetCustomResolution(1920, 1080);
            Assert.IsTrue(SettingsStore.TryGetCustomResolution(out int rw, out int rh));
            Assert.AreEqual(1920, rw);
            Assert.AreEqual(1080, rh);
            SettingsStore.ClearCustomResolution();
            Assert.IsFalse(SettingsStore.TryGetCustomResolution(out _, out _));
            SettingsStore.SetDisplayMode(1);
            Assert.AreEqual(1, SettingsStore.GetDisplayMode());
            SettingsStore.SetBrightShadows(true);
            Assert.IsTrue(SettingsStore.GetBrightShadows());
            SettingsStore.SetVSyncEnabled(false);
            Assert.IsFalse(SettingsStore.GetVSyncEnabled());
            SettingsStore.SetAntiAliasing(1);
            Assert.AreEqual(1, SettingsStore.GetAntiAliasing());
            SettingsStore.SetSubtitleScale(2.0f);
            Assert.AreEqual(1.35f, SettingsStore.GetSubtitleScale(), 0.0001f);
            SettingsStore.SetInstantSubtitles(true);
            Assert.IsTrue(SettingsStore.GetInstantSubtitles());
            SettingsStore.SetSensitivity(5.0f);
            Assert.AreEqual(3.0f, SettingsStore.GetSensitivity(), 0.0001f);
            SettingsStore.SetInvertY(true);
            Assert.IsTrue(SettingsStore.GetInvertY());
            SettingsStore.SetFov(99f);
            Assert.AreEqual(85f, SettingsStore.GetFov(), 0.0001f);
            SettingsStore.SetHeadbobScale(2.0f);
            Assert.AreEqual(1.5f, SettingsStore.GetHeadbobScale(), 0.0001f);

            // 5. SubsystemRegistration coverage across static-owning runtime types
            Type[] expectedResetTypes =
            {
                typeof(PlayerController),
                typeof(DayManager),
                typeof(InteriorLightingController),
                typeof(Day3ConditionController),
                typeof(DayTransitionOverlay),
                typeof(RuntimeBootstrap),
                typeof(InventoryState),
                typeof(ModalCoordinator),
                typeof(ObjectiveHUD),
                typeof(MainMenuUI),
                typeof(DocumentJournalUI),
                typeof(InventoryInspectorUI),
                typeof(GameSettingsUI),
                typeof(SanityEffects),
                typeof(InteractionSystem),
                typeof(Canal420AudioManager),
                typeof(HorrorScreenOverlay),
                typeof(ProceduralCRTFeed),
                typeof(SafeBoxPuzzle),
                typeof(InspectableObject),
                typeof(HallucinationTrigger),
                typeof(FallingPictureFrame),
                typeof(TVController),
                typeof(PreferenceStore),
                typeof(Canal420.Core.Persistence.SaveStorageService),
                typeof(InputFacade),
                typeof(LocalizationService)
            };
            for (int i = 0; i < expectedResetTypes.Length; i++)
            {
                Type t = expectedResetTypes[i];
                MethodInfo[] methods = t.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
                bool hasSubsystemReset = false;
                for (int m = 0; m < methods.Length; m++)
                {
                    var attr = methods[m].GetCustomAttribute<RuntimeInitializeOnLoadMethodAttribute>();
                    if (attr != null && attr.loadType == RuntimeInitializeLoadType.SubsystemRegistration)
                    {
                        hasSubsystemReset = true;
                        break;
                    }
                }
                Assert.IsTrue(hasSubsystemReset, $"{t.Name} must declare a SubsystemRegistration static reset method.");
            }
        }

        [Test]
        [Category("B2_04")]
        public void B2_04_SaveStorageServiceAtomicFallbackMigrationAndSkuParity()
        {
            // 1. Ensure test save root isolation is active and outside Application.persistentDataPath
            Assert.IsTrue(Canal420.Core.Persistence.SaveStorageService.IsUsingTestSaveRoot);
            Assert.IsFalse(Canal420.Core.Persistence.SaveStorageService.ActiveSaveRootDirectory
                .StartsWith(Path.GetFullPath(Application.persistentDataPath), StringComparison.OrdinalIgnoreCase));

            // 2. Atomic write + .bak rotation & corruption fallback
            var slot1 = new Canal420.Core.Persistence.SaveSlotData
            {
                currentDayIndex = 2,
                completedFlags = new List<string> { "checar_secretaria", "olhar_papeis" },
                discoveredDocumentIds = new List<string> { "papeis_tavares" },
                discoveredClueIds = new List<string> { "calendario_outubro_1995" },
                carryOverItemIds = new List<string> { "lanterna" },
                journalDocuments = new List<Canal420.Core.Persistence.SavedDocumentRecord>
                {
                    new Canal420.Core.Persistence.SavedDocumentRecord
                    {
                        title = "Balancete",
                        body = "Tavares cobrou ontem.",
                        style = (int)DocumentStyle.CorporateMemo,
                        dayDiscovered = 1
                    }
                },
                journalClues = new List<Canal420.Core.Persistence.SavedClueRecord>
                {
                    new Canal420.Core.Persistence.SavedClueRecord
                    {
                        id = "calendario_outubro_1995",
                        title = "Calendário Outubro/95",
                        detail = "29/10/1995 marcado.",
                        dayDiscovered = 1
                    }
                }
            };
            Assert.IsTrue(Canal420.Core.Persistence.SaveStorageService.SaveSlot(slot1));
            Assert.IsTrue(File.Exists(Canal420.Core.Persistence.SaveStorageService.PrimarySlotPath));
            Assert.IsFalse(File.Exists(Canal420.Core.Persistence.SaveStorageService.TempSlotPath), ".tmp must be consumed atomically.");

            var slot2 = new Canal420.Core.Persistence.SaveSlotData
            {
                currentDayIndex = 3,
                completedFlags = new List<string> { "checar_secretaria", "olhar_papeis", "energia_corredor_ativa" },
                discoveredDocumentIds = new List<string> { "papeis_tavares", "receita_tarja_preta" }
            };
            Assert.IsTrue(Canal420.Core.Persistence.SaveStorageService.SaveSlot(slot2));
            Assert.IsTrue(File.Exists(Canal420.Core.Persistence.SaveStorageService.BackupSlotPath), "Second save must rotate previous valid primary to .bak.");

            // Corrupt primary JSON -> must recover cleanly from .bak (Day 2)
            File.WriteAllText(Canal420.Core.Persistence.SaveStorageService.PrimarySlotPath, "{CORRUPT_JSON");
            Assert.IsTrue(Canal420.Core.Persistence.SaveStorageService.TryLoadSlot(
                out Canal420.Core.Persistence.SaveSlotData recovered, out bool recoveredFromBackup));
            Assert.IsTrue(recoveredFromBackup);
            Assert.IsNotNull(recovered);
            Assert.AreEqual(2, recovered.currentDayIndex);
            Assert.AreEqual(1, recovered.journalDocuments.Count);
            Assert.AreEqual("Balancete", recovered.journalDocuments[0].title);

            // 3. One-time legacy PreferenceStore Canal420_SavedDay migration
            Canal420.Core.Persistence.SaveStorageService.DeleteSlot();
            PreferenceStore.SetInt(Canal420.Core.Persistence.SaveStorageService.LegacyPrefKeySavedDay, 3);
            PreferenceStore.Save();

            Assert.IsTrue(Canal420.Core.Persistence.SaveStorageService.TryLoadSlot(
                out Canal420.Core.Persistence.SaveSlotData migrated, out bool migratedFromBackup));
            Assert.IsFalse(migratedFromBackup);
            Assert.IsNotNull(migrated);
            Assert.AreEqual(3, migrated.currentDayIndex);
            Assert.IsTrue(File.Exists(Canal420.Core.Persistence.SaveStorageService.PrimarySlotPath));
            Assert.IsFalse(PreferenceStore.HasKey(Canal420.Core.Persistence.SaveStorageService.LegacyPrefKeySavedDay),
                "Legacy key must be removed after one-time migration.");

            // 4. SKU boundary rules (CANAL420_DEMO vs Full 12-Day)
#if CANAL420_DEMO
            Assert.IsTrue(Canal420.Core.Campaign.CampaignSkuRules.IsDemoSku);
            Assert.AreEqual(4, Canal420.Core.Campaign.CampaignSkuRules.ActiveMaxDay);
            Assert.AreEqual(4, Canal420.Core.Campaign.CampaignSkuRules.ClampDayForActiveSku(9));
            Assert.IsFalse(Canal420.Core.Campaign.CampaignSkuRules.IsDayPermittedInActiveSku(5));
            Assert.IsTrue(Canal420.Core.Campaign.CampaignSkuRules.ShouldShowDemoEndScreenAfterDay(4, 12));
#else
            Assert.IsFalse(Canal420.Core.Campaign.CampaignSkuRules.IsDemoSku);
            Assert.AreEqual(12, Canal420.Core.Campaign.CampaignSkuRules.ActiveMaxDay);
            Assert.AreEqual(9, Canal420.Core.Campaign.CampaignSkuRules.ClampDayForActiveSku(9));
            Assert.IsTrue(Canal420.Core.Campaign.CampaignSkuRules.IsDayPermittedInActiveSku(12));
            Assert.IsFalse(Canal420.Core.Campaign.CampaignSkuRules.ShouldShowDemoEndScreenAfterDay(4, 12));
            Assert.IsTrue(Canal420.Core.Campaign.CampaignSkuRules.ShouldShowDemoEndScreenAfterDay(4, 4));
#endif

            // 5. CampaignCatalogSO Days 1..4 parity check
            Canal420.Core.Campaign.CampaignCatalogSO catalog = Canal420.Core.Campaign.CampaignCatalogSO.LoadDefault();
            Assert.IsNotNull(catalog, "Default CampaignCatalogSO must exist under Resources.");
            Assert.GreaterOrEqual(catalog.days.Count, 4);
            Assert.IsNotNull(catalog.GetDayDefinition(1));
            Assert.IsNotNull(catalog.GetDayDefinition(2));
            Assert.IsNotNull(catalog.GetDayDefinition(3));
            Assert.IsNotNull(catalog.GetDayDefinition(4));
            Assert.AreEqual(8, catalog.itemCatalog.Count, "All 8 canonical items must be cataloged.");
            Assert.GreaterOrEqual(catalog.documentCatalog.Count, 5);
            for (int i = 0; i < catalog.itemCatalog.Count; i++)
            {
                var itemDef = catalog.itemCatalog[i];
                Assert.IsNotNull(itemDef);
                Assert.IsNotNull(InventoryState.GetItemDefinition(itemDef.itemId),
                    $"ItemDefinitionSO '{itemDef.itemId}' must exist in InventoryState catalog.");
            }
        }

        [Test]
        [Category("B2_05")]
        public void B2_05_LocalizationParityReducedFlashingAudioBusesAndInputRebind()
        {
            // 1. 100% key parity between pt-BR.json and en-US.json (zero missing/empty keys)
            List<string> ptKeys = LocalizationService.GetAllKeys(LocalizationService.PtBr);
            List<string> enKeys = LocalizationService.GetAllKeys(LocalizationService.EnUs);
            Assert.Greater(ptKeys.Count, 50, "pt-BR localization table must contain core UI/script keys.");
            CollectionAssert.AreEquivalent(ptKeys, enKeys, "pt-BR and en-US localization tables must have 100% key parity.");

            for (int i = 0; i < ptKeys.Count; i++)
            {
                string key = ptKeys[i];
                Assert.IsTrue(LocalizationService.TryGetRawValue(LocalizationService.PtBr, key, out string ptVal));
                Assert.IsTrue(LocalizationService.TryGetRawValue(LocalizationService.EnUs, key, out string enVal));
                Assert.IsFalse(string.IsNullOrWhiteSpace(ptVal), $"Empty pt-BR value for key '{key}'.");
                Assert.IsFalse(string.IsNullOrWhiteSpace(enVal), $"Empty en-US value for key '{key}'.");
            }

            // 1b. Every localization key in pt-BR.json must be actively referenced in C# (zero dead/orphan JSON keys)
            string scriptsRoot = Canal420AssetPaths.ResolveProjectPath(Canal420AssetPaths.ScriptsFolder);
            string[] csFiles = Directory.GetFiles(scriptsRoot, "*.cs", SearchOption.AllDirectories);
            var csCorpus = new StringBuilder();
            for (int i = 0; i < csFiles.Length; i++)
            {
                csCorpus.AppendLine(File.ReadAllText(csFiles[i], Encoding.UTF8));
            }
            string allCs = csCorpus.ToString();
            for (int i = 0; i < ptKeys.Count; i++)
            {
                Assert.IsTrue(allCs.Contains($"\"{ptKeys[i]}\"", StringComparison.Ordinal),
                    $"Localization key '{ptKeys[i]}' in pt-BR.json is not referenced in Assets/Scripts/ (orphan key).");
            }

            // 2. Verbatim PT-BR parity check against roteiro_completo_canal_420.md
            string roteiroPath = Canal420AssetPaths.ResolveProjectPath("roteiro_completo_canal_420.md");
            Assert.IsTrue(File.Exists(roteiroPath), "roteiro_completo_canal_420.md missing.");
            string roteiroText = File.ReadAllText(roteiroPath, Encoding.UTF8);
            string[] verbatimKeys =
            {
                "menu.continue", "menu.new_game", "menu.play", "menu.options", "menu.quit",
                "menu.end_subtitle", "journal.title", "inv.title", "safe.header",
                "day1.card_title", "day1.card_subtitle", "day2.card_title", "day2.card_subtitle",
                "day3.card_title", "day3.card_subtitle"
            };
            for (int i = 0; i < verbatimKeys.Length; i++)
            {
                Assert.IsTrue(LocalizationService.TryGetRawValue(LocalizationService.PtBr, verbatimKeys[i], out string v));
                StringAssert.Contains(v, roteiroText, $"pt-BR key '{verbatimKeys[i]}' diverged from roteiro_completo_canal_420.md.");
            }

            // 3. Language switching pt-BR <-> en-US updates GameSettingsUI rendered Text across all 4 tabs
            GameObject settingsHost = new GameObject("TempSettings_B2_05_Loc");
            try
            {
                GameSettingsUI settings = settingsHost.AddComponent<GameSettingsUI>();
                settings.BuildUIIfNeededForTests();
                GameObject root = settings.CanvasRootRef;
                Assert.IsNotNull(root);

                settings.SetLanguageForTests(LocalizationService.EnUs);
                Assert.AreEqual("Continue", LocalizationService.Get("menu.continue"));
                Assert.AreEqual("en-US", SettingsStore.GetLanguage());
                // Video tab rendered texts
                Assert.AreEqual("Brightness", FindChildRecursive(root.transform, "Brightness_Label").GetComponent<UnityEngine.UI.Text>().text);
                Assert.AreEqual("Graphics quality", FindChildRecursive(root.transform, "Quality_Label").GetComponent<UnityEngine.UI.Text>().text);
                Assert.AreEqual("Anti-aliasing", FindChildRecursive(root.transform, "AA_Label").GetComponent<UnityEngine.UI.Text>().text);
                Assert.AreEqual("Resolution", FindChildRecursive(root.transform, "Resolution_Label").GetComponent<UnityEngine.UI.Text>().text);
                Assert.AreEqual("Display mode", FindChildRecursive(root.transform, "DisplayMode_Label").GetComponent<UnityEngine.UI.Text>().text);
                Assert.AreEqual("VSync", FindChildRecursive(root.transform, "VSync_Label").GetComponent<UnityEngine.UI.Text>().text);
                Assert.AreEqual("Brighter shadows", FindChildRecursive(root.transform, "BrightShadows_Label").GetComponent<UnityEngine.UI.Text>().text);
                Assert.AreEqual("Reduce flashing", FindChildRecursive(root.transform, "ReducedFlashing_Label").GetComponent<UnityEngine.UI.Text>().text);
                // Audio tab rendered texts
                Assert.AreEqual("Master volume", FindChildRecursive(root.transform, "Audio_Label").GetComponent<UnityEngine.UI.Text>().text);
                Assert.AreEqual("Voice / TV", FindChildRecursive(root.transform, "VoiceTVBus_Label").GetComponent<UnityEngine.UI.Text>().text);
                Assert.AreEqual("Ambience / SFX", FindChildRecursive(root.transform, "AmbienceSfxBus_Label").GetComponent<UnityEngine.UI.Text>().text);
                Assert.AreEqual("Horror stingers", FindChildRecursive(root.transform, "StingersBus_Label").GetComponent<UnityEngine.UI.Text>().text);
                Assert.AreEqual("Subtitle size", FindChildRecursive(root.transform, "SubScale_Label").GetComponent<UnityEngine.UI.Text>().text);
                Assert.AreEqual("Instant subtitles", FindChildRecursive(root.transform, "InstantSubtitles_Label").GetComponent<UnityEngine.UI.Text>().text);
                // Controls tab rendered texts
                Assert.AreEqual("Sensitivity", FindChildRecursive(root.transform, "Sensitivity_Label").GetComponent<UnityEngine.UI.Text>().text);
                Assert.AreEqual("Field of view", FindChildRecursive(root.transform, "Fov_Label").GetComponent<UnityEngine.UI.Text>().text);
                Assert.AreEqual("Camera bob", FindChildRecursive(root.transform, "Headbob_Label").GetComponent<UnityEngine.UI.Text>().text);
                Assert.AreEqual("Invert Y axis", FindChildRecursive(root.transform, "InvertY_Label").GetComponent<UnityEngine.UI.Text>().text);
                Assert.AreEqual("Flashlight", FindChildRecursive(root.transform, "Act_Flashlight").GetComponent<UnityEngine.UI.Text>().text);
                // Game tab rendered texts
                Assert.AreEqual("Language", FindChildRecursive(root.transform, "Language_Label").GetComponent<UnityEngine.UI.Text>().text);
                Assert.AreEqual("Quit game", FindChildRecursive(root.transform, "Btn_QuitGame").GetComponentInChildren<UnityEngine.UI.Text>().text);

                settings.SetLanguageForTests(LocalizationService.PtBr);
                Assert.AreEqual("Continuar", LocalizationService.Get("menu.continue"));
                Assert.AreEqual("Brilho", FindChildRecursive(root.transform, "Brightness_Label").GetComponent<UnityEngine.UI.Text>().text);
                Assert.AreEqual("Volume geral (Master)", FindChildRecursive(root.transform, "Audio_Label").GetComponent<UnityEngine.UI.Text>().text);
                Assert.AreEqual("Sensibilidade", FindChildRecursive(root.transform, "Sensitivity_Label").GetComponent<UnityEngine.UI.Text>().text);
                Assert.AreEqual("Idioma", FindChildRecursive(root.transform, "Language_Label").GetComponent<UnityEngine.UI.Text>().text);
            }
            finally
            {
                LocalizationService.SetLanguage(LocalizationService.PtBr, savePrefs: false);
                Object.DestroyImmediate(settingsHost);
            }

            // 4. Reduced Flashing strobe clamping in HorrorScreenOverlay
            var overlayGo = new GameObject("TempHorrorOverlay_B205");
            try
            {
                HorrorScreenOverlay overlay = overlayGo.AddComponent<HorrorScreenOverlay>();
                SettingsStore.SetReducedFlashing(false);
                overlay.TriggerSubliminalFlash(SubliminalType.Date1009, 0.095f, 0.65f);
                Assert.AreEqual(0.65f, overlay.FlashMaxAlphaRef, 0.001f);

                SettingsStore.SetReducedFlashing(true);
                overlay.TriggerSubliminalFlash(SubliminalType.Date1009, 0.095f, 0.65f);
                Assert.LessOrEqual(overlay.FlashMaxAlphaRef, 0.14f, "Reduced Flashing must clamp subliminal flash alpha <= 0.14f.");
                overlay.TriggerHighContrastStrobeFrame(0.10f);
                Assert.LessOrEqual(overlay.FlashMaxAlphaRef, 0.14f, "Reduced Flashing must clamp high-contrast strobe alpha <= 0.14f.");
            }
            finally
            {
                SettingsStore.SetReducedFlashing(false);
                Object.DestroyImmediate(overlayGo);
            }

            // 5. AudioBus group defaults (1.0f ADR-005 parity) & live group propagation
            Canal420AudioManager audio = Object.FindAnyObjectByType<Canal420AudioManager>();
            Assert.IsNotNull(audio);
            Assert.AreEqual(1.0f, SettingsStore.GetVoiceTVBusVolume(), 0.001f);
            Assert.AreEqual(1.0f, SettingsStore.GetAmbienceSfxBusVolume(), 0.001f);
            Assert.AreEqual(1.0f, SettingsStore.GetHorrorStingersBusVolume(), 0.001f);
            try
            {
                audio.ApplyGroupedBusVolumes(0.50f, 0.25f, 0.10f);
                Assert.AreEqual(0.50f, audio.GetBusEffectiveGain(AudioBus.Voice), 0.001f);
                Assert.AreEqual(0.50f, audio.GetBusEffectiveGain(AudioBus.TV), 0.001f);
                Assert.AreEqual(0.25f, audio.GetBusEffectiveGain(AudioBus.Ambience), 0.001f);
                Assert.AreEqual(0.25f, audio.GetBusEffectiveGain(AudioBus.Diegetic3D), 0.001f);
                Assert.AreEqual(0.25f, audio.GetBusEffectiveGain(AudioBus.Footsteps), 0.001f);
                Assert.AreEqual(0.25f, audio.GetBusEffectiveGain(AudioBus.UI), 0.001f);
                Assert.AreEqual(0.10f, audio.GetBusEffectiveGain(AudioBus.HorrorStingers), 0.001f);
            }
            finally
            {
                audio.ApplyGroupedBusVolumes(1f, 1f, 1f);
            }

            // 6. InputFacade binding override round-trip + Reset to Defaults
            Assert.IsNotNull(InputFacade.RuntimeAsset);
            InputFacade.ResetAllBindingsToDefault(saveToSettings: true);
            string defaultFlashlight = InputFacade.GetBindingDisplayString(GameVerb.Flashlight);
            Assert.AreEqual("F", defaultFlashlight, StringComparer.OrdinalIgnoreCase.Compare(defaultFlashlight, "F") == 0 ? "OK" : $"Expected F, got {defaultFlashlight}");
            Assert.IsTrue(InputFacade.ApplyBindingOverride(GameVerb.Flashlight, "<Keyboard>/g", saveToSettings: true));
            Assert.IsTrue(InputFacade.HasCustomOverride(GameVerb.Flashlight));
            Assert.IsFalse(string.IsNullOrEmpty(SettingsStore.GetInputBindingsJson()));
            StringAssert.AreEqualIgnoringCase("G", InputFacade.GetBindingDisplayString(GameVerb.Flashlight));
            InputFacade.ResetAllBindingsToDefault(saveToSettings: true);
            Assert.IsFalse(InputFacade.HasCustomOverride(GameVerb.Flashlight));
            StringAssert.AreEqualIgnoringCase("F", InputFacade.GetBindingDisplayString(GameVerb.Flashlight));
        }

        [Test]
        [Category("B3_04")]
        public void B3_04_InteractionCachingNestedCanvasesAndLazyOverlayTextures()
        {
            // 1. InspectableObject caches NormalizedTaskId and reread prompt across Configure* calls
            var inspGo = new GameObject("TempInsp_B3_04");
            try
            {
                InspectableObject insp = inspGo.AddComponent<InspectableObject>();
                insp.ConfigureTask("  Papel_Test_01 ", "Ler aviso", "Aviso.", sound: FoleySoundId.None);
                Assert.AreEqual("papel_test_01", insp.NormalizedTaskId);
                Assert.AreEqual("Ler aviso", insp.GetInteractionPrompt());

                insp.ConfigureDocument("  Doc_Novo ", "Examinar ficha", "Ficha", "Texto", "Li.", style: DocumentStyle.HandwrittenNote);
                Assert.AreEqual("doc_novo", insp.NormalizedTaskId);
            }
            finally
            {
                Object.DestroyImmediate(inspGo);
            }

            // 2. InventoryState.HasDay3CorridorPower maintains atomic O(1) state
            InventoryState.ClearAll();
            Assert.IsFalse(InventoryState.HasDay3CorridorPower);
            InventoryState.AddItem(InventoryState.Day3CorridorPowerItemId);
            Assert.IsTrue(InventoryState.HasDay3CorridorPower);
            Assert.IsTrue(InventoryState.HasItem(InventoryState.Day3CorridorPowerItemId));
            InventoryState.RemoveItem(InventoryState.Day3CorridorPowerItemId);
            Assert.IsFalse(InventoryState.HasDay3CorridorPower);

            // 3. InteractionSystem HUD isolates rapid-update widgets onto nested Canvas components
            var interGo = new GameObject("TempInteraction_B3_04");
            try
            {
                InteractionSystem sys = interGo.AddComponent<InteractionSystem>();
                typeof(InteractionSystem).GetMethod("BuildRuntimeGreyboxHUD", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(sys, null);
                var canvasObj = typeof(InteractionSystem).GetField("runtimeCanvasObject", BindingFlags.Instance | BindingFlags.NonPublic)?.GetValue(sys) as GameObject;
                Assert.IsNotNull(canvasObj, "HUD_Interacao_Auto must exist.");
                foreach (string widgetName in new[] { "Crosshair_Dot", "Prompt_Text", "Subtitle_Container", "VHS_Pickup_Toast" })
                {
                    Transform child = FindChildRecursive(canvasObj.transform, widgetName);
                    Assert.IsNotNull(child, $"Missing HUD widget {widgetName}.");
                    Assert.IsNotNull(child.GetComponent<Canvas>(), $"Widget {widgetName} must own an isolated nested Canvas.");
                }
            }
            finally
            {
                Object.DestroyImmediate(interGo);
            }

            // 4. HorrorScreenOverlay must NOT eagerly generate all 6 textures on Awake before a trigger fires
            var overlayGo = new GameObject("TempOverlay_B3_04");
            try
            {
                HorrorScreenOverlay overlay = overlayGo.AddComponent<HorrorScreenOverlay>();
                typeof(HorrorScreenOverlay).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(overlay, null);
                var hollowField = typeof(HorrorScreenOverlay).GetField("texHollowEyes", BindingFlags.Instance | BindingFlags.NonPublic);
                var dateField = typeof(HorrorScreenOverlay).GetField("texDate1009", BindingFlags.Instance | BindingFlags.NonPublic);
                var panicField = typeof(HorrorScreenOverlay).GetField("texPanicEdge", BindingFlags.Instance | BindingFlags.NonPublic);
                Assert.IsNull(hollowField?.GetValue(overlay), "texHollowEyes must lazy-allocate on first use.");
                Assert.IsNull(dateField?.GetValue(overlay), "texDate1009 must lazy-allocate on first use.");
                Assert.IsNull(panicField?.GetValue(overlay), "texPanicEdge must lazy-allocate on first panic.");

                overlay.TriggerSubliminalFlash(SubliminalType.Date1009, 0.095f, 0.40f);
                Assert.IsNotNull(dateField?.GetValue(overlay), "texDate1009 must generate when Date1009 flash triggers.");
                Assert.IsNull(hollowField?.GetValue(overlay), "Unused subliminal textures must remain unallocated.");
            }
            finally
            {
                Object.DestroyImmediate(overlayGo);
            }
        }

        [Test]
        [Category("B5_01")]
        public void B5_01_CommercialBuildProfilesLinkXmlPlatformServiceAndSettings()
        {
            // 1. Build Profiles (Windows.asset & macOS.asset) populate m_Scenes with SampleScene.unity
            BuildProfile winProfile = AssetDatabase.LoadAssetAtPath<BuildProfile>(Canal420AssetPaths.WindowsBuildProfileAssetPath);
            BuildProfile macProfile = AssetDatabase.LoadAssetAtPath<BuildProfile>(Canal420AssetPaths.MacOSBuildProfileAssetPath);
            Assert.IsNotNull(winProfile, $"Missing Windows BuildProfile at {Canal420AssetPaths.WindowsBuildProfileAssetPath}.");
            Assert.IsNotNull(macProfile, $"Missing macOS BuildProfile at {Canal420AssetPaths.MacOSBuildProfileAssetPath}.");
            Assert.IsTrue(winProfile.overrideGlobalScenes, "Windows BuildProfile must override global scene list.");
            Assert.IsTrue(macProfile.overrideGlobalScenes, "macOS BuildProfile must override global scene list.");
            Assert.IsNotNull(winProfile.scenes);
            Assert.IsNotNull(macProfile.scenes);
            Assert.IsTrue(System.Array.Exists(winProfile.scenes, s => s != null && s.enabled && s.path == Canal420AssetPaths.SampleScenePath),
                "Windows BuildProfile m_Scenes must contain enabled SampleScene.unity.");
            Assert.IsTrue(System.Array.Exists(macProfile.scenes, s => s != null && s.enabled && s.path == Canal420AssetPaths.SampleScenePath),
                "macOS BuildProfile m_Scenes must contain enabled SampleScene.unity.");

            // Verify macOS BuildProfile keeps ARM64 architecture (PDR-P04)
            var macProfileSo = new SerializedObject(macProfile);
            SerializedProperty archProp = macProfileSo.FindProperty("m_PlatformBuildProfile.m_Architecture");
            Assert.IsNotNull(archProp, "macOS BuildProfile m_PlatformBuildProfile.m_Architecture property missing.");
            Assert.AreEqual(1, archProp.intValue, "macOS BuildProfile must remain ARM64-only (m_Architecture == 1).");

            // 2. Assets/link.xml exists and parses cleanly preserving Persistence, Platform, Campaign, Localization & InputSystem
            string linkFullPath = Canal420AssetPaths.ResolveProjectPath(Canal420AssetPaths.LinkXmlAssetPath);
            Assert.IsTrue(File.Exists(linkFullPath), $"Missing {Canal420AssetPaths.LinkXmlAssetPath}.");
            var xml = new XmlDocument();
            xml.Load(linkFullPath);
            string rawXml = xml.OuterXml;
            StringAssert.Contains("Canal420.Core.Persistence", rawXml);
            StringAssert.Contains("Canal420.Core.Platform", rawXml);
            StringAssert.Contains("Canal420.Core.Campaign", rawXml);
            StringAssert.Contains("Canal420.Core.LocalizationService", rawXml);
            StringAssert.Contains("Unity.InputSystem", rawXml);
            StringAssert.Contains("com.rlabrecque.steamworks.net", rawXml);

            // 3. ProjectSettings commercial hardening
            Assert.IsTrue(PlayerSettings.resizableWindow, "PlayerSettings.resizableWindow must be enabled.");
            Assert.IsTrue(PlayerSettings.forceSingleInstance, "PlayerSettings.forceSingleInstance must be enabled.");
            Assert.AreEqual(StackTraceLogType.None, PlayerSettings.GetStackTraceLogType(LogType.Log), "Log stack traces must be None.");
            Assert.AreEqual(StackTraceLogType.None, PlayerSettings.GetStackTraceLogType(LogType.Warning), "Warning stack traces must be None.");
            Assert.AreEqual(StackTraceLogType.ScriptOnly, PlayerSettings.GetStackTraceLogType(LogType.Error), "Error stack traces must remain ScriptOnly.");

            Assert.IsFalse(PlayerSettings.GetUseDefaultGraphicsAPIs(BuildTarget.StandaloneOSX), "macOS Graphics API must be explicit.");
            GraphicsDeviceType[] macApis = PlayerSettings.GetGraphicsAPIs(BuildTarget.StandaloneOSX);
            Assert.IsTrue(macApis != null && macApis.Length == 1 && macApis[0] == GraphicsDeviceType.Metal, "macOS Graphics API must be Metal.");

            Assert.IsFalse(PlayerSettings.GetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64), "Windows Graphics API must be explicit.");
            GraphicsDeviceType[] winApis = PlayerSettings.GetGraphicsAPIs(BuildTarget.StandaloneWindows64);
            Assert.IsTrue(winApis != null && winApis.Length == 1 && winApis[0] == GraphicsDeviceType.Direct3D11, "Windows Graphics API must be Direct3D11.");

            // 4. Canal420BuildHelper CLI argument parsing
            Canal420BuildHelper.BuildConfig parsed = Canal420BuildHelper.ParseCliConfig(
                BuildTarget.StandaloneOSX,
                new[] { "-buildTarget", "Win64", "-buildVersion", "1.2.3", "-demoBuild", "true", "-outputPath", "Builds/Custom/Game.exe", "-scriptingBackend", "IL2CPP", "-noSyncRootApp" });
            Assert.AreEqual(BuildTarget.StandaloneWindows64, parsed.Target);
            Assert.AreEqual("1.2.3", parsed.BuildVersion);
            Assert.IsTrue(parsed.IsDemoBuild);
            Assert.AreEqual("Builds/Custom/Game.exe", parsed.OutputPath);
            Assert.AreEqual(ScriptingImplementation.IL2CPP, parsed.ScriptingBackendOverride);
            Assert.IsFalse(parsed.SyncRootMacBundle);

            // 5. NullPlatformService offline boundary + overlay event
            var offline = new NullPlatformService();
            Assert.AreEqual("Offline", offline.PlatformName);
            Assert.IsFalse(offline.IsInitialized);
            offline.Initialize();
            Assert.IsTrue(offline.IsInitialized);
            Assert.IsFalse(offline.UnlockAchievement("ach_test"));
            int overlayEvents = 0;
            bool lastOverlayState = false;
            offline.OnOverlayToggled += active => { overlayEvents++; lastOverlayState = active; };
            offline.SetOverlayActiveForTests(true);
            Assert.IsTrue(offline.IsOverlayActive);
            Assert.IsTrue(lastOverlayState);
            offline.SetOverlayActiveForTests(false);
            Assert.AreEqual(2, overlayEvents);
            offline.Shutdown();
            Assert.IsFalse(offline.IsInitialized);

            // 6. External macOS signing/notarization script exists outside Assets/
            string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            string signScript = Path.Combine(projectRoot, "Tools", "sign_notarize_macos.sh");
            Assert.IsTrue(File.Exists(signScript), "Missing Tools/sign_notarize_macos.sh.");
            string signText = File.ReadAllText(signScript);
            StringAssert.Contains("APPLE_SIGN_IDENTITY", signText);
            StringAssert.Contains("notarytool", signText);
        }
    }
}
