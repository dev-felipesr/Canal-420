#if UNITY_EDITOR
using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;
using Canal420.Audio;
using Canal420.Core;
using Canal420.Effects;
using Canal420.Events;
using Canal420.Interaction;
using Canal420.Player;
using Canal420.Puzzles;
using Canal420.UI;
using Object = UnityEngine.Object;

namespace Canal420.EditorTools
{
    [TestFixture]
    public class Canal420PlayModeTests
    {
        private bool prevSuppressAutoBootstrap;
        private int prevSavedDay;
        private bool hadSavedDay;
        private float prevMasterVol;

        [SetUp]
        public void SetUp()
        {
            prevSuppressAutoBootstrap = MainMenuUI.SuppressAutoBootstrapForTests;
            // Persists across EnterPlayMode Domain Reload via SessionState inside SuppressAutoBootstrapForTests
            MainMenuUI.SuppressAutoBootstrapForTests = true;

            hadSavedDay = PlayerPrefs.HasKey("Canal420_SavedDay");
            prevSavedDay = hadSavedDay ? PlayerPrefs.GetInt("Canal420_SavedDay", 1) : -1;
            prevMasterVol = PlayerPrefs.GetFloat("Canal420_MasterVolume", 1f);

            if (!EditorApplication.isPlaying)
            {
                EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity", OpenSceneMode.Single);
            }
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1f;
            AudioListener.pause = false;
            ObjectiveHUD.IsBlockingModalOpen = false;
            InventoryState.ClearAll();
            DoorInteractable.PlayerHasSafeKey = false;

            if (EditorApplication.isPlaying)
            {
                yield return new ExitPlayMode();
            }

            MainMenuUI.SuppressAutoBootstrapForTests = prevSuppressAutoBootstrap;
            if (hadSavedDay && prevSavedDay >= 1 && prevSavedDay <= 3)
            {
                PlayerPrefs.SetInt("Canal420_SavedDay", prevSavedDay);
            }
            else
            {
                PlayerPrefs.DeleteKey("Canal420_SavedDay");
            }
            PlayerPrefs.SetFloat("Canal420_MasterVolume", prevMasterVol);
            PlayerPrefs.Save();
        }

        [UnityTest]
        public IEnumerator PlayMode_MainMenuLiveShowcaseInputIsolationAndSettingsRoundTrip()
        {
            yield return new EnterPlayMode();
            yield return null;
            yield return null;

            Canal420LightingTests.AssertGameBatches(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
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

            CanvasGroup blackFade = GetPrivateField<CanvasGroup>(dm, "blackFadeGroup");
            Assert.IsNotNull(blackFade, "blackFadeGroup missing.");
            Assert.LessOrEqual(blackFade.alpha, 0.01f, "blackFadeGroup must be transparent (0) while Main Menu live 3D showcase is open.");

            GameObject menuCanvas = GetPrivateField<GameObject>(menu, "canvasRoot");
            Transform crtFallback = FindChildRecursive(menuCanvas.transform, "CRT_Standby_Backdrop");
            Assert.IsNotNull(crtFallback);
            Assert.IsFalse(crtFallback.gameObject.activeSelf,
                "Opaque CRT_Standby_Backdrop must be hidden when live 3D showcase camera is active.");

            // 2. Physical 3D TV runs MainMenuStandby live glow
            ProceduralCRTFeed crtFeed = GetPrivateField<ProceduralCRTFeed>(tv, "crtFeed");
            Light tvGlow = GetPrivateField<Light>(tv, "tvGlowLight");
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
            float savedFovPref = PlayerPrefs.GetFloat("Canal420_FOV", 60f);
            bool hadFovPref = PlayerPrefs.HasKey("Canal420_FOV");
            settings.OpenSettingsMenu();
            yield return null;
            Assert.IsTrue(settings.IsOpen, "GameSettingsUI should open from Main Menu.");
            Assert.AreEqual(1f, Time.timeScale, 0.01f, "Options opened from Main Menu must keep Time.timeScale == 1f for live preview.");
            Assert.IsFalse(AudioListener.pause, "AudioListener must remain unpaused in Options from Main Menu for live volume preview.");

            GameObject settingsCanvas = GetPrivateField<GameObject>(settings, "canvasRoot");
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
            MethodInfo onFovChangedMi = typeof(GameSettingsUI).GetMethod("OnFovSliderChanged", BindingFlags.Instance | BindingFlags.NonPublic);
            if (onFovChangedMi != null)
            {
                onFovChangedMi.Invoke(settings, new object[] { 74f });
                yield return null;
                if (Camera.main != null)
                {
                    Assert.AreEqual(MainMenuUI.ShowcaseCameraFov, Camera.main.fieldOfView, 0.25f,
                        "Changing FOV in Main Menu Options must not fight ShowcaseCameraFov.");
                }
                Assert.AreEqual(74f, player.BaseFOV, 0.1f, "Chosen FOV must persist to PlayerController.BaseFOV.");
            }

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

            if (hadFovPref) PlayerPrefs.SetFloat("Canal420_FOV", savedFovPref);
            else PlayerPrefs.DeleteKey("Canal420_FOV");
            PlayerPrefs.Save();
        }

        [UnityTest]
        public IEnumerator PlayMode_AudioRainDesyncOcclusionSilenceAndPausedVolumeUpdates()
        {
            yield return new EnterPlayMode();
            yield return null;
            yield return null;

            DayManager dm = Object.FindAnyObjectByType<DayManager>();
            if (dm != null) AbortOpeningTransitionForTest(dm);

            Canal420AudioManager audio = Object.FindAnyObjectByType<Canal420AudioManager>();
            Assert.IsNotNull(audio, "Canal420AudioManager missing.");

            // 1. All 4 rain window sources are playing with staggered playback times & varied pitches (no comb-filter lock)
            AudioSource[] rainSources = GetPrivateField<AudioSource[]>(audio, "rainWindowSources");
            AudioSource extFloor = GetPrivateField<AudioSource>(audio, "exteriorFloorSource");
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
            Assert.AreEqual(0f, GetPrivateField<AudioSource>(audio, "roomToneSource").volume, 0.0001f);
            Assert.AreEqual(0f, extFloor.volume, 0.0001f, "PulseSilenceDread must immediately silence exteriorFloorSource.");
            for (int i = 0; i < rainSources.Length; i++)
            {
                Assert.AreEqual(0f, rainSources[i].volume, 0.0001f,
                    $"PulseSilenceDread must immediately silence rainWindowSources[{i}].");
            }

            // 4. Power grid toggle cleanly stops & restarts refrigerator hum
            AudioSource fridgeSrc = GetPrivateField<AudioSource>(audio, "fridgeHumSource");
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
            yield return new EnterPlayMode();
            yield return null;
            yield return null;

            DayManager dm = Object.FindAnyObjectByType<DayManager>();
            PlayerController player = Object.FindAnyObjectByType<PlayerController>();
            Canal420AudioManager audio = Object.FindAnyObjectByType<Canal420AudioManager>();
            Assert.IsNotNull(dm);
            Assert.IsNotNull(player);
            Assert.IsNotNull(audio);
            AbortOpeningTransitionForTest(dm);

            MethodInfo applyDayMi = typeof(DayManager).GetMethod("ApplyDaySetupImmediate", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(applyDayMi, "DayManager.ApplyDaySetupImmediate missing.");

            // --- DAY 1 ---
            applyDayMi.Invoke(dm, new object[] { GameDay.Day1, true });
            yield return null;

            Assert.AreEqual(GameDay.Day1, dm.CurrentDay);
            Assert.IsTrue(GetPrivateField<GameObject>(dm, "propsDia1").activeSelf, "Props_Dia1 must be active on Day 1.");
            Assert.IsFalse(GetPrivateField<GameObject>(dm, "propsDia2").activeSelf, "Props_Dia2 must be inactive on Day 1.");
            Assert.IsFalse(GetPrivateField<GameObject>(dm, "propsDia3").activeSelf, "Props_Dia3 must be inactive on Day 1.");
            Assert.IsFalse(GetPrivateField<GameObject>(dm, "quartoFilhas").activeSelf, "Quarto_Filhas must be inactive on Day 1.");
            Assert.IsTrue(GetPrivateField<DoorInteractable>(dm, "officeDoor").IsLocked, "Office door must be locked on Day 1.");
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
            // EnterPlayMode runs inside the EditMode runner. Measure the 0.9 s budget
            // in the same scaled clock as the hinge instead of relying on frame count.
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
            applyDayMi.Invoke(dm, new object[] { GameDay.Day2, true });
            yield return null;

            Assert.AreEqual(GameDay.Day2, dm.CurrentDay);
            Assert.IsFalse(bathDoor.IsOpen, "Free interior doors must reset closed on day transition.");
            Assert.IsTrue(GetPrivateField<GameObject>(dm, "propsDia2").activeSelf);
            Assert.IsFalse(GetPrivateField<DoorInteractable>(dm, "officeDoor").IsLocked, "Office door must be unlocked on Day 2.");
            Assert.IsTrue(player.IsDepressantActive, "Day 2 must activate depressant movement mode.");

            // --- DAY 3 ---
            applyDayMi.Invoke(dm, new object[] { GameDay.Day3, true });
            yield return null;

            Assert.AreEqual(GameDay.Day3, dm.CurrentDay);
            Assert.IsTrue(GetPrivateField<GameObject>(dm, "propsDia3").activeSelf);
            Assert.IsFalse(dm.IsDay3PrePillGateBlocked(out _), "Day 3 must not enforce rigid pre-pill gate.");
            Assert.IsFalse(GetPrivateField<bool>(audio, "isPowerGridActive"), "Day 3 must start in power blackout.");

            // Alarm clock frozen at 03:12:00 on Day 3
            Transform alarmTr = FindChildRecursive(casa.transform, "Despertador_CriadoMudo");
            AnalogClockController alarmClock = alarmTr.GetComponent<AnalogClockController>();
            Assert.IsFalse(alarmClock.IsRunning, "Bedroom alarm clock must freeze on Day 3 blackout.");
            alarmClock.GetDisplayedTime(out int ah, out int am, out _);
            Assert.AreEqual(3, ah);
            Assert.AreEqual(12, am);

            // Collecting Day 3 flashlight equips FlashlightController
            MethodInfo handleTaskMi = typeof(DayManager).GetMethod("HandleTaskCompleted", BindingFlags.Instance | BindingFlags.NonPublic);
            InventoryState.AddItem("lanterna_dia3");
            handleTaskMi.Invoke(dm, new object[] { "pegar_lanterna_dia3" });
            yield return null;

            FlashlightController fc = player.GetComponent<FlashlightController>();
            Assert.IsNotNull(fc);
            Assert.IsTrue(fc.HasFlashlight && fc.IsLightOn, "Picking up lanterna_dia3 must equip & illuminate FlashlightController.");

            // Consuming stimulant capsule clears blackout vertigo and starts boost
            handleTaskMi.Invoke(dm, new object[] { "engolir_capsula_dia3" });
            yield return null;
            Assert.IsTrue(dm.IsStimulantBoostOrReboundActive, "Consuming stimulant capsule must trigger stabilization/rebound boost.");
            Assert.AreEqual(0f, GetPrivateField<float>(dm, "day3BlackoutVertigo01"), 0.001f);

            // Unlocking Safe 1009 activates Quarto_Filhas and grants unified safe key
            InventoryState.AddItem(InventoryState.SafeCorridorKeyId);
            Assert.IsTrue(DoorInteractable.PlayerHasSafeKey);
            MethodInfo safeUnlockedMi = typeof(DayManager).GetMethod("HandleDay3SafeUnlocked", BindingFlags.Instance | BindingFlags.NonPublic);
            safeUnlockedMi.Invoke(dm, null);
            yield return null;
            Assert.IsTrue(GetPrivateField<GameObject>(dm, "quartoFilhas").activeSelf,
                "Unlocking Safe 1009 must pre-activate Quarto_Filhas.");

            // --- DAY 4 + END SCREEN ---
            applyDayMi.Invoke(dm, new object[] { GameDay.Day4_Prelude, true });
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
            yield return new EnterPlayMode();
            // Closures must be created after EnterPlayMode reloads the scripting domain.
            yield return RunDay2DoorBeforeTapeAndLatePrescription();
        }

        private static IEnumerator RunDay2DoorBeforeTapeAndLatePrescription()
        {
            yield return null;
            DayManager dm = BeginDayForTest(GameDay.Day2);
            PlayerController player = Object.FindAnyObjectByType<PlayerController>();
            TVController tv = GetPrivateField<TVController>(dm, "tvController");
            DoorInteractable door = GetPrivateField<DoorInteractable>(dm, "corridorLockedDoor");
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
            yield return new EnterPlayMode();
            // Closures must be created after EnterPlayMode reloads the scripting domain.
            yield return RunDay3CluesReplayAndProbeRefresh();
        }

        private static IEnumerator RunDay3CluesReplayAndProbeRefresh()
        {
            yield return null;
            DayManager dm = BeginDayForTest(GameDay.Day3);
            var handleTask = typeof(DayManager).GetMethod("HandleTaskCompleted", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(handleTask);

            dm.RefreshInteriorReflectionProbes();
            Coroutine initialPass = GetPrivateField<Coroutine>(dm, "probeRefreshCoroutine");
            Assert.IsNotNull(initialPass);
            yield return null;
            dm.RefreshInteriorReflectionProbes();
            Assert.AreSame(initialPass, GetPrivateField<Coroutine>(dm, "probeRefreshCoroutine"));

            InteractionSystem interaction = InteractionSystem.Instance;
            handleTask.Invoke(dm, new object[] { "arquivo_metalico_opc" });
            interaction.ShowDocument("JORNAL", "Teste PlayMode.");
            Assert.IsTrue(interaction.IsDocumentOpen);
            handleTask.Invoke(dm, new object[] { "bilhete_margaret_dia3_opc" });
            handleTask.Invoke(dm, new object[] { "calendario_d3_opc" });
            handleTask.Invoke(dm, new object[] { "calendario_folha_anterior_opc" });
            Assert.IsTrue(dm.HasCompletedDay3Clue(" CALENDARIO_D3_OPC "));
            var queue = GetPrivateField<System.Collections.Generic.Queue<string>>(dm, "pendingDay3Clues");
            CollectionAssert.AreEqual(new[] { "arquivo_metalico_opc", "bilhete_margaret_dia3_opc",
                "calendario_folha_anterior_opc" }, queue.ToArray());
            yield return new WaitForSeconds(0.6f);
            Assert.IsFalse(dm.IsStimulantBoostOrReboundActive);
            interaction.CloseDocument();
            yield return WaitForCondition(() => dm.IsStimulantBoostOrReboundActive, "Newspaper crash was lost.");
            yield return WaitForCondition(() => queue.Count == 0, "Clues failed to drain.");

            WatcherHallucination watcher = Object.FindAnyObjectByType<WatcherHallucination>(FindObjectsInactive.Include);
            Assert.IsNotNull(watcher);
            typeof(WatcherHallucination).GetField("hasTriggered", BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(watcher, true);
            watcher.DisarmAndHide();
            Assert.IsTrue(watcher.HasTriggered, "A mid-day disarm must preserve the one-shot.");
            dm.RecordDay2EndPose(new Vector3(-0.84f, 0.02f, -3.0f), 180f);
            ApplyDayForTest(dm, GameDay.Day3);
            Assert.IsFalse(watcher.HasTriggered);
            Assert.IsFalse(dm.HasCompletedDay3Clue("arquivo_metalico_opc"));
            Assert.IsFalse(GetPrivateField<bool>(dm, "hasRecordedDay2EndPose"));
            ApplyDayForTest(dm, GameDay.Day3);
            var spawn = GetPrivateField<Transform>(dm, "spawnDia3");
            Assert.AreEqual(spawn.position.z, Object.FindAnyObjectByType<PlayerController>().transform.position.z, 0.02f);
        }

        [UnityTest]
        public IEnumerator PlayMode_Day3PortraitBeforePowerSafeAndRoomModal()
        {
            yield return new EnterPlayMode();
            // Closures must be created after EnterPlayMode reloads the scripting domain.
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

            DoorInteractable door = GetPrivateField<DoorInteractable>(dm, "corridorLockedDoor");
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
            yield return new EnterPlayMode();
            // Closures must be created after EnterPlayMode reloads the scripting domain.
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

            MethodInfo applyDayMi = typeof(DayManager).GetMethod("ApplyDaySetupImmediate", BindingFlags.Instance | BindingFlags.NonPublic);
            applyDayMi.Invoke(dm, new object[] { GameDay.Day1, true });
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

            MethodInfo returnMenuMi = typeof(GameSettingsUI).GetMethod("ReturnToMainMenuFromSettings", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(returnMenuMi);
            returnMenuMi.Invoke(settings, null);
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
            var setup = typeof(DayManager).GetMethod("ApplyDaySetupImmediate", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(setup);
            setup.Invoke(dm, new object[] { day, true });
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
            float deadline = Time.realtimeSinceStartup + 12f;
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
            FieldInfo transFi = typeof(DayManager).GetField("isTransitioning", BindingFlags.Instance | BindingFlags.NonPublic);
            FieldInfo activeCoroFi = typeof(DayManager).GetField("activeTransitionCoroutine", BindingFlags.Instance | BindingFlags.NonPublic);
            FieldInfo pendingMenuFi = typeof(DayManager).GetField("openingPendingMainMenu", BindingFlags.Instance | BindingFlags.NonPublic);
            FieldInfo probeCoroFi = typeof(DayManager).GetField("probeRefreshCoroutine", BindingFlags.Instance | BindingFlags.NonPublic);
            FieldInfo lastProbeFrameFi = typeof(DayManager).GetField("lastProbeRefreshFrame", BindingFlags.Instance | BindingFlags.NonPublic);
            if (transFi != null) transFi.SetValue(dm, false);
            if (activeCoroFi != null) activeCoroFi.SetValue(dm, null);
            if (pendingMenuFi != null) pendingMenuFi.SetValue(dm, false);
            if (probeCoroFi != null) probeCoroFi.SetValue(dm, null);
            if (lastProbeFrameFi != null) lastProbeFrameFi.SetValue(dm, -1);
            dm.SetBlackFadeAlphaImmediate(0f);
            GameObject studioLogo = GetPrivateField<GameObject>(dm, "studioLogoRoot");
            if (studioLogo != null) studioLogo.SetActive(false);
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

        private static T GetPrivateField<T>(object target, string fieldName)
        {
            FieldInfo fi = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(fi, $"Field '{fieldName}' not found on {target.GetType().Name}.");
            return (T)fi.GetValue(target);
        }
    }
}
#endif
