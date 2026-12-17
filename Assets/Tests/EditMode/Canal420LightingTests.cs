#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Canal420.Audio;
using Canal420.Core;
using Canal420.Interaction;
using Canal420.Tests.EditMode;
using Object = UnityEngine.Object;

namespace Canal420.EditorTools
{
    [InitializeOnLoad]
    public class Canal420LightingTests
    {
        private const string SessionKey = "Canal420_LightingTests_Verified_v71";
        private static int pendingRebuildRetries = 10;

        internal const string EnableAutoTestsPrefKey = "Canal420_EnableAutoTests";

        internal static bool IsDeferredAutoCheckAllowedForState(bool isBatchMode, bool optInPref)
        {
            return !isBatchMode && optInPref;
        }

        static Canal420LightingTests()
        {
            EditorApplication.delayCall += TryRunDeferredEditorCheck;
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
        }

        private static void OnPlayModeStateChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.EnteredEditMode)
            {
                pendingRebuildRetries = 10;
                EditorApplication.delayCall += TryRunDeferredEditorCheck;
            }
        }

        private static void TryRunDeferredEditorCheck()
        {
            if (Application.isBatchMode || !EditorPrefs.GetBool(EnableAutoTestsPrefKey, false))
                return;

            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
                return;

            if (SessionState.GetBool(SessionKey, false))
                return;

            Scene active = SceneManager.GetActiveScene();
            if (!active.IsValid() || !active.isLoaded)
                return;

            GameObject casa = GameObject.Find("Casa_Base");
            if (casa == null)
                return;

            DayManager dm = Object.FindAnyObjectByType<DayManager>();
            InteriorLightingController lighting = dm != null ? dm.GetComponent<InteriorLightingController>() : null;
            ReflectionProbe[] probes = lighting != null ? lighting.InteriorReflectionProbes : null;
            TVController wiredTv = dm != null ? dm.TvControllerRef : null;
            GameObject d2Root = Canal420TestHelpers.FindInactiveRoot("Props_Dia2");
            GameObject d3Root = Canal420TestHelpers.FindInactiveRoot("Props_Dia3");
            Transform bottleTr = d3Root != null ? Canal420TestHelpers.FindChildRecursive(d3Root.transform, "Frasco_Estimulante_Dia3") : null;
            InspectableObject bottleInsp = bottleTr != null ? bottleTr.GetComponent<InspectableObject>() : null;
            string currentBottleDoc = bottleInsp != null ? bottleInsp.DocumentBodyRef : null;
            Transform margaretTr = d3Root != null ? Canal420TestHelpers.FindChildRecursive(d3Root.transform, "Margaret_Jumpscare") : null;
            bool phase3SceneBuilt = d2Root != null
                && Canal420TestHelpers.FindChildRecursive(d2Root.transform, "Gravata_Frouxa") != null
                && Canal420TestHelpers.FindChildRecursive(d2Root.transform, "Aparicao_Porta_Banheiro_D2") != null
                && d3Root != null
                && Canal420TestHelpers.FindChildRecursive(d3Root.transform, "Estimulante_Dia3_Mesa") != null
                && Canal420TestHelpers.FindChildRecursive(d3Root.transform, "Espelho_Dia3") != null
                && Canal420TestHelpers.FindChildRecursive(d3Root.transform, "Cabelo_Caido_Esq") != null
                && margaretTr != null
                && margaretTr.GetComponentInChildren<SkinnedMeshRenderer>(true) != null
                && margaretTr.GetComponent<Animator>() != null
                && margaretTr.GetComponent<Animator>().runtimeAnimatorController != null
                && !string.IsNullOrEmpty(currentBottleDoc)
                && currentBottleDoc.Contains("DATA: --/--/--")
                && !currentBottleDoc.Contains("Restam apenas duas");
            GameObject filhasRoot = Canal420TestHelpers.FindInactiveRoot("Quarto_Filhas");
            Transform perfilBoxTr = Canal420TestHelpers.FindChildRecursive(casa.transform, "Perfil_Porta_Box");
            bool phase4SceneBuilt = Canal420TestHelpers.FindChildRecursive(casa.transform, "Borda_Bandeja_N") != null
                && Canal420TestHelpers.FindChildRecursive(casa.transform, "Aro_Trempe_0_0_N") != null
                && perfilBoxTr != null && perfilBoxTr.localPosition.y > 1.040f
                && filhasRoot != null
                && Canal420TestHelpers.FindChildRecursive(filhasRoot.transform, "Cadeira_Infantil_1") != null;
            Canal420AudioManager audioMgr = Object.FindAnyObjectByType<Canal420AudioManager>();
            AudioClip[] woodSteps = audioMgr != null ? audioMgr.CustomWoodStepsRef : null;
            bool audioReady = woodSteps != null && woodSteps.Length > 0;
            if (audioReady && audioMgr != null)
            {
                List<Canal420AudioManager.FoleyClipOverride> ov = audioMgr.FoleyOverridesRef;
                if (ov != null)
                {
                    for (int i = 0; i < ov.Count; i++)
                    {
                        if (ov[i].soundId == FoleySoundId.EerieLullabyHum && ov[i].clip != null && ov[i].clip.name == "eerie_lullaby_hum")
                        {
                            audioReady = false;
                            break;
                        }
                    }
                }
            }
            Transform ovenPlateCheckTr = Canal420TestHelpers.FindChildRecursive(casa.transform, "Prato_Tampado_Forno");
            BoxCollider ovenPlateCheckCol = ovenPlateCheckTr != null ? ovenPlateCheckTr.GetComponent<BoxCollider>() : null;
            bool m4CollidersReady = ovenPlateCheckCol != null && ovenPlateCheckCol.enabled && !ovenPlateCheckCol.isTrigger;
            if (casa.transform.Find(Canal420GreyboxBuilder.VersionMarkerName) == null || !phase3SceneBuilt || !phase4SceneBuilt || !m4CollidersReady || !audioReady || wiredTv == null || probes == null || probes.Length != 8 || probes[0] == null)
            {
                if (pendingRebuildRetries-- > 0)
                {
                    EditorApplication.delayCall += TryRunDeferredEditorCheck;
                }
                return;
            }

            SessionState.SetBool(SessionKey, true);
            RunAllSuiteAndValidators(fromAutoHook: true);
        }

        [MenuItem("Canal 420/Executar Auditoria e Testes de Iluminação", priority = 15)]
        public static void MenuRunAllSuite()
        {
            if (GameObject.Find("Casa_Base") == null)
            {
                EditorSceneManager.OpenScene(Canal420AssetPaths.SampleScenePath, OpenSceneMode.Single);
            }
            RunAllSuiteAndValidators(fromAutoHook: false);
        }

        /// <summary>
        /// Abre SampleScene em batchmode, reconstrói a arquitetura ativa e executa testes e auditorias.
        /// </summary>
        public static void RunBatchBuildAndAudit()
        {
            EditorSceneManager.OpenScene(Canal420AssetPaths.SampleScenePath, OpenSceneMode.Single);
            Canal420GreyboxBuilder.MenuBuildResidence();
            RunAllSuiteBatch();
        }

        public static void RunAllSuiteBatch()
        {
            EditorSceneManager.OpenScene(Canal420AssetPaths.SampleScenePath, OpenSceneMode.Single);
            int failed = RunAllSuiteAndValidators(fromAutoHook: false, runValidators: false);
            Canal420SceneValidator.ValidateAllBatch();
            if (failed > 0)
            {
                throw new InvalidOperationException($"Canal420LightingTests.RunAllSuiteBatch failed with {failed} failing test(s).");
            }
        }

        internal static void AssertGameBatches(Scene scene) => Canal420TestHelpers.AssertGameBatches(scene);

        private static int RunAllSuiteAndValidators(bool fromAutoHook, bool runValidators = true)
        {
            using (PreferenceStore.OverrideForTests(new InMemoryPreferencesBackend()))
            {
                var lighting = new LightingInvariantTests();
                var geometry = new GeometryAnchorTests();
                var shaders = new ShaderBatchingTests();
                var audio = new AudioInvariantTests();
                var ui = new UIModalInvariantTests();
                var narrative = new NarrativeProgressionTests();

                Action[] cases =
                {
                    lighting.ZeroExternalLightAndZeroSkyboxInScene,
                    geometry.TwoSidedWallsAndNonOccludingLampShades,
                    lighting.AllMotivatedLightsCastContainedShadowsAndLowSaturation,
                    lighting.InternalBoxProjectedReflectionProbesConfigured,
                    lighting.AllDaysPreserveIndoorRulesAndBlackoutProgression,
                    lighting.SanityEffectsPreventsCrushedBlacksAndProfileIsValid,
                    lighting.SafeVisorLightOnlyLitWhenRevealedAndPowered,
                    geometry.GeometryAnchorsAndDoorsRemainUntouched,
                    lighting.BrightShadowsAndFullBrightnessSettingsWorkSelectively,
                    ui.ResolutionAndVSyncDefaultsAndNotchClamping,
                    shaders.FaucetSplashParticleSystemBuildsWithoutDurationWarning,
                    shaders.ProceduralCRTFeedHoistedSamplersPreserveExactPixels,
                    shaders.HorrorScreenOverlayFlashStaysVisibleForMinFrames,
                    audio.AudioAssetsAllHavePreloadAudioDataEnabled,
                    shaders.ProceduralCRTFeedSingleRenderBurstAndTVDay3MinFrames,
                    narrative.Phase3StimulantWatchersDomesticHorrorAndTrapIntegrity,
                    geometry.Phase4VisualBugFixesAndWholeHouse3DModelOverhaul,
                    narrative.GameplayFlowSequencingAndLightRecoveryInvariants,
                    narrative.Phase2RetroSurfacesArtworksAndHudSuppressionInvariants,
                    narrative.Phase3SkinnedRigPsychologicalEventsAndClimaxInvariants,
                    ui.P0StabilityAudioPerformanceAndUiInvariants,
                    ui.P1PauseProjectorDoorAndAudioMixInvariants,
                    shaders.M1VisualShadersCookiesWindowsAndParticlesInvariants,
                    audio.M2AudioBusesLimiterRainDesyncSpectrumAndSilenceInvariants,
                    ui.M3VerbsInventoryModalsSettingsAndMainMenuInvariants,
                    narrative.M4NarrativeCohesionDay3VertigoEnvironmentalLoreAndClocksInvariants
                };

                int passed = 0;
                int failed = 0;
                foreach (Action test in cases)
                {
                    try
                    {
                        test();
                        passed++;
                    }
                    catch (Exception ex)
                    {
                        failed++;
                        Debug.LogError($"[Canal 420 LightingTests] FALHOU {test.Method.Name}: {ex.Message}\n{ex.StackTrace}");
                    }
                }

                if (failed == 0)
                {
                    Debug.Log($"[Canal 420 LightingTests] TODOS OS TESTES PASSARAM ({passed}/{cases.Length}) {(fromAutoHook ? "[AutoCheck]" : "[Manual]")}.");
                }
                else
                {
                    Debug.LogError($"[Canal 420 LightingTests] RESUMO: {passed}/{cases.Length} passaram, {failed} falharam.");
                }

                if (runValidators)
                {
                    Canal420SceneValidator.ValidateOpenScene();
                    Canal420SceneValidator.AuditSceneGeometry();
                }
                return failed;
            }
        }
    }
}
#endif
