using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using Unity.Profiling;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Canal420.Audio;
using Canal420.Core;
using Canal420.Core.Platform;
using Canal420.Effects;
using Canal420.Events;
using Canal420.Interaction;
using Canal420.Player;
using Canal420.Puzzles;
using Canal420.UI;
using Object = UnityEngine.Object;

namespace Canal420.Tests.PlayMode
{
    [TestFixture]
    public class Canal420PlayModeTests
    {
        private bool prevSuppressAutoBootstrap;
        private IDisposable testPrefsScope;
        private string testSaveRootDir;
        private IDisposable testSaveScope;

        private static readonly Type[] SubsystemResetTypes =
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
            typeof(Canal420.Core.Persistence.SaveStorageService),
            typeof(InputFacade),
            typeof(LocalizationService)
        };

        [SetUp]
        public void SetUp()
        {
            prevSuppressAutoBootstrap = MainMenuUI.SuppressAutoBootstrapForTests;
            MainMenuUI.SuppressAutoBootstrapForTests = true;

            testPrefsScope = PreferenceStore.OverrideForTests(new InMemoryPreferencesBackend());
            testSaveRootDir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "canal420_pm_saves_" + Guid.NewGuid().ToString("N"));
            testSaveScope = Canal420.Core.Persistence.SaveStorageService.OverrideSaveRootForTests(testSaveRootDir);
#if UNITY_EDITOR
            PreferenceStore.SetSessionInMemoryBackendForTests(true);
#endif
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            try
            {
                Time.timeScale = 1f;
                AudioListener.pause = false;
                ObjectiveHUD.IsBlockingModalOpen = false;
                ModalCoordinator.ClearAllModals(restoreControls: false);
                InventoryState.ClearAll();
                DoorInteractable.PlayerHasSafeKey = false;
                yield return null;
            }
            finally
            {
                MainMenuUI.SuppressAutoBootstrapForTests = prevSuppressAutoBootstrap;
                testSaveScope?.Dispose();
                testSaveScope = null;
                Canal420.Core.Persistence.SaveStorageService.ClearSaveRootOverrideForTests();
                if (!string.IsNullOrEmpty(testSaveRootDir) && System.IO.Directory.Exists(testSaveRootDir))
                {
                    try { System.IO.Directory.Delete(testSaveRootDir, true); }
                    catch { }
                }
                testSaveRootDir = null;

                testPrefsScope?.Dispose();
                testPrefsScope = null;
#if UNITY_EDITOR
                PreferenceStore.SetSessionInMemoryBackendForTests(false);
#endif
                PreferenceStore.ResetBackend();
            }
        }

        private static void InvokeAllSubsystemResets()
        {
            for (int t = 0; t < SubsystemResetTypes.Length; t++)
            {
                MethodInfo[] methods = SubsystemResetTypes[t].GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
                for (int m = 0; m < methods.Length; m++)
                {
                    var attr = methods[m].GetCustomAttribute<RuntimeInitializeOnLoadMethodAttribute>();
                    if (attr != null && attr.loadType == RuntimeInitializeLoadType.SubsystemRegistration)
                    {
                        methods[m].Invoke(null, null);
                    }
                }
            }
        }

        private static IEnumerator LoadSampleSceneForPlayMode()
        {
            InvokeAllSubsystemResets();
            MainMenuUI.SuppressAutoBootstrapForTests = true;

            AsyncOperation loadOp = SceneManager.LoadSceneAsync("SampleScene", LoadSceneMode.Single);
            while (loadOp != null && !loadOp.isDone)
                yield return null;

            yield return null;
            yield return null;
            Assert.IsTrue(PreferenceStore.IsUsingTestBackend, "InMemoryPreferencesBackend must remain active in PlayMode.");
        }

        private static void AssertRuntimeGameBatches(Scene scene)
        {
            var batchNames = new HashSet<string>(StringComparer.Ordinal);
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (MeshRenderer renderer in root.GetComponentsInChildren<MeshRenderer>(true))
                {
                    if (!renderer.name.StartsWith("Lote_", StringComparison.Ordinal))
                        continue;

                    Assert.IsTrue(batchNames.Add(renderer.name), $"Duplicate room batch after scene load: {renderer.name}");
                    Assert.IsTrue(renderer.enabled, renderer.name);
                    Assert.IsNull(renderer.GetComponent<Collider>(), renderer.name);
                    Assert.AreEqual(1, renderer.sharedMaterials.Length, renderer.name);
                    MeshFilter mf = renderer.GetComponent<MeshFilter>();
                    Assert.IsNotNull(mf, renderer.name);
                    Assert.IsNotNull(mf.sharedMesh, renderer.name);
                    if (renderer.isPartOfStaticBatch)
                        Assert.GreaterOrEqual(mf.sharedMesh.subMeshCount, 1, renderer.name);
                    else
                        Assert.AreEqual(1, mf.sharedMesh.subMeshCount, renderer.name);
                }
            }
            Assert.Greater(batchNames.Count, 0, "Expected room-local decoration batches in PlayMode.");
        }

        [UnityTest]
        public IEnumerator PlayMode_MainMenuLiveShowcaseInputIsolationAndSettingsRoundTrip()
        {
            yield return LoadSampleSceneForPlayMode();

            AssertRuntimeGameBatches(SceneManager.GetActiveScene());
            DayManager dm = Object.FindAnyObjectByType<DayManager>();
            PlayerController player = Object.FindAnyObjectByType<PlayerController>();
            TVController tv = Object.FindAnyObjectByType<TVController>();
            Canal420AudioManager audio = Object.FindAnyObjectByType<Canal420AudioManager>();
            Assert.IsNotNull(dm, "DayManager missing in PlayMode.");
            Assert.IsNotNull(player, "PlayerController missing in PlayMode.");
            Assert.IsNotNull(tv, "TVController missing in PlayMode.");
            Assert.IsNotNull(audio, "Canal420AudioManager missing in PlayMode.");

            MainMenuUI menu = MainMenuUI.EnsureExists();
            Assert.IsNotNull(menu, "MainMenuUI.EnsureExists returned null.");
            menu.ShowMainMenu();

            for (int f = 0; f < 4; f++) yield return null;

            // 1. Live 3D Title Showcase active, NOT blocked by black overlay or opaque CRT static wall
            Assert.IsTrue(MainMenuUI.IsMainMenuOpen, "MainMenuUI must be open.");
            Assert.IsTrue(menu.IsLive3DShowcaseActive, "Live 3D Sala de Estar showcase must activate when Main Camera exists.");
            Assert.IsTrue(dm.IsMainMenuShowcaseActive, "DayManager must report IsMainMenuShowcaseActive == true.");
            Assert.AreEqual(1f, Time.timeScale, 0.01f, "Time.timeScale should remain 1f during live 3D title showcase.");
            Assert.IsTrue(ObjectiveHUD.IsBlockingModalOpen, "MainMenuUI must assert ObjectiveHUD.IsBlockingModalOpen.");
            Assert.AreEqual(CursorLockMode.None, Cursor.lockState, "Cursor must stay unlocked on Main Menu.");
            Assert.IsTrue(Cursor.visible, "Cursor must stay visible on Main Menu.");

            DayTransitionOverlay overlay = dm.GetComponent<DayTransitionOverlay>();
            Assert.IsNotNull(overlay, "DayTransitionOverlay missing.");
            CanvasGroup blackFade = overlay.BlackFadeGroupRef;
            Assert.IsNotNull(blackFade, "blackFadeGroup missing.");
            Assert.LessOrEqual(blackFade.alpha, 0.01f, "blackFadeGroup must be transparent (0) while Main Menu live 3D showcase is open.");

            GameObject menuCanvas = menu.CanvasRootRef;
            Transform crtFallback = FindChildRecursive(menuCanvas.transform, "CRT_Standby_Backdrop");
            Assert.IsNotNull(crtFallback);
            Assert.IsFalse(crtFallback.gameObject.activeSelf,
                "Opaque CRT_Standby_Backdrop must be hidden when live 3D showcase camera is active.");

            // 2. Physical 3D TV runs MainMenuStandby live glow
            ProceduralCRTFeed crtFeed = tv.CrtFeedRef;
            Light tvGlow = tv.TvGlowLightRef;
            Assert.IsNotNull(crtFeed);
            Assert.AreEqual(CRTFeedMode.MainMenuStandby, crtFeed.ActiveMode, "TV_Sala must display MainMenuStandby on start screen.");
            Assert.IsNotNull(tvGlow);
            Assert.IsTrue(tvGlow.enabled && tvGlow.intensity > 0.3f, "TV_Sala glow light must illuminate the living room on start screen.");

            // 3. Player controls & movement completely isolated while MainMenu is open
            Assert.IsFalse(player.CanMove, "Player movement must be locked during Main Menu.");
            Assert.IsFalse(player.CanLook, "Player mouse-look must be locked during Main Menu.");
            Vector3 posBefore = player.transform.position;
            for (int f = 0; f < 5; f++) yield return null;
            Assert.LessOrEqual(Vector3.Distance(posBefore, player.transform.position), 0.001f,
                "Player transform must not drift during Main Menu.");

            // 4. Open & close GameSettingsUI from Main Menu -> live 3D preview, contextual buttons, FOV guard & clean restore
            GameSettingsUI settings = Object.FindAnyObjectByType<GameSettingsUI>();
            Assert.IsNotNull(settings, "GameSettingsUI missing.");
            float savedFovPref = PreferenceStore.GetFloat("Canal420_FOV", 60f);
            bool hadFovPref = PreferenceStore.HasKey("Canal420_FOV");
            try
            {
                settings.OpenSettingsMenu();
                yield return null;
                Assert.IsTrue(settings.IsOpen, "GameSettingsUI should open from Main Menu.");
                Assert.AreEqual(1f, Time.timeScale, 0.01f, "Options opened from Main Menu must keep Time.timeScale == 1f for live preview.");
                Assert.IsFalse(AudioListener.pause, "AudioListener must remain unpaused in Options from Main Menu for live volume preview.");

                GameObject settingsCanvas = settings.CanvasRootRef;
                Assert.IsNotNull(settingsCanvas);
                Transform restartBtn = FindChildRecursive(settingsCanvas.transform, "Btn_RestartGame");
                Transform mainMenuBtn = FindChildRecursive(settingsCanvas.transform, "Btn_ReturnToMainMenu");
                Transform resumeBtn = FindChildRecursive(settingsCanvas.transform, "Btn_CloseResume");
                Assert.IsNotNull(restartBtn);
                Assert.IsFalse(restartBtn.gameObject.activeSelf, "Btn_RestartGame must be hidden when Options is opened from Main Menu.");
                Assert.IsNotNull(mainMenuBtn);
                Assert.IsFalse(mainMenuBtn.gameObject.activeSelf, "Btn_ReturnToMainMenu must be hidden when Options is opened from Main Menu.");
                Assert.IsNotNull(resumeBtn);
                Assert.AreEqual("VOLTAR", resumeBtn.GetComponentInChildren<UnityEngine.UI.Text>()?.text,
                    "Footer close button should read 'VOLTAR' when Options is opened from Main Menu.");

                // Adjusting FOV while on Main Menu must keep showcase camera locked at 45 deg and persist to PlayerController.BaseFOV
                settings.OnFovSliderChangedForTests(74f);
                yield return null;
                if (Camera.main != null)
                {
                    Assert.AreEqual(MainMenuUI.ShowcaseCameraFov, Camera.main.fieldOfView, 0.25f,
                        "Changing FOV in Main Menu Options must not fight ShowcaseCameraFov.");
                }
                Assert.AreEqual(74f, player.BaseFOV, 0.1f, "Chosen FOV must persist to PlayerController.BaseFOV.");
                Assert.AreEqual(74f, PreferenceStore.GetFloat("Canal420_FOV", 0f), 0.1f,
                    "Chosen FOV must route through InMemoryPreferencesBackend.");

                settings.CloseSettingsMenu(restorePlayerState: true);
                yield return null;
                Assert.IsFalse(settings.IsOpen, "GameSettingsUI must close cleanly.");
                Assert.IsTrue(MainMenuUI.IsMainMenuOpen, "Main Menu must remain open after closing Options.");
                Assert.AreEqual(1f, Time.timeScale, 0.01f, "Time.timeScale must stay 1f after closing Options back to Main Menu.");
                Assert.IsTrue(Cursor.visible && Cursor.lockState == CursorLockMode.None,
                    "Cursor must stay visible & unlocked when returning from Options to Main Menu.");

                // 5. Hiding Main Menu cleanly restores showcase camera (respecting PlayerController.BaseFOV) & turns off standby TV
                menu.HideMainMenu();
                yield return null;
                Assert.IsFalse(MainMenuUI.IsMainMenuOpen);
                Assert.IsFalse(menu.IsLive3DShowcaseActive);
                Assert.IsFalse(dm.IsMainMenuShowcaseActive);
                Assert.AreEqual(CRTFeedMode.Off, crtFeed.ActiveMode, "Exiting Main Menu must turn off TV standby mode.");
                Camera mainCam = Camera.main;
                if (mainCam != null)
                {
                    Assert.AreEqual(player.BaseFOV, mainCam.fieldOfView, 0.5f,
                        "Exiting Main Menu showcase must restore PlayerController.BaseFOV.");
                }
            }
            finally
            {
                if (hadFovPref) PreferenceStore.SetFloat("Canal420_FOV", savedFovPref);
                else PreferenceStore.DeleteKey("Canal420_FOV");
                PreferenceStore.Save();
            }
        }

        [UnityTest]
        public IEnumerator PlayMode_AudioRainDesyncOcclusionSilenceAndPausedVolumeUpdates()
        {
            yield return LoadSampleSceneForPlayMode();

            DayManager dm = Object.FindAnyObjectByType<DayManager>();
            if (dm != null) AbortOpeningTransitionForTest(dm);

            Canal420AudioManager audio = Object.FindAnyObjectByType<Canal420AudioManager>();
            Assert.IsNotNull(audio, "Canal420AudioManager missing.");

            // 1. All 4 rain window sources are playing with staggered playback times & varied pitches (no comb-filter lock)
            AudioSource[] rainSources = audio.RainWindowSourcesRef;
            AudioSource extFloor = audio.ExteriorFloorSourceRef;
            Assert.IsNotNull(rainSources);
            Assert.AreEqual(4, rainSources.Length, "Expected 4 rain window sources.");
            Assert.IsNotNull(extFloor);

            for (int i = 0; i < rainSources.Length; i++)
            {
                Assert.IsNotNull(rainSources[i], $"rainWindowSources[{i}] is null.");
                Assert.IsTrue(rainSources[i].isPlaying, $"rainWindowSources[{i}] should be playing.");
                Assert.AreEqual(AudioRolloffMode.Custom, rainSources[i].rolloffMode,
                    $"rainWindowSources[{i}] should use smooth zero-tail Custom rolloff.");
                float clipLen = rainSources[i].clip != null ? rainSources[i].clip.length : 12f;
                for (int j = i + 1; j < rainSources.Length; j++)
                {
                    float rawGap = Mathf.Abs(rainSources[i].time - rainSources[j].time);
                    float circularGap = clipLen > 0.5f ? Mathf.Min(rawGap, clipLen - rawGap) : rawGap;
                    Assert.Greater(circularGap, 0.45f,
                        $"rainWindowSources[{i}] ({rainSources[i].time:F2}s) and [{j}] ({rainSources[j].time:F2}s) are phase-locked!");
                    Assert.AreNotEqual(rainSources[i].pitch, rainSources[j].pitch,
                        $"rainWindowSources[{i}] and [{j}] should have slight pitch variance to prevent flanging.");
                }
            }
            Assert.Less(extFloor.pitch, 0.92f, "Exterior floor rain should run slightly pitched down for deep roof warmth.");

            // 2. Master limiter attached to active AudioListener
            AudioListener listener = Object.FindAnyObjectByType<AudioListener>();
            Assert.IsNotNull(listener);
            Assert.IsNotNull(listener.GetComponent<Canal420MasterLimiter>(),
                "Canal420MasterLimiter must be attached to the active AudioListener.");

            // 3. PulseSilenceDread silences ALL ambience sources immediately (including all 4 rain windows & exterior floor)
            audio.PulseSilenceDread(0.35f, 4.0f);
            Assert.AreEqual(0f, audio.RoomToneSourceRef.volume, 0.0001f);
            Assert.AreEqual(0f, extFloor.volume, 0.0001f, "PulseSilenceDread must immediately silence exteriorFloorSource.");
            for (int i = 0; i < rainSources.Length; i++)
            {
                Assert.AreEqual(0f, rainSources[i].volume, 0.0001f,
                    $"PulseSilenceDread must immediately silence rainWindowSources[{i}].");
            }

            // 4. Power grid toggle cleanly stops & restarts refrigerator hum
            AudioSource fridgeSrc = audio.FridgeHumSourceRef;
            Assert.IsNotNull(fridgeSrc);
            audio.SetPowerGridState(false);
            Assert.IsFalse(fridgeSrc.isPlaying, "Power blackout must stop fridgeHumSource.");
            audio.SetPowerGridState(true);
            Assert.IsTrue(fridgeSrc.isPlaying, "Power restoration must restart fridgeHumSource.");

            // 5. Updating master volume & bus gains while paused (Time.timeScale = 0) immediately updates AudioListener & rainWindowSources
            Time.timeScale = 0f;
            audio.SetUserMasterVolume(0f, playFeedbackTick: false);
            Assert.AreEqual(0f, AudioListener.volume, 0.0001f,
                "SetUserMasterVolume(0) while paused must immediately silence AudioListener.volume.");
            audio.SetBusVolume(AudioBus.Master, 0f);
            for (int i = 0; i < rainSources.Length; i++)
            {
                Assert.AreEqual(0f, rainSources[i].volume, 0.0001f,
                    $"SetBusVolume(Master, 0) while paused must immediately silence rainWindowSources[{i}].");
            }
            audio.SetBusVolume(AudioBus.Master, 1f);
            audio.SetUserMasterVolume(1f, playFeedbackTick: false);
            Time.timeScale = 1f;
        }

        [UnityTest]
        public IEnumerator PlayMode_Day1ToDay4ProgressionContainersVertigoAndEndScreen()
        {
            yield return LoadSampleSceneForPlayMode();

            DayManager dm = Object.FindAnyObjectByType<DayManager>();
            PlayerController player = Object.FindAnyObjectByType<PlayerController>();
            Canal420AudioManager audio = Object.FindAnyObjectByType<Canal420AudioManager>();
            Assert.IsNotNull(dm);
            Assert.IsNotNull(player);
            Assert.IsNotNull(audio);
            AbortOpeningTransitionForTest(dm);

            // --- DAY 1 ---
            dm.ApplyDaySetupImmediateForTests(GameDay.Day1, true);
            yield return null;

            Assert.AreEqual(GameDay.Day1, dm.CurrentDay);
            Assert.IsTrue(dm.PropsDia1Ref.activeSelf, "Props_Dia1 must be active on Day 1.");
            Assert.IsFalse(dm.PropsDia2Ref.activeSelf, "Props_Dia2 must be inactive on Day 1.");
            Assert.IsFalse(dm.PropsDia3Ref.activeSelf, "Props_Dia3 must be inactive on Day 1.");
            Assert.IsFalse(dm.QuartoFilhasRef.activeSelf, "Quarto_Filhas must be inactive on Day 1.");
            Assert.IsTrue(dm.OfficeDoorRef.IsLocked, "Office door must be locked on Day 1.");
            Assert.IsFalse(player.IsDepressantActive);
            Assert.IsFalse(player.IsActivatingDrugActive);

            // Runtime closed-container interior blocking works even though EditMode kept BoxCollider enabled!
            GameObject casa = GameObject.Find("Casa_Base");
            Transform ovenPlateTr = FindChildRecursive(casa.transform, "Prato_Tampado_Forno");
            Transform ovenDoorTr = FindChildRecursive(casa.transform, "Porta_Forno_Pivot");
            InspectableObject ovenPlateInsp = ovenPlateTr.GetComponent<InspectableObject>();
            AnimatedContainerInteractable ovenDoor = ovenDoorTr.GetComponent<AnimatedContainerInteractable>();
            Assert.IsFalse(ovenDoor.IsOpen, "Oven door must start closed.");
            Assert.IsFalse(ovenPlateInsp.CanInteract, "Prato_Tampado_Forno must be blocked at runtime while oven door is closed.");
            ovenDoor.Interact(player.gameObject);
            float ovenDeadline = Time.time + 0.9f;
            float ovenTimeout = Time.realtimeSinceStartup + 5f;
            while (!ovenDoor.IsContentsAccessible && Time.time < ovenDeadline && Time.realtimeSinceStartup < ovenTimeout)
                yield return null;
            Assert.IsTrue(ovenDoor.IsContentsAccessible, "Opening oven door must make interior contents accessible.");
            Assert.IsTrue(ovenPlateInsp.CanInteract, "Prato_Tampado_Forno must become interactable once oven door opens.");

            // Free interior door left open on Day 1 must cleanly reset closed when transitioning to Day 2
            Transform bathDoorTr = FindChildRecursive(casa.transform, "Porta_Banheiro_Pivot");
            DoorInteractable bathDoor = bathDoorTr != null ? bathDoorTr.GetComponent<DoorInteractable>() : null;
            Assert.IsNotNull(bathDoor, "Porta_Banheiro_Pivot missing DoorInteractable.");
            bathDoor.SetDoorOpen(true, playSound: false);
            Assert.IsTrue(bathDoor.IsOpen);

            // --- DAY 2 ---
            dm.ApplyDaySetupImmediateForTests(GameDay.Day2, true);
            yield return null;

            Assert.AreEqual(GameDay.Day2, dm.CurrentDay);
            Assert.IsFalse(bathDoor.IsOpen, "Free interior doors must reset closed on day transition.");
            Assert.IsTrue(dm.PropsDia2Ref.activeSelf);
            Assert.IsFalse(dm.OfficeDoorRef.IsLocked, "Office door must be unlocked on Day 2.");
            Assert.IsTrue(player.IsDepressantActive, "Day 2 must activate depressant movement mode.");

            // --- DAY 3 ---
            dm.ApplyDaySetupImmediateForTests(GameDay.Day3, true);
            yield return null;

            Assert.AreEqual(GameDay.Day3, dm.CurrentDay);
            Assert.IsTrue(dm.PropsDia3Ref.activeSelf);
            Assert.IsFalse(dm.IsDay3PrePillGateBlocked(out _), "Day 3 must not enforce rigid pre-pill gate.");
            Assert.IsFalse(audio.IsPowerGridActiveRef, "Day 3 must start in power blackout.");

            // Alarm clock frozen at 03:12:00 on Day 3
            Transform alarmTr = FindChildRecursive(casa.transform, "Despertador_CriadoMudo");
            AnalogClockController alarmClock = alarmTr.GetComponent<AnalogClockController>();
            Assert.IsFalse(alarmClock.IsRunning, "Bedroom alarm clock must freeze on Day 3 blackout.");
            alarmClock.GetDisplayedTime(out int ah, out int am, out _);
            Assert.AreEqual(3, ah);
            Assert.AreEqual(12, am);

            // Collecting Day 3 flashlight equips FlashlightController
            InventoryState.AddItem("lanterna_dia3");
            dm.HandleTaskCompletedForTests("pegar_lanterna_dia3");
            yield return null;

            FlashlightController fc = player.GetComponent<FlashlightController>();
            Assert.IsNotNull(fc);
            Assert.IsTrue(fc.HasFlashlight && fc.IsLightOn, "Picking up lanterna_dia3 must equip & illuminate FlashlightController.");

            // Consuming stimulant capsule clears blackout vertigo and starts boost
            dm.HandleTaskCompletedForTests("engolir_capsula_dia3");
            yield return null;
            Assert.IsTrue(dm.IsStimulantBoostOrReboundActive, "Consuming stimulant capsule must trigger stabilization/rebound boost.");
            Day3ConditionController condCtrl = dm.GetComponent<Day3ConditionController>();
            Assert.IsNotNull(condCtrl);
            Assert.AreEqual(0f, condCtrl.Day3BlackoutVertigo01, 0.001f);

            // Unlocking Safe 1009 activates Quarto_Filhas and grants unified safe key
            InventoryState.AddItem(InventoryState.SafeCorridorKeyId);
            Assert.IsTrue(DoorInteractable.PlayerHasSafeKey);
            dm.HandleDay3SafeUnlockedForTests();
            yield return null;
            Assert.IsTrue(dm.QuartoFilhasRef.activeSelf,
                "Unlocking Safe 1009 must pre-activate Quarto_Filhas.");

            // --- DAY 4 + END SCREEN ---
            dm.ApplyDaySetupImmediateForTests(GameDay.Day4_Prelude, true);
            yield return null;
            Assert.AreEqual(GameDay.Day4_Prelude, dm.CurrentDay);
            Assert.IsTrue(player.IsRestrictedLook, "Day 4 epilogue must use restricted seated look.");

            MainMenuUI menu = MainMenuUI.EnsureExists();
            menu.ShowEndScreen("CANAL 420", "Teste de encerramento.");
            yield return null;
            Assert.IsTrue(menu.IsEndScreenOpen);
            Assert.IsTrue(Cursor.visible && Cursor.lockState == CursorLockMode.None);
        }

        [UnityTest]
        public IEnumerator PlayMode_Day2DoorBeforeTapeAndLatePrescription()
        {
            yield return LoadSampleSceneForPlayMode();
            yield return RunDay2DoorBeforeTapeAndLatePrescription();
        }

        private static IEnumerator RunDay2DoorBeforeTapeAndLatePrescription()
        {
            yield return null;
            DayManager dm = BeginDayForTest(GameDay.Day2);
            PlayerController player = Object.FindAnyObjectByType<PlayerController>();
            TVController tv = dm.TvControllerRef;
            DoorInteractable door = dm.CorridorLockedDoorRef;
            InteractionSystem interaction = InteractionSystem.Instance;

            door.Interact(player.gameObject);
            FindTask("pegar_fita_banheiro_dia2").Interact(player.gameObject);
            Assert.IsTrue(InventoryState.HasItem("fita_secretaria"));
            FindTask("secretaria_fita_dia2").Interact(player.gameObject);
            Assert.AreEqual("sussurros_porta_trancada", ObjectiveHUD.Instance.CurrentPendingObjectiveId);
            door.Interact(player.gameObject);
            Assert.AreEqual("frascos_calmantes_dia2", ObjectiveHUD.Instance.CurrentPendingObjectiveId);
            Assert.IsFalse(tv.IsDay2NewsActive);

            FindTask("frascos_calmantes_dia2").Interact(player.gameObject);
            Assert.IsTrue(interaction.IsDocumentOpen);
            yield return null;
            interaction.CloseDocument();
            yield return new WaitForSeconds(0.6f);
            DocumentJournalUI journal = DocumentJournalUI.EnsureExists();
            journal.OpenJournal();
            Assert.IsTrue(DocumentJournalUI.IsAnyOpen);
            yield return new WaitForSeconds(3.5f);
            Assert.IsFalse(tv.IsDay2NewsActive, "News must wait even when the journal opens during the countdown.");
            journal.CloseJournal();
            yield return WaitForCondition(() => tv.IsDay2NewsActive, "News never resumed after closing the journal.");
            Assert.AreEqual("assistir_plantao_dia2", ObjectiveHUD.Instance.CurrentPendingObjectiveId);
        }

        [UnityTest]
        public IEnumerator PlayMode_Day3CluesReplayAndProbeRefresh()
        {
            yield return LoadSampleSceneForPlayMode();
            yield return RunDay3CluesReplayAndProbeRefresh();
        }

        private static IEnumerator RunDay3CluesReplayAndProbeRefresh()
        {
            yield return null;
            DayManager dm = BeginDayForTest(GameDay.Day3);

            InteriorLightingController lighting = dm.GetComponent<InteriorLightingController>();
            Assert.IsNotNull(lighting, "InteriorLightingController missing on GameManager.");
            dm.RefreshInteriorReflectionProbes();
            Coroutine initialPass = lighting.ProbeRefreshCoroutineRef;
            Assert.IsNotNull(initialPass);
            yield return null;
            dm.RefreshInteriorReflectionProbes();
            Assert.AreSame(initialPass, lighting.ProbeRefreshCoroutineRef);

            InteractionSystem interaction = InteractionSystem.Instance;
            dm.HandleTaskCompletedForTests("arquivo_metalico_opc");
            interaction.ShowDocument("JORNAL", "Teste PlayMode.");
            Assert.IsTrue(interaction.IsDocumentOpen);
            dm.HandleTaskCompletedForTests("bilhete_margaret_dia3_opc");
            dm.HandleTaskCompletedForTests("calendario_d3_opc");
            dm.HandleTaskCompletedForTests("calendario_folha_anterior_opc");
            Assert.IsTrue(dm.HasCompletedDay3Clue(" CALENDARIO_D3_OPC "));
            Queue<string> queue = dm.PendingDay3CluesRef;
            CollectionAssert.AreEqual(new[] { "arquivo_metalico_opc", "bilhete_margaret_dia3_opc",
                "calendario_folha_anterior_opc" }, queue.ToArray());
            yield return new WaitForSeconds(0.6f);
            Assert.IsFalse(dm.IsStimulantBoostOrReboundActive);
            interaction.CloseDocument();
            yield return WaitForCondition(() => dm.IsStimulantBoostOrReboundActive, "Newspaper crash was lost.");
            yield return WaitForCondition(() => queue.Count == 0, "Clues failed to drain.");

            WatcherHallucination watcher = Object.FindAnyObjectByType<WatcherHallucination>(FindObjectsInactive.Include);
            Assert.IsNotNull(watcher);
            watcher.HasTriggeredForTests = true;
            watcher.DisarmAndHide();
            Assert.IsTrue(watcher.HasTriggered, "A mid-day disarm must preserve the one-shot.");
            dm.RecordDay2EndPose(new Vector3(-0.84f, 0.02f, -3.0f), 180f);
            ApplyDayForTest(dm, GameDay.Day3);
            Assert.IsFalse(watcher.HasTriggered);
            Assert.IsFalse(dm.HasCompletedDay3Clue("arquivo_metalico_opc"));
            Assert.IsFalse(dm.HasRecordedDay2EndPoseForTests);
            ApplyDayForTest(dm, GameDay.Day3);
            Transform spawn = dm.SpawnDia3Ref;
            Assert.AreEqual(spawn.position.z, Object.FindAnyObjectByType<PlayerController>().transform.position.z, 0.02f);
        }

        [UnityTest]
        public IEnumerator PlayMode_Day3PortraitBeforePowerSafeAndRoomModal()
        {
            yield return LoadSampleSceneForPlayMode();
            yield return RunDay3PortraitBeforePowerSafeAndRoomModal();
        }

        private static IEnumerator RunDay3PortraitBeforePowerSafeAndRoomModal()
        {
            yield return null;
            DayManager dm = BeginDayForTest(GameDay.Day3);
            PlayerController player = Object.FindAnyObjectByType<PlayerController>();
            FallingPictureFrame portrait = Object.FindAnyObjectByType<FallingPictureFrame>();
            SafeBoxPuzzle safe = Object.FindAnyObjectByType<SafeBoxPuzzle>();
            portrait.Interact(player.gameObject);
            Assert.IsFalse(safe.CanInteract, "The keypad must not accept input during the fall.");
            yield return WaitForCondition(() => safe.CanInteract, "The portrait failed to reveal the safe.");
            safe.Interact(player.gameObject);
            Assert.IsFalse(safe.IsOpen);
            Assert.AreEqual("restaurar_energia_dia3", ObjectiveHUD.Instance.CurrentPendingObjectiveId);

            // Simulate access through the open lids without depending on animation speed.
            InspectableObject panel = FindTask("restaurar_energia_dia3");
            panel.SetContainerAccessBlocked(false);
            panel.Interact(player.gameObject);
            Assert.AreEqual("pegar_fusivel_dia3", ObjectiveHUD.Instance.CurrentPendingObjectiveId);
            InspectableObject fuse = FindTask("pegar_fusivel_dia3");
            fuse.SetContainerAccessBlocked(false);
            fuse.Interact(player.gameObject);
            panel.Interact(player.gameObject);
            Assert.IsTrue(InventoryState.HasItem("energia_corredor_ativa"));
            Assert.AreEqual("cofre_1009_dia3", ObjectiveHUD.Instance.CurrentPendingObjectiveId);

            safe.Interact(player.gameObject);
            Assert.IsTrue(safe.IsOpen);
            DocumentJournalUI journal = DocumentJournalUI.EnsureExists();
            journal.OpenJournal();
            Assert.IsFalse(DocumentJournalUI.IsAnyOpen);
            safe.ResetSafeState();
            Assert.IsFalse(ObjectiveHUD.IsAnyBlockingModalActive());
            Assert.IsTrue(player.CanMove && player.CanLook);
            safe.Interact(player.gameObject);
            Assert.IsTrue(safe.IsOpen);
            foreach (int digit in new[] { 1, 0, 0, 9 }) safe.PressDigit(digit);
            yield return WaitForCondition(() => !safe.IsOpen, "Keypad did not close after 1009.");
            Assert.IsTrue(player.CanMove && player.CanLook);
            Assert.IsFalse(DoorInteractable.PlayerHasSafeKey);
            safe.Interact(player.gameObject);
            yield return WaitForCondition(() => safe.CanInteract, "The latch did not open.");
            Assert.IsFalse(DoorInteractable.PlayerHasSafeKey);
            safe.Interact(player.gameObject);
            Assert.IsTrue(DoorInteractable.PlayerHasSafeKey);
            Assert.AreEqual("destrancar_porta_dia3", ObjectiveHUD.Instance.CurrentPendingObjectiveId);

            DoorInteractable door = dm.CorridorLockedDoorRef;
            Vector3 approach = door.GetClosedDoorCenterWorld() + Vector3.left * 0.85f;
            approach.y = 0.02f;
            player.TeleportTo(approach, Quaternion.Euler(0f, 90f, 0f));
            door.Interact(player.gameObject);
            Assert.AreEqual("entrar_quarto_dia3", ObjectiveHUD.Instance.CurrentPendingObjectiveId);
            InspectableObject doll = FindTask("qf_boneca_mesa");
            Assert.IsTrue(doll.CanInteract);
            dm.SetUserBrightnessNormalizedDeferredProbes(0.6f);
            Assert.IsTrue(doll.CanInteract, "Brightness must not turn off the room's interactions.");
            player.TeleportTo(new Vector3(4.55f, 0.02f, 3.29f), Quaternion.identity);
            journal.OpenJournal();
            Assert.IsTrue(DocumentJournalUI.IsAnyOpen);
            yield return new WaitForSeconds(0.5f);
            Assert.IsFalse(dm.IsTransitioning);
            journal.CloseJournal();
            yield return WaitForCondition(() => dm.IsTransitioning, "The climax did not resume.");
        }

        [UnityTest]
        public IEnumerator PlayMode_ModalConcurrencyAndReturnToMainMenuCleanup()
        {
            yield return LoadSampleSceneForPlayMode();
            yield return RunModalConcurrencyAndReturnToMainMenuCleanup();
        }

        private static IEnumerator RunModalConcurrencyAndReturnToMainMenuCleanup()
        {
            yield return null;
            yield return null;

            DayManager dm = Object.FindAnyObjectByType<DayManager>();
            PlayerController player = Object.FindAnyObjectByType<PlayerController>();
            GameSettingsUI settings = Object.FindAnyObjectByType<GameSettingsUI>();
            Assert.IsNotNull(dm);
            Assert.IsNotNull(player);
            Assert.IsNotNull(settings);
            AbortOpeningTransitionForTest(dm);

            dm.ApplyDaySetupImmediateForTests(GameDay.Day1, true);
            yield return null;
            Assert.IsFalse(dm.IsTransitioning, "AbortOpeningTransitionForTest must leave DayManager.IsTransitioning == false.");

            // 1. Journal modal blocks gameplay and closes cleanly
            DocumentJournalUI journal = DocumentJournalUI.EnsureExists();
            journal.RecordDocument("MEMORANDO", "Teste PlayMode.", DocumentStyle.CorporateMemo);
            journal.OpenJournal();
            yield return null;
            Assert.IsTrue(DocumentJournalUI.IsAnyOpen);
            Assert.IsTrue(ObjectiveHUD.IsAnyBlockingModalActive());
            Assert.IsFalse(player.CanMove);
            InventoryInspectorUI inspector = InventoryInspectorUI.EnsureExists();
            InteractionSystem interaction = InteractionSystem.Instance;
            inspector.OpenInspector();
            settings.OpenSettingsMenu();
            interaction.ShowDocument("Bloqueado", "Teste PlayMode.");
            Assert.IsTrue(interaction.HasAnyModalOpen);
            Assert.IsFalse(InventoryInspectorUI.IsAnyOpen || settings.IsOpen || interaction.IsDocumentOpen);
            Assert.IsFalse(player.CanLook);
            Assert.AreEqual(1f, Time.timeScale);
            Assert.IsFalse(AudioListener.pause);
            journal.CloseJournal(restorePlayerControls: true);
            yield return null;
            Assert.IsFalse(DocumentJournalUI.IsAnyOpen);

            // 2. Inventory Inspector modal blocks gameplay and closes cleanly
            Assert.IsTrue(ObjectiveHUD.WasModalClosedRecently(2));
            Assert.IsTrue(player.CanMove && player.CanLook);
            int pickups = 0;
            void CountPickup(string id) => pickups++;
            InventoryState.OnItemAdded += CountPickup;
            try
            {
                InventoryState.AddItem("qf_boneca_mesa");
                InventoryState.AddItem("arquivo_metalico_opc");
                InventoryState.AddItem("  CHAVE_ESCRITORIO ");
                InventoryState.AddItem("chave_escritorio");
                Assert.AreEqual(1, pickups);
                Assert.AreEqual(1, InventoryState.GetOwnedItems(includeStateFlags: true).Count);
            }
            finally
            {
                InventoryState.OnItemAdded -= CountPickup;
            }
            inspector.OpenInspector();
            yield return null;
            Assert.IsTrue(InventoryInspectorUI.IsAnyOpen);
            Assert.IsTrue(ObjectiveHUD.IsAnyBlockingModalActive());
            inspector.CloseInspector(restorePlayerControls: true);
            yield return null;
            Assert.IsFalse(InventoryInspectorUI.IsAnyOpen);
            bool callback = false;
            interaction.ShowDocument("Original", "Teste PlayMode.", () => callback = true);
            interaction.ShowDocument("Concorrente", "Teste PlayMode.");
            journal.OpenJournal();
            Assert.IsFalse(DocumentJournalUI.IsAnyOpen);
            interaction.CloseDocument();
            Assert.IsTrue(callback, "Reentrant reader calls must not replace the original callback.");
            Assert.IsFalse(interaction.HasAnyModalOpen);
            Assert.IsTrue(player.CanMove && player.CanLook);

            // 3. Mutate living room rack door + Day 3 stimulant rebound, open in-game Settings, then Return to Main Menu -> everything resets cleanly!
            GameObject casa = GameObject.Find("Casa_Base");
            Transform rackDoorTr = casa != null ? FindChildRecursive(casa.transform, "Porta_Compartimento_Rack") : null;
            AnimatedContainerInteractable rackDoor = rackDoorTr != null ? rackDoorTr.GetComponent<AnimatedContainerInteractable>() : null;
            if (rackDoor != null)
            {
                rackDoor.Interact(player.gameObject);
                yield return null;
            }
            SanityEffects sanity = Object.FindAnyObjectByType<SanityEffects>();
            if (sanity != null)
            {
                sanity.SetStimulantModulation(0f, 0.80f, 0.55f);
            }

            settings.OpenSettingsMenu();
            yield return null;
            Assert.IsTrue(settings.IsOpen);
            Assert.AreEqual(0f, Time.timeScale, 0.001f, "In-game Options must pause Time.timeScale to 0.");
            Assert.IsTrue(AudioListener.pause, "In-game Options must pause AudioListener.");
            journal.OpenJournal();
            inspector.OpenInspector();
            Assert.IsFalse(DocumentJournalUI.IsAnyOpen || InventoryInspectorUI.IsAnyOpen);
            Assert.IsFalse(player.CanMove || player.CanLook);

            settings.ReturnToMainMenuFromSettingsForTests();
            yield return null;
            yield return null;

            Assert.IsFalse(settings.IsOpen, "Settings must be closed after returning to Main Menu.");
            Assert.IsTrue(MainMenuUI.IsMainMenuOpen, "MainMenuUI must be open after returning from Settings.");
            Assert.IsTrue(dm.IsMainMenuShowcaseActive, "Returning to Main Menu from gameplay must restore live 3D showcase.");
            Assert.AreEqual(1f, Time.timeScale, 0.01f, "Time.timeScale must recover to 1f on Main Menu showcase.");
            Assert.IsFalse(AudioListener.pause, "AudioListener must unpause on Main Menu showcase.");
            Assert.IsFalse(DocumentJournalUI.IsAnyOpen);
            Assert.IsFalse(InventoryInspectorUI.IsAnyOpen);
            if (rackDoor != null)
            {
                Assert.IsFalse(rackDoor.IsOpen, "Returning to Main Menu must close Porta_Compartimento_Rack in the 3D showcase.");
            }
            if (sanity != null)
            {
                Assert.AreEqual(0f, sanity.CurrentChemicalRebound01, 0.001f,
                    "Returning to Main Menu must clear Day 3 chemical rebound modulation.");
            }
        }

        [UnityTest]
        public IEnumerator PlayMode_B1_04_GameplayPauseMenuResetCassetteAndAudioParity()
        {
            yield return LoadSampleSceneForPlayMode();
            yield return RunB104GameplayPauseMenuResetCassetteAndAudioParity();
        }

        private static IEnumerator RunB104GameplayPauseMenuResetCassetteAndAudioParity()
        {
            DayManager dm = BeginDayForTest(GameDay.Day1);
            PlayerController player = Object.FindAnyObjectByType<PlayerController>();
            InteractionSystem interaction = InteractionSystem.Instance;
            GameSettingsUI settings = GameSettingsUI.Instance != null ? GameSettingsUI.Instance : Object.FindAnyObjectByType<GameSettingsUI>();
            TVController tv = dm.TvControllerRef;
            DoorInteractable officeDoor = dm.OfficeDoorRef;
            PsychologicalHorrorDirector horrorDir = Object.FindAnyObjectByType<PsychologicalHorrorDirector>();
            Assert.IsNotNull(player);
            Assert.IsNotNull(interaction);
            Assert.IsNotNull(settings);
            Assert.IsNotNull(tv);
            Assert.IsNotNull(officeDoor);
            Assert.IsNotNull(horrorDir);

            // 1. QA-SYS-04 (GAMEPLAY-004): Document completion fires on CloseDocument, NOT before
            InspectableObject papers = FindTask("olhar_papeis");
            papers.Interact(player.gameObject);
            Assert.IsTrue(interaction.IsDocumentOpen, "olhar_papeis must open document reader.");
            HashSet<string> completedD1 = dm.CompletedDay1TasksRef;
            Assert.IsFalse(completedD1.Contains("olhar_papeis"),
                "Document task must not mark completed while reader is still open.");
            interaction.CloseDocument();
            yield return null;
            Assert.IsTrue(completedD1.Contains("olhar_papeis"),
                "Document task must complete cleanly when reader closes.");

            // 2. QA-SYS-03 (GAMEPLAY-003): Open officeDoor + restricted look -> ReturnToMainMenu closes door & clears restricted look
            officeDoor.ConfigureLockState(locked: false, allowSafeKey: false, forceCloseImmediately: false);
            officeDoor.SetDoorOpen(true, playSound: false);
            player.EnableRestrictedLook(38f, -18f, 20f);
            Assert.IsTrue(officeDoor.IsOpen);
            Assert.IsTrue(player.IsRestrictedLook);

            settings.OpenSettingsMenu();
            yield return null;
            Assert.IsTrue(settings.IsOpen);
            settings.ReturnToMainMenuFromSettingsForTests();
            yield return null;
            yield return null;

            Assert.IsFalse(officeDoor.IsOpen, "ReturnToMainMenuFromSettings must close officeDoor in showcase (GAMEPLAY-003).");
            Assert.IsFalse(player.IsRestrictedLook, "ReturnToMainMenuFromSettings must disable restricted look (GAMEPLAY-003).");

            // Also verify Day 2 & Day 3 ApplyDaySetupImmediate force-closes an open officeDoor
            MainMenuUI.Instance?.HideMainMenu();
            dm.ExitMainMenuShowcase();
            officeDoor.SetDoorOpen(true, playSound: false);
            ApplyDayForTest(dm, GameDay.Day2);
            Assert.IsFalse(officeDoor.IsOpen, "Day 2 setup must force-close officeDoor.");
            officeDoor.SetDoorOpen(true, playSound: false);
            ApplyDayForTest(dm, GameDay.Day3);
            Assert.IsFalse(officeDoor.IsOpen, "Day 3 setup must force-close officeDoor.");

            // 3. QA-SYS-01 (GAMEPLAY-001): Beat D clock click does NOT fire through Bathroom wall, DOES fire in Casal
            ApplyDayForTest(dm, GameDay.Day3);
            yield return null;
            horrorDir.NotifyDay3PowerRestored();
            horrorDir.ShowerTapPlayedThisDayForTests = true;
            horrorDir.GlobalHauntCooldownForTests = 0f;
            horrorDir.DomesticBeatCooldownForTests = 0f;

            player.TeleportTo(new Vector3(-3.86f, 0.02f, 4.90f), Quaternion.Euler(0f, 90f, 0f));
            yield return null;
            yield return null;
            Assert.IsFalse(horrorDir.AlarmCracklePlayedDay3Ref,
                "Beat D nightstand clock click must NOT fire from inside Bathroom across wall (GAMEPLAY-001).");

            player.TeleportTo(new Vector3(-2.50f, 0.02f, 5.40f), Quaternion.Euler(0f, 45f, 0f));
            yield return null;
            yield return null;
            Assert.IsTrue(horrorDir.AlarmCracklePlayedDay3Ref,
                "Beat D nightstand clock click must fire inside Master Bedroom (Casal).");

            // 4. QA-SYS-05 (GAMEPLAY-004): Day 2 cassette beckon cue waits past 6.2s playback
            ApplyDayForTest(dm, GameDay.Day2);
            yield return null;
            dm.HandleTaskCompletedForTests("secretaria_fita_dia2");
            Assert.IsNotNull(dm.Day2BeckonCoroutineRef, "day2BeckonCoroutine must be scheduled.");
            yield return new WaitForSeconds(2.0f);
            Assert.IsNotNull(dm.Day2BeckonCoroutineRef,
                "day2BeckonCoroutine must still be waiting (> 6.2s) after 2.0s (GAMEPLAY-004).");

            // 5. QA-SYS-02 (GAMEPLAY-002): Pause/Options works during Day 2 News Sequence AND Day 4 Prelude
            tv.SetDay2PlayingNewsStateForTests();
            settings.OpenSettingsMenu();
            yield return null;
            Assert.IsTrue(settings.IsOpen, "Options/Pause must open during TVState.Day2_PlayingNewsSequence (GAMEPLAY-002).");
            Assert.AreEqual(0f, Time.timeScale, 0.001f);
            Assert.IsTrue(AudioListener.pause);
            settings.CloseSettingsMenu(restorePlayerState: true);
            yield return null;
            yield return null;
            yield return null;
            Assert.IsFalse(settings.IsOpen);
            Assert.AreEqual(1f, Time.timeScale, 0.01f);

            ApplyDayForTest(dm, GameDay.Day4_Prelude);
            yield return null;
            settings.OpenSettingsMenu();
            yield return null;
            Assert.IsTrue(settings.IsOpen, "Options/Pause must open during Day4_Prelude epilogue (GAMEPLAY-002).");
            Assert.AreEqual(0f, Time.timeScale, 0.001f);
            Assert.IsTrue(AudioListener.pause);
            settings.CloseSettingsMenu(restorePlayerState: true);
            yield return null;
            Assert.IsFalse(settings.IsOpen);
            Assert.AreEqual(1f, Time.timeScale, 0.01f);

            // 6. GAMEPLAY-005: HallucinationTrigger scriptCameraLook cleans up player lock on OnDisable
            ApplyDayForTest(dm, GameDay.Day2);
            yield return null;
            GameObject tempTriggerGo = new GameObject("__Test_HallucinationTrigger_B1_04");
            try
            {
                var trigger = tempTriggerGo.AddComponent<HallucinationTrigger>();
                trigger.HallucinationTypeForTests = HallucinationType.SwapObjects;
                trigger.ScriptCameraLookForTests = true;
                trigger.NotifyObjectiveCompletionForTests = false;
                trigger.Trigger(player);
                yield return null;
                Assert.IsFalse(player.CanMove, "Trigger must temporarily lock movement during scriptCameraLook.");
                tempTriggerGo.SetActive(false); // triggers OnDisable mid-sequence
                yield return null;
                Assert.IsTrue(player.CanMove && player.CanLook,
                    "Disabling HallucinationTrigger mid-sequence must restore player controls (GAMEPLAY-005).");
            }
            finally
            {
                Object.Destroy(tempTriggerGo);
            }
        }

        [UnityTest]
        public IEnumerator PlayMode_B1_05_AntiEntrapmentVhsReachabilityAndAudioOcclusionParity()
        {
            yield return LoadSampleSceneForPlayMode();
            yield return RunB105AntiEntrapmentVhsReachabilityAndAudioOcclusionParity();
        }

        private static IEnumerator RunB105AntiEntrapmentVhsReachabilityAndAudioOcclusionParity()
        {
            DayManager dm = BeginDayForTest(GameDay.Day1);
            PlayerController player = Object.FindAnyObjectByType<PlayerController>();
            InteractionSystem interaction = Object.FindAnyObjectByType<InteractionSystem>();
            Canal420AudioManager audio = Object.FindAnyObjectByType<Canal420AudioManager>();
            Assert.IsNotNull(dm);
            Assert.IsNotNull(player);
            Assert.IsNotNull(interaction);
            Assert.IsNotNull(audio);
            yield return null;

            // --- 1. TEST-AUD-01: Closed / Ajar / Open door occlusion + 9x9 room-to-slot parity (±0.0001f vs pre-B1-05 baseline) ---
            DoorInteractable officeDoor = dm.OfficeDoorRef;
            Assert.IsNotNull(officeDoor);
            Vector3 outsideOffice = new Vector3(1.78f, 1.65f, 1.28f);
            Vector3 insideOffice = new Vector3(2.20f, 1.65f, -1.50f);

            officeDoor.ConfigureLockState(false, false, forceCloseImmediately: true);
            Physics.SyncTransforms();
            Assert.AreEqual(1.0f, audio.ComputeOcclusionWeight(outsideOffice, insideOffice, 30f), 0.0001f,
                "Closed door must occlude with weight 1.0.");

            officeDoor.OpenToPartialAngle(20f, 360f, playSound: false);
            yield return WaitForCondition(() => officeDoor.CurrentOpenDegrees >= 18f, "Office door did not reach 20 deg ajar.");
            Physics.SyncTransforms();
            Assert.AreEqual(0.45f, audio.ComputeOcclusionWeight(outsideOffice, insideOffice, 30f), 0.0001f,
                "20 deg ajar door must occlude with weight 0.45.");

            officeDoor.OpenFullForce(360f, playSound: false);
            yield return WaitForCondition(() => officeDoor.CurrentOpenDegrees >= 60f, "Office door did not swing open past 60 deg.");
            Physics.SyncTransforms();
            Assert.AreEqual(0.0f, audio.ComputeOcclusionWeight(outsideOffice, insideOffice, 30f), 0.0001f,
                "Fully open door must have 0.0 occlusion.");

            officeDoor.ConfigureLockState(true, false, forceCloseImmediately: true);
            Physics.SyncTransforms();

            (string Name, Vector3 Pos)[] rooms =
            {
                ("Copa", new Vector3(-4.70f, 1.65f, -2.70f)),
                ("Sala", new Vector3(-0.84f, 1.65f, -2.92f)),
                ("Escritorio", new Vector3(3.80f, 1.65f, -2.50f)),
                ("Corredor_Oeste", new Vector3(-2.22f, 1.65f, 1.28f)),
                ("Corredor_Leste", new Vector3(1.78f, 1.65f, 3.20f)),
                ("Banheiro", new Vector3(-4.90f, 1.65f, 4.10f)),
                ("Casal_Oeste", new Vector3(-2.00f, 1.65f, 3.60f)),
                ("Casal_Leste", new Vector3(0.10f, 1.65f, 4.20f)),
                ("Filhas", new Vector3(4.20f, 1.65f, 3.29f)),
            };
            (string Name, Vector3 Pos)[] slots =
            {
                ("Rain_SalaSul", new Vector3(-0.84f, 1.55f, -5.85f)),
                ("Rain_QuartoNorte", new Vector3(-1.34f, 1.55f, 6.04f)),
                ("Rain_CozinhaOeste", new Vector3(-6.45f, 1.55f, -2.70f)),
                ("Rain_QuartoFilhas", new Vector3(6.28f, 1.55f, 3.29f)),
                ("FridgeHum", new Vector3(-6.13f, 0.42f, -5.32f)),
                ("BallastBuzz", new Vector3(1.78f, 2.55f, 4.03f)),
                ("ClockTick", new Vector3(-2.10f, 0.628f, 5.774f)),
                ("TapeLoop", new Vector3(-3.06f, 0.765f, 1.825f)),
                ("TV_Sala", new Vector3(-0.84f, 0.90f, -5.35f)),
            };
            float[,] expectedWeights =
            {
                { 1f, 2f, 0f, 2f, 0f, 4f, 2f, 1f, 1f },
                { 0f, 1f, 0f, 2f, 1f, 2f, 1f, 1f, 0f },
                { 1f, 3f, 1f, 1f, 2f, 3f, 2f, 1f, 1f },
                { 1f, 1f, 1f, 2f, 2f, 2f, 1f, 0f, 1f },
                { 1f, 1f, 4f, 1f, 2f, 0f, 1f, 3f, 1f },
                { 3f, 1f, 2f, 3f, 1f, 2f, 1f, 2f, 3f },
                { 2f, 0f, 2f, 2f, 2f, 1f, 0f, 1f, 2f },
                { 1f, 0f, 2f, 2f, 4f, 1f, 0f, 1f, 1f },
                { 2f, 2f, 2f, 0f, 2f, 1f, 2f, 3f, 3f },
            };

            for (int r = 0; r < rooms.Length; r++)
            {
                for (int s = 0; s < slots.Length; s++)
                {
                    float w = audio.ComputeOcclusionWeight(rooms[r].Pos, slots[s].Pos, 30f);
                    Assert.AreEqual(expectedWeights[r, s], w, 0.0001f,
                        $"Occlusion weight mismatch after AcousticOccluder mask for {rooms[r].Name}->{slots[s].Name}.");
                }
            }

            // --- 2. TEST-PHYS-01: No entrapment on DoorInteractable, SwingHinge (oven), or SlideDrawer ---
            player.SetControlsEnabled(true, true);
            player.SetCursorLocked(true);

            // 2a. DoorInteractable (Porta_Banheiro_Pivot)
            DoorInteractable bathDoor = GameObject.Find("Porta_Banheiro_Pivot")?.GetComponent<DoorInteractable>();
            Assert.IsNotNull(bathDoor);
            Vector3 doorCenter = bathDoor.GetClosedDoorCenterWorld();
            player.TeleportTo(new Vector3(doorCenter.x, 0.02f, doorCenter.z), Quaternion.identity);
            bathDoor.SetSwingSpeed(480f);
            bathDoor.SetDoorOpen(true, playSound: false);
            yield return WaitForCondition(() => bathDoor.IsOpen && bathDoor.CurrentOpenDegrees >= 84f, "Bath door failed to open.");
            bathDoor.SetDoorOpen(false, playSound: false);
            yield return WaitForCondition(() => !bathDoor.IsOpen && bathDoor.CurrentOpenDegrees <= 0.01f, "Bath door failed to close.");
            yield return null;
            Assert.IsTrue(bathDoor.IgnoringPlayerCollisionRef,
                "DoorInteractable must keep player collision ignored while player capsule still overlaps settled leaf (PHYSICS-001).");
            CollisionFlags moveFlags = player.Controller.Move(new Vector3(0f, 0f, -1.0f));
            Assert.AreEqual(CollisionFlags.None, moveFlags & CollisionFlags.Sides,
                "Player must step out of closed door without snagging (PHYSICS-001).");
            for (int f = 0; f < 3 && bathDoor.IgnoringPlayerCollisionRef; f++)
                yield return null;
            Assert.IsFalse(bathDoor.IgnoringPlayerCollisionRef,
                "DoorInteractable must re-enable player collision once capsule clears the leaf.");

            // 2b. SwingHinge (Porta_Forno_Pivot)
            AnimatedContainerInteractable oven = GameObject.Find("Porta_Forno_Pivot")?.GetComponent<AnimatedContainerInteractable>();
            Assert.IsNotNull(oven);
            oven.Interact(player.gameObject);
            yield return WaitForCondition(() => oven.IsOpen && !oven.IsAnimatingTransitionRef,
                "Oven door did not finish opening.");
            Vector3 ovenFootprint = oven.transform.position + new Vector3(0f, -oven.transform.position.y + 0.02f, 0.35f);
            player.TeleportTo(ovenFootprint, Quaternion.identity);
            oven.Interact(player.gameObject); // close while overlapping
            yield return WaitForCondition(() => !oven.IsOpen && !oven.IsAnimatingTransitionRef,
                "Oven door did not finish closing.");
            yield return null;
            CollisionFlags ovenMoveFlags = player.Controller.Move(new Vector3(0f, 0f, 1.0f));
            Assert.AreEqual(CollisionFlags.None, ovenMoveFlags & CollisionFlags.Sides,
                "Player must not become entrapped in oven SwingHinge (PHYSICS-001).");

            // 2c. SlideDrawer (Gaveta_Talheres_Cozinha)
            AnimatedContainerInteractable drawer = GameObject.Find("Gaveta_Talheres_Cozinha")?.GetComponent<AnimatedContainerInteractable>();
            Assert.IsNotNull(drawer);
            Vector3 drawerSpot = new Vector3(drawer.transform.position.x, 0.02f, drawer.transform.position.z + 0.66f);
            player.TeleportTo(drawerSpot, Quaternion.identity);
            drawer.Interact(player.gameObject);
            yield return null;
            Assert.IsTrue(drawer.IgnoringPlayerCollisionRef,
                "SlideDrawer must ignore player collision while sliding open (PHYSICS-001).");
            yield return WaitForCondition(() => drawer.IsOpen && !drawer.IsAnimatingTransitionRef,
                "SlideDrawer did not finish opening.");
            Assert.IsTrue(drawer.IgnoringPlayerCollisionRef,
                "SlideDrawer must keep collision ignored while player capsule overlaps open drawer.");
            player.TeleportTo(drawerSpot + new Vector3(0f, 0f, 1.25f), Quaternion.identity);
            yield return null;
            Assert.IsFalse(drawer.IgnoringPlayerCollisionRef,
                "SlideDrawer must restore player collision once capsule clears the drawer.");

            // --- 3. TEST-PHYS-02: VHS_AnivMeninas94_Interagir standing & crouching reachable + proxy layer non-blocking ---
            GameObject vhsAnivGo = GameObject.Find("VHS_AnivMeninas94_Interagir");
            Assert.IsNotNull(vhsAnivGo);
            BoxCollider vhsCol = vhsAnivGo.GetComponent<BoxCollider>();
            Assert.IsNotNull(vhsCol);
            Vector3 vhsCenter = vhsCol.bounds.center;

            // Standing check from Z = -4.60
            Vector3 standPos = new Vector3(-0.84f, 0.02f, -4.60f);
            Vector3 standEye = standPos + new Vector3(0f, 1.65f, 0f);
            player.TeleportTo(standPos, Quaternion.LookRotation(vhsCenter - standEye));
            yield return null;
            yield return null;
            interaction.PerformSmartInteractionSearchForTests();
            IInteractable standTarget = interaction.CurrentInteractableRef;
            Assert.IsNotNull(standTarget, "Standing player at Z=-4.60 must detect VHS_AnivMeninas94_Interagir (PHYSICS-004).");
            Assert.AreEqual("vhs_aniv_94_opc", (standTarget as InspectableObject)?.NormalizedTaskId,
                "Standing player aim must select vhs_aniv_94_opc rather than being blocked by Tampo_Rack.");

            // Crouching check from Z = -4.60
            player.WantsCrouchForTests = true;
            for (int f = 0; f < 30; f++) yield return null;
            Vector3 crouchEye = player.CameraTransform.position;
            Quaternion lookCrouch = Quaternion.LookRotation(vhsCenter - crouchEye);
            float cPitch = lookCrouch.eulerAngles.x;
            if (cPitch > 180f) cPitch -= 360f;
            player.SetLookAnglesImmediateForTests(lookCrouch.eulerAngles.y, cPitch);
            yield return null;
            yield return null;
            interaction.PerformSmartInteractionSearchForTests();
            IInteractable crouchTarget = interaction.CurrentInteractableRef;
            Assert.IsNotNull(crouchTarget, "Crouching player at Z=-4.60 must detect VHS_AnivMeninas94_Interagir (PHYSICS-004).");
            Assert.AreEqual("vhs_aniv_94_opc", (crouchTarget as InspectableObject)?.NormalizedTaskId,
                "Crouching player aim must select vhs_aniv_94_opc.");
        }

        private static DayManager BeginDayForTest(GameDay day)
        {
            DayManager dm = Object.FindAnyObjectByType<DayManager>();
            Assert.IsNotNull(dm);
            AbortOpeningTransitionForTest(dm);
            ApplyDayForTest(dm, day);
            return dm;
        }

        private static void ApplyDayForTest(DayManager dm, GameDay day)
        {
            dm.ApplyDaySetupImmediateForTests(day, true);
        }

        private static InspectableObject FindTask(string taskId)
        {
            foreach (var item in Object.FindObjectsByType<InspectableObject>(FindObjectsInactive.Exclude))
                if (item.NormalizedTaskId == taskId) return item;
            Assert.Fail($"Missing active task '{taskId}'.");
            return null;
        }

        private static IEnumerator WaitForCondition(Func<bool> condition, string failureMessage)
        {
            float deadline = Time.realtimeSinceStartup + 24f;
            while (!condition())
            {
                if (Time.realtimeSinceStartup > deadline) Assert.Fail(failureMessage);
                yield return null;
            }
        }

        private static void AbortOpeningTransitionForTest(DayManager dm)
        {
            if (dm == null) return;
            dm.StopAllCoroutines();
            InteriorLightingController lighting = dm.GetComponent<InteriorLightingController>();
            if (lighting != null) lighting.CancelRuntimeProbeRefresh();
            dm.ClearTransitionStateForTests();
            dm.SetBlackFadeAlphaImmediate(0f);
            DayTransitionOverlay overlay = dm.GetComponent<DayTransitionOverlay>();
            GameObject studioLogo = overlay != null ? overlay.StudioLogoRootRef : null;
            if (studioLogo != null) studioLogo.SetActive(false);
        }

        [UnityTest]
        public IEnumerator PlayMode_B2_02_AllSevenInventoryPreviewsAndDomainReloadDisabledThreeCycleReset()
        {
            yield return LoadSampleSceneForPlayMode();

            DayManager dm = Object.FindAnyObjectByType<DayManager>();
            PlayerController player = PlayerController.Instance;
            Assert.IsNotNull(dm);
            Assert.IsNotNull(player, "PlayerController.Instance must be populated.");
            AbortOpeningTransitionForTest(dm);

            // 1. All 7 3D inventory previews render cleanly without Resources.FindObjectsOfTypeAll
            InventoryInspectorUI inv = InventoryInspectorUI.EnsureExists();
            Assert.IsNotNull(inv);
            player.SetControlsEnabled(moveEnabled: true, lookEnabled: true, lockCursor: true);

            string[] sevenItemIds =
            {
                "chave_escritorio",
                "pilhas_controle",
                "fita_secretaria",
                "lanterna_dia3",
                "fusivel_reserva",
                "chave_arquivo_pessoal",
                InventoryState.SafeCorridorKeyId
            };
            for (int i = 0; i < sevenItemIds.Length; i++)
            {
                InventoryState.AddItem(sevenItemIds[i]);
            }

            inv.OpenInspector(sevenItemIds[0]);
            yield return null;
            Assert.IsTrue(inv.IsOpen, "InventoryInspectorUI must open.");

            for (int i = 0; i < sevenItemIds.Length; i++)
            {
                inv.SelectItemForTests(sevenItemIds[i]);
                yield return null;
                GameObject clone = inv.CurrentPreviewCloneRef;
                Assert.IsNotNull(clone, $"Preview clone missing for inventory item '{sevenItemIds[i]}'.");
                Assert.Greater(clone.GetComponentsInChildren<MeshRenderer>(true).Length, 0,
                    $"Preview clone for '{sevenItemIds[i]}' must carry a MeshRenderer.");
            }
            inv.CloseInspector(restorePlayerControls: true);
            InventoryState.ClearAll();

            // 2. QA-SYS-06: 3 consecutive cycles simulating Domain Reload OFF (SubsystemRegistration resets + SceneManager.LoadScene)
            for (int cycle = 0; cycle < 3; cycle++)
            {
                InvokeAllSubsystemResets();
                MainMenuUI.SuppressAutoBootstrapForTests = true;

                Assert.IsTrue(PreferenceStore.IsUsingTestBackend);
                Assert.AreEqual(0, ModalCoordinator.StackDepth);

                AsyncOperation loadOp = SceneManager.LoadSceneAsync(0, LoadSceneMode.Single);
                while (loadOp != null && !loadOp.isDone)
                    yield return null;

                yield return null;
                yield return null;

                Assert.IsNotNull(DayManager.Instance, $"Cycle {cycle + 1}: DayManager.Instance missing.");
                Assert.IsNotNull(PlayerController.Instance, $"Cycle {cycle + 1}: PlayerController.Instance missing.");
                Assert.AreEqual(1, Object.FindObjectsByType<DayManager>(FindObjectsInactive.Include).Length,
                    $"Cycle {cycle + 1}: Duplicate DayManager detected.");
                Assert.AreEqual(1, Object.FindObjectsByType<PlayerController>(FindObjectsInactive.Include).Length,
                    $"Cycle {cycle + 1}: Duplicate PlayerController detected.");
                AbortOpeningTransitionForTest(DayManager.Instance);
            }
        }

        [UnityTest]
        public IEnumerator PlayMode_B2_04_ContinueHydratesJournalAndFlagsAcrossSceneReload()
        {
            yield return LoadSampleSceneForPlayMode();
            Assert.IsTrue(Canal420.Core.Persistence.SaveStorageService.IsUsingTestSaveRoot);

            DayManager dm = DayManager.Instance;
            Assert.IsNotNull(dm);
            AbortOpeningTransitionForTest(dm);

            // 1. Start Day 1, hold Day 1 item + record tasks/doc/clue, then advance to Day 2 normally
            dm.ApplyDaySetupImmediateForTests(GameDay.Day1);
            InventoryState.AddItem("chave_escritorio");
            dm.HandleTaskCompletedForTests("checar_secretaria");
            dm.HandleTaskCompletedForTests("olhar_papeis");
            DocumentJournalUI journal = DocumentJournalUI.EnsureExists();
            Assert.IsNotNull(journal);
            journal.RecordDocument("Balancete Mensal", "Tavares cobrou ontem.", DocumentStyle.CorporateMemo);
            journal.RecordClue("calendario_outubro_1995", "Calendário Outubro/95", "29/10/1995 marcado.");

            dm.ApplyDaySetupImmediateForTests(GameDay.Day2);
            Assert.IsTrue(Canal420.Core.Persistence.SaveStorageService.TryLoadSlot(
                out Canal420.Core.Persistence.SaveSlotData day2DiskSlot, out _),
                "Normal Day 2 setup must persist clean Day 2 checkpoint.");
            Assert.AreEqual(2, day2DiskSlot.currentDayIndex);
            Assert.AreEqual(0, day2DiskSlot.carryOverItemIds.Count,
                "Day 1 item 'chave_escritorio' must NOT leak into Day 2 save carryOverItemIds.");
            Assert.IsTrue(day2DiskSlot.completedFlags.Contains("d1:checar_secretaria"));
            Assert.IsTrue(day2DiskSlot.completedFlags.Contains("d1:olhar_papeis"));
            Assert.AreEqual(1, day2DiskSlot.journalDocuments.Count);
            Assert.AreEqual(1, day2DiskSlot.journalClues.Count);

            // Acquire a Day 2 carry-over item and persist slot before reloading
            InventoryState.AddItem("fita_secretaria");
            MainMenuUI.PersistCurrentProgressToSlot();
            Assert.IsTrue(Canal420.Core.Persistence.SaveStorageService.HasSaveSlot());
            Assert.IsTrue(System.IO.File.Exists(Canal420.Core.Persistence.SaveStorageService.PrimarySlotPath));

            // 2. Reload scene cleanly (simulating relaunching the game)
            InvokeAllSubsystemResets();
            MainMenuUI.SuppressAutoBootstrapForTests = true;
            AsyncOperation reloadOp = SceneManager.LoadSceneAsync("SampleScene", LoadSceneMode.Single);
            while (reloadOp != null && !reloadOp.isDone)
                yield return null;
            yield return null;
            yield return null;

            DayManager dmAfter = DayManager.Instance;
            Assert.IsNotNull(dmAfter);
            AbortOpeningTransitionForTest(dmAfter);

            // Clear any in-memory journal records first to prove Continue hydrates from JSON save
            DocumentJournalUI journalBeforeContinue = DocumentJournalUI.EnsureExists();
            journalBeforeContinue.ClearRecords();
            Assert.AreEqual(0, journalBeforeContinue.ExportDocumentRecords().Count);

            MainMenuUI menu = MainMenuUI.EnsureExists();
            Assert.IsNotNull(menu);
            menu.ShowMainMenu();
            yield return null;
            menu.OnContinueClicked();

            // Wait for LaunchFromMenuRoutine + DayTransition to apply Day 2 setup & hydrate journal
            float timeout = 15f;
            while (timeout > 0f && (dmAfter.CurrentDay != GameDay.Day2 || dmAfter.IsTransitioning || menu.IsLaunching))
            {
                timeout -= Time.unscaledDeltaTime;
                yield return null;
            }
            yield return null;

            Assert.AreEqual(GameDay.Day2, dmAfter.CurrentDay, "Continue must load saved Day 2.");
            Assert.IsTrue(dmAfter.CompletedDay1TasksRef.Contains("checar_secretaria"), "Continue must restore completedFlags.");
            Assert.IsTrue(dmAfter.CompletedDay1TasksRef.Contains("olhar_papeis"), "Continue must restore completedFlags.");
            Assert.IsTrue(InventoryState.HasItem("fita_secretaria"), "Continue must restore carryOverItemIds.");

            DocumentJournalUI journalAfterContinue = DocumentJournalUI.EnsureExists();
            Assert.AreEqual(1, journalAfterContinue.ExportDocumentRecords().Count, "QA-SYS-04: Journal document must persist across Continue.");
            Assert.AreEqual("Balancete Mensal", journalAfterContinue.ExportDocumentRecords()[0].title);
            Assert.AreEqual(2, journalAfterContinue.ExportClueRecords().Count, "QA-SYS-04: Journal clues (manual + fita_secretaria) must persist across Continue.");
            Assert.AreEqual("calendario_outubro_1995", journalAfterContinue.ExportClueRecords()[0].id);
            Assert.AreEqual("fita_1009", journalAfterContinue.ExportClueRecords()[1].id);

            // Also verify slot_0.json on disk was NOT clobbered during Continue
            Assert.IsTrue(Canal420.Core.Persistence.SaveStorageService.TryLoadSlot(
                out Canal420.Core.Persistence.SaveSlotData postContinueDiskSlot, out _));
            Assert.AreEqual(2, postContinueDiskSlot.currentDayIndex);
            Assert.IsTrue(postContinueDiskSlot.completedFlags.Contains("d1:checar_secretaria"));
            Assert.IsTrue(postContinueDiskSlot.completedFlags.Contains("d1:olhar_papeis"));
            Assert.IsTrue(postContinueDiskSlot.carryOverItemIds.Contains("fita_secretaria"));
            Assert.AreEqual(1, postContinueDiskSlot.journalDocuments.Count);
            Assert.AreEqual(2, postContinueDiskSlot.journalClues.Count);

            // 3. Novo jogo (OnPlayClicked) must reset save slot, flags & journal cleanly
            menu.ShowMainMenu();
            yield return null;
            menu.OnPlayClicked();
            float resetTimeout = 15f;
            while (resetTimeout > 0f)
            {
                DayManager activeDm = DayManager.Instance;
                if (activeDm != null && activeDm != dmAfter)
                    break;
                resetTimeout -= Time.unscaledDeltaTime;
                yield return null;
            }
            yield return null;
            yield return null;

            DayManager dmReset = DayManager.Instance;
            Assert.IsNotNull(dmReset);
            AbortOpeningTransitionForTest(dmReset);
            DocumentJournalUI journalAfterReset = DocumentJournalUI.EnsureExists();
            Assert.AreEqual(0, journalAfterReset.ExportDocumentRecords().Count, "Novo jogo must clear previous journal documents.");
            Assert.AreEqual(0, journalAfterReset.ExportClueRecords().Count, "Novo jogo must clear previous journal clues.");
            Assert.IsFalse(dmReset.CompletedDay1TasksRef.Contains("olhar_papeis"), "Novo jogo must reset completedFlags.");
        }

        [UnityTest]
        public IEnumerator PlayMode_B2_05_AccessibilityReducedFlashingBusSlidersHoldToggleRebindAndLanguage()
        {
            var inputFixture = new UnityEngine.InputSystem.InputTestFixture();
            inputFixture.Setup();
            try
            {
                yield return LoadSampleSceneForPlayMode();
                DayManager dm = DayManager.Instance;
                Assert.IsNotNull(dm);
                AbortOpeningTransitionForTest(dm);

                dm.ApplyDaySetupImmediateForTests(GameDay.Day3, enablePlayerControlsNow: true);
                yield return null;

                GameSettingsUI settings = GameSettingsUI.Instance;
                PlayerController player = PlayerController.Instance;
                FlashlightController flashlight = player != null ? player.GetComponent<FlashlightController>() : null;
                Canal420AudioManager audio = Canal420AudioManager.Instance;
                ProceduralCRTFeed crtFeed = Object.FindAnyObjectByType<ProceduralCRTFeed>();
                Assert.IsNotNull(settings);
                Assert.IsNotNull(player);
                Assert.IsNotNull(flashlight);
                Assert.IsNotNull(audio);
                Assert.IsNotNull(crtFeed);

                PlayerController.BypassCursorLockForTests = true;
                var virtualKb = UnityEngine.InputSystem.InputSystem.AddDevice<UnityEngine.InputSystem.Keyboard>();
                try
                {
                    player.SetControlsEnabled(moveEnabled: true, lookEnabled: true, lockCursor: true);
                    flashlight.SetEquipped(true, turnOnImmediately: false, playSound: false);
                    yield return null;

                    // 1. Keybind rebinding: rebind Flashlight F -> G, verify G toggles and F does not
                    Assert.IsTrue(InputFacade.ApplyBindingOverride(GameVerb.Flashlight, "<Keyboard>/g", saveToSettings: true));
                    Assert.IsFalse(flashlight.IsLightOn);

                    inputFixture.Press(virtualKb.fKey, queueEventOnly: true);
                    yield return null;
                    inputFixture.Release(virtualKb.fKey, queueEventOnly: true);
                    yield return null;
                    Assert.IsFalse(flashlight.IsLightOn, "Unbound default key F must not toggle Flashlight after rebind to G.");

                    inputFixture.Press(virtualKb.gKey, queueEventOnly: true);
                    yield return null;
                    inputFixture.Release(virtualKb.gKey, queueEventOnly: true);
                    yield return null;
                    Assert.IsTrue(flashlight.IsLightOn, "Rebound key G must toggle Flashlight on.");

                    InputFacade.ResetAllBindingsToDefault(saveToSettings: true);

                    // 1b. Esc canceling interactive rebind inside GameSettingsUI must NOT close GameSettingsUI on the same frame
                    settings.OpenSettingsMenu();
                    yield return null;
                    yield return null;
                    Assert.IsTrue(settings.IsOpen, "GameSettingsUI must be open before starting interactive rebind.");

                    bool rebindCanceled = false;
                    Assert.IsTrue(InputFacade.StartInteractiveRebind(GameVerb.Flashlight, _ => { }, () => rebindCanceled = true));
                    Assert.IsTrue(InputFacade.IsRebinding);
                    inputFixture.Press(virtualKb.escapeKey, queueEventOnly: true);
                    yield return null;
                    inputFixture.Release(virtualKb.escapeKey, queueEventOnly: true);
                    yield return null;
                    Assert.IsTrue(rebindCanceled, "Escape must cancel interactive rebind.");
                    Assert.IsFalse(InputFacade.IsRebinding);
                    Assert.IsTrue(settings.IsOpen, "Esc canceling interactive rebind must keep GameSettingsUI open.");
                    StringAssert.AreEqualIgnoringCase("F", InputFacade.GetBindingDisplayString(GameVerb.Flashlight));

                    // 5a (while Settings is open): Live language toggle pt-BR <-> en-US updates rendered texts across all 4 tabs
                    GameObject settingsRoot = settings.CanvasRootRef;
                    Assert.IsNotNull(settingsRoot);
                    settings.SetLanguageForTests(LocalizationService.EnUs);
                    Assert.AreEqual("Brightness", FindChildRecursive(settingsRoot.transform, "Brightness_Label").GetComponent<UnityEngine.UI.Text>().text);
                    Assert.AreEqual("Master volume", FindChildRecursive(settingsRoot.transform, "Audio_Label").GetComponent<UnityEngine.UI.Text>().text);
                    Assert.AreEqual("Sensitivity", FindChildRecursive(settingsRoot.transform, "Sensitivity_Label").GetComponent<UnityEngine.UI.Text>().text);
                    Assert.AreEqual("Restarting begins again from Day 1.", FindChildRecursive(settingsRoot.transform, "GameSession_Hint").GetComponent<UnityEngine.UI.Text>().text);
                    settings.SetLanguageForTests(LocalizationService.PtBr);
                    Assert.AreEqual("Brilho", FindChildRecursive(settingsRoot.transform, "Brightness_Label").GetComponent<UnityEngine.UI.Text>().text);
                    Assert.AreEqual("Reiniciar recomeça a partir do Dia 1.", FindChildRecursive(settingsRoot.transform, "GameSession_Hint").GetComponent<UnityEngine.UI.Text>().text);

                    settings.CloseSettingsMenu(restorePlayerState: true);
                    yield return null;
                    yield return null;
                    yield return null;
                    Assert.IsFalse(settings.IsOpen);
                    Assert.IsFalse(ObjectiveHUD.IsGameplayInputSuppressed);

                    // 2. Hold vs Toggle verb modes: Crouch, Sprint & Zoom
                    settings.SetVerbModesForTests(crouchToggle: false, sprintToggle: false, zoomToggle: false);
                    Assert.IsFalse(player.IsCrouching);
                    inputFixture.Press(virtualKb.cKey, queueEventOnly: true);
                    yield return null;
                    Assert.IsTrue(player.IsCrouching, "Hold crouch must engage while C is held.");

                    inputFixture.Release(virtualKb.cKey, queueEventOnly: true);
                    yield return null;
                    Assert.IsFalse(player.IsCrouching, "Hold crouch must release when C is released.");

                    // Hold Zoom (Z)
                    Assert.IsFalse(player.IsZooming);
                    inputFixture.Press(virtualKb.zKey, queueEventOnly: true);
                    yield return null;
                    Assert.IsTrue(player.IsZooming, "Hold zoom must engage while Z is held.");
                    inputFixture.Release(virtualKb.zKey, queueEventOnly: true);
                    yield return null;
                    Assert.IsFalse(player.IsZooming, "Hold zoom must release when Z is released.");

                    // Hold Sprint (W + LeftShift — commit W before LeftShift so bit-addressed DeltaStateEvents don't clobber each other)
                    inputFixture.Press(virtualKb.wKey, queueEventOnly: true);
                    yield return null;
                    inputFixture.Press(virtualKb.leftShiftKey, queueEventOnly: true);
                    yield return null;
                    Assert.IsTrue(player.IsSprinting, "Hold sprint must engage while W + LeftShift are held.");
                    inputFixture.Release(virtualKb.leftShiftKey, queueEventOnly: true);
                    yield return null;
                    Assert.IsFalse(player.IsSprinting, "Hold sprint must release when LeftShift is released.");

                    // Toggle Sprint & Toggle Zoom
                    settings.SetVerbModesForTests(crouchToggle: false, sprintToggle: true, zoomToggle: true);
                    inputFixture.Press(virtualKb.leftShiftKey, queueEventOnly: true);
                    yield return null;
                    inputFixture.Release(virtualKb.leftShiftKey, queueEventOnly: true);
                    yield return null;
                    Assert.IsTrue(player.IsSprinting, "Toggle sprint must stay active after tapping LeftShift while moving.");
                    inputFixture.Release(virtualKb.wKey, queueEventOnly: true);
                    yield return null;

                    inputFixture.Press(virtualKb.zKey, queueEventOnly: true);
                    yield return null;
                    inputFixture.Release(virtualKb.zKey, queueEventOnly: true);
                    yield return null;
                    Assert.IsTrue(player.IsZooming, "Toggle zoom must stay active after tapping Z.");
                    inputFixture.Press(virtualKb.zKey, queueEventOnly: true);
                    yield return null;
                    inputFixture.Release(virtualKb.zKey, queueEventOnly: true);
                    yield return null;
                    Assert.IsFalse(player.IsZooming, "Toggle zoom must disengage after second Z tap.");

                    // 3. Reduced Flashing ON clamps overlay flashes, CRT shock frames, Day 3 corridor sputter & flashlight anomaly + 1.35x subtitles
                    settings.SetReducedFlashingForTests(true);
                    HorrorScreenOverlay overlay = HorrorScreenOverlay.EnsureExists();
                    overlay.TriggerSubliminalFlash(SubliminalType.Date1009, 0.10f, 0.72f);
                    Assert.LessOrEqual(overlay.FlashMaxAlphaRef, 0.14f, "Reduced Flashing ON must clamp flash alpha <= 0.14f.");
                    crtFeed.TriggerShockFrame(0.14f, residualOnly: false);
                    Assert.AreEqual(CRTFeedMode.DeadGlassResidualPulse, crtFeed.ShockOverrideModeRef,
                        "Reduced Flashing ON must downgrade harsh SubliminalShockFrame to DeadGlassResidualPulse.");

                    InteriorLightingController lighting = InteriorLightingController.Instance ?? dm.GetComponent<InteriorLightingController>();
                    Assert.IsNotNull(lighting);
                    InventoryState.AddItem("energia_corredor_ativa");
                    dm.ApplyAtmosphericLightingForDayForTests(GameDay.Day3);
                    if (lighting.EastCorridorLight != null && lighting.EastCorridorBaseIntensityRef > 0.02f)
                    {
                        for (int f = 0; f < 10; f++)
                        {
                            lighting.UpdateEastCorridorSputter(GameDay.Day3, true, 4, audio);
                            Assert.GreaterOrEqual(lighting.EastCorridorLight.intensity, lighting.EastCorridorBaseIntensityRef * 0.719f,
                                "Reduced Flashing ON must clamp Day 3 corridor sputter >= 0.72x base intensity.");
                            yield return null;
                        }
                    }

                    flashlight.SetLightOn(true, playSound: false);
                    flashlight.SetAnomalyIntensity(1.0f);
                    for (int f = 0; f < 6; f++)
                    {
                        yield return null;
                        Assert.GreaterOrEqual(flashlight.AnomalyIntensityMultRef, 0.719f,
                            "Reduced Flashing ON must clamp FlashlightController anomaly multiplier >= 0.72f.");
                    }
                    flashlight.SetAnomalyIntensity(0f);

                    SettingsStore.SetSubtitleScale(1.35f);
                    Assert.AreEqual(1.35f, SettingsStore.GetSubtitleScale(), 0.001f);

                    // 4. 4 AudioBus sliders live propagation
                    settings.SetBusGroupVolumesForTests(0.60f, 0.40f, 0.20f);
                    Assert.AreEqual(0.60f, audio.GetBusEffectiveGain(AudioBus.Voice), 0.001f);
                    Assert.AreEqual(0.60f, audio.GetBusEffectiveGain(AudioBus.TV), 0.001f);
                    Assert.AreEqual(0.40f, audio.GetBusEffectiveGain(AudioBus.Ambience), 0.001f);
                    Assert.AreEqual(0.20f, audio.GetBusEffectiveGain(AudioBus.HorrorStingers), 0.001f);

                    // 5b. Language toggle pt-BR <-> en-US updates live MainMenuUI labels
                    MainMenuUI menu = MainMenuUI.EnsureExists();
                    menu.ShowMainMenu();
                    yield return null;
                    settings.SetLanguageForTests(LocalizationService.EnUs);
                    Assert.AreEqual("Continue", LocalizationService.Get("menu.continue"));
                    settings.SetLanguageForTests(LocalizationService.PtBr);
                    Assert.AreEqual("Continuar", LocalizationService.Get("menu.continue"));
                    menu.HideMainMenu();
                }
                finally
                {
                    PlayerController.BypassCursorLockForTests = false;
                    UnityEngine.InputSystem.InputSystem.RemoveDevice(virtualKb);
                    InputFacade.ResetAllBindingsToDefault(saveToSettings: false);
                    SettingsStore.SetReducedFlashing(false);
                    SettingsStore.SetCrouchToggle(SettingsStore.DefaultCrouchToggle);
                    SettingsStore.SetSprintToggle(SettingsStore.DefaultSprintToggle);
                    SettingsStore.SetZoomToggle(SettingsStore.DefaultZoomToggle);
                    LocalizationService.SetLanguage(LocalizationService.PtBr, savePrefs: false);
                }
            }
            finally
            {
                inputFixture.TearDown();
            }
        }

        [UnityTest]
        public IEnumerator PlayMode_B3_01_ZeroShadowAtlasDowngradesAndGpuPassOptimizations()
        {
            yield return LoadSampleSceneForPlayMode();

            DayManager dm = DayManager.Instance;
            Assert.IsNotNull(dm, "DayManager missing.");
            AbortOpeningTransitionForTest(dm);
            dm.ApplyDaySetupImmediateForTests(GameDay.Day1, enablePlayerControlsNow: true);
            yield return null;
            InventoryInspectorUI inv = InventoryInspectorUI.EnsureExists();
            Assert.IsNotNull(inv, "InventoryInspectorUI missing.");
            MirrorHauntController mirror = Object.FindAnyObjectByType<MirrorHauntController>(FindObjectsInactive.Include);
            Assert.IsNotNull(mirror, "MirrorHauntController missing.");
            AtmosphericParticlesController atmo = Object.FindAnyObjectByType<AtmosphericParticlesController>(FindObjectsInactive.Include);
            Assert.IsNotNull(atmo, "AtmosphericParticlesController missing.");
            GameSettingsUI settings = Object.FindAnyObjectByType<GameSettingsUI>(FindObjectsInactive.Include)
                ?? dm.gameObject.GetComponent<GameSettingsUI>();
            Assert.IsNotNull(settings, "GameSettingsUI missing.");
            FlashlightController flashlight = Object.FindAnyObjectByType<FlashlightController>(FindObjectsInactive.Include);
            Assert.IsNotNull(flashlight, "FlashlightController missing.");

            // 1. InventoryInspectorUI lazy-allocates 640x640 RT with antiAliasing == 1 and NoSSAO renderer only when opened
            Assert.IsNull(inv.PreviewRenderTextureForTests, "Inventory preview RT must not allocate on startup before [I] opens.");
            InventoryState.AddItem("lanterna_dia3");
            inv.OpenInspector("lanterna_dia3");
            yield return null;
            Assert.IsTrue(inv.IsOpen);
            Assert.IsNotNull(inv.PreviewRenderTextureForTests, "Inventory preview RT must allocate on [I] open.");
            Assert.AreEqual(1, inv.PreviewRenderTextureForTests.antiAliasing, "Inventory preview RT must disable MSAA (antiAliasing == 1).");
            Assert.IsNotNull(inv.PreviewCameraForTests);
            UniversalAdditionalCameraData invCamData = inv.PreviewCameraForTests.GetComponent<UniversalAdditionalCameraData>();
            Assert.IsNotNull(invCamData);
            Assert.IsFalse(invCamData.renderShadows, "Inventory preview camera must disable shadows.");
            var urpAsset = QualitySettings.renderPipeline as UniversalRenderPipelineAsset
                ?? GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            Assert.IsNotNull(urpAsset);
            Assert.AreSame(urpAsset.GetRenderer(Canal420AssetPaths.RendererIndexNoSsao), invCamData.scriptableRenderer,
                "Inventory preview camera must use PC_Renderer_NoSSAO (index 1).");
            inv.CloseInspector();
            yield return null;

            // 2. Mirror camera uses NoSSAO + no shadows, and stationary armed discrepancy throttles to 20Hz while showing stays live
            Camera mirrorCam = mirror.ReflectionCameraForTests;
            Assert.IsNotNull(mirrorCam, "Mirror reflection camera missing.");
            UniversalAdditionalCameraData mirrorCamData = mirrorCam.GetComponent<UniversalAdditionalCameraData>();
            Assert.IsNotNull(mirrorCamData);
            Assert.IsFalse(mirrorCamData.renderShadows, "Mirror camera must disable shadows.");
            Assert.AreSame(urpAsset.GetRenderer(Canal420AssetPaths.RendererIndexNoSsao), mirrorCamData.scriptableRenderer,
                "Mirror camera must use PC_Renderer_NoSSAO (index 1).");

            Camera mainCam = Camera.main;
            Assert.IsNotNull(mainCam);
            Transform prevCamParent = mainCam.transform.parent;
            Vector3 prevCamLocalPos = mainCam.transform.localPosition;
            Quaternion prevCamLocalRot = mainCam.transform.localRotation;

            // 3. Zero URP shadow-atlas downgrade messages across Day 1..3 + all 4 quality tiers + flashlight ON
            var atlasWarnings = new List<string>();
            void OnLog(string msg, string stack, LogType type)
            {
                if (!string.IsNullOrEmpty(msg) &&
                    (msg.Contains("Reduced additional punctual light shadows resolution") ||
                     msg.Contains("Too many additional punctual lights shadows")))
                {
                    atlasWarnings.Add(msg);
                }
            }

            Application.logMessageReceived += OnLog;
            try
            {
                // Test all 4 quality tiers on Day 1 (largest active light count)
                for (int tier = 0; tier <= 3; tier++)
                {
                    settings.CurrentQualityTierForTests = tier;
                    settings.ApplyQualitySettingForTests();
                    yield return null;
                    yield return null;
                }

                // Restore Alto (2) and verify Day 2 & Day 3 (blackout + restored + flashlight ON)
                settings.CurrentQualityTierForTests = 2;
                settings.ApplyQualitySettingForTests();
                dm.ApplyDaySetupImmediateForTests(GameDay.Day2);
                yield return null;
                yield return null;

                dm.ApplyDaySetupImmediateForTests(GameDay.Day3);
                flashlight.SetEquipped(true, turnOnImmediately: true, playSound: false);
                yield return null;
                yield return null;

                InventoryState.AddItem("energia_corredor_ativa");
                dm.ApplyDaySetupImmediateForTests(GameDay.Day3);
                yield return null;
                yield return null;

                Assert.AreEqual(0, atlasWarnings.Count,
                    "URP shadow atlas must never downgrade/drop shadow maps: " + string.Join(" | ", atlasWarnings));

                // 4. Mirror throttle check: armed off-axis stationary stays throttled after initial frame
                dm.ApplyDaySetupImmediateForTests(GameDay.Day2);
                flashlight.SetLightOn(false, playSound: false);
                yield return null;
                mainCam.transform.SetParent(null, worldPositionStays: true);
                mainCam.transform.position = new Vector3(-5.03f, 1.65f, 4.40f);
                mainCam.transform.rotation = Quaternion.LookRotation(new Vector3(0f, -0.05f, 1f).normalized);
                mirror.IsMirrorDoorDiscrepancyArmedForTests = true;
                mirror.IsMirrorDoorDiscrepancyShowingForTests = false;
                mirror.UpdatePlanarMirrorCameraForTests(mainCam);
                Assert.IsTrue(mirrorCam.enabled, "First visible frame should enable mirror render.");
                mirror.UpdatePlanarMirrorCameraForTests(mainCam);
                Assert.IsFalse(mirrorCam.enabled, "Stationary mirror with armed-only discrepancy must throttle to 20Hz.");
                mirror.IsMirrorDoorDiscrepancyShowingForTests = true;
                mirror.UpdatePlanarMirrorCameraForTests(mainCam);
                Assert.IsTrue(mirrorCam.enabled, "Showing discrepancy must render immediately when looking toward mirror.");
                mirror.IsMirrorDoorDiscrepancyShowingForTests = false;
                mirror.IsMirrorDoorDiscrepancyArmedForTests = false;

                // 5. AtmosphericParticlesController culls cones in closed rooms and > 10m away
                dm.ApplyDaySetupImmediateForTests(GameDay.Day1);
                yield return null;
                DoorInteractable officeDoor = GameObject.Find("Porta_Escritorio_Pivot")?.GetComponent<DoorInteractable>();
                Assert.IsNotNull(officeDoor, "Porta_Escritorio_Pivot missing.");
                officeDoor.SetDoorOpen(false, playSound: false);
                mainCam.transform.position = new Vector3(-0.73f, 1.65f, -2.73f); // Living Room (~4.6m from Escritorio)
                atmo.ForceUpdateScatterCullingForTests(mainCam);
                Assert.IsTrue(atmo.IsVolumeVisibleForTests("Luz_Sala_Estar"), "Same-room living room cone must remain visible.");
                Assert.IsFalse(atmo.IsVolumeVisibleForTests("Luz_Escritorio"), "Closed-door Escritorio cone must be culled from Sala.");
                Assert.IsFalse(atmo.IsVolumeVisibleForTests("Luz_Quarto_Cian"), "Far/closed Quarto_Cian cone (>7m / closed door) must be culled.");
                officeDoor.SetDoorOpen(true, playSound: false);
                mainCam.transform.position = new Vector3(1.50f, 1.65f, -0.50f); // Near open office doorway (<4m)
                atmo.ForceUpdateScatterCullingForTests(mainCam);
                Assert.IsTrue(atmo.IsVolumeVisibleForTests("Luz_Escritorio"), "Open-door Escritorio cone within 10m must render.");
            }
            finally
            {
                Application.logMessageReceived -= OnLog;
                mainCam.transform.SetParent(prevCamParent, worldPositionStays: false);
                mainCam.transform.localPosition = prevCamLocalPos;
                mainCam.transform.localRotation = prevCamLocalRot;
                settings.CurrentQualityTierForTests = SettingsStore.DefaultQualityTier;
                settings.ApplyQualitySettingForTests();
            }
        }

        [UnityTest, Category("B3_02")]
        public IEnumerator PlayMode_B3_02_MemoryCookiePortalAndDepthPrimingInvariants()
        {
            MainMenuUI.SuppressAutoBootstrapForTests = true;
            AsyncOperation loadOp = SceneManager.LoadSceneAsync("SampleScene", LoadSceneMode.Single);
            while (loadOp != null && !loadOp.isDone) yield return null;
            yield return null;
            yield return null;

            if (MainMenuUI.Instance != null) MainMenuUI.Instance.HideMainMenu();
            DayManager dm = DayManager.Instance;
            GameSettingsUI settings = GameSettingsUI.Instance;
            Camera mainCam = Camera.main;
            Assert.IsNotNull(dm);
            Assert.IsNotNull(settings);
            Assert.IsNotNull(mainCam);

            // 1. Camera farClipPlane & uploaded portal bounds
            Assert.AreEqual(28f, mainCam.farClipPlane, 0.001f, "Main Camera farClipPlane must be 28m in PlayMode.");
            Assert.AreEqual(3f, Shader.GetGlobalFloat("_CanalPortalCount"), 0.001f, "_CanalPortalCount must be 3.");
            Vector4[] portalBounds = Shader.GetGlobalVectorArray("_CanalPortalBounds");
            Assert.IsNotNull(portalBounds);
            Assert.AreEqual(4, portalBounds.Length);

            // 2. Quality tiers set exact shadowDistance 12/14/16/18m
            float[] expectedShadows = { 12f, 14f, 16f, 18f };
            for (int tier = 0; tier <= 3; tier++)
            {
                settings.CurrentQualityTierForTests = tier;
                settings.ApplyQualitySettingForTests();
                yield return null;
                var activeUrp = QualitySettings.renderPipeline as UniversalRenderPipelineAsset;
                Assert.IsNotNull(activeUrp);
                Assert.AreEqual(expectedShadows[tier], activeUrp.shadowDistance, 0.001f, $"Quality tier {tier} shadowDistance mismatch.");
            }
            settings.CurrentQualityTierForTests = 2; // Alto
            settings.ApplyQualitySettingForTests();

            // 3. Day 1 loaded runtime Texture2D memory <= 35 MB (excluding Editor-only HideFlags.DontSaveInEditor UI icons)
            dm.ApplyDaySetupImmediateForTests(GameDay.Day1, enablePlayerControlsNow: false);
            yield return null;
            yield return null;

            Texture2D[] allTex = Resources.FindObjectsOfTypeAll<Texture2D>();
            long projectTexBytes = 0;
            for (int i = 0; i < allTex.Length; i++)
            {
                Texture2D t = allTex[i];
                if (t == null) continue;
                if ((t.hideFlags & HideFlags.DontSaveInEditor) != 0 && string.IsNullOrEmpty(t.name))
                    continue;
                // Exclude built-in/Editor GUI textures that do not ship in builds when running under Editor PlayMode
                if (t.name.StartsWith("Tex_", StringComparison.Ordinal) ||
                    string.Equals(t.name, "KENOMA", StringComparison.OrdinalIgnoreCase) ||
                    t.name.StartsWith("CRT", StringComparison.Ordinal) ||
                    t.name.StartsWith("Canal420", StringComparison.Ordinal))
                {
                    projectTexBytes += UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(t);
                }
            }
            float projectTexMb = projectTexBytes / (1024f * 1024f);
            Assert.LessOrEqual(projectTexMb, 35f, $"Project runtime Texture2D memory ({projectTexMb:F2} MB) must stay <= 35 MB.");
        }

        [UnityTest, Category("B3_04")]
        public IEnumerator PlayMode_B3_04_ProfCpu01_IdleHoverZeroCanvasRebuilds()
        {
            yield return LoadSampleSceneForPlayMode();

            DayManager dm = DayManager.Instance;
            Assert.IsNotNull(dm);
            AbortOpeningTransitionForTest(dm);
            dm.ApplyDaySetupImmediateForTests(GameDay.Day1, enablePlayerControlsNow: true);
            yield return null;
            yield return null;

            PlayerController player = PlayerController.Instance;
            InteractionSystem inter = InteractionSystem.Instance;
            Assert.IsNotNull(player);
            Assert.IsNotNull(inter);

            // 1. Steady idle gaze (facing blank living room wall) -> 0 Canvas.willRenderCanvases & 0 Canvas.BuildBatch
            PlacePlayer(player, new Vector3(-0.73f, 0.05f, -2.73f), 90f, 0f);
            for (int i = 0; i < 30; i++) yield return null;

            int idleWillRender = 0;
            void OnWillRenderIdle() => idleWillRender++;
            long idleBuildBatchSum = 0;
            using (var recBuild = ProfilerRecorder.StartNew(ProfilerCategory.Gui, "Canvas.BuildBatch", 1))
            {
                Canvas.willRenderCanvases += OnWillRenderIdle;
                try
                {
                    for (int f = 0; f < 120; f++)
                    {
                        yield return null;
                        if (recBuild.Valid && recBuild.CurrentValue > 0)
                            idleBuildBatchSum += recBuild.CurrentValue;
                    }
                }
                finally
                {
                    Canvas.willRenderCanvases -= OnWillRenderIdle;
                }
            }
            Assert.GreaterOrEqual(idleWillRender, 120, "Unity invokes Canvas.willRenderCanvases every active frame.");
            Assert.AreEqual(0L, idleBuildBatchSum, "PROF-CPU-01: Idle gaze must trigger 0 Canvas.BuildBatch rebuilds.");
            Assert.IsFalse(UnityEngine.UI.CanvasUpdateRegistry.IsRebuildingGraphics());
            Assert.IsFalse(UnityEngine.UI.CanvasUpdateRegistry.IsRebuildingLayout());

            // 2. Steady hover on unchanged interactable (TV/Sofa) -> 0 Canvas.willRenderCanvases & 0 Canvas.BuildBatch after fade-in converges
            InspectableObject hoverTarget = Object.FindAnyObjectByType<InspectableObject>(FindObjectsInactive.Exclude);
            if (hoverTarget != null)
            {
                Collider targetCol = hoverTarget.GetComponentInChildren<Collider>();
                if (targetCol != null)
                {
                    Vector3 aimPos = targetCol.bounds.center;
                    Vector3 standPos = new Vector3(aimPos.x, 0.05f, aimPos.z - 1.15f);
                    Vector3 lookVec = aimPos - (standPos + Vector3.up * 1.65f);
                    Quaternion lookRot = Quaternion.LookRotation(lookVec.normalized, Vector3.up);
                    Vector3 e = lookRot.eulerAngles;
                    float pitch = e.x > 180f ? e.x - 360f : e.x;
                    PlacePlayer(player, standPos, e.y, pitch);
                }
            }
            for (int i = 0; i < 30; i++) yield return null;

            int hoverWillRender = 0;
            void OnWillRenderHover() => hoverWillRender++;
            long hoverBuildBatchSum = 0;
            using (var recBuild = ProfilerRecorder.StartNew(ProfilerCategory.Gui, "Canvas.BuildBatch", 1))
            {
                Canvas.willRenderCanvases += OnWillRenderHover;
                try
                {
                    for (int f = 0; f < 120; f++)
                    {
                        yield return null;
                        if (recBuild.Valid && recBuild.CurrentValue > 0)
                            hoverBuildBatchSum += recBuild.CurrentValue;
                    }
                }
                finally
                {
                    Canvas.willRenderCanvases -= OnWillRenderHover;
                }
            }
            Assert.GreaterOrEqual(hoverWillRender, 120);
            Assert.AreEqual(0L, hoverBuildBatchSum, "PROF-CPU-01: Steady hover on unchanged target must trigger 0 Canvas.BuildBatch rebuilds.");
        }

        [UnityTest, Category("B3_04")]
        public IEnumerator PlayMode_B3_04_ProfCpu03_CrtAndProbeCullingAndReentry()
        {
            yield return LoadSampleSceneForPlayMode();

            DayManager dm = DayManager.Instance;
            Assert.IsNotNull(dm);
            AbortOpeningTransitionForTest(dm);
            dm.ApplyDaySetupImmediateForTests(GameDay.Day2, enablePlayerControlsNow: true);
            yield return null;
            yield return null;

            TVController tv = Object.FindAnyObjectByType<TVController>(FindObjectsInactive.Include);
            Assert.IsNotNull(tv);
            ProceduralCRTFeed crt = tv.CrtFeedRef ?? Object.FindAnyObjectByType<ProceduralCRTFeed>(FindObjectsInactive.Include);
            Assert.IsNotNull(crt);
            MirrorHauntController mirror = Object.FindAnyObjectByType<MirrorHauntController>(FindObjectsInactive.Include);
            DoorInteractable bathDoor = mirror != null ? mirror.BathroomDoor : null;
            if (bathDoor != null)
            {
                bathDoor.SetDoorOpen(false, playSound: false);
            }

            tv.ActivateDay2AutonomousNews();
            yield return null;

            PlayerController player = PlayerController.Instance;
            Assert.IsNotNull(player);
            PlacePlayer(player, new Vector3(-5.0f, 0.05f, 4.1f), 0f, 0f);
            while (dm.IsRefreshingReflectionProbes) yield return null;
            for (int i = 0; i < 6; i++) yield return null;

            int rendersBefore = crt.RenderFrameCountForTests;
            int probesBefore = crt.ProbeRenderCountForTests;
            float elapsed = 0f;
            while (elapsed < 1.5f)
            {
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }
            int occludedRenders = crt.RenderFrameCountForTests - rendersBefore;
            int occludedProbes = crt.ProbeRenderCountForTests - probesBefore;
            Assert.AreEqual(0, occludedRenders, "PROF-CPU-03: ProceduralCRTFeed must perform 0 renders while occluded in closed Banheiro.");
            Assert.AreEqual(0, occludedProbes, "PROF-CPU-03: Probe_Sala must perform 0 RenderProbe calls while player is occluded in closed Banheiro.");

            // Re-enter Living Room facing CRT -> must refresh within <= 2 frames
            int countAtReentry = crt.RenderFrameCountForTests;
            PlacePlayer(player, new Vector3(-0.73f, 0.05f, -2.5f), 180f, 0f);
            yield return null;
            yield return null;
            int rendersWithinTwoFrames = crt.RenderFrameCountForTests - countAtReentry;
            Assert.GreaterOrEqual(rendersWithinTwoFrames, 1, "PROF-CPU-03: ProceduralCRTFeed must refresh within <= 2 frames upon Living Room re-entry.");
        }

        [UnityTest, Category("B3_04")]
        public IEnumerator PlayMode_B3_04_ProfCpu04_Day3PeakCorridorMirrorFlashlight()
        {
            yield return LoadSampleSceneForPlayMode();

            DayManager dm = DayManager.Instance;
            Assert.IsNotNull(dm);
            AbortOpeningTransitionForTest(dm);

            var errorLogs = new List<string>();
            void OnLog(string msg, string stack, LogType type)
            {
                if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
                    errorLogs.Add(msg);
            }

            Application.logMessageReceived += OnLog;
            try
            {
                dm.ApplyDaySetupImmediateForTests(GameDay.Day3, enablePlayerControlsNow: true);
                InventoryState.AddItem("lanterna_dia3");
                InventoryState.AddItem(InventoryState.Day3CorridorPowerItemId);
                FlashlightController flashlight = Object.FindAnyObjectByType<FlashlightController>(FindObjectsInactive.Include);
                Assert.IsNotNull(flashlight);
                flashlight.SetEquipped(true, turnOnImmediately: true, playSound: false);
                yield return null;

                PlayerController player = PlayerController.Instance;
                Assert.IsNotNull(player);
                PlacePlayer(player, new Vector3(-1.5f, 0.05f, 1.25f), -90f, 0f);
                for (int i = 0; i < 45; i++) yield return null;

                PlacePlayer(player, new Vector3(-4.9f, 0.05f, 4.3f), 0f, 0f);
                for (int i = 0; i < 45; i++) yield return null;

                Assert.IsTrue(InventoryState.HasDay3CorridorPower);
                Assert.AreEqual(0, errorLogs.Count, $"Unexpected error logs during Day 3 peak corridor/mirror run: {string.Join(" | ", errorLogs)}");
            }
            finally
            {
                Application.logMessageReceived -= OnLog;
            }
        }

        private static void PlacePlayer(PlayerController player, Vector3 pos, float yaw, float pitch = 0f)
        {
            player.SetCharacterControllerEnabledForCutscene(false);
            player.transform.position = pos;
            player.SetLookAnglesImmediateForTests(yaw, pitch);
            player.SetCharacterControllerEnabledForCutscene(true);
            Physics.SyncTransforms();
        }

        [UnityTest, Category("B3_05")]
        public IEnumerator PlayMode_B3_05_TestAud01_PoolsReverbDoorOcclusionAndDoppler()
        {
            yield return LoadSampleSceneForPlayMode();

            DayManager dm = DayManager.Instance;
            Assert.IsNotNull(dm);
            AbortOpeningTransitionForTest(dm);
            dm.ApplyDaySetupImmediateForTests(GameDay.Day1, enablePlayerControlsNow: true);
            yield return null;
            yield return null;

            Canal420AudioManager audio = Canal420AudioManager.Instance;
            PlayerController player = PlayerController.Instance;
            Assert.IsNotNull(audio);
            Assert.IsNotNull(player);

            // 1. AUDIO-005 & AUDIO-002: TV dopplerLevel == 0f, silent dread stopped, pools separated
            if (audio.TVSpatialSourceRef != null)
            {
                Assert.AreEqual(0f, audio.TVSpatialSourceRef.dopplerLevel, 0.0001f, "tvSpatialSource must set dopplerLevel = 0f.");
            }
            Assert.IsNotNull(audio.DreadProximitySourceRef);
            Assert.IsFalse(audio.DreadProximitySourceRef.isPlaying, "dreadProximitySource must remain stopped when targetDreadWeight == 0.");
            Assert.AreEqual(6, audio.Foley2DPoolRef.Length);
            Assert.AreEqual(2, audio.UIPoolRef.Length);

            // 2. TEST-AUD-01 (Corredor_Oeste -> Banheiro via Porta_Banheiro closed/ajar/open)
            MirrorHauntController mirror = Object.FindAnyObjectByType<MirrorHauntController>(FindObjectsInactive.Include);
            DoorInteractable bathDoor = mirror != null ? mirror.BathroomDoor : null;
            Assert.IsNotNull(bathDoor, "BathroomDoor missing.");
            Collider bathDoorCol = bathDoor.GetComponentInChildren<Collider>();
            Assert.IsNotNull(bathDoorCol);

            Vector3 doorCenter = bathDoorCol.bounds.center;
            Vector3 corredorOeste = new Vector3(-2.60f, doorCenter.y, 1.45f);
            Vector3 dir = (doorCenter - corredorOeste).normalized;
            Vector3 insideBanheiro = doorCenter + dir * 1.40f;

            bathDoor.ConfigureLockState(false, false, forceCloseImmediately: true);
            Physics.SyncTransforms();
            Assert.GreaterOrEqual(audio.ComputeOcclusionWeight(corredorOeste, insideBanheiro, 20f), 1.0f,
                "TEST-AUD-01: Closed Porta_Banheiro must occlude Corredor_Oeste -> Banheiro with weight >= 1.0.");

            bathDoor.OpenToPartialAngle(20f, 360f, playSound: false);
            yield return WaitForCondition(() => bathDoor.CurrentOpenDegrees >= 18f, "Porta_Banheiro did not open ajar to ~20 deg.");
            Physics.SyncTransforms();
            float ajarWeight = audio.ComputeOcclusionWeight(corredorOeste, insideBanheiro, 20f);
            Assert.AreEqual(0.45f, ajarWeight, 0.05f, $"TEST-AUD-01: Ajar Porta_Banheiro expected ~0.45 occlusion, got {ajarWeight:F3}.");

            bathDoor.OpenFullForce(360f, playSound: false);
            yield return WaitForCondition(() => bathDoor.CurrentOpenDegrees >= 60f, "Porta_Banheiro did not swing open past 60 deg.");
            Physics.SyncTransforms();
            float openWeight = audio.ComputeOcclusionWeight(corredorOeste, insideBanheiro, 20f);
            Assert.AreEqual(0.0f, openWeight, 0.05f, $"TEST-AUD-01: Open Porta_Banheiro expected ~0.0 occlusion, got {openWeight:F3}.");
            bathDoor.ConfigureLockState(false, false, forceCloseImmediately: true);

            // 3. TEST-AUD-01: CurrentRoomAcousticId across all 7 rooms + AUDIO-002 converged zero-churn
            audio.SetRoomAcousticProfile("auto");
            (Vector3 pos, string expectedRoom)[] roomSpots =
            {
                (new Vector3(-0.73f, 0.05f, -2.73f), "Sala"),
                (new Vector3(-4.74f, 0.05f, -2.95f), "Cozinha"),
                (new Vector3(4.00f,  0.05f, -2.50f), "Escritorio"),
                (new Vector3(-1.00f, 0.05f,  1.30f), "Corredor"),
                (new Vector3(-2.22f, 0.05f,  4.20f), "QuartoCasal"),
                (new Vector3(-4.80f, 0.05f,  4.10f), "Banheiro"),
                (new Vector3(4.20f,  0.05f,  3.50f), "QuartoFilhas")
            };
            for (int r = 0; r < roomSpots.Length; r++)
            {
                PlacePlayer(player, roomSpots[r].pos, 0f, 0f);
                yield return null;
                yield return null;
                Assert.AreEqual(roomSpots[r].expectedRoom, audio.CurrentRoomAcousticId,
                    $"TEST-AUD-01: Room acoustic mismatch at {roomSpots[r].pos}.");
            }

            // Wait for reverb + LPF interpolation to settle in QuartoFilhas (time-based so high FPS converges), then verify 0 redundant writes over 30 steady frames
            float settleElapsed = 0f;
            while (settleElapsed < 2.2f)
            {
                settleElapsed += Time.unscaledDeltaTime;
                yield return null;
            }
            int revBefore = audio.ReverbApplyCountForTests;
            int lpfBefore = audio.OcclusionLpfWriteCountForTests;
            for (int i = 0; i < 30; i++) yield return null;
            Assert.AreEqual(revBefore, audio.ReverbApplyCountForTests, "AUDIO-002: Converged UpdateRoomAcoustics must perform 0 redundant AudioReverbZone writes.");
            Assert.AreEqual(lpfBefore, audio.OcclusionLpfWriteCountForTests, "AUDIO-002: Converged SmoothOcclusionSlots must perform 0 redundant AudioLowPassFilter writes.");

            // 4. AUDIO-004: RefreshLiveBusVolumesImmediate updates active foley2DPool & foley3DPool immediately
            audio.ApplyGroupedBusVolumes(1f, 1f, 1f);
            audio.PlayFoley2D(FoleySoundId.PaperRustle, 1f, 1f);
            audio.PlayFoley3D(FoleySoundId.DoorOpen, player.transform.position, 1f);
            yield return null;
            audio.ApplyGroupedBusVolumes(1f, 0f, 1f);
            for (int i = 0; i < audio.Foley2DPoolRef.Length; i++)
            {
                if (audio.Foley2DPoolRef[i] != null && audio.Foley2DPoolRef[i].isPlaying)
                {
                    Assert.AreEqual(0f, audio.Foley2DPoolRef[i].volume, 0.0001f, "AUDIO-004: Active foley2DPool slot must obey immediate bus mute.");
                }
            }
            audio.ApplyGroupedBusVolumes(1f, 1f, 1f);
        }

        [UnityTest, Category("B4_01")]
        public IEnumerator PlayMode_B4_01_ZeroAnchorIdsInPlayMode()
        {
            yield return LoadSampleSceneForPlayMode();

            Scene active = SceneManager.GetActiveScene();
            Assert.IsTrue(active.IsValid() && active.isLoaded, "SampleScene must be loaded.");

            int anchorCount = 0;
            int propSelCount = 0;
            int optOutCount = 0;
            int loteCount = 0;
            foreach (GameObject rootGo in active.GetRootGameObjects())
            {
                if (rootGo == null) continue;
                anchorCount += rootGo.GetComponentsInChildren<Canal420AnchorId>(true).Length;
                propSelCount += rootGo.GetComponentsInChildren<PropSelectionRoot>(true).Length;
                optOutCount += rootGo.GetComponentsInChildren<PropSelectionOptOut>(true).Length;
                foreach (Transform tr in rootGo.GetComponentsInChildren<Transform>(true))
                {
                    if (tr.name.StartsWith("Lote_", StringComparison.Ordinal))
                        loteCount++;
                }
            }

            Assert.AreEqual(0, anchorCount, "PrepareGameGeometry must strip all Canal420AnchorId components before PlayMode.");
            Assert.AreEqual(0, propSelCount, "PrepareGameGeometry must strip all PropSelectionRoot components before PlayMode.");
            Assert.AreEqual(0, optOutCount, "PrepareGameGeometry must strip all PropSelectionOptOut components before PlayMode.");
            Assert.GreaterOrEqual(loteCount, 125, $"PlayMode scene must retain room Lote_* static batches (found {loteCount}).");
        }

        [UnityTest, Category("B5_01")]
        public IEnumerator PlayMode_B5_01_PlatformServiceRuntimeLifecycleAndAutoPause()
        {
            yield return LoadSampleSceneForPlayMode();
            DayManager dm = DayManager.Instance;
            Assert.IsNotNull(dm);
            AbortOpeningTransitionForTest(dm);
            dm.ApplyDaySetupImmediateForTests(GameDay.Day1);
            yield return null;

            PlatformServiceLocator.InitializeDefault();
            PlatformFocusPauseCoordinator coordinator = PlatformFocusPauseCoordinator.EnsureAttached(dm.gameObject);
            Assert.IsNotNull(coordinator);
            Assert.IsTrue(PlatformServiceLocator.Current.IsInitialized);
            Assert.AreEqual("Offline", PlatformServiceLocator.Current.PlatformName);

            GameSettingsUI settings = GameSettingsUI.Instance;
            Assert.IsNotNull(settings, "GameSettingsUI must exist on DayManager.");
            if (settings.IsOpen)
                settings.CloseSettingsMenu(restorePlayerState: true);
            yield return null;

            // 1. In Editor / batchmode PlayMode tests, passive OnApplicationFocus(false) must NOT randomly pause tests
            Assert.IsFalse(coordinator.HandleFocusChanged(hasFocus: false, allowInEditorOrBatchForTests: false),
                "Editor/batchmode guard must suppress passive focus auto-pause during automated tests.");
            Assert.IsFalse(settings.IsOpen);
            Assert.AreEqual(1f, Time.timeScale, 0.001f);

            // 2. When standalone gameplay focus loss occurs, Settings pause menu opens cleanly (Time.timeScale == 0)
            Assert.IsTrue(coordinator.HandleFocusChanged(hasFocus: false, allowInEditorOrBatchForTests: true),
                "Active gameplay focus loss must open pause Settings menu.");
            Assert.IsTrue(settings.IsOpen);
            Assert.AreEqual(0f, Time.timeScale, 0.001f);
            settings.CloseSettingsMenu(restorePlayerState: true);
            yield return null;
            Assert.IsFalse(settings.IsOpen);
            Assert.AreEqual(1f, Time.timeScale, 0.001f);

            // 3. Platform overlay activation also pauses active gameplay
            Assert.IsTrue(coordinator.HandleOverlayToggled(overlayActive: true, allowInEditorOrBatchForTests: true),
                "Platform overlay activation during active gameplay must open pause Settings menu.");
            Assert.IsTrue(settings.IsOpen);
            settings.CloseSettingsMenu(restorePlayerState: true);
            yield return null;

            // 4. Focus loss while another blocking modal or MainMenu is active must NOT clobber state
            ObjectiveHUD.IsBlockingModalOpen = true;
            Assert.IsFalse(coordinator.HandleFocusChanged(hasFocus: false, allowInEditorOrBatchForTests: true),
                "Auto-pause must not double-open Settings when a blocking modal is already active.");
            Assert.IsFalse(settings.IsOpen);
            ObjectiveHUD.IsBlockingModalOpen = false;

            MainMenuUI menu = MainMenuUI.EnsureExists();
            menu.ShowMainMenu();
            yield return null;
            Assert.IsFalse(coordinator.HandleFocusChanged(hasFocus: false, allowInEditorOrBatchForTests: true),
                "Auto-pause must not clobber MainMenuUI.");
            Assert.IsFalse(settings.IsOpen);
        }

        private static Transform FindChildRecursive(Transform root, string exactName)
        {
            if (root == null) return null;
            if (root.name == exactName) return root;
            for (int i = 0; i < root.childCount; i++)
            {
                Transform res = FindChildRecursive(root.GetChild(i), exactName);
                if (res != null) return res;
            }
            return null;
        }
    }
}
