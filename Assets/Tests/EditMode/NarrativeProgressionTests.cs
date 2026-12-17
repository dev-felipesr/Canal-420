using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Canal420.Audio;
using Canal420.Core;
using Canal420.Effects;
using Canal420.Events;
using Canal420.Interaction;
using Canal420.Player;
using Canal420.Puzzles;
using Canal420.UI;
using Canal420.EditorTools;
using static Canal420.Tests.EditMode.Canal420TestHelpers;
using Object = UnityEngine.Object;

namespace Canal420.Tests.EditMode
{
    [TestFixture]
    public class NarrativeProgressionTests : Canal420EditModeTestBase
    {
        [Test]
        public void Phase3StimulantWatchersDomesticHorrorAndTrapIntegrity()
        {
            GameObject casa = GameObject.Find("Casa_Base");
            GameObject propsD2 = FindInactiveRoot("Props_Dia2");
            GameObject propsD3 = FindInactiveRoot("Props_Dia3");
            DayManager dm = Object.FindAnyObjectByType<DayManager>();
            PlayerController pc = Object.FindAnyObjectByType<PlayerController>();
            SanityEffects sanity = Object.FindAnyObjectByType<SanityEffects>();
            SafeBoxPuzzle safe = Object.FindAnyObjectByType<SafeBoxPuzzle>(FindObjectsInactive.Include);

            Assert.IsNotNull(casa, "Casa_Base missing.");
            Assert.IsNotNull(propsD2, "Props_Dia2 missing.");
            Assert.IsNotNull(propsD3, "Props_Dia3 missing.");
            Assert.IsNotNull(dm, "DayManager missing.");
            Assert.IsNotNull(pc, "PlayerController missing.");
            Assert.IsNotNull(sanity, "SanityEffects missing.");
            Assert.IsNotNull(safe, "SafeBoxPuzzle missing.");

            // 1. SafeBoxPuzzle keeps code 1009 free without artificial clue gates
            Assert.AreEqual("1009", safe.CorrectCodeRef);
            Assert.IsTrue(safe.RequiresCircuitPowerRef);

            // 2. Day 3 stimulant physical anchor + dry-swallow consumable (excluded from BatchingStatic)
            Transform stimBottleTr = FindChildRecursive(propsD3.transform, "Frasco_Estimulante_Dia3");
            Transform stimCapsTr = FindChildRecursive(propsD3.transform, "Capsulas_Estimulante_Dia3");
            Assert.IsNotNull(stimBottleTr, "Frasco_Estimulante_Dia3 missing from Props_Dia3.");
            Assert.IsNotNull(stimCapsTr, "Capsulas_Estimulante_Dia3 missing from Props_Dia3.");

            InspectableObject bottleInsp = stimBottleTr.GetComponent<InspectableObject>();
            Assert.IsNotNull(bottleInsp);
            string bottleDoc = bottleInsp.DocumentBodyRef;
            Assert.IsNotNull(bottleDoc, "Stimulant bottle label document body must not be null.");
            Assert.IsTrue(bottleDoc.Contains("Fenproporex 25 mg") && bottleDoc.Contains("Cafeína"),
                "Stimulant bottle label document must specify Fenproporex 25 mg + Cafeína.");
            Assert.IsTrue(bottleDoc.Contains("DATA: --/--/--"),
                "Stimulant bottle label document must use the updated timeless redacted date.");
            Assert.IsFalse(bottleDoc.Contains("Restam apenas duas") || bottleDoc.Contains("duas cápsulas soltas"),
                "Stimulant bottle label document must stay timeless even after swallowing capsules.");

            InspectableObject capsInsp = stimCapsTr.GetComponent<InspectableObject>();
            Assert.IsNotNull(capsInsp);
            Assert.AreEqual("engolir_capsula_dia3", capsInsp.NormalizedTaskId);
            Assert.AreEqual("Engolir cápsula a seco", capsInsp.InteractionPrompt);
            Assert.IsTrue(capsInsp.IsMultiUseConsumableRef);
            Assert.AreEqual(FoleySoundId.DryPillSwallow, capsInsp.InteractSoundRef);
            GameObject[] stepVisuals = capsInsp.ConsumableStepVisualsRef;
            Assert.IsNotNull(stepVisuals);
            Assert.AreEqual(2, stepVisuals.Length, "Expected 2 loose stimulant capsules for dry swallow.");
            AssertSubtreeNotBatchingStatic(stimCapsTr, "Capsulas_Estimulante_Dia3");

            Transform bottleLabelTr = FindChildRecursive(stimBottleTr, "Rotulo_Manipulado_D3");
            Assert.IsNotNull(bottleLabelTr, "Rotulo_Manipulado_D3 missing under Frasco_Estimulante_Dia3.");
            Assert.IsNotNull(bottleLabelTr.GetComponent<MeshRenderer>()?.sharedMaterial?.mainTexture, "Rotulo_Manipulado_D3 texture missing.");

            Transform blisterTr = FindChildRecursive(stimCapsTr, "Cartela_Rebite_D3");
            Assert.IsNotNull(blisterTr, "Cartela_Rebite_D3 missing under Capsulas_Estimulante_Dia3.");
            Transform blisterPrintTr = blisterTr.Find("Impressao_Cartela");
            Assert.IsNotNull(blisterPrintTr?.GetComponent<MeshRenderer>()?.sharedMaterial?.mainTexture, "Cartela_Rebite_D3 printed back texture missing.");
            for (int b = 1; b <= 6; b++)
            {
                Transform blisterCell = blisterTr.Find($"Bolha_{b}");
                Assert.IsNotNull(blisterCell, $"Cartela_Rebite_D3 missing Bolha_{b}.");
                Assert.AreEqual("M_Metal_Dark", blisterCell.GetComponent<MeshRenderer>()?.sharedMaterial?.name,
                    $"Cartela_Rebite_D3 Bolha_{b} should be popped (M_Metal_Dark) to match the two loose capsules.");
            }

            // 3. PlayerController continuous chemical modifiers & SanityEffects rebound modulation
            bool savedActivating = pc.IsActivatingDrugActive;
            bool savedDepressant = pc.IsDepressantActive;
            try
            {
                pc.SetDepressantEffect(false);
                pc.SetActivatingDrugEffect(true);
                Assert.AreEqual(2.42f, pc.GetCurrentTargetMoveSpeedForTests(), 0.005f, "Base Day 3 stimulant speed must be 2.42 m/s.");

                pc.SetChemicalEffectModifiers(0.5f, 0.90f, 0.70f, 0.04f, 1.5f, 1.0f, -3.0f);
                float midSpeed = pc.GetCurrentTargetMoveSpeedForTests();
                Assert.Greater(midSpeed, 1.815f * 0.89f);
                Assert.Less(midSpeed, 2.42f);

                pc.SetActivatingDrugEffect(false);
                pc.ResetChemicalEffectsImmediate();
                Assert.AreEqual(1.815f, pc.GetCurrentTargetMoveSpeedForTests(), 0.005f, "Reset normal speed must return to 1.815 m/s.");

                sanity.SetStimulantModulation(0f, 0.85f, 0.65f);
                Assert.AreEqual(0.85f, sanity.CurrentChemicalRebound01, 0.001f);
                sanity.ClearStimulantModulationImmediate();
                Assert.AreEqual(0f, sanity.CurrentChemicalRebound01, 0.001f);
            }
            finally
            {
                pc.SetDepressantEffect(savedDepressant);
                pc.SetActivatingDrugEffect(savedActivating);
                pc.ResetChemicalEffectsImmediate();
                pc.SetHorrorCameraInfluence(0f, 0f);
                sanity.ClearStimulantModulationImmediate();
            }

            // 4. Watcher differentiation: SlumpedCian (D2) vs ChildWatcher (~1.18m, D3)
            Transform watcherD2Rig = FindChildRecursive(propsD2.transform, "Watcher_Dia2_Corredor");
            Transform watcherD2Fig = FindChildRecursive(propsD2.transform, "Watcher_Figura_D2");
            Transform watcherD3Rig = FindChildRecursive(propsD3.transform, "Watcher_Dia3_Corredor");
            Transform watcherD3Fig = FindChildRecursive(propsD3.transform, "Watcher_Figura_D3");
            Assert.IsNotNull(watcherD2Rig);
            Assert.IsNotNull(watcherD2Fig);
            Assert.IsNotNull(watcherD3Rig);
            Assert.IsNotNull(watcherD3Fig);

            WatcherHallucination whD2 = watcherD2Rig.GetComponent<WatcherHallucination>();
            WatcherHallucination whD3 = watcherD3Rig.GetComponent<WatcherHallucination>();
            Assert.IsNotNull(whD2);
            Assert.IsNotNull(whD3);
            Assert.AreEqual(1.46f, whD2.EyeHeightOffset, 0.01f, "Watcher_D2 eyeHeightOffset must be 1.46m.");
            Assert.AreEqual(0.98f, whD3.EyeHeightOffset, 0.02f, "Watcher_D3 eyeHeightOffset must align with child head (~0.98m).");
            Assert.IsTrue(whD3.HideViaDarkBlackoutRef, "Watcher_D3 must retreat via 0.22s dark blackout.");

            Assert.IsNotNull(FindChildRecursive(watcherD2Fig, "Gravata_Frouxa"), "Watcher_Figura_D2 must exhibit SlumpedCian shirt/tie details.");
            Assert.IsNotNull(FindChildRecursive(watcherD3Fig, "Cabelo_Caido_Esq"), "Watcher_Figura_D3 must exhibit ChildWatcher shoulder hair.");
            AssertSubtreeNotBatchingStatic(watcherD2Fig, "Watcher_Figura_D2");
            AssertSubtreeNotBatchingStatic(watcherD3Fig, "Watcher_Figura_D3");

            string[] reqJoints = { "Torso_Esguio", "Ombros_Curvados", "Braco_Esq", "Braco_Dir", "Pescoco_Inclinado", "Cabeca_Silhueta" };
            foreach (Transform fig in new[] { watcherD2Fig, watcherD3Fig })
            {
                for (int j = 0; j < reqJoints.Length; j++)
                {
                    Assert.IsNotNull(fig.Find(reqJoints[j]), $"{fig.name} missing required joint {reqJoints[j]}.");
                }
                Assert.IsNotNull(fig.Find("Cabeca_Silhueta/Boca_Escura"), $"{fig.name} missing Cabeca_Silhueta/Boca_Escura.");

                Renderer[] renderers = fig.GetComponentsInChildren<Renderer>(true);
                Assert.Greater(renderers.Length, 0, $"{fig.name} must have at least one Renderer (SkinnedMeshRenderer).");
                float minY = float.MaxValue;
                float maxY = float.MinValue;
                for (int i = 0; i < renderers.Length; i++)
                {
                    Renderer r = renderers[i];
                    if (r == null) continue;
                    Material[] mats = r.sharedMaterials;
                    if (mats != null)
                    {
                        for (int m = 0; m < mats.Length; m++)
                        {
                            if (mats[m] != null)
                            {
                                Assert.AreNotEqual("M_Porcelain_White", mats[m].name, $"{fig.name} must not use bright M_Porcelain_White eyes.");
                            }
                        }
                    }
                    Bounds b = ComputeSafeWorldBoundsForTest(r);
                    if (b.min.y < minY) minY = b.min.y;
                    if (b.max.y > maxY) maxY = b.max.y;
                }
                Assert.GreaterOrEqual(minY, -0.005f, $"{fig.name} sinks below floor (min.y={minY:F4}).");
                Assert.LessOrEqual(minY, 0.015f, $"{fig.name} floats above floor (min.y={minY:F4}).");
                if (fig == watcherD3Fig)
                {
                    Assert.GreaterOrEqual(maxY, 1.08f, $"ChildWatcher height too short ({maxY:F3}m).");
                    Assert.LessOrEqual(maxY, 1.26f, $"ChildWatcher height too tall ({maxY:F3}m, expected ~1.18m).");
                }
            }

            Material childGownMat = AssetDatabase.LoadAssetAtPath<Material>(Canal420AssetPaths.GreyboxMaterialPath("M_Child_Nightgown_Dusty.mat"));
            Assert.IsNotNull(childGownMat, "M_Child_Nightgown_Dusty.mat missing.");
            Color.RGBToHSV(childGownMat.color, out _, out float childSat, out _);
            Assert.LessOrEqual(childSat, 0.45f, $"M_Child_Nightgown_Dusty saturation {childSat:F2} exceeds 0.45.");

            // 5. Domestic psychological horror: non-batched office chair, room guards, Espelho_Dia3, evolving Porta_Rua_Interagir, procedural audio beats
            Transform officeChair = FindChildRecursive(casa.transform, "Cadeira_Escritorio");
            Assert.IsNotNull(officeChair, "Cadeira_Escritorio missing.");
            AssertSubtreeNotBatchingStatic(officeChair, "Cadeira_Escritorio");

            Assert.IsTrue(PsychologicalHorrorDirector.IsInLivingRoomForTvAnomaly(new Vector3(-0.84f, 0f, -2.20f)),
                "Day 1 TV thermal anomaly must allow Living Room positions.");
            Assert.IsFalse(PsychologicalHorrorDirector.IsInLivingRoomForTvAnomaly(new Vector3(-4.02f, 0f, -5.42f)),
                "Day 1 TV thermal anomaly must NOT fire from inside Kitchen behind Parede_Cozinha_Sala.");
            Assert.IsFalse(PsychologicalHorrorDirector.IsInLivingRoomForTvAnomaly(new Vector3(4.00f, 0f, -2.50f)),
                "Day 1 TV thermal anomaly must NOT fire from inside Office.");

            Assert.IsTrue(PsychologicalHorrorDirector.IsInCorridorForLockedDoor(new Vector3(1.78f, 0f, 3.20f)),
                "Internal latch beat must fire inside north corridor approaching Porta_Quarto_Pivot.");
            Assert.IsFalse(PsychologicalHorrorDirector.IsInCorridorForLockedDoor(new Vector3(0.32f, 0f, 5.78f)),
                "Internal latch beat must NOT fire from inside Master Bedroom behind Parede_Quarto_Corredor.");

            Transform mirrorD3 = FindChildRecursive(propsD3.transform, "Espelho_Dia3");
            Assert.IsNotNull(mirrorD3, "Espelho_Dia3 missing from Props_Dia3.");
            Assert.AreEqual("espelho_dia3_opc", mirrorD3.GetComponent<InspectableObject>()?.NormalizedTaskId);

            // Day 2 reflective planar mirror + 3D doorway apparition + close-range sink tape guard + zero corridor perspective warp + no phone ringing
            Transform mirrorApparitionTr = FindChildRecursive(propsD2.transform, "Aparicao_Porta_Banheiro_D2");
            Assert.IsNotNull(mirrorApparitionTr, "Aparicao_Porta_Banheiro_D2 missing from Props_Dia2.");
            AssertSubtreeNotBatchingStatic(mirrorApparitionTr, "Aparicao_Porta_Banheiro_D2");
            Assert.IsNotNull(mirrorApparitionTr.Find("Cabeca_Silhueta/Boca_Escura"), "Aparicao_Porta_Banheiro_D2 missing Cabeca_Silhueta/Boca_Escura.");
            Assert.IsNotNull(mirrorApparitionTr.GetComponent<HumanoidSpasmAnimator>(), "Aparicao_Porta_Banheiro_D2 must have HumanoidSpasmAnimator.");

            Transform tapeD2Tr = FindChildRecursive(propsD2.transform, "Fita_Cassete_D2");
            Assert.IsNotNull(tapeD2Tr, "Fita_Cassete_D2 missing from Props_Dia2.");
            InspectableObject tapeD2Insp = tapeD2Tr.GetComponent<InspectableObject>();
            Assert.IsNotNull(tapeD2Insp);
            Vector3 tapeWorldPos = tapeD2Tr.position;
            Assert.IsFalse(tapeD2Insp.IsWithinInteractionConstraints(new Vector3(-4.50f, 1.54f, 3.20f), Vector3.forward, tapeWorldPos),
                "Fita_Cassete_D2 must reject interaction from far away (~2.5m from doorway).");
            Assert.IsFalse(tapeD2Insp.IsWithinInteractionConstraints(new Vector3(-3.90f, 1.54f, 4.95f), Vector3.back, tapeWorldPos),
                "Fita_Cassete_D2 must reject interaction when facing away from sink/mirror.");
            Assert.IsTrue(tapeD2Insp.IsWithinInteractionConstraints(new Vector3(-3.90f, 1.54f, 4.95f), Vector3.forward, tapeWorldPos),
                "Fita_Cassete_D2 must allow interaction when standing directly in front of sink facing mirror.");

            // Verify corridor proximity dread never warps FOV, camera roll, or lens distortion (corridor perspective bug permanently fixed)
            float savedProxDread = sanity.CurrentProximityDreadForTests;
            float savedSpike = sanity.SpikeWeightForTests;
            try
            {
                sanity.ClearStimulantModulationImmediate();
                sanity.SpikeWeightForTests = 0f;
                sanity.CurrentProximityDreadForTests = 1.0f;
                sanity.ApplyEffectsToVolumeForTests();
                Assert.AreEqual(0f, pc.AmbientFovOffsetForTests, 0.001f,
                    "Corridor proximity dread must NEVER warp FOV (perspective bug regression).");
                Assert.AreEqual(0f, pc.AmbientRollOffsetForTests, 0.001f,
                    "Corridor proximity dread must NEVER tilt camera roll (perspective bug regression).");
                LensDistortion ld = sanity.LensDistortionRef;
                if (ld != null)
                {
                    Assert.AreEqual(0f, ld.intensity.value, 0.001f,
                        "Corridor proximity dread must NEVER add fish-eye LensDistortion.");
                    Assert.AreEqual(1.0f, ld.scale.value, 0.001f,
                        "Idle LensDistortion scale must remain 1.00 (no constant 3% zoom warp).");
                }
            }
            finally
            {
                sanity.CurrentProximityDreadForTests = savedProxDread;
                sanity.SpikeWeightForTests = savedSpike;
                sanity.ApplyEffectsToVolumeForTests();
            }

            Assert.IsNull(typeof(PsychologicalHorrorDirector).GetField("phoneHalfRingPlayedThisDay", BindingFlags.Instance | BindingFlags.NonPublic),
                "Phone ringing beat must stay removed from PsychologicalHorrorDirector across all days.");

            // Day 2 & Day 3 mirror immediate flash must update state cleanly without starting EditMode coroutines or mutating bathroom lights
            // Using DayManager internal test seams
            MirrorHauntController mirrorHaunt = Object.FindAnyObjectByType<MirrorHauntController>(FindObjectsInactive.Include);
            Assert.IsNotNull(mirrorHaunt, "MirrorHauntController missing.");
            Assert.AreEqual(mirrorApparitionTr.gameObject, mirrorHaunt.DoorwayApparitionObject,
                "MirrorHauntController must link Aparicao_Porta_Banheiro_D2.");
            Shader wiredMirrorShader = mirrorHaunt.PlanarMirrorShaderRef;
            Assert.IsNotNull(wiredMirrorShader, "MirrorHauntController must have planarMirrorShader assigned.");
            Assert.AreEqual("Canal420/PlanarMirror", wiredMirrorShader.name, "Planar mirror shader mismatch.");
            // Using MirrorHauntController internal test seams
            InteriorLightingController lighting = dm.GetComponent<InteriorLightingController>();
            Assert.IsNotNull(lighting);
            Light bathroomCeiling = FindLight(lighting.HouseInteriorLights, "luz_banheiro");
            Light bathroomSconce = FindLight(lighting.SecondaryMotivatedLights, "luz_arandela_banheiro");
            try
            {
                dm.ApplyAtmosphericLightingForDayForTests(GameDay.Day1);
                Assert.IsTrue(bathroomCeiling.enabled, "Precondition: bathroom ceiling light must be ON before mirror EditMode check.");
                Assert.IsTrue(bathroomSconce.enabled, "Precondition: bathroom sconce light must be ON before mirror EditMode check.");

                mirrorHaunt.ConfigureForDay(GameDay.Day2);
                mirrorHaunt.TriggerImmediateMirrorFlash();
                Assert.IsTrue(mirrorHaunt.Day2TriggeredForTests,
                    "TriggerImmediateMirrorFlash on Day 2 must mark day2Triggered.");
                if (!Application.isPlaying)
                {
                    Assert.IsFalse(mirrorHaunt.IsRunningSequenceForTests,
                        "TriggerImmediateMirrorFlash on Day 2 must not start coroutines in EditMode.");
                    Assert.IsTrue(bathroomCeiling.enabled,
                        "TriggerImmediateMirrorFlash on Day 2 in EditMode must not mutate bathroom ceiling light.");
                    Assert.IsTrue(bathroomSconce.enabled,
                        "TriggerImmediateMirrorFlash on Day 2 in EditMode must not mutate bathroom sconce light.");
                }
                mirrorHaunt.TriggerImmediateMirrorFlash();
                if (!Application.isPlaying)
                {
                    Assert.IsFalse(mirrorHaunt.IsRunningSequenceForTests,
                        "Repeat TriggerImmediateMirrorFlash on Day 2 must not start coroutines in EditMode.");
                    Assert.IsTrue(bathroomCeiling.enabled,
                        "Repeat TriggerImmediateMirrorFlash on Day 2 in EditMode must not mutate bathroom ceiling light.");
                    Assert.IsTrue(bathroomSconce.enabled,
                        "Repeat TriggerImmediateMirrorFlash on Day 2 in EditMode must not mutate bathroom sconce light.");
                }

                mirrorHaunt.ConfigureForDay(GameDay.Day3);
                mirrorHaunt.PeripheralShowTimerForTests = 0.85f;
                mirrorHaunt.TriggerImmediateMirrorFlash();
                Assert.IsTrue(mirrorHaunt.Day3TriggeredForTests,
                    "TriggerImmediateMirrorFlash on Day 3 must mark day3Triggered.");
                Assert.AreEqual(0f, mirrorHaunt.PeripheralShowTimerForTests, 0.0001f,
                    "TriggerImmediateMirrorFlash on Day 3 must clear peripheralShowTimer to avoid duplicate GlassTap.");
                if (!Application.isPlaying)
                {
                    Assert.IsFalse(mirrorHaunt.IsRunningSequenceForTests,
                        "TriggerImmediateMirrorFlash on Day 3 must not start coroutines in EditMode.");
                    Assert.IsTrue(bathroomCeiling.enabled,
                        "TriggerImmediateMirrorFlash on Day 3 in EditMode must not mutate bathroom ceiling light.");
                    Assert.IsTrue(bathroomSconce.enabled,
                        "TriggerImmediateMirrorFlash on Day 3 in EditMode must not mutate bathroom sconce light.");
                }
            }
            finally
            {
                mirrorHaunt.ConfigureForDay(GameDay.Day1);
                dm.ApplyAtmosphericLightingForDayForTests(GameDay.Day1);
            }

            // DayManager Day 3 linear gate: flashlight -> mandatory pills -> breaker/portrait + Day 2 end pose continuity
            Transform flashlightD3Tr = FindChildRecursive(propsD3.transform, "Lanterna_Dia3");
            Assert.IsNotNull(flashlightD3Tr, "Lanterna_Dia3 pickup missing from Props_Dia3.");
            Assert.AreEqual("pegar_lanterna_dia3", flashlightD3Tr.GetComponent<InspectableObject>()?.NormalizedTaskId);
            Assert.IsNotNull(pc.GetComponent<FlashlightController>(), "Player must carry FlashlightController.");

            Day3ConditionController condCtrl = dm.EnsureConditionControllerForTests() ?? dm.GetComponent<Day3ConditionController>();
            Assert.IsNotNull(condCtrl, "Day3ConditionController missing on DayManager.");
            try
            {
                InventoryState.ClearAll();
                dm.SetCurrentDayForTests(GameDay.Day1);
                condCtrl.SetStimulantStateForTests(mandatoryPillTaken: false, boostOrReboundActive: false);
                dm.Day3DoorTrapWaitingForEntryForTests = false;
                Assert.IsFalse(dm.CanConsumeStimulantCapsule(out _), "Stimulant capsule must not be consumable on Day 1.");

                dm.SetCurrentDayForTests(GameDay.Day3);
                Assert.IsFalse(dm.CanConsumeStimulantCapsule(out _), "Stimulant capsule must wait until Day 3 flashlight is collected.");
                Assert.IsFalse(dm.IsDay3PrePillGateBlocked(out _), "M4 systemic vertigo replaces the old rigid pre-pill breaker gate.");

                InventoryState.AddItem("lanterna_dia3");
                Assert.IsTrue(dm.CanConsumeStimulantCapsule(out _), "Stimulant capsule must be consumable on Day 3 after getting flashlight.");
                Assert.IsFalse(dm.IsDay3PrePillGateBlocked(out _), "Breaker/portrait remains freely accessible while chemical vertigo pressures pill use.");

                condCtrl.SetStimulantStateForTests(mandatoryPillTaken: true, boostOrReboundActive: false);
                Assert.IsFalse(dm.IsDay3PrePillGateBlocked(out _), "Breaker/portrait gate remains open after flashlight + pill.");

                condCtrl.SetStimulantStateForTests(mandatoryPillTaken: true, boostOrReboundActive: true);
                Assert.IsFalse(dm.CanConsumeStimulantCapsule(out _), "Stimulant capsule must respect cooldown while boost/rebound is active.");

                condCtrl.SetStimulantStateForTests(mandatoryPillTaken: true, boostOrReboundActive: false);
                dm.Day3DoorTrapWaitingForEntryForTests = true;
                Assert.IsFalse(dm.CanConsumeStimulantCapsule(out _), "Stimulant capsule must be blocked during Quarto_Filhas door trap.");
            }
            finally
            {
                InventoryState.ClearAll();
                dm.SetCurrentDayForTests(GameDay.Day1);
                condCtrl.SetStimulantStateForTests(mandatoryPillTaken: false, boostOrReboundActive: false);
                dm.Day3DoorTrapWaitingForEntryForTests = false;
            }

            Transform frontDoorTr = FindChildRecursive(casa.transform, "Porta_Rua_Interagir");
            Assert.IsNotNull(frontDoorTr, "Porta_Rua_Interagir missing from Casa_Base.");
            InspectableObject frontDoorInsp = frontDoorTr.GetComponent<InspectableObject>();
            Assert.IsNotNull(frontDoorInsp);

            try
            {
                dm.Day3SafeUnlockedForTests = false;
                dm.SyncFrontDoorForDayForTests(GameDay.Day1);
                string d1Sub = frontDoorInsp.ThoughtSubtitleRef;
                dm.SyncFrontDoorForDayForTests(GameDay.Day2);
                string d2Sub = frontDoorInsp.ThoughtSubtitleRef;
                dm.SyncFrontDoorForDayForTests(GameDay.Day3);
                string d3PreSub = frontDoorInsp.ThoughtSubtitleRef;
                dm.Day3SafeUnlockedForTests = true;
                dm.SyncFrontDoorForDayForTests(GameDay.Day3);
                string d3PostSub = frontDoorInsp.ThoughtSubtitleRef;

                Assert.AreNotEqual(d1Sub, d2Sub, "Porta_Rua_Interagir must evolve between Day 1 and Day 2.");
                Assert.AreNotEqual(d2Sub, d3PreSub, "Porta_Rua_Interagir must evolve between Day 2 and Day 3.");
                Assert.AreNotEqual(d3PreSub, d3PostSub, "Porta_Rua_Interagir must evolve on Day 3 after unlocking the safe.");
            }
            finally
            {
                dm.Day3SafeUnlockedForTests = false;
                dm.SyncFrontDoorForDayForTests(GameDay.Day1);
            }

            // Procedural Phase 3 audio clips synthesize with valid non-zero waveforms (zero asset preload cost)
            (string Name, Func<System.Random, AudioClip> Synth)[] synthMethods =
            {
                ("CreateDryPillSwallow", Canal420AudioManager.CreateDryPillSwallowForTests),
                ("CreateHeavyHeartbeatThud", Canal420AudioManager.CreateHeavyHeartbeatThudForTests),
                ("CreateTVGlassThermalCrack", Canal420AudioManager.CreateTVGlassThermalCrackForTests),
                ("CreatePhoneHalfRingAborted", Canal420AudioManager.CreatePhoneHalfRingAbortedForTests),
                ("CreateInternalLatchForcedSlow", Canal420AudioManager.CreateInternalLatchForcedSlowForTests)
            };
            var rng = new System.Random(4209);
            for (int i = 0; i < synthMethods.Length; i++)
            {
                AudioClip clip = synthMethods[i].Synth(rng);
                try
                {
                    Assert.IsNotNull(clip, $"{synthMethods[i]} returned null AudioClip.");
                    Assert.Greater(clip.samples, 1000, $"{synthMethods[i]} clip too short.");
                    float[] data = new float[clip.samples];
                    Assert.IsTrue(clip.GetData(data, 0));
                    float peak = 0f;
                    for (int s = 0; s < data.Length; s++)
                    {
                        float a = Mathf.Abs(data[s]);
                        if (a > peak) peak = a;
                    }
                    Assert.Greater(peak, 0.10f, $"{synthMethods[i]} synthesized silent waveform.");
                }
                finally
                {
                    if (clip != null) Object.DestroyImmediate(clip);
                }
            }

            // 6. Margaret trap pitch-black darkness helper toggles cleanly and restores cleanly
            try
            {
                InteriorLightingController lightingCtrl = dm.GetComponent<InteriorLightingController>();
                Assert.IsNotNull(lightingCtrl);
                ReflectionProbe[] roomProbes = lightingCtrl.InteriorReflectionProbes;
                dm.SetPitchBlackTrapDarknessForTests();
                Assert.AreEqual(1f, Shader.GetGlobalFloat("_Canal420TrapBlackout"));
                foreach (var p in roomProbes) Assert.AreEqual(0f, p.intensity, p.name);
                Assert.AreEqual(Color.black, RenderSettings.ambientSkyColor);
                Assert.AreEqual(Color.black, RenderSettings.ambientEquatorColor);
                Assert.AreEqual(Color.black, RenderSettings.ambientGroundColor);
                Assert.AreEqual(0f, RenderSettings.reflectionIntensity, 0.0001f);

                dm.RestoreJumpscareBlackoutAmbientForTests();
                Assert.AreEqual(0f, Shader.GetGlobalFloat("_Canal420TrapBlackout"));
                foreach (var p in roomProbes) Assert.AreEqual(0.08f, p.intensity, 0.0001f, p.name);
                Assert.Greater(RenderSettings.ambientEquatorColor.maxColorComponent, 0.01f);
                Assert.Greater(RenderSettings.reflectionIntensity, 0.20f);
            }
            finally
            {
                dm.ApplyAtmosphericLightingForDayForTests(GameDay.Day1);
            }
        }


        [Test]
        public void GameplayFlowSequencingAndLightRecoveryInvariants()
        {
            // 1. ObjectiveHUD dynamic priority promotion & label updates
            GameObject hudHost = new GameObject("__Test_ObjectiveHUD_Flow");
            try
            {
                ObjectiveHUD hud = hudHost.AddComponent<ObjectiveHUD>();
                hud.ConfigureDayHeader("TESTE", Color.white);
                hud.AddOrUpdateObjective("task_a", "Tarefa A", completed: false, visible: true);
                hud.AddOrUpdateObjective("task_b", "Tarefa B", completed: false, visible: true);
                Assert.AreEqual("task_a", hud.CurrentPendingObjectiveId);

                hud.AddOrUpdateObjective("task_urgent", "Urgente", completed: false, visible: true);
                hud.PromoteObjectiveToFront("task_urgent");
                Assert.AreEqual("task_urgent", hud.CurrentPendingObjectiveId,
                    "PromoteObjectiveToFront must surface urgent unlocked subtask ahead of blocked parent objective.");

                hud.SetObjectiveLabel("task_b", "Tarefa B Atualizada");
                hud.MarkCompleted("task_urgent", silentCompletion: true);
                hud.MarkCompleted("task_a", silentCompletion: true);
                Assert.AreEqual("task_b", hud.CurrentPendingObjectiveId);
            }
            finally
            {
                Object.DestroyImmediate(hudHost);
            }

            // 2. SafeBoxPuzzle ResetSafeState cleans up blocking modal flag cleanly
            GameObject d3Root = FindInactiveRoot("Props_Dia3");
            Assert.IsNotNull(d3Root, "Props_Dia3 not found.");
            Transform safeTr = FindChildRecursive(d3Root.transform, "Cofre_Parede_1009");
            Assert.IsNotNull(safeTr, "Cofre_Parede_1009 not found.");
            SafeBoxPuzzle safe = safeTr.GetComponent<SafeBoxPuzzle>();
            Assert.IsNotNull(safe, "SafeBoxPuzzle component missing.");
            bool prevModalFlag = ObjectiveHUD.IsBlockingModalOpen;
            try
            {
                // Simulate open keypad modal state for SafeBoxPuzzle.ResetSafeState
                safe.IsKeypadOpenRef = true;
                ObjectiveHUD.IsBlockingModalOpen = true;
                safe.ResetSafeState();
                Assert.IsFalse(ObjectiveHUD.IsBlockingModalOpen,
                    "SafeBoxPuzzle.ResetSafeState must clear ObjectiveHUD.IsBlockingModalOpen if reset while open.");
            }
            finally
            {
                ObjectiveHUD.IsBlockingModalOpen = prevModalFlag;
            }

            // 3. Light & sputter recovery on WatcherHallucination, HallucinationTrigger, PsychologicalHorrorDirector, MirrorHauntController
            GameObject lightHost = new GameObject("__Test_LightRecovery");
            try
            {
                Light testLight = lightHost.AddComponent<Light>();
                testLight.type = LightType.Point;
                testLight.intensity = 1.75f;
                testLight.color = new Color(0.95f, 0.85f, 0.72f);

                // WatcherHallucination blackout pulse recovery on DisarmAndHide (lights are pulsed via Light.enabled)
                WatcherHallucination watcher = lightHost.AddComponent<WatcherHallucination>();
                watcher.NearbyLightsToPulseForTests = new[] { testLight };
                watcher.PulsedLightsWereLitForTests = new[] { true };
                watcher.HasUnrestoredPulsedLightsForTests = true;
                testLight.enabled = false;
                watcher.DisarmAndHide();
                Assert.IsTrue(testLight.enabled,
                    "WatcherHallucination.DisarmAndHide must re-enable pulsed lights if interrupted mid-blackout.");
                Assert.IsFalse(watcher.HasUnrestoredPulsedLightsForTests,
                    "WatcherHallucination must clear its pending-restore flag after restoring.");

                // PsychologicalHorrorDirector: interrupted light haunt is restored when the director is
                // disabled/stopped mid-routine, but a day reconfiguration must NOT force the light back on
                // (DayManager re-applies the new day's lighting, e.g. Day 3 blackout).
                PsychologicalHorrorDirector dir = lightHost.AddComponent<PsychologicalHorrorDirector>();
                dir.ActiveHauntedLightForTests = testLight;
                dir.ActiveHauntedLightSavedIntensityForTests = 1.75f;
                dir.ActiveHauntedLightSavedColorForTests = new Color(0.95f, 0.85f, 0.72f);
                testLight.enabled = false;
                testLight.intensity = 0.01f;
                dir.ClearTrackedHauntedLightForTests(true);
                Assert.IsTrue(testLight.enabled, "Interrupted haunted light must be re-enabled on restore.");
                Assert.AreEqual(1.75f, testLight.intensity, 0.001f,
                    "PsychologicalHorrorDirector must restore interrupted haunted light intensity.");
                Assert.IsNull(dir.ActiveHauntedLightForTests, "Tracked haunted light must be cleared after restore.");

                dir.ActiveHauntedLightForTests = testLight;
                dir.ActiveHauntedLightSavedIntensityForTests = 1.75f;
                testLight.enabled = false;
                dir.ConfigureForDay(GameDay.Day3, null, null, null);
                Assert.IsFalse(testLight.enabled,
                    "ConfigureForDay must drop the tracked haunted light without overriding the new day's lighting.");
                Assert.IsNull(dir.ActiveHauntedLightForTests, "ConfigureForDay must clear the tracked haunted light.");
                testLight.enabled = true;
                testLight.intensity = 1.75f;

                // MirrorHauntController bathroom light restoration when disabled mid-flicker
                MirrorHauntController mh = lightHost.AddComponent<MirrorHauntController>();
                mh.BathroomSconceLightForTests = testLight;
                mh.DippedSconcePendingRestoreForTests = true;
                testLight.enabled = false;
                mh.RestoreDippedBathroomLightsIfPendingForTests();
                Assert.IsTrue(testLight.enabled,
                    "MirrorHauntController must re-enable dipped bathroom light if interrupted mid-apparition.");

                // HallucinationTrigger corridor sputter refcount & light restoration on ResetHallucinationState
                HallucinationTrigger ht = lightHost.AddComponent<HallucinationTrigger>();
                ht.SetLightsToFlicker(new[] { testLight });
                ht.ActiveSavedIntensitiesForTests = new[] { 1.75f };
                ht.SetOwnedCorridorSputterSuppressedForTests(true);
                testLight.intensity = 0f;
                Assert.IsTrue(ht.SuppressedCorridorSputterRef, "Expected owned sputter suppression active during test flicker.");
                ht.ResetHallucinationState();
                Assert.IsFalse(ht.SuppressedCorridorSputterRef,
                    "HallucinationTrigger.ResetHallucinationState must release owned corridor sputter suppression.");
                Assert.AreEqual(1.75f, testLight.intensity, 0.001f,
                    "HallucinationTrigger.ResetHallucinationState must restore interrupted flicker light intensity.");
            }
            finally
            {
                Object.DestroyImmediate(lightHost);
            }
        }


        [Test]
        public void Phase2RetroSurfacesArtworksAndHudSuppressionInvariants()
        {
            // 1. All 10 distinct 128x128 low-detail retro surface textures exist with repeat wrap & linear import
            string[] expectedRetroTex =
            {
                Canal420AssetPaths.RetroSurfaceTexturePath("Tex_Retro_Plaster.png"),
                Canal420AssetPaths.RetroSurfaceTexturePath("Tex_Retro_FloorWood.png"),
                Canal420AssetPaths.RetroSurfaceTexturePath("Tex_Retro_WoodGrain.png"),
                Canal420AssetPaths.RetroSurfaceTexturePath("Tex_Retro_TileGrid.png"),
                Canal420AssetPaths.RetroSurfaceTexturePath("Tex_Retro_SofaUpholstery.png"),
                Canal420AssetPaths.RetroSurfaceTexturePath("Tex_Retro_RugCarpet.png"),
                Canal420AssetPaths.RetroSurfaceTexturePath("Tex_Retro_BedQuilt.png"),
                Canal420AssetPaths.RetroSurfaceTexturePath("Tex_Retro_CurtainLinen.png"),
                Canal420AssetPaths.RetroSurfaceTexturePath("Tex_Retro_WoolCoat.png"),
                Canal420AssetPaths.RetroSurfaceTexturePath("Tex_Retro_MattePaperCarpet.png")
            };
            for (int i = 0; i < expectedRetroTex.Length; i++)
            {
                Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(expectedRetroTex[i]);
                Assert.IsNotNull(tex, $"Missing Phase 2 retro surface texture: {expectedRetroTex[i]}");
                Assert.AreEqual(128, tex.width, $"{tex.name} must stay low-res 128x128.");
                Assert.AreEqual(128, tex.height, $"{tex.name} must stay low-res 128x128.");
                Assert.AreEqual(TextureWrapMode.Repeat, tex.wrapMode, $"{tex.name} must tile seamlessly (Repeat).");
            }

            // 2. Structural & distinct fabric/ceramic materials use LowPolyDirtyLit + subtle _SurfaceTex (zero PBR maps)
            string[] retroMats =
            {
                Canal420AssetPaths.GreyboxMaterialPath("M_Wall_Plaster.mat"),
                Canal420AssetPaths.GreyboxMaterialPath("M_Floor_Wood.mat"),
                Canal420AssetPaths.GreyboxMaterialPath("M_Floor_Tile.mat"),
                Canal420AssetPaths.GreyboxMaterialPath("M_Ceiling.mat"),
                Canal420AssetPaths.GreyboxMaterialPath("M_Door_Wood.mat"),
                Canal420AssetPaths.GreyboxMaterialPath("M_Furniture_Wood.mat"),
                Canal420AssetPaths.GreyboxMaterialPath("M_Sofa_Fabric.mat"),
                Canal420AssetPaths.GreyboxMaterialPath("M_Rug_Fabric.mat"),
                Canal420AssetPaths.GreyboxMaterialPath("M_Bed_Blanket.mat"),
                Canal420AssetPaths.GreyboxMaterialPath("M_Curtain_Linen.mat"),
                Canal420AssetPaths.GreyboxMaterialPath("M_Margaret_Coat_Wool.mat"),
                Canal420AssetPaths.GreyboxMaterialPath("M_Ceramic_Azulejo.mat")
            };
            string[] forbiddenPbr = { "_BaseMap", "_MainTex", "_BumpMap", "_MetallicGlossMap", "_OcclusionMap" };
            for (int i = 0; i < retroMats.Length; i++)
            {
                Material mat = AssetDatabase.LoadAssetAtPath<Material>(retroMats[i]);
                Assert.IsNotNull(mat, $"Material missing: {retroMats[i]}");
                Assert.AreEqual("Canal420/LowPolyDirtyLit", mat.shader.name, $"{mat.name} must use Canal420/LowPolyDirtyLit.");
                Assert.IsNotNull(mat.GetTexture("_SurfaceTex"), $"{mat.name} missing retro _SurfaceTex.");
                float strength = mat.GetFloat("_SurfaceTexStrength");
                Assert.GreaterOrEqual(strength, 0.10f, $"{mat.name} _SurfaceTexStrength too low.");
                Assert.LessOrEqual(strength, 0.30f, $"{mat.name} _SurfaceTexStrength exceeds subtle cap (0.30).");
                for (int p = 0; p < forbiddenPbr.Length; p++)
                {
                    if (mat.HasProperty(forbiddenPbr[p]))
                    {
                        Assert.IsNull(mat.GetTexture(forbiddenPbr[p]), $"{mat.name} must NOT bind complex PBR map '{forbiddenPbr[p]}'.");
                    }
                }
            }

            // 2b. Sofa, rug, bed blanket, curtains, and Margaret's coat each use a DISTINCT retro cloth texture
            Texture sofaTex = AssetDatabase.LoadAssetAtPath<Material>(Canal420AssetPaths.GreyboxMaterialPath("M_Sofa_Fabric.mat")).GetTexture("_SurfaceTex");
            Texture rugTex = AssetDatabase.LoadAssetAtPath<Material>(Canal420AssetPaths.GreyboxMaterialPath("M_Rug_Fabric.mat")).GetTexture("_SurfaceTex");
            Texture bedTex = AssetDatabase.LoadAssetAtPath<Material>(Canal420AssetPaths.GreyboxMaterialPath("M_Bed_Blanket.mat")).GetTexture("_SurfaceTex");
            Texture curtainTex = AssetDatabase.LoadAssetAtPath<Material>(Canal420AssetPaths.GreyboxMaterialPath("M_Curtain_Linen.mat")).GetTexture("_SurfaceTex");
            Texture coatTex = AssetDatabase.LoadAssetAtPath<Material>(Canal420AssetPaths.GreyboxMaterialPath("M_Margaret_Coat_Wool.mat")).GetTexture("_SurfaceTex");
            Assert.AreNotEqual(sofaTex, rugTex, "Sofa and rug must use distinct retro cloth textures.");
            Assert.AreNotEqual(sofaTex, bedTex, "Sofa and bed blanket must use distinct retro cloth textures.");
            Assert.AreNotEqual(rugTex, bedTex, "Rug and bed blanket must use distinct retro cloth textures.");
            Assert.AreNotEqual(curtainTex, sofaTex, "Curtains and sofa must use distinct retro cloth textures.");
            Assert.AreNotEqual(coatTex, sofaTex, "Margaret's wool coat and sofa must use distinct retro cloth textures.");

            // 2c. Office filing cabinet drawers use flat painted metal (M_Office_Cabinet_Metal, zero tile texture)
            Material cabMetalMat = AssetDatabase.LoadAssetAtPath<Material>(Canal420AssetPaths.GreyboxMaterialPath("M_Office_Cabinet_Metal.mat"));
            Assert.IsNotNull(cabMetalMat, "M_Office_Cabinet_Metal.mat missing.");
            Assert.AreEqual("Universal Render Pipeline/Lit", cabMetalMat.shader.name, "M_Office_Cabinet_Metal must be flat URP Lit painted metal.");
            Assert.LessOrEqual(cabMetalMat.GetFloat("_Metallic"), 0.08f, "M_Office_Cabinet_Metal painted enamel must stay dielectric (metallic <= 0.08).");
            Assert.IsNull(cabMetalMat.GetTexture("_BaseMap"), "M_Office_Cabinet_Metal must have no diffuse texture.");

            GameObject casa = GameObject.Find("Casa_Base");
            GameObject filhas = FindInactiveRoot("Quarto_Filhas");
            Assert.IsNotNull(casa, "Casa_Base missing.");
            Transform arquivoTr = FindChildRecursive(casa.transform, "Arquivo_Metalico");
            Assert.IsNotNull(arquivoTr, "Arquivo_Metalico missing.");
            Transform lowDrawerTr = FindChildRecursive(arquivoTr, "Gaveta_Baixa_Fixa");
            Assert.IsNotNull(lowDrawerTr, "Gaveta_Baixa_Fixa missing.");
            Assert.AreEqual("M_Office_Cabinet_Metal", lowDrawerTr.GetComponent<MeshRenderer>().sharedMaterial.name,
                "Office filing cabinet drawers must use flat M_Office_Cabinet_Metal instead of floor tile.");

            // 2d. No flat floor wear slabs or wall damp stain slabs remain anywhere in the house
            Transform[] allCasaTransforms = casa.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < allCasaTransforms.Length; i++)
            {
                string n = allCasaTransforms[i].name;
                Assert.IsFalse(n.StartsWith("Desgaste_Piso_", StringComparison.Ordinal), $"Flat floor wear block '{n}' must be removed.");
                Assert.IsFalse(n.StartsWith("Mancha_Umidade_", StringComparison.Ordinal), $"Flat wall damp block '{n}' must be removed.");
                Assert.AreNotEqual("Sujeira_Azulejo_Fogao", n, "Flat wall grime block Sujeira_Azulejo_Fogao must be removed.");
                Assert.AreNotEqual("Mancha_Queimado_Fogao", n, "Flat stovetop stain block Mancha_Queimado_Fogao must be removed.");
            }
            if (filhas != null)
            {
                Transform[] allFilhasTransforms = filhas.GetComponentsInChildren<Transform>(true);
                for (int i = 0; i < allFilhasTransforms.Length; i++)
                {
                    Assert.IsFalse(allFilhasTransforms[i].name.StartsWith("Mancha_Umidade_", StringComparison.Ordinal),
                        $"Flat wall damp block '{allFilhasTransforms[i].name}' in Quarto_Filhas must be removed.");
                }
            }

            // 2e. Stove grates are grounded with Pe_Trempe feet and coffee dripper grounds clear paper rim cleanly
            Assert.IsNotNull(FindChildRecursive(casa.transform, "Pe_Trempe_0_0_0"), "Stove grates must have grounded support feet Pe_Trempe_*");
            Transform coffeeSet = FindChildRecursive(casa.transform, "Conjunto_Coador_Cafe_Balcao");
            Assert.IsNotNull(coffeeSet, "Conjunto_Coador_Cafe_Balcao missing.");
            Transform filterCone = FindChildRecursive(coffeeSet, "Filtro_Papel_Cone");
            Transform coffeeGrounds = FindChildRecursive(coffeeSet, "Borra_Cafe_Filtro");
            Assert.IsNotNull(filterCone, "Filtro_Papel_Cone missing.");
            Assert.IsNotNull(coffeeGrounds, "Borra_Cafe_Filtro missing.");
            Bounds filterBounds = filterCone.GetComponent<MeshRenderer>().bounds;
            Bounds groundsBounds = coffeeGrounds.GetComponent<MeshRenderer>().bounds;
            Assert.Greater(filterBounds.max.y - groundsBounds.max.y, 0.015f,
                "Coffee grounds must sit cleanly recessed below the hollow paper filter rim (zero Z-fighting).");

            // 3. Upgraded dirty low-poly 2D artworks are assigned on all framed pictures, newspaper & child drawings
            string[] upgradedDetailMats =
            {
                Canal420AssetPaths.DetailMaterialPath("M_Art_Quadro_Margaret_Normal.mat"),
                Canal420AssetPaths.DetailMaterialPath("M_Art_Quadro_Margaret_Corrupted.mat"),
                Canal420AssetPaths.DetailMaterialPath("M_Art_Quadro_Familia_1.mat"),
                Canal420AssetPaths.DetailMaterialPath("M_Art_Quadro_Familia_2.mat"),
                Canal420AssetPaths.DetailMaterialPath("M_Art_Quadro_Distorcido_1.mat"),
                Canal420AssetPaths.DetailMaterialPath("M_Art_Quadro_Distorcido_2.mat"),
                Canal420AssetPaths.DetailMaterialPath("M_Print_Jornal_Baixada.mat"),
                Canal420AssetPaths.DetailMaterialPath("M_Print_Desenho_Casa.mat"),
                Canal420AssetPaths.DetailMaterialPath("M_Print_Desenho_Familia.mat")
            };
            for (int i = 0; i < upgradedDetailMats.Length; i++)
            {
                Material mat = AssetDatabase.LoadAssetAtPath<Material>(upgradedDetailMats[i]);
                Assert.IsNotNull(mat, $"Missing Phase 2 detail material: {upgradedDetailMats[i]}");
                Assert.IsNotNull(mat.mainTexture, $"Missing upgraded texture on {mat.name}.");
            }

            // 4. ObjectiveHUD preserves LegacyRuntime.ttf and ref-counted event suppression hides/restores cleanly
            GameObject hudHost = new GameObject("__Test_ObjectiveHUD_EventHide");
            try
            {
                ObjectiveHUD hud = hudHost.AddComponent<ObjectiveHUD>();
                hud.ConfigureDayHeader("DIA 3", Color.white);
                hud.AddOrUpdateObjective("test_step", "Passo teste", completed: false, visible: true);
                hud.SetHUDVisible(true, immediate: true);

                Font font = hud.UiFontRef;
                Assert.IsNotNull(font, "ObjectiveHUD uiFont must not be null.");
                Assert.AreEqual("LegacyRuntime", font.name, "ObjectiveHUD must preserve LegacyRuntime.ttf.");

                Assert.IsFalse(hud.IsSuppressedByEvent);
                hud.PushEventHide(immediate: true);
                Assert.IsTrue(hud.IsSuppressedByEvent);
                hud.PushEventHide(immediate: false);
                hud.PopEventHide();
                Assert.IsTrue(hud.IsSuppressedByEvent, "Nested PushEventHide must stay suppressed until all callers pop.");
                hud.PopEventHide();
                Assert.IsFalse(hud.IsSuppressedByEvent, "ObjectiveHUD must restore once all event hides pop.");
                hud.PushEventHide(immediate: true);
                hud.ClearEventHides();
                Assert.IsFalse(hud.IsSuppressedByEvent, "ClearEventHides must reset refcount cleanly.");
            }
            finally
            {
                Object.DestroyImmediate(hudHost);
            }

            // 5. Flashlight beam calibrated for Day 3 contrast (focused halogen range & angle)
            FlashlightController fc = Object.FindAnyObjectByType<FlashlightController>(FindObjectsInactive.Include);
            Assert.IsNotNull(fc, "FlashlightController missing on Player.");
            Assert.LessOrEqual(fc.BeamRangeRef, 11.5f, "Flashlight beamRange should stay focused for Day 3 contrast.");
            Assert.LessOrEqual(fc.SpotAngleRef, 50f, "Flashlight spotAngle should stay focused for Day 3 contrast.");

            SanityEffects sanity = Object.FindAnyObjectByType<SanityEffects>();
            Assert.IsNotNull(sanity, "SanityEffects missing.");
            Assert.GreaterOrEqual(sanity.BurnoutFilmGrainRef, 0.16f, "Phase 2 VHS film grain baseline must be applied on SanityEffects.");
        }


        [Test]
        public void Phase3SkinnedRigPsychologicalEventsAndClimaxInvariants()
        {
            GameObject casa = GameObject.Find("Casa_Base");
            GameObject propsD2 = FindInactiveRoot("Props_Dia2");
            GameObject propsD3 = FindInactiveRoot("Props_Dia3");
            Assert.IsNotNull(casa, "Casa_Base missing.");
            Assert.IsNotNull(propsD2, "Props_Dia2 missing.");
            Assert.IsNotNull(propsD3, "Props_Dia3 missing.");

            // 1. Saved skeletal AnimatorController & all 6 real AnimationClips in Assets/Models/Characters/
            string controllerPath = Canal420AssetPaths.CharacterAnimatorControllerPath;
            RuntimeAnimatorController charController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(controllerPath);
            Assert.IsNotNull(charController, "Missing AC_Canal420_Humanoid.controller in Assets/Models/Characters/.");

            Object[] controllerSubAssets = AssetDatabase.LoadAllAssetsAtPath(controllerPath);
            int validTransitionCount = 0;
            for (int i = 0; i < controllerSubAssets.Length; i++)
            {
                if (controllerSubAssets[i] is AnimatorStateTransition tr)
                {
                    Assert.IsNotNull(tr.destinationState,
                        "Orphaned AnimatorStateTransition sub-asset with null destinationState found in AC_Canal420_Humanoid.controller.");
                    validTransitionCount++;
                }
            }
            Assert.AreEqual(6, validTransitionCount, "AC_Canal420_Humanoid.controller must contain exactly 6 active mode transitions and 0 orphans.");

            string[] expectedClips =
            {
                Canal420AssetPaths.CharacterAnimationPath("Anim_Char_Idle.anim"),
                Canal420AssetPaths.CharacterAnimationPath("Anim_Char_LurkPeek.anim"),
                Canal420AssetPaths.CharacterAnimationPath("Anim_Char_RunRetreat.anim"),
                Canal420AssetPaths.CharacterAnimationPath("Anim_Char_FrenziedLunge.anim"),
                Canal420AssetPaths.CharacterAnimationPath("Anim_Char_BrokenNeckStill.anim"),
                Canal420AssetPaths.CharacterAnimationPath("Anim_Char_VisceralAttackLunge.anim")
            };
            for (int i = 0; i < expectedClips.Length; i++)
            {
                AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(expectedClips[i]);
                Assert.IsNotNull(clip, $"Missing skeletal AnimationClip: {expectedClips[i]}");
                Assert.Greater(clip.length, 0.15f, $"AnimationClip {clip.name} has invalid short length.");
                if (clip.name == "Anim_Char_VisceralAttackLunge")
                {
                    Assert.LessOrEqual(clip.length, 0.23f,
                        "Anim_Char_VisceralAttackLunge must complete within the 0.22s climax lunge window.");
                }
                var bindings = AnimationUtility.GetCurveBindings(clip);
                Assert.GreaterOrEqual(bindings.Length, 16, $"AnimationClip {clip.name} must drive real skeletal bone curves.");
            }

            // 1b. Verify PS1 face textures render genuine pale skin + dark recessed sockets + dark scalp (regression guard against inverted SmoothStep)
            string[] faceTexPaths =
            {
                Canal420AssetPaths.CharacterTexturePath("Tex_Char_Margaret_Face.png"),
                Canal420AssetPaths.CharacterTexturePath("Tex_Char_Child_Face.png"),
                Canal420AssetPaths.CharacterTexturePath("Tex_Char_Cian_Face.png")
            };
            for (int i = 0; i < faceTexPaths.Length; i++)
            {
                string fullPath = Path.Combine(Directory.GetCurrentDirectory(), faceTexPaths[i]);
                Assert.IsTrue(File.Exists(fullPath), $"Missing PS1 face texture: {faceTexPaths[i]}");
                Texture2D tmpTex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                try
                {
                    Assert.IsTrue(tmpTex.LoadImage(File.ReadAllBytes(fullPath)), $"Failed to decode {faceTexPaths[i]}.");
                    Color centerSkin = tmpTex.GetPixel(tmpTex.width / 2, Mathf.RoundToInt(tmpTex.height * 0.44f));
                    Color leftSocket = tmpTex.GetPixel(Mathf.RoundToInt(tmpTex.width * 0.432f), Mathf.RoundToInt(tmpTex.height * 0.545f));
                    Color topCrown = tmpTex.GetPixel(tmpTex.width / 2, Mathf.RoundToInt(tmpTex.height * 0.94f));
                    float centerLuma = centerSkin.r * 0.299f + centerSkin.g * 0.587f + centerSkin.b * 0.114f;
                    float socketLuma = leftSocket.r * 0.299f + leftSocket.g * 0.587f + leftSocket.b * 0.114f;
                    float crownLuma = topCrown.r * 0.299f + topCrown.g * 0.587f + topCrown.b * 0.114f;
                    Assert.GreaterOrEqual(centerLuma, 0.52f, $"{faceTexPaths[i]} front face skin is too dark (luma={centerLuma:F2}).");
                    Assert.LessOrEqual(socketLuma, centerLuma - 0.25f, $"{faceTexPaths[i]} eye sockets lack depth contrast (socket={socketLuma:F2}, center={centerLuma:F2}).");
                    Assert.LessOrEqual(crownLuma, 0.25f, $"{faceTexPaths[i]} scalp crown should remain dark hair (luma={crownLuma:F2}).");
                }
                finally
                {
                    Object.DestroyImmediate(tmpTex);
                }
            }

            // 2. All 5 horror figures use real SkinnedMeshRenderer + 17-bone skeleton + Animator + PS1 low-poly triangle budget (1200..2500)
            (string Name, Transform Root, string ExpectedMeshPrefix)[] characters =
            {
                ("Margaret_Jumpscare", propsD3.transform, "Mesh_Rigged_Margaret"),
                ("Aparicao_Porta_Banheiro_D2", propsD2.transform, "Mesh_Rigged_Margaret"),
                ("Watcher_Figura_D3", propsD3.transform, "Mesh_Rigged_ChildWatcher"),
                ("Watcher_Figura_D2", propsD2.transform, "Mesh_Rigged_SlumpedCian"),
                ("Vulto_Sombra_Negra", propsD2.transform, "Mesh_Rigged_ShadowDash")
            };
            foreach (var c in characters)
            {
                Transform tr = FindChildRecursive(c.Root, c.Name);
                Assert.IsNotNull(tr, $"Rigged character '{c.Name}' missing.");
                AssertSubtreeNotBatchingStatic(tr, c.Name);

                SkinnedMeshRenderer smr = tr.GetComponentInChildren<SkinnedMeshRenderer>(true);
                Assert.IsNotNull(smr, $"{c.Name} must use SkinnedMeshRenderer.");
                Assert.IsNotNull(smr.sharedMesh, $"{c.Name} SkinnedMeshRenderer.sharedMesh is null.");
                Assert.AreEqual(c.ExpectedMeshPrefix, smr.sharedMesh.name, $"{c.Name} rigged mesh mismatch.");

                string meshPath = AssetDatabase.GetAssetPath(smr.sharedMesh);
                Assert.IsTrue(meshPath.StartsWith(Canal420AssetPaths.CharacterModelsPrefix, StringComparison.Ordinal),
                    $"{c.Name} skinned mesh must be saved under {Canal420AssetPaths.CharacterModelsPrefix} (actual: '{meshPath}').");

                int triCount = smr.sharedMesh.triangles.Length / 3;
                Assert.GreaterOrEqual(triCount, 1200, $"{c.Name} triangle count too low ({triCount}).");
                Assert.LessOrEqual(triCount, 2500, $"{c.Name} triangle count exceeds PS1/VHS budget ({triCount}).");
                Assert.GreaterOrEqual(smr.bones.Length, 15, $"{c.Name} must bind >= 15 skeletal bones.");
                Assert.AreEqual(smr.bones.Length, smr.sharedMesh.bindposes.Length, $"{c.Name} bindposes count mismatch.");
                Assert.AreEqual(smr.sharedMesh.vertexCount, smr.sharedMesh.boneWeights.Length, $"{c.Name} boneWeights missing.");
                Assert.IsTrue(smr.updateWhenOffscreen, $"{c.Name} must set updateWhenOffscreen=true to prevent close-up lunge culling.");

                // Articulated elbows & knees exist for real skeletal running/lunging deformation
                Assert.IsNotNull(tr.Find("Braco_Esq/Antebraco_Esq"), $"{c.Name} missing left elbow bone Antebraco_Esq.");
                Assert.IsNotNull(tr.Find("Braco_Dir/Antebraco_Dir"), $"{c.Name} missing right elbow bone Antebraco_Dir.");
                Assert.IsNotNull(tr.Find("Perna_Esq/Canela_Esq"), $"{c.Name} missing left knee bone Canela_Esq.");
                Assert.IsNotNull(tr.Find("Perna_Dir/Canela_Dir"), $"{c.Name} missing right knee bone Canela_Dir.");

                Animator anim = tr.GetComponent<Animator>();
                Assert.IsNotNull(anim, $"{c.Name} must have an Animator component.");
                if (anim.runtimeAnimatorController is AnimatorOverrideController aoc)
                {
                    Assert.AreSame(charController, aoc.runtimeAnimatorController,
                        $"{c.Name} AnimatorOverrideController must wrap AC_Canal420_Humanoid.controller.");
                }
                else
                {
                    Assert.AreSame(charController, anim.runtimeAnimatorController,
                        $"{c.Name} must bind AC_Canal420_Humanoid.controller.");
                }
                Assert.IsFalse(anim.applyRootMotion, $"{c.Name} Animator must keep applyRootMotion=false.");

                // Guard hair crown skinning on Margaret/Child rigs so scalp vertices stay 100% locked to Cabeca_Silhueta (bone 4)
                if (c.ExpectedMeshPrefix == "Mesh_Rigged_Margaret" || c.ExpectedMeshPrefix == "Mesh_Rigged_ChildWatcher")
                {
                    Vector3[] verts = smr.sharedMesh.vertices;
                    BoneWeight[] bws = smr.sharedMesh.boneWeights;
                    float maxY = smr.sharedMesh.bounds.max.y;
                    for (int vi = 0; vi < verts.Length; vi++)
                    {
                        if (verts[vi].y >= maxY - 0.035f)
                        {
                            BoneWeight bw = bws[vi];
                            float swayWeight = (bw.boneIndex0 == 16 ? bw.weight0 : 0f)
                                             + (bw.boneIndex1 == 16 ? bw.weight1 : 0f)
                                             + (bw.boneIndex2 == 16 ? bw.weight2 : 0f)
                                             + (bw.boneIndex3 == 16 ? bw.weight3 : 0f);
                            Assert.LessOrEqual(swayWeight, 0.001f,
                                $"{c.Name} crown vertex at Y={verts[vi].y:F3} has non-zero hair-sway weight ({swayWeight:F2}), causing scalp detachment.");
                        }
                    }
                }
            }

            // 3. Phase 3.1 Continuity & Gaslighting systems wired + non-batched + zero phone ringing
            Transform diningChair = FindChildRecursive(casa.transform, "Cadeira_Jantar_Norte");
            Assert.IsNotNull(diningChair, "Cadeira_Jantar_Norte missing for Day 2 silent chair shift.");
            AssertSubtreeNotBatchingStatic(diningChair, "Cadeira_Jantar_Norte");

            MirrorHauntController mirrorHaunt = Object.FindAnyObjectByType<MirrorHauntController>(FindObjectsInactive.Include);
            Assert.IsNotNull(mirrorHaunt, "MirrorHauntController missing.");
            Assert.IsNotNull(mirrorHaunt.BathroomDoor, "MirrorHauntController must link Porta_Banheiro_Pivot for Event 2 mirror door discrepancy.");
            Assert.AreEqual("Porta_Banheiro_Pivot", mirrorHaunt.BathroomDoor.name);
            Assert.AreEqual(-86f, mirrorHaunt.BathroomDoor.DefaultOpenAngle, 0.01f,
                "Porta_Banheiro_Pivot.DefaultOpenAngle must return its serialized -86f angle.");

            // Verify DoorInteractable.DefaultOpenAngle initializes from serialized openAngle even BEFORE Awake() runs
            // and is not clobbered if Awake() executes after OpenToPartialAngle().
            GameObject tempDoorGo = new GameObject("__Test_DoorInteractable_PreAwake");
            try
            {
                DoorInteractable tempDoor = tempDoorGo.AddComponent<DoorInteractable>();
                tempDoor.OpenAngleForTests = -86f;
                tempDoor.SwingSpeedForTests = 148f;
                Assert.IsFalse(tempDoor.YawInitializedForTests, "Fresh EditMode DoorInteractable should start uninitialized before Awake().");
                Assert.AreEqual(-86f, tempDoor.DefaultOpenAngle, 0.01f,
                    "DefaultOpenAngle must initialize from openAngle (-86f) before Awake() instead of returning fallback +90f.");

                tempDoor.OpenToPartialAngle(18f, 16f, playSound: false);
                tempDoor.AwakeForTests();
                Assert.AreEqual(-86f, tempDoor.DefaultOpenAngle, 0.01f,
                    "Awake() must NOT overwrite defaultOpenAngle when initialized prior to Awake().");
                tempDoor.ResetSwingSpeed();
                Assert.AreEqual(148f, tempDoor.SwingSpeedForTests, 0.01f,
                    "ResetSwingSpeed() must restore original defaultSwingSpeed (148f), not temporary partial swingSpeed (16f).");
            }
            finally
            {
                Object.DestroyImmediate(tempDoorGo);
            }

            // Also verify pre-Awake() Interact() on an uninitialized negative-angle door does NOT corrupt openAngle/DefaultOpenAngle to +90f.
            GameObject tempDoorInteractGo = new GameObject("__Test_DoorInteractable_PreAwakeInteract");
            try
            {
                DoorInteractable tempDoor = tempDoorInteractGo.AddComponent<DoorInteractable>();
                tempDoor.OpenAngleForTests = -86f;
                tempDoor.SwingSpeedForTests = 148f;

                tempDoor.Interact(null);
                Assert.IsTrue(tempDoor.IsOpen, "Pre-Awake Interact() must open unlocked door.");
                Assert.AreEqual(-86f, tempDoor.DefaultOpenAngle, 0.01f,
                    "Pre-Awake Interact() must NOT overwrite defaultOpenAngle with +90f.");
                Assert.AreEqual(-86f, tempDoor.OpenAngleForTests, 0.01f,
                    "Pre-Awake Interact() must preserve serialized openAngle (-86f).");
                Assert.AreEqual(148f, tempDoor.SwingSpeedForTests, 0.01f,
                    "Pre-Awake Interact() must preserve serialized swingSpeed (148f).");
            }
            finally
            {
                Object.DestroyImmediate(tempDoorInteractGo);
            }

            // Exercise Event 2 Mirror Door Discrepancy transform override & restore on real Porta_Banheiro_Pivot
            DoorInteractable bathDoor = mirrorHaunt.BathroomDoor;
            Transform bathPivot = bathDoor.DoorPivot;
            Quaternion savedBathRot = bathPivot.localRotation;
            bool savedBathIsOpen = bathDoor.IsOpenForTests;
            try
            {
                mirrorHaunt.ConfigureForDay(GameDay.Day2);
                Assert.IsFalse(mirrorHaunt.IsMirrorDoorDiscrepancyArmed);
                mirrorHaunt.ArmMirrorDoorDiscrepancy();
                Assert.IsTrue(mirrorHaunt.IsMirrorDoorDiscrepancyArmed, "Mirror door discrepancy must arm on Day 2.");

                float closedYaw = bathDoor.ClosedYaw;
                bathDoor.IsOpenForTests = false;
                mirrorHaunt.IsMirrorDoorDiscrepancyShowingForTests = true;
                mirrorHaunt.ApplyBathroomDoorMirrorDiscrepancyOverrideIfActiveForTests();
                Assert.AreEqual(-36f, Mathf.DeltaAngle(closedYaw, bathPivot.localEulerAngles.y), 0.1f,
                    "Closed bathroom door mirror discrepancy must swing INWARD (-36 deg), never outward (+36 deg).");
                mirrorHaunt.RestoreBathroomDoorOverrideIfNeededForTests();
                Assert.AreEqual(0f, Mathf.DeltaAngle(closedYaw, bathPivot.localEulerAngles.y), 0.1f,
                    "RestoreBathroomDoorOverrideIfNeeded must restore closed bathroom door rotation exactly.");

                bathDoor.IsOpenForTests = true;
                mirrorHaunt.ApplyBathroomDoorMirrorDiscrepancyOverrideIfActiveForTests();
                Assert.AreEqual(-6f, Mathf.DeltaAngle(closedYaw, bathPivot.localEulerAngles.y), 0.1f,
                    "Open bathroom door mirror discrepancy must show nearly shut (-6 deg) in reflection.");
                mirrorHaunt.RestoreBathroomDoorOverrideIfNeededForTests();
                Assert.AreEqual(0f, Mathf.DeltaAngle(closedYaw, bathPivot.localEulerAngles.y), 0.1f,
                    "RestoreBathroomDoorOverrideIfNeeded must restore open-state test rotation cleanly.");

                mirrorHaunt.ConfigureForDay(GameDay.Day1);
                Assert.IsFalse(mirrorHaunt.IsMirrorDoorDiscrepancyArmed, "ConfigureForDay(Day1) must reset mirror door discrepancy.");
            }
            finally
            {
                mirrorHaunt.RestoreBathroomDoorOverrideIfNeededForTests();
                bathDoor.IsOpenForTests = savedBathIsOpen;
                bathPivot.localRotation = savedBathRot;
                mirrorHaunt.ConfigureForDay(GameDay.Day1);
            }

            Transform portraitTr = FindChildRecursive(propsD3.transform, "Quadro_Margaret_Parede");
            Assert.IsNotNull(portraitTr, "Quadro_Margaret_Parede missing.");
            AssertSubtreeNotBatchingStatic(portraitTr, "Quadro_Margaret_Parede");
            FallingPictureFrame portraitFrame = portraitTr.GetComponent<FallingPictureFrame>();
            Assert.IsNotNull(portraitFrame, "FallingPictureFrame missing on Quadro_Margaret_Parede.");
            GameObject[] chips = portraitFrame.PlasterChipsToRevealRef;
            Assert.IsNotNull(chips, "FallingPictureFrame must link plasterChipsToReveal.");
            Assert.AreEqual(2, chips.Length, "Expected 2 plaster chips linked to Quadro_Margaret_Parede.");
            Vector3 savedPortraitPos = portraitTr.localPosition;
            Quaternion savedPortraitRot = portraitTr.localRotation;
            try
            {
                portraitFrame.ResetFrameState();
                Assert.IsFalse(portraitFrame.HasShiftedOffscreen);
                Assert.IsTrue(portraitFrame.ApplyOffscreenCrookedShift(), "Off-screen portrait shift must apply cleanly before touch.");
                Assert.IsTrue(portraitFrame.HasShiftedOffscreen);
                Assert.Greater(Quaternion.Angle(savedPortraitRot, portraitTr.localRotation), 8.0f,
                    "Off-screen portrait shift must visibly increase tilt angle.");
                Assert.AreEqual(savedPortraitPos.x, portraitTr.localPosition.x, 0.0005f,
                    "Off-screen portrait shift must stay flush on wall X plane.");
                Assert.IsFalse(portraitFrame.ApplyOffscreenCrookedShift(), "Off-screen portrait shift must only fire once.");
            }
            finally
            {
                portraitFrame.ResetFrameState();
                portraitTr.localPosition = savedPortraitPos;
                portraitTr.localRotation = savedPortraitRot;
                for (int i = 0; i < chips.Length; i++)
                {
                    if (chips[i] != null) chips[i].SetActive(true);
                }
            }

            // Confirm zero phone ringing field/regression on PsychologicalHorrorDirector + real _EMISSION glow on Day 3 unplugged LED
            Assert.IsNull(typeof(PsychologicalHorrorDirector).GetField("phoneHalfRingPlayedThisDay", BindingFlags.Instance | BindingFlags.NonPublic),
                "Phone ringing must remain completely removed across all days.");

            Transform secD3Tr = FindChildRecursive(propsD3.transform, "Secretaria_Eletronica_D3");
            Transform secD3LedTr = secD3Tr != null ? secD3Tr.Find("LED_Mensagens") : null;
            Assert.IsNotNull(secD3LedTr, "Secretaria_Eletronica_D3/LED_Mensagens missing for Phase 3.1 Event 5.");
            AssertSubtreeNotBatchingStatic(secD3LedTr, "Secretaria_Eletronica_D3/LED_Mensagens");
            Renderer secD3LedRenderer = secD3LedTr.GetComponent<Renderer>();
            Assert.IsNotNull(secD3LedRenderer, "Secretaria_Eletronica_D3/LED_Mensagens missing Renderer.");
            Material origSecD3LedMat = secD3LedRenderer.sharedMaterial;
            GameObject tempDirectorGo = new GameObject("TempHorrorDirectorTest");
            try
            {
                PsychologicalHorrorDirector tempDir = tempDirectorGo.AddComponent<PsychologicalHorrorDirector>();

                tempDir.CacheSceneInteractivePropsForTests();
                tempDir.SetDay3UnpluggedLedGlowForTests(true);
                Assert.IsTrue(tempDir.IsDay3UnpluggedLedEmissiveActive,
                    "Day 3 unplugged answering machine LED must enable _EMISSION keyword so it genuinely glows red in darkness.");
                Assert.Greater(secD3LedRenderer.sharedMaterial.GetColor("_EmissionColor").r, 1.0f,
                    "Day 3 unplugged LED _EmissionColor.r must be HDR red when lit.");

                tempDir.ClearDay3UnpluggedLedGlowForTests();
                Assert.IsFalse(tempDir.IsDay3UnpluggedLedEmissiveActive,
                    "Clearing Day 3 unplugged LED must turn off emissive glow.");
                Assert.AreSame(origSecD3LedMat, secD3LedRenderer.sharedMaterial,
                    "Clearing Day 3 unplugged LED must restore original dark LED material.");

                // Verify Day 3 newspaper clue interrupted immediately by another clue STILL notifies horrorDirector.NotifyDay3NewspaperRead()
                DayManager tempDm = tempDirectorGo.AddComponent<DayManager>();
                tempDm.SetCurrentDayForTests(GameDay.Day3);
                tempDm.HorrorDirectorRef = tempDir;
                tempDir.ActiveDayForTests = GameDay.Day3;
                tempDir.Day3NewspaperReadRef = false;

                tempDm.HandleTaskCompletedForTests("arquivo_metalico_opc");
                tempDm.HandleTaskCompletedForTests("bilhete_margaret_dia3_opc");
                Assert.IsTrue(tempDir.Day3NewspaperReadRef,
                    "Interrupting arquivo_metalico_opc reaction with another Day 3 clue must still notify horrorDirector.NotifyDay3NewspaperRead().");
            }
            finally
            {
                secD3LedRenderer.sharedMaterial = origSecD3LedMat;
                secD3LedRenderer.SetPropertyBlock(null);
                Object.DestroyImmediate(tempDirectorGo);
            }

            // Verify ConfigureStaticFlagsAndBatching clears stale BatchingStatic flags on nested dynamic subtrees (idempotent re-bake safety)
            GameObject tempBatchArch = new GameObject("__Test_BatchArchRoot");
            GameObject tempBatchDaily = new GameObject("__Test_BatchDailyRoot");
            try
            {
                GameObject staticParent = new GameObject("Mesa_Jantar_Vazia");
                staticParent.transform.SetParent(tempBatchArch.transform, false);
                staticParent.AddComponent<MeshFilter>();
                staticParent.AddComponent<MeshRenderer>();

                GameObject dynChair = new GameObject("Cadeira_Jantar_Norte");
                dynChair.transform.SetParent(staticParent.transform, false);
                dynChair.AddComponent<MeshFilter>();
                dynChair.AddComponent<MeshRenderer>();
                GameObjectUtility.SetStaticEditorFlags(dynChair, StaticEditorFlags.BatchingStatic);

                GameObject dailyMachine = new GameObject("Secretaria_Eletronica_D3");
                dailyMachine.transform.SetParent(tempBatchDaily.transform, false);
                GameObject dynLed = new GameObject("LED_Mensagens");
                dynLed.transform.SetParent(dailyMachine.transform, false);
                dynLed.AddComponent<MeshFilter>();
                dynLed.AddComponent<MeshRenderer>();
                GameObjectUtility.SetStaticEditorFlags(dynLed, StaticEditorFlags.BatchingStatic);

                Canal420GreyboxBuilder.ConfigureStaticFlagsAndBatching(null, tempBatchArch.transform, new[] { tempBatchDaily.transform });

                AssertSubtreeNotBatchingStatic(dynChair.transform, "Temp/Cadeira_Jantar_Norte");
                AssertSubtreeNotBatchingStatic(dynLed.transform, "Temp/LED_Mensagens");
                Assert.AreNotEqual(0, (int)(GameObjectUtility.GetStaticEditorFlags(staticParent) & StaticEditorFlags.BatchingStatic),
                    "Static furniture parent must still receive BatchingStatic.");
            }
            finally
            {
                Object.DestroyImmediate(tempBatchArch);
                Object.DestroyImmediate(tempBatchDaily);
            }

            // 4. Phase 3.3 Climax Margaret spawn safety inside Quarto_Filhas obstacle-free zone + FlashlightController climax API
            (Vector3 playerPos, Vector3 camFwd)[] climaxSamples =
            {
                (new Vector3(3.55f, 0f, 4.35f), Vector3.left),
                (new Vector3(3.45f, 0f, 4.50f), Vector3.left),
                (new Vector3(3.45f, 0f, 4.35f), Vector3.right),
                (new Vector3(4.30f, 0f, 3.30f), Vector3.right),
                (new Vector3(3.85f, 0f, 2.80f), Vector3.forward),
                (new Vector3(4.10f, 0f, 4.40f), Vector3.back)
            };
            for (int i = 0; i < climaxSamples.Length; i++)
            {
                Vector3 pos = DayManager.ComputeSafeMargaretClimaxPosition(climaxSamples[i].playerPos, climaxSamples[i].camFwd);
                Assert.AreEqual(0f, pos.y, 0.0001f, $"Climax Margaret pos #{i} must stay grounded at Y=0.");
                Assert.GreaterOrEqual(pos.x, 3.07f, $"Climax Margaret pos #{i} clipped west wall/door.");
                Assert.LessOrEqual(pos.x, 4.79f, $"Climax Margaret pos #{i} clipped east beds/table.");
                Assert.GreaterOrEqual(pos.z, 2.14f, $"Climax Margaret pos #{i} clipped south dresser/bed.");
                Assert.LessOrEqual(pos.z, 4.49f, $"Climax Margaret pos #{i} clipped Cama_Filha_1 footboard corner (Z >= 4.776).");
                float dist = Vector2.Distance(new Vector2(pos.x, pos.z), new Vector2(climaxSamples[i].playerPos.x, climaxSamples[i].playerPos.z));
                Assert.GreaterOrEqual(dist, 1.04f, $"Climax Margaret pos #{i} spawned too close to player ({dist:F2}m).");
            }

            FlashlightController fc = Object.FindAnyObjectByType<FlashlightController>(FindObjectsInactive.Include);
            Assert.IsNotNull(fc, "FlashlightController missing.");
            try
            {
                fc.SetEquipped(true, turnOnImmediately: true, playSound: false);
                fc.StartClimaxWeakTremble(0.26f, 0.56f);
                Assert.IsTrue(fc.IsClimaxOverrideActive, "StartClimaxWeakTremble must enable climax override.");
                Assert.IsTrue(fc.IsLightOn, "StartClimaxWeakTremble must keep weak beam on.");
                fc.StopClimaxEffectsAndBlackout();
                Assert.IsFalse(fc.IsClimaxOverrideActive, "StopClimaxEffectsAndBlackout must clear climax override.");
                Assert.IsFalse(fc.IsLightOn, "StopClimaxEffectsAndBlackout must extinguish beam.");
            }
            finally
            {
                fc.SetEquipped(false, turnOnImmediately: false, playSound: false);
            }
        }


        [Test]
        public void M4NarrativeCohesionDay3VertigoEnvironmentalLoreAndClocksInvariants()
        {
            DayManager dm = Object.FindAnyObjectByType<DayManager>();
            Assert.IsNotNull(dm, "DayManager missing.");

            // 1. Day 3 hard pre-pill gate removed (systemic vertigo replaces rigid block)
            Assert.IsFalse(dm.IsDay3PrePillGateBlocked(out _),
                "Day 3 must not enforce a rigid pre-pill gate; systemic vertigo drives pill consumption.");

            // 2. Environmental lore spots & interior container spots keep active non-trigger colliders in EditMode
            GameObject casa = GameObject.Find("Casa_Base");
            Assert.IsNotNull(casa, "Casa_Base missing.");
            string[] expectedActiveLoreSpots =
            {
                "Fogao_Interagir",
                "Prato_Tampado_Forno",
                "Compartimento_Rack_Interagir",
                "VCR_Interagir",
                "VHS_Natal93_Interagir",
                "VHS_AnivMeninas94_Interagir",
                "VHS_NaoApagar94_Interagir",
                "Geladeira_Bilhetes_Interagir",
                "Relogio_Estante_Parado"
            };
            for (int i = 0; i < expectedActiveLoreSpots.Length; i++)
            {
                Transform tr = FindChildRecursive(casa.transform, expectedActiveLoreSpots[i]);
                Assert.IsNotNull(tr, $"M4 lore spot '{expectedActiveLoreSpots[i]}' missing under Casa_Base.");
                BoxCollider bc = tr.GetComponent<BoxCollider>();
                Assert.IsNotNull(bc, $"M4 lore spot '{expectedActiveLoreSpots[i]}' missing BoxCollider.");
                Assert.IsTrue(bc.enabled && !bc.isTrigger,
                    $"M4 lore spot '{expectedActiveLoreSpots[i]}' must serialize with active non-trigger BoxCollider.");
                Assert.IsNotNull(tr.GetComponent<InspectableObject>(),
                    $"M4 lore spot '{expectedActiveLoreSpots[i]}' missing InspectableObject.");
            }

            // 3. AnalogClockController stopped mantle clock reads 23:40:18 and bedroom alarm clock exists
            Transform mantleTr = FindChildRecursive(casa.transform, "Relogio_Estante_Parado");
            AnalogClockController mantleClock = mantleTr.GetComponent<AnalogClockController>();
            Assert.IsNotNull(mantleClock, "Relogio_Estante_Parado must carry AnalogClockController.");
            Assert.IsFalse(mantleClock.IsRunning, "Relogio_Estante_Parado must be stopped.");
            mantleClock.GetDisplayedTime(out int mh, out int mm, out int ms);
            Assert.AreEqual(23, mh, "Mantle clock must read 23h.");
            Assert.AreEqual(40, mm, "Mantle clock must read 40m.");
            Assert.AreEqual(18, ms, "Mantle clock must read 18s.");

            Transform alarmTr = FindChildRecursive(casa.transform, "Despertador_CriadoMudo");
            Assert.IsNotNull(alarmTr, "Despertador_CriadoMudo missing.");
            Assert.IsNotNull(alarmTr.GetComponent<AnalogClockController>(), "Despertador_CriadoMudo missing AnalogClockController.");

            // 4. Quarto_Filhas carries all 5 climax inspectables
            GameObject filhas = FindInactiveRoot("Quarto_Filhas");
            Assert.IsNotNull(filhas, "Quarto_Filhas missing.");
            string[] climaxProps = { "Cama_Filha_1", "Cama_Filha_2", "Boneca_Greybox", "Desenho_Parede_2", "Caixinha_Musica_Infantil" };
            for (int i = 0; i < climaxProps.Length; i++)
            {
                Transform cp = FindChildRecursive(filhas.transform, climaxProps[i]);
                Assert.IsNotNull(cp, $"Quarto_Filhas climax prop '{climaxProps[i]}' missing.");
                Assert.IsNotNull(cp.GetComponent<InspectableObject>(),
                    $"Quarto_Filhas climax prop '{climaxProps[i]}' missing InspectableObject.");
            }

            // 5. DocumentJournalUI zero-spoiler, zero-duplicate & lore-accurate clue mapping invariants
            GameObject spoilerTestHost = new GameObject("__Test_JournalNoSpoilers_M4");
            GameDay savedDmDay = dm.CurrentDay;
            bool savedPickedVhs = dm.HasPickedNaoApagarVhsDay2ForTests;
            DocumentJournalUI prevJournalInst = DocumentJournalUI.Instance;
            DayManager prevDmInst = DayManager.Instance;
            try
            {
                DayManager.Instance = dm;
                DocumentJournalUI journal = spoilerTestHost.AddComponent<DocumentJournalUI>();
                DocumentJournalUI.Instance = journal;
                journal.ClearRecords();

                // Day 1: Inspecting the closed rack compartment or stovetop must NOT spoil VHS 94 or closed oven plate
                dm.SetCurrentDayForTests(GameDay.Day1);
                journal.HandleTaskCompletedForClueForTests("compartimento_rack_opc");
                journal.HandleTaskCompletedForClueForTests("fogao_opc");
                Assert.AreEqual(0, journal.ClueCount,
                    "compartimento_rack_opc and fogao_opc must not log VHS/oven-plate spoilers.");

                // Day 1: Bedroom alarm clock must NOT spoil Day 3 blackout time 03h12
                journal.HandleTaskCompletedForClueForTests("despertador_quarto_opc");
                Assert.AreEqual(1, journal.ClueCount);
                string alarmDetail = journal.GetClueDetailAtForTests(0) ?? string.Empty;
                Assert.IsFalse(alarmDetail.Contains("03h12") || alarmDetail.Contains("apagão"),
                    $"despertador_quarto_opc spoiled Day 3 blackout on Day 1: '{alarmDetail}'.");

                // Day 1: Mantle clock must NOT spoil Day 2 recording/plantão and must NOT create duplicate entries
                journal.HandleTaskCompletedForClueForTests("relogio_estante_parado_opc");
                dm.HandleTaskCompletedForTests("relogio_estante_parado_opc");
                Assert.AreEqual(2, journal.ClueCount,
                    "relogio_estante_parado_opc must record strictly 1 clue without duplicating across DayManager & DocumentJournalUI.");
                string mantleD1Detail = journal.GetClueDetailAtForTests(1) ?? string.Empty;
                Assert.IsFalse(mantleD1Detail.Contains("gravação") || mantleD1Detail.Contains("plantão") || mantleD1Detail.Contains("23h42"),
                    $"relogio_estante_parado_opc spoiled future broadcast/recording on Day 1: '{mantleD1Detail}'.");

                InspectableObject mantleInsp = mantleTr.GetComponent<InspectableObject>();
                Assert.IsNotNull(mantleInsp);
                dm.SyncMantleClockInspectableForTests(GameDay.Day1);
                string mantleD1Sub = mantleInsp.ThoughtSubtitleRef ?? string.Empty;
                Assert.IsFalse(mantleD1Sub.Contains("gravação") || mantleD1Sub.Contains("plantão"),
                    $"Day 1 mantle clock subtitle spoiled future day: '{mantleD1Sub}'.");

                dm.SyncMantleClockInspectableForTests(GameDay.Day2);
                string mantleD2Sub = mantleInsp.ThoughtSubtitleRef ?? string.Empty;
                Assert.IsFalse(mantleD2Sub.Contains("gravação") || mantleD2Sub.Contains("plantão"),
                    $"Day 2 mantle clock subtitle spoiled future day: '{mantleD2Sub}'.");

                // Day 2: VHS NÃO APAGAR / 94 picked up + task event must produce strictly 1 canonical entry (no duplicate)
                dm.SetCurrentDayForTests(GameDay.Day2);
                dm.HasPickedNaoApagarVhsDay2ForTests = false;
                journal.HandleTaskCompletedForClueForTests("vhs_nao_apagar_94_opc");
                dm.HandleTaskCompletedForTests("vhs_nao_apagar_94_opc");
                Assert.AreEqual(3, journal.ClueCount,
                    "vhs_nao_apagar_94_opc must unify under a single canonical clue ID with zero duplicates.");
                string vhsClueId = journal.GetClueIdAtForTests(2) ?? string.Empty;
                Assert.AreEqual("vhs_nao_apagar_94", vhsClueId, "VHS 94 clue must use canonical ID 'vhs_nao_apagar_94'.");

                // Prato no forno records cleanly on Day 2 (neutral)
                journal.HandleTaskCompletedForClueForTests("prato_forno_opc");
                Assert.AreEqual(4, journal.ClueCount);
                string plateD2Detail = journal.GetClueDetailAtForTests(3) ?? string.Empty;
                Assert.IsFalse(plateD2Detail.Contains("bilhete de Margaret"),
                    $"Day 2 prato_forno_opc must not reference Day 3 Margaret note: '{plateD2Detail}'.");

                // Day 3: Mantle clock updates the SAME clue in-place (count stays 4), cites 23h42 plantão and NEVER 22h47 gravação
                dm.SetCurrentDayForTests(GameDay.Day3);
                journal.HandleTaskCompletedForClueForTests("relogio_estante_parado_opc");
                Assert.AreEqual(4, journal.ClueCount,
                    "Re-inspecting relogio_estante_parado_opc on Day 3 must update existing entry in-place without duplicating.");
                string mantleD3Detail = journal.GetClueDetailAtForTests(1) ?? string.Empty;
                Assert.IsTrue(mantleD3Detail.Contains("plantão") && mantleD3Detail.Contains("23h42"),
                    $"Day 3 mantle clock clue must accurately reference 23h42 plantão: '{mantleD3Detail}'.");
                Assert.IsFalse(mantleD3Detail.Contains("gravação"),
                    $"Day 3 mantle clock clue must NOT contradict 22h47 answering-machine recording: '{mantleD3Detail}'.");

                dm.SyncMantleClockInspectableForTests(GameDay.Day3);
                string mantleD3Sub = mantleInsp.ThoughtSubtitleRef ?? string.Empty;
                Assert.IsTrue(mantleD3Sub.Contains("plantão"), $"Day 3 mantle clock subtitle must cite plantão: '{mantleD3Sub}'.");
                Assert.IsFalse(mantleD3Sub.Contains("gravação"), $"Day 3 mantle clock subtitle must not say gravação: '{mantleD3Sub}'.");

                // Day 3: prato_forno_opc AFTER reading bilhete_margaret_dia3_opc must NOT be clobbered regardless of OnTaskCompleted order
                HashSet<string> d3CluesSet = dm.CompletedDay3CluesRef;
                Assert.IsNotNull(d3CluesSet);
                bool hadMargaretNoteClue = d3CluesSet.Contains("bilhete_margaret_dia3_opc");
                try
                {
                    d3CluesSet.Add("bilhete_margaret_dia3_opc");
                    Assert.IsTrue(dm.HasCompletedDay3Clue("bilhete_margaret_dia3_opc"));
                    // Simulate real runtime delegate order: DayManager (Awake) runs BEFORE DocumentJournalUI (AfterSceneLoad)
                    dm.HandleTaskCompletedForTests("prato_forno_opc");
                    journal.HandleTaskCompletedForClueForTests("prato_forno_opc");
                    Assert.AreEqual(4, journal.ClueCount,
                        "Re-inspecting prato_forno_opc on Day 3 must update in-place without duplicating.");
                    string plateD3Detail = journal.GetClueDetailAtForTests(3) ?? string.Empty;
                    Assert.IsTrue(plateD3Detail.Contains("bilhete de Margaret"),
                        $"Day 3 prato_forno_opc Margaret-note connection was clobbered: '{plateD3Detail}'.");
                }
                finally
                {
                    if (!hadMargaretNoteClue) d3CluesSet.Remove("bilhete_margaret_dia3_opc");
                }
            }
            finally
            {
                dm.SetCurrentDayForTests(savedDmDay);
                dm.HasPickedNaoApagarVhsDay2ForTests = savedPickedVhs;
                dm.RestoreVhsNaoApagarVisualsIfNeededForTests();
                dm.RefreshRackVcrInspectableStateForTests(GameDay.Day1);
                dm.SyncMantleClockInspectableForTests(GameDay.Day1);
                Object.DestroyImmediate(spoilerTestHost);
                DocumentJournalUI.Instance = prevJournalInst;
                DayManager.Instance = prevDmInst;
            }

            // 6. Serialized ReflectionProbe coordination & PlayerController crouch reset contracts
            Assert.IsFalse(dm.IsRefreshingReflectionProbes, "DayManager.IsRefreshingReflectionProbes should be false when idle in EditMode.");
            Assert.IsFalse(ProceduralCRTFeed.IsAnyProbeRenderInFlight, "ProceduralCRTFeed.IsAnyProbeRenderInFlight should be false when idle in EditMode.");
            PlayerController pcCrouch = Object.FindAnyObjectByType<PlayerController>();
            Assert.IsNotNull(pcCrouch);
            pcCrouch.IsCrouchingForTests = true;
            pcCrouch.CrouchBlend01ForTests = 1f;
            pcCrouch.ResetCrouchImmediate();
            Assert.IsFalse(pcCrouch.IsCrouching, "ResetCrouchImmediate must clear IsCrouching.");
            Assert.AreEqual(0f, pcCrouch.CrouchBlend01ForTests, 0.001f, "ResetCrouchImmediate must zero crouchBlend01.");
        }


        [Test, Category("B0_04")]
        public void B0_04_DayProgressionRulesCharacterizationInvariants()
        {
            // Day 1 completion normalization (trim + invariant lowercase, null/whitespace ignored)
            var requiredDay1 = new List<string> { "lavar_rosto", "  CHEGAR_ESCRITORIO  ", null, "  " };
            var completedDay1 = new HashSet<string> { "lavar_rosto" };
            Assert.IsFalse(DayProgressionRules.HasCompletedDay1Tasks(completedDay1, requiredDay1));
            completedDay1.Add("chegar_escritorio");
            Assert.IsTrue(DayProgressionRules.HasCompletedDay1Tasks(completedDay1, requiredDay1));
            Assert.IsTrue(DayProgressionRules.HasCompletedDay1Tasks(completedDay1, null));

            // Day 2 news unlock: door-before-tape + late prescription
            var d2Events = new HashSet<string> { "sussurros_porta_trancada" };
            Assert.IsFalse(DayProgressionRules.CanStartDay2News(d2Events, 5));
            d2Events.Add("secretaria_fita_dia2");
            Assert.IsFalse(DayProgressionRules.CanStartDay2News(d2Events, 5),
                "Mandatory prescription (frascos_calmantes_dia2) must still gate Day 2 news.");
            d2Events.Add("frascos_calmantes_dia2");
            Assert.IsTrue(DayProgressionRules.CanStartDay2News(d2Events, 5),
                "Late prescription after door + tape must unlock Day 2 news.");

            // Day 2 news unlock: threshold >= 5 without door lock check, plus floor Max(3, threshold)
            var d2ThresholdEvents = new HashSet<string>
            {
                "frascos_calmantes_dia2",
                "secretaria_fita_dia2",
                "vulto_corredor",
                "quadros_familia_alterados"
            };
            Assert.IsFalse(DayProgressionRules.CanStartDay2News(d2ThresholdEvents, 5));
            d2ThresholdEvents.Add("pre_sussurros_corredor");
            Assert.IsTrue(DayProgressionRules.CanStartDay2News(d2ThresholdEvents, 5),
                "5 distinct Day 2 events with prescription + tape must unlock Day 2 news even without door check.");
            var d2TwoEvents = new HashSet<string> { "frascos_calmantes_dia2", "secretaria_fita_dia2" };
            Assert.IsFalse(DayProgressionRules.CanStartDay2News(d2TwoEvents, 1),
                "Math.Max(3, eventThreshold) floor prevents 2-event trigger even if threshold <= 2.");

            // Day 3 objective priority and order-independence across fuse/power/portrait/safe
            Assert.AreEqual("pegar_lanterna_dia3",
                DayProgressionRules.NextDay3Objective(false, false, false, false, false, false, false));
            Assert.AreEqual("engolir_capsula_dia3",
                DayProgressionRules.NextDay3Objective(false, false, false, false, false, false, true));
            Assert.AreEqual("restaurar_energia_dia3",
                DayProgressionRules.NextDay3Objective(false, false, false, false, false, true, false));
            // Portrait falling BEFORE power still guides back to restoring power
            Assert.AreEqual("restaurar_energia_dia3",
                DayProgressionRules.NextDay3Objective(false, false, true, false, false, false, false));
            // Panel checked without fuse prioritizes fuse pickup regardless of portrait/capsule
            Assert.AreEqual("pegar_fusivel_dia3",
                DayProgressionRules.NextDay3Objective(false, false, true, false, true, true, true));
            // Fuse collected prioritizes power restoration over panel/portrait/capsule
            Assert.AreEqual("restaurar_energia_dia3",
                DayProgressionRules.NextDay3Objective(false, false, true, true, true, true, true));
            // Power restored: portrait vs safe 1009 regardless of fuse/panel/capsule
            Assert.AreEqual("retrato_margaret_dia3",
                DayProgressionRules.NextDay3Objective(false, true, false, false, false, false, false));
            Assert.AreEqual("cofre_1009_dia3",
                DayProgressionRules.NextDay3Objective(false, true, true, false, false, false, false));
            // Key/safe unlocked always takes highest priority
            Assert.AreEqual("destrancar_porta_dia3",
                DayProgressionRules.NextDay3Objective(true, false, false, false, false, false, false));

            // Canonical clue equivalence
            Assert.AreEqual("calendario_folha_anterior_opc",
                DayProgressionRules.CanonicalClueId("calendario_d3_opc"));
            Assert.AreEqual("calendario_folha_anterior_opc",
                DayProgressionRules.CanonicalClueId("calendario_folha_anterior_opc"));
            Assert.AreEqual("agenda_rasgada_opc",
                DayProgressionRules.CanonicalClueId("agenda_rasgada_opc"));
        }


        [Test, Category("B0_04")]
        public void B0_04_DaughtersRoomVisitCharacterizationInvariants()
        {
            // Outside bounds does not advance InsideSeconds or trigger slam
            var visit = new DaughtersRoomVisit();
            Assert.IsFalse(visit.ShouldSlam(2.50f, 3.00f, 5.0f));
            Assert.IsFalse(visit.IsInside);
            Assert.AreEqual(0f, visit.InsideSeconds, 0.0001f);

            // Depth trigger X >= 4.45m for 0.20s; leaving resets deepSeconds while preserving InsideSeconds
            Assert.IsFalse(visit.ShouldSlam(4.50f, 3.00f, 0.15f));
            Assert.IsTrue(visit.IsInside);
            Assert.AreEqual(0.15f, visit.InsideSeconds, 0.0001f);

            // Step outside room (resets deepSeconds) then step back deep for 0.15s (< 0.20s required)
            Assert.IsFalse(visit.ShouldSlam(2.60f, 3.00f, 1.0f));
            Assert.IsFalse(visit.IsInside);
            Assert.AreEqual(0.15f, visit.InsideSeconds, 0.0001f);
            Assert.IsFalse(visit.ShouldSlam(4.50f, 3.00f, 0.15f));
            Assert.IsTrue(visit.ShouldSlam(4.50f, 3.00f, 0.06f));

            // 18s fallback timer inside room (deltaTime == 0f does not advance)
            var fallbackVisit = new DaughtersRoomVisit();
            Assert.IsFalse(fallbackVisit.ShouldSlam(3.20f, 3.00f, 0f));
            Assert.IsTrue(fallbackVisit.IsInside);
            Assert.AreEqual(0f, fallbackVisit.InsideSeconds, 0.0001f);
            Assert.IsFalse(fallbackVisit.ShouldSlam(3.20f, 3.00f, 17.90f));
            Assert.IsTrue(fallbackVisit.ShouldSlam(3.20f, 3.00f, 0.15f));

            // Optional wall drawing must NOT trigger propDelay or MusicBoxPlayed
            var optionalVisit = new DaughtersRoomVisit();
            optionalVisit.Inspect("desenho_parede_2");
            Assert.IsFalse(optionalVisit.HasInspectedProp);
            Assert.IsFalse(optionalVisit.MusicBoxPlayed);
            Assert.IsFalse(optionalVisit.ShouldSlam(3.20f, 3.00f, 5.0f));

            // Bed delay (1.15s)
            var bedVisit = new DaughtersRoomVisit();
            bedVisit.Inspect("qf_cama_filha_1");
            Assert.IsTrue(bedVisit.HasInspectedProp);
            Assert.IsFalse(bedVisit.MusicBoxPlayed);
            Assert.IsFalse(bedVisit.ShouldSlam(3.20f, 3.00f, 1.10f));
            Assert.IsTrue(bedVisit.ShouldSlam(3.20f, 3.00f, 0.06f));

            var bed2Visit = new DaughtersRoomVisit();
            bed2Visit.Inspect("qf_cama_filha_2");
            Assert.IsFalse(bed2Visit.ShouldSlam(3.20f, 3.00f, 1.10f));
            Assert.IsTrue(bed2Visit.ShouldSlam(3.20f, 3.00f, 0.06f));

            // Doll delay (0.95s)
            var dollVisit = new DaughtersRoomVisit();
            dollVisit.Inspect("qf_boneca_mesa");
            Assert.IsFalse(dollVisit.ShouldSlam(3.20f, 3.00f, 0.90f));
            Assert.IsTrue(dollVisit.ShouldSlam(3.20f, 3.00f, 0.06f));

            // Music box delay (2.35s) sets MusicBoxPlayed and Math.Min shortens if doll inspected next
            var musicVisit = new DaughtersRoomVisit();
            musicVisit.Inspect("qf_caixinha_musica");
            Assert.IsTrue(musicVisit.MusicBoxPlayed);
            Assert.IsFalse(musicVisit.ShouldSlam(3.20f, 3.00f, 2.30f));
            Assert.IsTrue(musicVisit.ShouldSlam(3.20f, 3.00f, 0.06f));

            var resetAndMinVisit = new DaughtersRoomVisit();
            resetAndMinVisit.Inspect("qf_caixinha_musica");
            resetAndMinVisit.Inspect("qf_boneca_mesa");
            Assert.IsTrue(resetAndMinVisit.MusicBoxPlayed);
            Assert.IsFalse(resetAndMinVisit.ShouldSlam(3.20f, 3.00f, 0.90f));
            Assert.IsTrue(resetAndMinVisit.ShouldSlam(3.20f, 3.00f, 0.06f));
        }


        [Test, Category("B1_04")]
        public void B1_04_HorrorRoomGuardsAudioAwakeParityAndPauseNarrativeContracts()
        {
            string projectRoot = Canal420GreyboxBuilder.ResolveProjectRootPath();
            string scriptsRoot = Canal420AssetPaths.ResolveProjectPath(projectRoot, Canal420AssetPaths.ScriptsFolder);

            // 1. GAMEPLAY-001: Room boundaries cleanly separate Banheiro and Casal around X = -3.44
            Assert.AreEqual("Banheiro", DayManager.InteriorRoom(new Vector3(-3.65f, 0.02f, 5.40f)),
                "Bathroom coordinate (-3.65, 5.40) must resolve to Banheiro.");
            Assert.AreEqual("Casal", DayManager.InteriorRoom(new Vector3(-2.50f, 0.02f, 5.40f)),
                "Master bedroom coordinate (-2.50, 5.40) must resolve to Casal.");

            string horrorDirSrc = File.ReadAllText(Path.Combine(scriptsRoot, "Events/PsychologicalHorrorDirector.cs"));
            StringAssert.Contains("DayManager.InteriorRoom(p) == \"Banheiro\"", horrorDirSrc, "Beat C must guard on Banheiro.");
            StringAssert.Contains("DayManager.InteriorRoom(p) == \"Casal\"", horrorDirSrc, "Beat D must guard on Casal.");

            // 2. BUILD-007: Canal420AudioManager.Awake must not silently call AutoAssignImportedClips in Editor
            string audioMgrSrc = File.ReadAllText(Path.Combine(scriptsRoot, "Audio/Canal420AudioManager.cs"));
            int awakeIdx = audioMgrSrc.IndexOf("private void Awake()", StringComparison.Ordinal);
            Assert.GreaterOrEqual(awakeIdx, 0, "Canal420AudioManager.Awake not found.");
            int awakeEndIdx = audioMgrSrc.IndexOf("private void InitializeBusStates()", awakeIdx, StringComparison.Ordinal);
            Assert.Greater(awakeEndIdx, awakeIdx, "InitializeBusStates marker not found.");
            string awakeBody = audioMgrSrc.Substring(awakeIdx, awakeEndIdx - awakeIdx);
            Assert.IsFalse(awakeBody.Contains("AutoAssignImportedClips"),
                "Canal420AudioManager.Awake must not call AutoAssignImportedClips (BUILD-007).");

            Canal420AudioManager audioMgr = Object.FindAnyObjectByType<Canal420AudioManager>();
            Assert.IsNotNull(audioMgr, "Canal420AudioManager missing from SampleScene.");
            SerializedObject audioSo = new SerializedObject(audioMgr);
            string[] reqAmbience =
            {
                "customRoomTone", "customTVNormal", "customTV420", "customTVBleed",
                "customRainWindow", "customFridgeHum", "customBallastBuzz", "customDay4Bed"
            };
            foreach (string f in reqAmbience)
            {
                Assert.IsNotNull(audioSo.FindProperty(f)?.objectReferenceValue,
                    $"Serialized ambience clip '{f}' must be wired in SampleScene (BUILD-007).");
            }

            // 3. GAMEPLAY-004 / GAMEPLAY-005 / GAMEPLAY-008 source-level runtime safety contracts
            string dayMgrSrc = File.ReadAllText(Path.Combine(scriptsRoot, "Core/DayManager.cs"));
            Assert.IsFalse(dayMgrSrc.Contains("NarrativeTime.Wait(1.35f)"),
                "PlayEastCorridorBeckonCueRoutine must not fire at 1.35s during 6.2s cassette playback.");
            StringAssert.Contains("NarrativeTime.Wait(6.35f)", dayMgrSrc,
                "PlayEastCorridorBeckonCueRoutine must wait past 6.2s cassette duration.");
            StringAssert.Contains("tvController.SetVcrStaticTearVisual(true)", dayMgrSrc,
                "VCR tear glow must route through TVController.SetVcrStaticTearVisual.");

            string frameSrc = File.ReadAllText(Path.Combine(scriptsRoot, "Puzzles/FallingPictureFrame.cs"));
            Assert.IsFalse(frameSrc.Contains("new WaitForSeconds(0.62f)"),
                "FallingPictureFrame delayed thud must use NarrativeTime.Wait.");

            string safeSrc = File.ReadAllText(Path.Combine(scriptsRoot, "Puzzles/SafeBoxPuzzle.cs"));
            Assert.IsFalse(safeSrc.Contains("restoreControls && isUnlocked && validateCoroutine != null"),
                "Dead CloseKeypad branch must be removed (GAMEPLAY-008).");

            string halluSrc = File.ReadAllText(Path.Combine(scriptsRoot, "Events/HallucinationTrigger.cs"));
            StringAssert.Contains("RestoreScriptedCameraLock()", halluSrc,
                "HallucinationTrigger must restore scripted camera lock in finally and OnDisable (GAMEPLAY-005).");
        }

    }
}
