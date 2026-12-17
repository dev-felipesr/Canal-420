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
using UnityEngine.TestTools;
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
    public class GeometryAnchorTests : Canal420EditModeTestBase
    {
        [Test, Category("ReadOnly")]
        public void TwoSidedWallsAndNonOccludingLampShades()
        {
            GameObject casa = GameObject.Find("Casa_Base");
            GameObject qFilhas = FindInactiveRoot("Quarto_Filhas");
            Assert.IsNotNull(casa);
            Assert.IsNotNull(qFilhas);

            int twoSidedChecked = 0;
            int shadesChecked = 0;
            foreach (Transform root in new[] { casa.transform, qFilhas.transform })
            {
                MeshRenderer[] renderers = root.GetComponentsInChildren<MeshRenderer>(true);
                for (int i = 0; i < renderers.Length; i++)
                {
                    MeshRenderer mr = renderers[i];
                    string n = mr.gameObject.name;
                    if (n.StartsWith("Parede_") ||
                        n.StartsWith("Batente_Janela_") ||
                        IsShadowBoxEnclosureName(n) ||
                        n == "Teto_Residencia" ||
                        n == "Base1" ||
                        n.StartsWith("Piso_") ||
                        n == "Folha_Porta" ||
                        n == "Porta_Rua_Folha" ||
                        n == "Porta_Entrada_Frente")
                    {
                        Assert.AreEqual(ShadowCastingMode.TwoSided, mr.shadowCastingMode, $"Structural surface {n} must cast TwoSided shadows to prevent wall light leaks.");
                        twoSidedChecked++;
                    }
                    else if (n == "Plafon_Teto" || n == "Plafon_Teto_Apagado" ||
                             n == "Cupula_Fosca" || n == "Cupula_Fosca_Apagada" || n == "Bulbo_Interno" ||
                             n == "Abajur_Margaret_Cupula" || n == "Abajur_Margaret_Cupula_Apagada" || n == "Bulbo_Abajur_Aceso" ||
                             n == "Cupula_Tecido" || n == "Cupula_Tecido_Apagada" || n == "Bulbo_Coluna_Aceso" ||
                             n == "Luminaria_Cupula" || n == "Luminaria_Cupula_Apagada" || n == "Luminaria_Vidro_Verde" || n == "Luminaria_Vidro_Apagado" ||
                             n == "Arandela_Acima_Espelho" || n == "Arandela_Acima_Espelho_Apagada" || n == "Tubo_Arandela_Aceso")
                    {
                        Assert.AreEqual(ShadowCastingMode.Off, mr.shadowCastingMode, $"Lamp shade/globe {n} must have ShadowCastingMode.Off so bulb inside does not self-occlude.");
                        shadesChecked++;
                    }
                }
            }

            Assert.GreaterOrEqual(twoSidedChecked, 25, "Expected >= 25 structural surfaces casting TwoSided shadows.");
            Assert.GreaterOrEqual(shadesChecked, 40, "Expected >= 40 ON/OFF lamp shade, bulb & diffuser meshes with shadows disabled.");
        }


        [Test, Category("ReadOnly")]
        public void GeometryAnchorsAndDoorsRemainUntouched()
        {
            AssertWorldPosApprox("Teto_Residencia", new Vector3(-0.10f, 2.81f, 0.10f));
            AssertWorldPosApprox("Base1", new Vector3(1.82f, -0.07f, -2.77f));
            AssertWorldPosApprox("TV_Sala", new Vector3(-0.84f, 0.56f, -5.45f));
            AssertWorldPosApprox("Mesa_Escritorio", new Vector3(5.72f, 0f, -2.55f));
            AssertWorldPosApprox("Criado_Mudo_Margaret", new Vector3(0.32f, 0f, 5.78f));
            AssertWorldPosApprox("Espelho_Banheiro", new Vector3(-4.02f, 1.62f, 6.018f));
            AssertWorldPosApprox("Porta_Quarto_Pivot", new Vector3(2.60f, 0f, 4.143f));
        }


        [Test, Category("ReadOnly")]
        public void Phase4VisualBugFixesAndWholeHouse3DModelOverhaul()
        {
            GameObject casa = GameObject.Find("Casa_Base");
            Assert.IsNotNull(casa, "Casa_Base not found.");

            // 1. Bug #V1 fixed: all 4 stove burner grates must lie horizontally (XZ), never vertically (XY)
            Transform stoveTr = FindChildRecursive(casa.transform, "Fogao");
            Assert.IsNotNull(stoveTr, "Fogao not found.");
            for (int ix = 0; ix < 2; ix++)
            {
                for (int iz = 0; iz < 2; iz++)
                {
                    Assert.IsNull(FindChildRecursive(stoveTr, $"Aro_Trempe_{ix}_{iz}_Sup"),
                        $"Vertical XY bar Aro_Trempe_{ix}_{iz}_Sup must not exist on horizontal stove grate.");
                    Transform barN = FindChildRecursive(stoveTr, $"Aro_Trempe_{ix}_{iz}_N");
                    Transform barO = FindChildRecursive(stoveTr, $"Aro_Trempe_{ix}_{iz}_O");
                    Assert.IsNotNull(barN, $"Horizontal stove grate bar Aro_Trempe_{ix}_{iz}_N missing.");
                    Assert.IsNotNull(barO, $"Horizontal stove grate bar Aro_Trempe_{ix}_{iz}_O missing.");
                    Bounds bN = barN.GetComponent<MeshRenderer>().bounds;
                    Assert.LessOrEqual(bN.size.y, 0.020f,
                        $"Stove grate Aro_Trempe_{ix}_{iz}_N is too tall ({bN.size.y:F3}m) — expected flat horizontal grate!");
                }
            }

            // 2. Bug #V2 fixed: Margaret's mirrored vanity tray rim on Comoda_Quarto must lie horizontally (XZ)
            Transform dresserTr = FindChildRecursive(casa.transform, "Comoda_Quarto");
            Assert.IsNotNull(dresserTr, "Comoda_Quarto not found.");
            Assert.IsNull(FindChildRecursive(dresserTr, "Borda_Bandeja_Sup"),
                "Vertical XY bar Borda_Bandeja_Sup must not exist on horizontal vanity tray.");
            Transform trayBarN = FindChildRecursive(dresserTr, "Borda_Bandeja_N");
            Transform trayBarL = FindChildRecursive(dresserTr, "Borda_Bandeja_L");
            Assert.IsNotNull(trayBarN, "Horizontal vanity tray rim Borda_Bandeja_N missing.");
            Assert.IsNotNull(trayBarL, "Horizontal vanity tray rim Borda_Bandeja_L missing.");
            Bounds trayBounds = trayBarN.GetComponent<MeshRenderer>().bounds;
            Assert.LessOrEqual(trayBounds.size.y, 0.025f,
                $"Vanity tray rim Borda_Bandeja_N must be flat horizontal (actual height {trayBounds.size.y:F3}m).");

            // 3. Bug #V3 fixed: text/prompt divergences corrected
            Transform rackInspTr = FindChildRecursive(casa.transform, "Compartimento_Rack_Interagir");
            Assert.IsNotNull(rackInspTr, "Compartimento_Rack_Interagir not found.");
            InspectableObject rackInsp = rackInspTr.GetComponent<InspectableObject>();
            Assert.IsNotNull(rackInsp, "Compartimento_Rack_Interagir must carry an InspectableObject.");
            string rackSub = rackInsp.ThoughtSubtitleRef ?? string.Empty;
            Assert.IsTrue(rackSub.Contains("fitas velhas") && !rackSub.Contains("gaveta do fundo"),
                $"Rack subtitle still references wrong drawer wording: '{rackSub}'");

            Transform wdTr = FindChildRecursive(casa.transform, "Portas_GuardaRoupa_Interagir");
            Assert.IsNotNull(wdTr, "Portas_GuardaRoupa_Interagir not found.");
            AnimatedContainerInteractable wdAnim = wdTr.GetComponent<AnimatedContainerInteractable>();
            string ajarThought = wdAnim.Day2AjarCloseThoughtRef;
            Assert.IsTrue(!string.IsNullOrWhiteSpace(ajarThought) && ajarThought.Contains("fechado") && !ajarThought.Contains("ontem...por que"),
                $"Wardrobe Day 2 ajar thought invalid: '{ajarThought}'");

            GameObject d1Root = FindInactiveRoot("Props_Dia1");
            Assert.IsNotNull(d1Root, "Props_Dia1 not found.");
            Transform battTr = FindChildRecursive(d1Root.transform, "Pilhas_Controle_D1");
            Assert.IsNotNull(battTr, "Pilhas_Controle_D1 not found.");
            string battPrompt = battTr.GetComponent<InspectableObject>().InteractionPromptRef;
            Assert.AreEqual("Pegar as pilhas", battPrompt, "Battery pickup prompt must not have trailing period.");

            // 4. Upgraded sculpted meshes wired across house and Daughters' Room
            AssertMeshAssetAssigned(casa.transform, "TV_Sala/Carcaca_TV", "Mesh_TV_Carcaca");
            AssertMeshAssetAssigned(casa.transform, "TV_Sala/Tubo_Traseiro_CRT", "Mesh_TV_TuboTraseiro");
            AssertMeshAssetAssigned(casa.transform, "Vaso_Sanitario/Vaso_CaixaAcoplada", "Mesh_Vaso_CaixaAcoplada");
            AssertMeshAssetAssigned(casa.transform, "Fogao/Pano_Forno_Frente", "Mesh_Pano_Forno");
            AssertMeshAssetAssigned(casa.transform, "Fogao/Bule_Cafe/Bule_Bico", "Mesh_Bico_Bule");
            AssertMeshAssetAssigned(casa.transform, "Armario_Remedios_Banheiro/Frasco_Interno_1/Corpo_Ambar", "Mesh_Frasco_Farmacia");

            GameObject filhasRoot = FindInactiveRoot("Quarto_Filhas");
            Assert.IsNotNull(filhasRoot, "Quarto_Filhas not found.");
            AssertMeshAssetAssigned(filhasRoot.transform, "Cama_Filha_1/Cobertor_Colorido", "Mesh_Coberta_Infantil");
            AssertMeshAssetAssigned(filhasRoot.transform, "Cama_Filha_2/Cobertor_Colorido", "Mesh_Coberta_Infantil");
            Assert.IsNotNull(FindChildRecursive(filhasRoot.transform, "Caixinha_Musica_Infantil"), "Music box missing on Comoda_Infantil.");
            Assert.IsNotNull(FindChildRecursive(filhasRoot.transform, "Pe_Comoda_Inf_0_0"), "Feet missing on Comoda_Infantil.");

            string[] childChairs = { "Cadeira_Infantil_1", "Cadeira_Infantil_2" };
            foreach (string chairName in childChairs)
            {
                Transform chTr = FindChildRecursive(filhasRoot.transform, chairName);
                Assert.IsNotNull(chTr, $"Upgraded child chair '{chairName}' missing in Quarto_Filhas.");
                MeshRenderer[] mrs = chTr.GetComponentsInChildren<MeshRenderer>(true);
                float minY = float.MaxValue;
                foreach (MeshRenderer mr in mrs)
                {
                    if (mr == null) continue;
                    MeshFilter mf = mr.GetComponent<MeshFilter>();
                    if (mf != null && mf.sharedMesh != null)
                    {
                        Matrix4x4 m = mr.transform.localToWorldMatrix;
                        Vector3[] vs = mf.sharedMesh.vertices;
                        for (int i = 0; i < vs.Length; i++)
                        {
                            float wy = m.MultiplyPoint3x4(vs[i]).y;
                            if (wy < minY) minY = wy;
                        }
                    }
                }
                Assert.LessOrEqual(Mathf.Abs(minY), 0.005f,
                    $"Child chair '{chairName}' must be grounded at Y=0.000m (actual min.y={minY:F4}m).");
            }

            // 5. Room 1 (Master Bedroom v50) & Shared Systems (Doors, Ceiling Plafons, Storytelling Props)
            AssertMeshAssetAssigned(casa.transform, "Porta_Quarto_Cian_Pivot/Detalhes_Folha_Porta/Alavanca_Pivo_A/Alavanca_Macaneta_A", "Mesh_Alavanca_Porta_A");
            AssertMeshAssetAssigned(casa.transform, "Luz_Quarto_Cian/Estado_Ligado/Cupula_Fosca", "Mesh_Cupula_Plafon_Opalina");
            AssertMeshAssetAssigned(casa.transform, "Cama_Casal_Cian/Travesseiro_Intocado_Margaret (1)", "Mesh_Travesseiro_Macio");
            AssertMeshAssetAssigned(casa.transform, "Cama_Casal_Cian/Travesseiro_Intocado_Margaret", "Mesh_Travesseiro_Macio");
            var home = casa.transform.Find(Canal420GreyboxBuilder.VersionMarkerName);
            Assert.IsNotNull(home);
            Assert.IsNotNull(home.Find("Estante_Sala/Porta_Retrato_Criado_Margaret (1)/Quadro_Inclinado/Foto_PortaRetrato"));
            Assert.IsNotNull(home.Find("Criado_Mudo_Margaret/Brinco_Perola_Margaret (1)/Cylinder"));
            foreach (string removed in new[] { "Bloco_Notas_Escritorio", "Casaco_Entrada_Grp", "Tampa_Olho_Magico",
                         "Listra_Central", "Barra_Reforco_Base_A", "Miojo_Fio_1", "Pano_Topo_Geladeira", "Rotulo_Lata_Cafe" })
                Assert.IsNull(FindChildRecursive(casa.transform, removed), removed);
            foreach (string panel in new[] { "Espelho_Porta", "Fundo_Escuro_Aereo_2" })
                Assert.AreEqual("M_Vidro_Espelhado_Armarios", FindChildRecursive(home, panel).GetComponent<MeshRenderer>().sharedMaterial.name);
            foreach (string door in new[] { "Sul_Esq", "Sul_Dir", "Norte_Sul", "Norte" })
            {
                var leaf = FindChildRecursive(home.Find("Guarda_Roupa_Cian"), "Porta_" + door + "_Pivot");
                for (int i = 0; i < 3; i++)
                {
                    var hinge = leaf.Find($"Dobradica_{door}_{i}");
                    Assert.IsNotNull(hinge);
                    Assert.Less(Mathf.Abs(hinge.localPosition.z), 0.004f);
                }
            }
            AssertMeshAssetAssigned(casa.transform, "Cama_Casal_Cian/Manta_Peseira_Casal", "Mesh_Manta_Peseira_Cama");

            Assert.IsNull(FindChildRecursive(casa.transform, "Espelho_Penteadeira_Comoda"), "Espelho_Penteadeira_Comoda was removed (wall above Comoda_Quarto stays clean).");
            Assert.IsNull(FindChildRecursive(casa.transform, "Quadro_Parede_Leste_Quarto"), "Quadro_Parede_Leste_Quarto was removed (east wall stays clean).");
            Assert.IsNull(FindChildRecursive(casa.transform, "Lixeira_Quarto"), "Lixeira_Quarto was removed.");
            Assert.IsNull(FindChildRecursive(casa.transform, "Caixa_Guardada_1"), "Caixa_Guardada_1 was removed.");
            Assert.IsNull(FindChildRecursive(casa.transform, "Caixa_Topo_GuardaRoupa"), "Caixa_Topo_GuardaRoupa was removed.");
            Assert.IsNull(FindChildRecursive(casa.transform, "Lote_Casal_M_Folder_Kraft_On_1"), "Bedroom kraft batch must no longer be generated.");

            Assert.IsNull(FindChildRecursive(casa.transform, "Cesto_Roupas_Quarto"), "Cesto_Roupas_Quarto was removed.");
            Assert.IsNull(FindChildRecursive(casa.transform, "Quadro_Virado_Quarto"), "Quadro_Virado_Quarto was removed.");
            Assert.IsNotNull(FindChildRecursive(casa.transform, "Chinelo_Margaret_Esq"), "Chinelo_Margaret_Esq missing on east side of bed.");
            Assert.IsNotNull(FindChildRecursive(casa.transform, "Porta_Retrato_Criado_Margaret"), "Porta_Retrato_Criado_Margaret missing on Margaret's nightstand.");

            string[] bedroomFloorProps = { "Cadeira_Valet_Quarto" };
            foreach (string propName in bedroomFloorProps)
            {
                Transform propTr = FindChildRecursive(casa.transform, propName);
                Assert.IsNotNull(propTr, $"Bedroom v50 floor prop '{propName}' missing.");
                MeshRenderer[] mrs = propTr.GetComponentsInChildren<MeshRenderer>(true);
                float minY = float.MaxValue;
                foreach (MeshRenderer mr in mrs)
                {
                    if (mr == null) continue;
                    MeshFilter mf = mr.GetComponent<MeshFilter>();
                    if (mf != null && mf.sharedMesh != null)
                    {
                        Matrix4x4 m = mr.transform.localToWorldMatrix;
                        Vector3[] vs = mf.sharedMesh.vertices;
                        for (int i = 0; i < vs.Length; i++)
                        {
                            float wy = m.MultiplyPoint3x4(vs[i]).y;
                            if (wy < minY) minY = wy;
                        }
                    }
                }
                Assert.LessOrEqual(Mathf.Abs(minY), 0.005f,
                    $"Bedroom prop '{propName}' must be grounded at Y=0.000m (actual min.y={minY:F4}m).");
            }

            // 6. Room 3 (Corridor & East Wing v51) & Shared Systems (SH-11 Framed Pictures, SH-12 Mail Bundles, SH-13 Brass Keys)
            AssertMeshAssetAssigned(casa.transform, "Gravura_Baia/Moldura_Externa_Perfil", "Mesh_Moldura_Quadro_L_100");
            AssertMeshAssetAssigned(casa.transform, "Gravura_Porto/Moldura_Externa_Perfil", "Mesh_Moldura_Quadro_L_100");
            AssertMeshAssetAssigned(casa.transform, "Contas_Debaixo_Porta/Envelope_Grp_1/Envelope_1", "Mesh_Envelope_90s");
            AssertMeshAssetAssigned(casa.transform, "Painel_Rua_Sup", "Mesh_Painel_Rua_Sup");
            AssertMeshAssetAssigned(casa.transform, "Corrente_Elo_0", "Mesh_Elo_Corrente_Porta");
            AssertMeshAssetAssigned(casa.transform, "Corrente_Elo_11", "Mesh_Elo_Corrente_Porta");
            AssertMeshAssetAssigned(casa.transform, "Capacho_Entrada/Moldura_Capacho", "Mesh_Moldura_Capacho_Entrada");
            AssertMeshAssetAssigned(casa.transform, "Cabideiro_Entrada/Haste", "Mesh_Coluna_Cabideiro_90s");

            Transform gateKeyTr = FindChildRecursive(casa.transform, "Chaveiro_Portao");
            Assert.IsNotNull(gateKeyTr, "Chaveiro_Portao missing.");
            float gateKeyMinLocalY = float.MaxValue;
            Matrix4x4 gateKeyToLocal = gateKeyTr.worldToLocalMatrix;
            foreach (MeshFilter mf in gateKeyTr.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf == null || mf.sharedMesh == null) continue;
                Matrix4x4 m = gateKeyToLocal * mf.transform.localToWorldMatrix;
                Vector3[] vs = mf.sharedMesh.vertices;
                for (int i = 0; i < vs.Length; i++)
                {
                    float ly = m.MultiplyPoint3x4(vs[i]).y;
                    if (ly < gateKeyMinLocalY) gateKeyMinLocalY = ly;
                }
            }
            Assert.GreaterOrEqual(gateKeyMinLocalY, -0.0001f,
                $"SH-13 key geometry must never sink below local Y=0 (Chaveiro_Portao minLocalY={gateKeyMinLocalY:F5}m).");

            Transform runnerTr = FindChildRecursive(casa.transform, "Passadeira_Corredor");
            Assert.IsNotNull(runnerTr, "Passadeira_Corredor missing.");
            float runnerMaxX = float.MinValue;
            foreach (MeshFilter mf in runnerTr.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf == null || mf.sharedMesh == null) continue;
                Matrix4x4 m = mf.transform.localToWorldMatrix;
                Vector3[] vs = mf.sharedMesh.vertices;
                for (int i = 0; i < vs.Length; i++)
                {
                    float wx = m.MultiplyPoint3x4(vs[i]).x;
                    if (wx > runnerMaxX) runnerMaxX = wx;
                }
            }
            Assert.LessOrEqual(runnerMaxX, 2.05f,
                $"Passadeira_Corredor east fringe ({runnerMaxX:F3}m) must stay <= 2.05m (>= 13cm clear of Day 3 plaster shards).");

            GameObject d2RootForV51 = FindInactiveRoot("Props_Dia2");
            Assert.IsNotNull(d2RootForV51, "Props_Dia2 not found.");
            Transform d2Norm1 = FindChildRecursive(d2RootForV51.transform, "Quadro_Normal_1");
            Transform d2Norm2 = FindChildRecursive(d2RootForV51.transform, "Quadro_Normal_2");
            Assert.IsNotNull(d2Norm1, "Quadro_Normal_1 missing.");
            Assert.IsNotNull(d2Norm2, "Quadro_Normal_2 missing.");
            Assert.IsNull(d2Norm1.Find("Prego_Suspensao"), "Quadro_Normal_1 must not duplicate persistent wall nail Prego_Parede_Familia_1_D2.");
            Assert.IsNull(d2Norm2.Find("Prego_Suspensao"), "Quadro_Normal_2 must not duplicate persistent wall nail Prego_Parede_Familia_2_D2.");

            GameObject d3RootForV51 = FindInactiveRoot("Props_Dia3");
            Assert.IsNotNull(d3RootForV51, "Props_Dia3 not found.");
            AssertMeshAssetAssigned(d3RootForV51.transform, "Quadro_Margaret_Parede/Moldura_Externa_Perfil", "Mesh_Moldura_Quadro_P_125");
            AssertMeshAssetAssigned(d3RootForV51.transform, "Cofre_Parede_1009/Moldura_Cofre_Externa", "Mesh_Moldura_Cofre_1009");
            AssertMeshAssetAssigned(d3RootForV51.transform, "Cofre_Parede_1009/Porta_Cofre_Pivot/Tecla_Cofre_0_0", "Mesh_Tecla_Cofre_90s");
            AssertMeshAssetAssigned(d3RootForV51.transform, "Cofre_Parede_1009/Chave_Latao_PortaFilhas/Chave_Latao_Detalhada/Ponta_Chave", "Mesh_Ponta_Chave");
            AssertMeshAssetAssigned(d3RootForV51.transform, "Lascas_Gesso_Quadro_1", "Mesh_Lasca_Gesso_1");
            AssertMeshAssetAssigned(d3RootForV51.transform, "Lascas_Gesso_Quadro_2", "Mesh_Lasca_Gesso_2");
            Assert.IsNotNull(FindChildRecursive(d3RootForV51.transform, "Plugue_DC_Desconectado"),
                "Day 3 unplugged DC plug cue missing on Secretaria_Eletronica_D3.");

            Transform safeV51Tr = FindChildRecursive(d3RootForV51.transform, "Cofre_Parede_1009");
            Assert.IsNotNull(safeV51Tr, "Cofre_Parede_1009 missing.");
            float minSafeWorldX = float.MaxValue;
            foreach (MeshFilter mf in safeV51Tr.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf == null || mf.sharedMesh == null) continue;
                Matrix4x4 m = mf.transform.localToWorldMatrix;
                Vector3[] vs = mf.sharedMesh.vertices;
                for (int i = 0; i < vs.Length; i++)
                {
                    float wx = m.MultiplyPoint3x4(vs[i]).x;
                    if (wx < minSafeWorldX) minSafeWorldX = wx;
                }
            }
            Assert.GreaterOrEqual(minSafeWorldX, 2.519f,
                $"Cofre_Parede_1009 protrudes to X={minSafeWorldX:F4}m and must stay strictly recessed behind Quadro_Margaret_Parede (Fundo_Quadro maxX=2.5173m).");
        }


        [Test, Category("B0_01")]
        public void B0_01_AutoHookGuardsRequireOptInAndBatchModeDisarmsAutoRun()
        {
            Assert.IsFalse(Canal420GreyboxBuilder.IsAutoRebuildAllowedForState(isBatchMode: true, optInPref: false));
            Assert.IsFalse(Canal420GreyboxBuilder.IsAutoRebuildAllowedForState(isBatchMode: true, optInPref: true));
            Assert.IsFalse(Canal420GreyboxBuilder.IsAutoRebuildAllowedForState(isBatchMode: false, optInPref: false));
            Assert.IsTrue(Canal420GreyboxBuilder.IsAutoRebuildAllowedForState(isBatchMode: false, optInPref: true));

            Assert.IsFalse(Canal420LightingTests.IsDeferredAutoCheckAllowedForState(isBatchMode: true, optInPref: false));
            Assert.IsFalse(Canal420LightingTests.IsDeferredAutoCheckAllowedForState(isBatchMode: true, optInPref: true));
            Assert.IsFalse(Canal420LightingTests.IsDeferredAutoCheckAllowedForState(isBatchMode: false, optInPref: false));
            Assert.IsTrue(Canal420LightingTests.IsDeferredAutoCheckAllowedForState(isBatchMode: false, optInPref: true));

            Assert.IsFalse(EditorPrefs.GetBool(Canal420GreyboxBuilder.EnableAutoRebuildPrefKey, false),
                "Canal420_EnableAutoRebuild must default to false.");
            Assert.IsFalse(EditorPrefs.GetBool(Canal420LightingTests.EnableAutoTestsPrefKey, false),
                "Canal420_EnableAutoTests must default to false.");
        }


        [Test, Category("B0_01")]
        public void B0_01_RebuildGuardsBlockWrongSceneDirtyCancelDivergenceAndUnwritableBackup()
        {
            string projectRoot = Canal420GreyboxBuilder.ResolveProjectRootPath();
            string projectParent = Path.GetDirectoryName(projectRoot);
            Assert.IsFalse(string.IsNullOrEmpty(projectParent));
            string scratchDir = Path.Combine(projectParent, "Canal420_B0_01_UnitScratch_" + Guid.NewGuid().ToString("N").Substring(0, 8));
            Directory.CreateDirectory(scratchDir);

            try
            {
                string defaultBackupDir = Canal420GreyboxBuilder.ResolveDefaultBackupProjectDir(projectRoot);
                Assert.IsFalse(defaultBackupDir.StartsWith(Path.GetFullPath(Application.dataPath), StringComparison.OrdinalIgnoreCase),
                    "Default backup dir must be outside Assets/.");
                Assert.IsFalse(defaultBackupDir.StartsWith(Path.GetFullPath(Path.Combine(projectRoot, "Temp")), StringComparison.OrdinalIgnoreCase),
                    "Default backup dir must be outside Temp/.");
                Assert.IsFalse(defaultBackupDir.StartsWith("/tmp", StringComparison.OrdinalIgnoreCase),
                    "Default backup dir must be outside /tmp.");

                // 1. Wrong / untitled scene must abort cleanly (both MenuBuildResidenceWithOptions and direct BuildAndFixCompleteResidence)
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                LogAssert.Expect(LogType.Error, new Regex("Reconstrução bloqueada por segurança: Active scene"));
                bool wrongSceneBuilt = Canal420GreyboxBuilder.MenuBuildResidenceWithOptions(new Canal420GreyboxBuilder.RebuildGuardOptions
                {
                    interactivePrompt = false,
                    acknowledgeDivergence = true,
                    backupRootOverride = Path.Combine(scratchDir, "backups_wrong_scene"),
                    manifestPathOverride = Path.Combine(scratchDir, "manifest_wrong.json")
                });
                Assert.IsFalse(wrongSceneBuilt, "Wrong/untitled scene must block rebuild.");
                Assert.IsNull(GameObject.Find("Casa_Base"), "Untitled scene must remain untouched.");

                LogAssert.Expect(LogType.Error, new Regex("BuildAndFixCompleteResidence bloqueado por segurança: Active scene"));
                Canal420GreyboxBuilder.BuildAndFixCompleteResidence(saveScene: true, logBanner: true);
                Assert.IsNull(GameObject.Find("Casa_Base"), "Direct BuildAndFixCompleteResidence must not bypass wrong-scene guard.");

                // Reopen SampleScene.unity without modifying it on disk
                Scene sample = EditorSceneManager.OpenScene(Canal420AssetPaths.SampleScenePath, OpenSceneMode.Single);
                GameObject casa = GameObject.Find("Casa_Base");
                Assert.IsNotNull(casa);
                Assert.IsNotNull(casa.transform.Find(Canal420GreyboxBuilder.VersionMarkerName));

                // 2. Dirty state + interactive Cancel must abort with zero mutation
                EditorSceneManager.MarkSceneDirty(sample);
                LogAssert.Expect(LogType.Error, new Regex("Reconstrução bloqueada por segurança: Active scene has unsaved changes"));
                bool dirtyCancelled = Canal420GreyboxBuilder.MenuBuildResidenceWithOptions(new Canal420GreyboxBuilder.RebuildGuardOptions
                {
                    interactivePrompt = false,
                    simulateDirtyDialogConfirm = false,
                    acknowledgeDivergence = true,
                    backupRootOverride = Path.Combine(scratchDir, "backups_dirty"),
                    manifestPathOverride = Path.Combine(scratchDir, "manifest_dirty.json")
                });
                Assert.IsFalse(dirtyCancelled, "Dirty scene cancellation must block rebuild.");
                Assert.IsNotNull(GameObject.Find("Casa_Base")?.transform.Find(Canal420GreyboxBuilder.VersionMarkerName));

                // Reload clean SampleScene (isDirty == false)
                sample = EditorSceneManager.OpenScene(Canal420AssetPaths.SampleScenePath, OpenSceneMode.Single);
                Assert.IsFalse(sample.isDirty);

                // 3a. Unknown divergence (missing manifest) must block when unacknowledged
                string missingManifest = Path.Combine(scratchDir, "nonexistent_manifest.json");
                LogAssert.Expect(LogType.Error, new Regex("Reconstrução bloqueada por segurança: .*Unknown divergence"));
                bool unknownBlocked = Canal420GreyboxBuilder.MenuBuildResidenceWithOptions(new Canal420GreyboxBuilder.RebuildGuardOptions
                {
                    interactivePrompt = false,
                    acknowledgeDivergence = false,
                    simulateDivergenceDialogConfirm = false,
                    backupRootOverride = Path.Combine(scratchDir, "backups_unknown"),
                    manifestPathOverride = missingManifest
                });
                Assert.IsFalse(unknownBlocked, "Unknown divergence must block unacknowledged rebuild.");

                // 3b. Saved-but-uncaptured divergence (mismatched SampleScene.unity manifest entry) must block when unacknowledged
                string divergedManifest = Path.Combine(scratchDir, "diverged_manifest.json");
                Canal420GreyboxBuilder.WriteBuilderGenerationManifestForCurrentDiskState(projectRoot, divergedManifest);
                string rawJson = File.ReadAllText(divergedManifest);
                string patchedJson = Regex.Replace(
                    rawJson,
                    "(\"relativePath\"\\s*:\\s*\"" + Regex.Escape(Canal420AssetPaths.SampleScenePath) + "\"[\\s\\S]*?\"sha256\"\\s*:\\s*\")[0-9a-fA-F]+(\")",
                    "${1}0000000000000000000000000000000000000000000000000000000000000000${2}");
                Assert.AreNotEqual(rawJson, patchedJson, "Expected to tamper SampleScene.unity hash in test manifest.");
                File.WriteAllText(divergedManifest, patchedJson);

                LogAssert.Expect(LogType.Error, new Regex("Reconstrução bloqueada por segurança: .*" + Regex.Escape(Canal420AssetPaths.SampleScenePath)));
                bool divergedBlocked = Canal420GreyboxBuilder.MenuBuildResidenceWithOptions(new Canal420GreyboxBuilder.RebuildGuardOptions
                {
                    interactivePrompt = false,
                    acknowledgeDivergence = false,
                    simulateDivergenceDialogConfirm = false,
                    backupRootOverride = Path.Combine(scratchDir, "backups_diverged"),
                    manifestPathOverride = divergedManifest
                });
                Assert.IsFalse(divergedBlocked, "Saved-but-uncaptured divergence must block unacknowledged rebuild.");

                // 4. Backup inside volatile Temp/ or Assets/ must abort
                string validManifest = Path.Combine(scratchDir, "valid_manifest.json");
                Canal420GreyboxBuilder.WriteBuilderGenerationManifestForCurrentDiskState(projectRoot, validManifest);
                LogAssert.Expect(LogType.Error, new Regex("Reconstrução bloqueada por segurança: Failed to resolve durable backup"));
                bool volatileBackupBlocked = Canal420GreyboxBuilder.MenuBuildResidenceWithOptions(new Canal420GreyboxBuilder.RebuildGuardOptions
                {
                    interactivePrompt = false,
                    acknowledgeDivergence = false,
                    backupRootOverride = Path.Combine(projectRoot, "Temp", "bad_backup"),
                    manifestPathOverride = validManifest
                });
                Assert.IsFalse(volatileBackupBlocked, "Backup inside Temp/ must be rejected before rebuild.");

                // 5. Unwritable backup target (regular file path instead of directory) must abort with zero mutation
                string unwritableTarget = Path.Combine(scratchDir, "unwritable_file_as_dir");
                File.WriteAllText(unwritableTarget, "locked");
                LogAssert.Expect(LogType.Error, new Regex("Reconstrução bloqueada por segurança: Durable backup creation/verification failed"));
                bool unwritableBlocked = Canal420GreyboxBuilder.MenuBuildResidenceWithOptions(new Canal420GreyboxBuilder.RebuildGuardOptions
                {
                    interactivePrompt = false,
                    acknowledgeDivergence = true,
                    backupRootOverride = unwritableTarget,
                    manifestPathOverride = validManifest
                });
                Assert.IsFalse(unwritableBlocked, "Unwritable backup target must abort rebuild before destroying scene roots.");
                Assert.IsNotNull(GameObject.Find("Casa_Base")?.transform.Find(Canal420GreyboxBuilder.VersionMarkerName));
            }
            finally
            {
                EditorSceneManager.OpenScene(Canal420AssetPaths.SampleScenePath, OpenSceneMode.Single);
                if (Directory.Exists(scratchDir))
                {
                    Directory.Delete(scratchDir, recursive: true);
                }
            }
        }


        [Test, Category("B1_01")]
        public void B1_01_OrphanCleanupDuplicatesRetentionsAndAudioIntegrity()
        {
            string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            string greyboxMeshesDir = Canal420AssetPaths.ResolveProjectPath(projectRoot, Canal420AssetPaths.GreyboxMeshesFolder);
            string[] residualLotes = Directory.GetFiles(greyboxMeshesDir, "Mesh_Lote_*.asset", SearchOption.TopDirectoryOnly);
            Assert.AreEqual(0, residualLotes.Length,
                $"All legacy v51 Mesh_Lote_*.asset files must remain pruned from {Canal420AssetPaths.GreyboxMeshesFolder}/.");

            string[] deletedPaths =
            {
                Canal420AssetPaths.GreyboxMeshPath("Mesh_Casaco_Cabideiro.asset"),
                Canal420AssetPaths.GreyboxMeshPath("Mesh_Manga_Casaco_Cabideiro.asset"),
                Canal420AssetPaths.GreyboxMeshPath("Mesh_Cesto_Roupas_Corpo.asset"),
                Canal420AssetPaths.GreyboxMeshPath("Mesh_Tampa_Cesto_Roupas.asset"),
                Canal420AssetPaths.GreyboxMeshPath("Mesh_Lixeira_Quarto.asset"),
                Canal420AssetPaths.GreyboxMeshPath("Mesh_TrashPaper_3.asset"),
                Canal420AssetPaths.GreyboxMeshPath("Mesh_CrumpledNapkin.asset"),
                Canal420AssetPaths.GreyboxMeshPath("Mesh_Pano_Topo_Geladeira.asset"),
                Canal420AssetPaths.GreyboxMeshPath("Mesh_Travesseiro_Cian_Usado.asset"),
                Canal420AssetPaths.GreyboxMeshPath("Mesh_Toalha_Dobrada_C.asset"),
                Canal420AssetPaths.GreyboxMeshPath("Mesh_Puxador_Arq_Media.asset"),
                Canal420AssetPaths.GreyboxMeshPath("Mesh_Soleira_Escritorio.asset"),
                Canal420AssetPaths.GreyboxMeshPath("Mesh_Soleira_PortaTrancada.asset"),
                Canal420AssetPaths.DetailMaterialPath("M_Print_Clock_Colon.mat"),
                Canal420AssetPaths.DetailMaterialPath("M_Print_Clock_Digit_0.mat"),
                Canal420AssetPaths.DetailMaterialPath("M_Print_Clock_Digit_2.mat"),
                Canal420AssetPaths.DetailMaterialPath("M_Print_Clock_Digit_3.mat"),
                Canal420AssetPaths.DetailMaterialPath("M_Print_Clock_Digit_4.mat"),
                Canal420AssetPaths.DetailMaterialPath("M_Print_Envelope.mat"),
                Canal420AssetPaths.DetailMaterialPath("M_Print_Espelho_Envelhecido.mat"),
                Canal420AssetPaths.GreyboxMaterialPath("M_Margaret_Nightgown.mat"),
                Canal420AssetPaths.DetailTexturePath("Tex_Relogio_Colon.png"),
                Canal420AssetPaths.DetailTexturePath("Tex_Relogio_Digito_0.png"),
                Canal420AssetPaths.DetailTexturePath("Tex_Relogio_Digito_2.png"),
                Canal420AssetPaths.DetailTexturePath("Tex_Relogio_Digito_3.png"),
                Canal420AssetPaths.DetailTexturePath("Tex_Relogio_Digito_4.png"),
                Canal420AssetPaths.DetailTexturePath("Tex_Envelope_Carta.png"),
                Canal420AssetPaths.DetailTexturePath("Tex_Espelho_Envelhecido.png")
            };
            foreach (string relPath in deletedPaths)
            {
                Assert.IsFalse(File.Exists(Canal420AssetPaths.ResolveProjectPath(projectRoot, relPath)),
                    $"Pruned B1-01 asset '{relPath}' must not remain on disk.");
            }

            // Explicit PDR-P06 retentions
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<Material>(Canal420AssetPaths.GreyboxMaterialPath("M_Portrait_Normal.mat")),
                "M_Portrait_Normal.mat fallback must be retained.");
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<Texture2D>(Canal420AssetPaths.RetroSurfaceTexturePath("Tex_Retro_FabricWeave.png")),
                "Tex_Retro_FabricWeave.png must be retained per PDR-P06.");

            // Zero missing mesh/material/script references in active SampleScene
            foreach (MeshFilter mf in Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include))
            {
                Assert.IsNotNull(mf.sharedMesh, $"Missing sharedMesh on MeshFilter '{mf.gameObject.name}'.");
            }
            foreach (MeshRenderer mr in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include))
            {
                Material[] mats = mr.sharedMaterials;
                Assert.IsTrue(mats != null && mats.Length > 0, $"Empty sharedMaterials on '{mr.gameObject.name}'.");
                for (int i = 0; i < mats.Length; i++)
                    Assert.IsNotNull(mats[i], $"Null sharedMaterial[{i}] on '{mr.gameObject.name}'.");
            }

            string sceneYaml = File.ReadAllText(Canal420AssetPaths.ResolveProjectPath(projectRoot, Canal420AssetPaths.SampleScenePath));
            Assert.IsFalse(sceneYaml.Contains("m_Script: {fileID: 0}"),
                "SampleScene.unity must contain zero missing MonoBehaviour script references.");

            // Audio integrity (ADR-005): 76 clips + preloadAudioData: 1
            string audioRoot = Canal420AssetPaths.ResolveProjectPath(projectRoot, Canal420AssetPaths.AudioFolder);
            string[] audioFiles = Directory.GetFiles(audioRoot, "*.*", SearchOption.AllDirectories);
            int clipCount = 0;
            foreach (string file in audioFiles)
            {
                string ext = Path.GetExtension(file).ToLowerInvariant();
                if (ext != ".wav" && ext != ".mp3") continue;
                clipCount++;
                string metaPath = file + ".meta";
                Assert.IsTrue(File.Exists(metaPath), $"Missing .meta for audio clip '{file}'.");
                StringAssert.Contains("preloadAudioData: 1", File.ReadAllText(metaPath),
                    $"preloadAudioData: 1 missing on '{metaPath}'.");
            }
            Assert.AreEqual(76, clipCount, $"Expected exactly 76 audio clips under {Canal420AssetPaths.AudioFolder}/.");
        }


        [Test, Category("B1_02")]
        public void B1_02_AllAssetPathsCentralizedAndResolveCleanly()
        {
            string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            string scriptsRoot = Canal420AssetPaths.ResolveProjectPath(projectRoot, Canal420AssetPaths.ScriptsFolder);
            Assert.IsTrue(Directory.Exists(scriptsRoot), "Scripts folder must exist.");

            var rawAssetsLiteralRegex = new Regex("\"" + Regex.Escape(Canal420AssetPaths.AssetsPrefix), RegexOptions.Compiled);
            var violations = new List<string>();
            foreach (string csFile in Directory.GetFiles(scriptsRoot, "*.cs", SearchOption.AllDirectories))
            {
                if (string.Equals(Path.GetFileName(csFile), "Canal420AssetPaths.cs", StringComparison.Ordinal))
                    continue;

                string[] lines = File.ReadAllLines(csFile);
                for (int i = 0; i < lines.Length; i++)
                {
                    string code = lines[i].Split(new[] { "//" }, StringSplitOptions.None)[0];
                    if (rawAssetsLiteralRegex.IsMatch(code))
                        violations.Add($"{Path.GetFileName(csFile)}:{i + 1}: {lines[i].Trim()}");
                }
            }

            Assert.AreEqual(0, violations.Count,
                "All asset path literals must be centralized in Canal420AssetPaths.cs:\n" + string.Join("\n", violations));

            // Runtime + Editor path resolution checks
            Assert.IsTrue(File.Exists(Canal420AssetPaths.ResolveProjectPath(projectRoot, Canal420AssetPaths.SampleScenePath)));
            Assert.IsTrue(File.Exists(Canal420AssetPaths.ResolveProjectPath(projectRoot, Canal420AssetPaths.KenomaAssetPath)));
            Assert.IsNotNull(Resources.Load<Texture2D>(Canal420AssetPaths.KenomaResourcePath),
                "Resources.Load via Canal420AssetPaths.KenomaResourcePath must resolve KENOMA texture.");

            string[] requiredAssets =
            {
                Canal420AssetPaths.PcRenderPipelineAssetPath,
                Canal420AssetPaths.PcRendererDataAssetPath,
                Canal420AssetPaths.SampleSceneProfileAssetPath,
                Canal420AssetPaths.DefaultVolumeProfileAssetPath,
                Canal420AssetPaths.LowPolyDirtyLitShaderPath,
                Canal420AssetPaths.CrtPhosphorDisplayShaderPath,
                Canal420AssetPaths.RainyWindowGlassShaderPath,
                Canal420AssetPaths.NightWindowBackdropShaderPath,
                Canal420AssetPaths.VolumetricLightConeShaderPath,
                Canal420AssetPaths.PlanarMirrorShaderPath,
                Canal420AssetPaths.CharacterAnimatorControllerPath,
                Canal420AssetPaths.RainWindowLoopAudioPath,
                Canal420AssetPaths.FridgeHumLoopAudioPath,
                Canal420AssetPaths.BallastBuzzLoopAudioPath
            };
            foreach (string assetPath in requiredAssets)
            {
                Assert.IsNotNull(AssetDatabase.LoadMainAssetAtPath(assetPath),
                    $"Canal420AssetPaths entry failed AssetDatabase load: {assetPath}");
            }

            string[] requiredFolders =
            {
                Canal420AssetPaths.GreyboxMaterialsFolder,
                Canal420AssetPaths.DetailMaterialsFolder,
                Canal420AssetPaths.GreyboxMeshesFolder,
                Canal420AssetPaths.GeneratedTexturesFolder,
                Canal420AssetPaths.DetailTexturesFolder,
                Canal420AssetPaths.RetroSurfaceTexturesFolder,
                Canal420AssetPaths.CharacterTexturesFolder,
                Canal420AssetPaths.CharacterModelsFolder,
                Canal420AssetPaths.CharacterAnimationsFolder,
                Canal420AssetPaths.AudioFolder
            };
            foreach (string folder in requiredFolders)
            {
                Assert.IsTrue(AssetDatabase.IsValidFolder(folder),
                    $"Canal420AssetPaths folder missing: {folder}");
            }
        }


        [Test, Category("B1_05")]
        public void B1_05_SemanticLayersCollisionMatrixTimeManagerDoorAngleAndColliderHygiene()
        {
            // 1. TagManager semantic layers + preserved 30/31
            int playerLayer = LayerMask.NameToLayer("Player");
            int proxyLayer = LayerMask.NameToLayer("InteractableProxy");
            int occluderLayer = LayerMask.NameToLayer("AcousticOccluder");
            int volumetricLayer = LayerMask.NameToLayer("VolumetricFX");
            int previewLayer = LayerMask.NameToLayer("InventoryPreview3D");

            Assert.AreEqual(6, playerLayer, "Layer 6 must be 'Player'.");
            Assert.AreEqual(7, proxyLayer, "Layer 7 must be 'InteractableProxy'.");
            Assert.AreEqual(8, occluderLayer, "Layer 8 must be 'AcousticOccluder'.");
            Assert.AreEqual(30, volumetricLayer, "Layer 30 must remain 'VolumetricFX'.");
            Assert.AreEqual(31, previewLayer, "Layer 31 must remain 'InventoryPreview3D'.");

            // 2. DynamicsManager collision matrix & QueriesHitTriggers = false
            Assert.IsFalse(Physics.queriesHitTriggers, "Physics.queriesHitTriggers must be false (PHYSICS-007).");
            Assert.IsTrue(Physics.GetIgnoreLayerCollision(playerLayer, proxyLayer),
                "Player <-> InteractableProxy collision must be disabled (PHYSICS-005/007).");
            Assert.IsFalse(Physics.GetIgnoreLayerCollision(playerLayer, occluderLayer),
                "Player <-> AcousticOccluder collision must remain enabled.");
            Assert.IsFalse(Physics.GetIgnoreLayerCollision(playerLayer, 0),
                "Player <-> Default collision must remain enabled.");

            for (int l = 0; l < 32; l++)
            {
                Assert.IsTrue(Physics.GetIgnoreLayerCollision(volumetricLayer, l),
                    $"VolumetricFX (30) must ignore collisions with layer {l}.");
                Assert.IsTrue(Physics.GetIgnoreLayerCollision(previewLayer, l),
                    $"InventoryPreview3D (31) must ignore collisions with layer {l}.");
            }

            // 3. TimeManager Maximum Allowed Timestep <= 0.10
            Assert.LessOrEqual(Time.maximumDeltaTime, 0.1001f,
                "Time.maximumDeltaTime must be <= 0.10s (PHYSICS-008).");

            // 4. Player layer + InteractionSystem assistSphereRadius & mask
            GameObject playerGo = GameObject.Find("Player");
            Assert.IsNotNull(playerGo, "Player root missing.");
            Assert.AreEqual(playerLayer, playerGo.layer, "Player must live on 'Player' layer.");

            InteractionSystem interaction = playerGo.GetComponent<InteractionSystem>();
            Assert.IsNotNull(interaction, "InteractionSystem missing on Player.");
            SerializedObject intSo = new SerializedObject(interaction);
            Assert.AreEqual(0.15f, intSo.FindProperty("assistSphereRadius").floatValue, 0.001f,
                "assistSphereRadius must be tuned to 0.15m (PHYSICS-004).");
            int intMask = intSo.FindProperty("interactableLayers").intValue;
            Assert.AreEqual(0, intMask & (1 << playerLayer), "interactableLayers must exclude Player.");
            Assert.AreEqual(0, intMask & (1 << 2), "interactableLayers must exclude Ignore Raycast.");
            Assert.AreEqual(0, intMask & (1 << volumetricLayer), "interactableLayers must exclude VolumetricFX.");
            Assert.AreEqual(0, intMask & (1 << previewLayer), "interactableLayers must exclude InventoryPreview3D.");
            Assert.AreNotEqual(0, intMask & (1 << proxyLayer), "interactableLayers must include InteractableProxy.");
            Assert.AreNotEqual(0, intMask & (1 << occluderLayer), "interactableLayers must include AcousticOccluder.");

            // 5. Collider & Door Angle hygiene (PHYSICS-002, PHYSICS-003)
            CapsuleCollider[] capsules = Object.FindObjectsByType<CapsuleCollider>(FindObjectsInactive.Include);
            Assert.AreEqual(0, capsules.Length, "Zero stray CapsuleColliders permitted in SampleScene (PHYSICS-002).");

            GameObject binGo = GameObject.Find("Lixeira_Cozinha");
            Assert.IsNotNull(binGo, "Lixeira_Cozinha missing.");
            BoxCollider binCol = binGo.GetComponent<BoxCollider>();
            Assert.IsNotNull(binCol, "Lixeira_Cozinha must carry BoxCollider on unit-scaled parent (PHYSICS-002).");
            Assert.GreaterOrEqual(binCol.size.x, 0.24f);
            Assert.GreaterOrEqual(binCol.size.y, 0.36f);
            Assert.GreaterOrEqual(binCol.size.z, 0.24f);
            Transform binBody = binGo.transform.Find("Corpo_Lixeira_Cozinha");
            Assert.IsNotNull(binBody);
            Assert.IsNull(binBody.GetComponent<BoxCollider>(), "Scaled Corpo_Lixeira_Cozinha must not carry BoxCollider.");

            GameObject lockedDoorGo = GameObject.Find("Porta_Quarto_Pivot");
            Assert.IsNotNull(lockedDoorGo, "Porta_Quarto_Pivot missing.");
            DoorInteractable lockedDoor = lockedDoorGo.GetComponent<DoorInteractable>();
            Assert.IsNotNull(lockedDoor);
            Assert.AreEqual(86f, lockedDoor.DefaultOpenAngle, 0.01f,
                "Porta_Quarto_Pivot openAngle must be clamped to 86 deg (PHYSICS-003).");
        }



        [Test, Category("B2_03")]
        public void B2_03_AssemblyDefinitionsInternalsVisibleToAndLowReflectionSeams()
        {
            string projectRoot = Canal420GreyboxBuilder.ResolveProjectRootPath();

            // 1. All 4 .asmdef files exist with valid assembly names & zero circular references
            (string Path, string Name)[] expectedAsmdefs =
            {
                (Canal420AssetPaths.ScriptsFolder + "/Canal420.Runtime.asmdef", "Canal420.Runtime"),
                (Canal420AssetPaths.ScriptsFolder + "/Editor/Canal420.Editor.asmdef", "Canal420.Editor"),
                (Canal420AssetPaths.TestsEditModeFolder + "/Canal420.Tests.EditMode.asmdef", "Canal420.Tests.EditMode"),
                (Canal420AssetPaths.TestsPlayModeFolder + "/Canal420.Tests.PlayMode.asmdef", "Canal420.Tests.PlayMode"),
            };
            for (int i = 0; i < expectedAsmdefs.Length; i++)
            {
                string full = Canal420AssetPaths.ResolveProjectPath(projectRoot, expectedAsmdefs[i].Path);
                Assert.IsTrue(File.Exists(full), $"Missing .asmdef: {expectedAsmdefs[i].Path}");
                string json = File.ReadAllText(full);
                StringAssert.Contains($"\"name\": \"{expectedAsmdefs[i].Name}\"", json, expectedAsmdefs[i].Path);
            }

            string editorAsm = File.ReadAllText(Canal420AssetPaths.ResolveProjectPath(projectRoot, expectedAsmdefs[1].Path));
            StringAssert.DoesNotContain("Canal420.Tests.EditMode", editorAsm, "Editor assembly must not depend on Tests.EditMode.");
            StringAssert.DoesNotContain("Canal420.Tests.PlayMode", editorAsm, "Editor assembly must not depend on Tests.PlayMode.");

            string playModeAsm = File.ReadAllText(Canal420AssetPaths.ResolveProjectPath(projectRoot, expectedAsmdefs[3].Path));
            StringAssert.DoesNotContain("Canal420.Editor", playModeAsm, "PlayMode test assembly must not reference Editor assembly.");
            StringAssert.DoesNotContain("Canal420.Tests.EditMode", playModeAsm, "PlayMode test assembly must not reference EditMode test assembly.");

            // 2. Centralized InternalsVisibleTo in AssemblyInfo.cs & EditorAssemblyInfo.cs
            string runtimeAsmInfo = File.ReadAllText(Canal420AssetPaths.ResolveProjectPath(projectRoot, Canal420AssetPaths.ScriptsFolder + "/Core/AssemblyInfo.cs"));
            StringAssert.Contains("InternalsVisibleTo(\"Canal420.Editor\")", runtimeAsmInfo);
            StringAssert.Contains("InternalsVisibleTo(\"Canal420.Tests.EditMode\")", runtimeAsmInfo);
            StringAssert.Contains("InternalsVisibleTo(\"Canal420.Tests.PlayMode\")", runtimeAsmInfo);

            string editorAsmInfo = File.ReadAllText(Canal420AssetPaths.ResolveProjectPath(projectRoot, Canal420AssetPaths.ScriptsFolder + "/Editor/EditorAssemblyInfo.cs"));
            StringAssert.Contains("InternalsVisibleTo(\"Canal420.Tests.EditMode\")", editorAsmInfo);

            // 3. PlayMode tests run natively under -testPlatform PlayMode without EnterPlayMode / ExitPlayMode / UnityEditor
            string pmPath = Canal420AssetPaths.ResolveProjectPath(projectRoot, Canal420AssetPaths.TestsPlayModeFolder + "/Canal420PlayModeTests.cs");
            Assert.IsTrue(File.Exists(pmPath), "Canal420PlayModeTests.cs must reside under Assets/Tests/PlayMode/.");
            string pmSrc = File.ReadAllText(pmPath);
            StringAssert.DoesNotContain("EnterPlayMode", pmSrc, "PlayMode tests must use SceneManager.LoadSceneAsync instead of EnterPlayMode.");
            StringAssert.DoesNotContain("ExitPlayMode", pmSrc, "PlayMode tests must not use ExitPlayMode.");
            StringAssert.DoesNotContain("EditorSceneManager", pmSrc, "PlayMode tests must not depend on EditorSceneManager.");

            // 4. BindingFlags.NonPublic reflection reduced by >= 80% from baseline 149 (target <= 29)
            int nonPublicCount = 0;
            foreach (string rootDir in new[]
            {
                Canal420AssetPaths.ResolveProjectPath(projectRoot, Canal420AssetPaths.ScriptsFolder),
                Canal420AssetPaths.ResolveProjectPath(projectRoot, Canal420AssetPaths.TestsFolder)
            })
            {
                foreach (string cs in Directory.GetFiles(rootDir, "*.cs", SearchOption.AllDirectories))
                {
                    nonPublicCount += Regex.Matches(File.ReadAllText(cs), @"BindingFlags\.NonPublic").Count;
                }
            }
            Assert.LessOrEqual(nonPublicCount, 29,
                $"BindingFlags.NonPublic must be reduced >= 80% from 149 (<= 29), found {nonPublicCount}.");
        }

        [Test, Category("B4_01")]
        public void B4_01_OverridePersistenceCheckB3ReplayAndZeroLeakedAnchors()
        {
            // 1. Default SceneOverrides ledger exists on disk with 0 entries and SampleScene anchors are unique.
            Canal420SceneOverrides diskLedger = Canal420SceneOverrides.LoadOrNull();
            Assert.IsNotNull(diskLedger, $"Missing ledger asset at {Canal420AssetPaths.SceneOverridesAssetPath}.");
            Assert.AreEqual(0, diskLedger.Count, "Default Canal420SceneOverrides.asset should start empty (0 entries).");

            Scene sample = EditorSceneManager.OpenScene(Canal420AssetPaths.SampleScenePath, OpenSceneMode.Single);
            Canal420SceneOverrides tempLedger = ScriptableObject.CreateInstance<Canal420SceneOverrides>();
            try
            {
                var seenIds = new HashSet<string>(StringComparer.Ordinal);
                int totalGosBaseline = 0;
                int totalAnchorsBaseline = 0;
                int totalLotesBaseline = 0;
                foreach (GameObject rootGo in sample.GetRootGameObjects())
                {
                    if (rootGo == null) continue;
                    foreach (Transform t in rootGo.GetComponentsInChildren<Transform>(true))
                    {
                        totalGosBaseline++;
                        if (t.name.StartsWith("Lote_", StringComparison.Ordinal))
                            totalLotesBaseline++;
                    }
                    foreach (Canal420AnchorId anchor in rootGo.GetComponentsInChildren<Canal420AnchorId>(true))
                    {
                        totalAnchorsBaseline++;
                        Assert.IsFalse(string.IsNullOrEmpty(anchor.StableId), $"Empty StableId on {anchor.name}.");
                        Assert.IsTrue(seenIds.Add(anchor.StableId), $"Duplicate StableId '{anchor.StableId}' in SampleScene.unity.");
                    }
                }

                Assert.AreEqual(5415, totalGosBaseline, "SampleScene.unity must preserve exact 5,415 GO count with empty ledger.");
                Assert.AreEqual(0, totalLotesBaseline, "Editable SampleScene.unity must contain 0 Lote_* batches.");
                Assert.Greater(totalAnchorsBaseline, 5000, "Generated greybox assemblies/sub-parts must carry deterministic Canal420AnchorIds.");

                GameObject casaBase = GameObject.Find("Casa_Base");
                Assert.IsNotNull(casaBase);
                Transform arch = casaBase.transform.Find(Canal420GreyboxBuilder.VersionMarkerName);
                Assert.IsNotNull(arch);

                Transform caboJ = arch.Find("Cabideiro_Entrada/Guarda_Chuva/Cabo_J_Curvo");
                Assert.IsNotNull(caboJ, "Cabideiro_Entrada/Guarda_Chuva/Cabo_J_Curvo must exist.");
                Canal420AnchorId caboAnchor = caboJ.GetComponent<Canal420AnchorId>();
                Assert.IsNotNull(caboAnchor);
                Assert.AreEqual("corredor.cabideiro.guarda_chuva.cabo_j", caboAnchor.StableId);

                Transform openBook = arch.Find("Poltrona_Canto/Livro_Aberto_Poltrona");
                Assert.IsNotNull(openBook, "Poltrona_Canto/Livro_Aberto_Poltrona must exist before deletion test.");
                Canal420AnchorId bookAnchor = openBook.GetComponent<Canal420AnchorId>();
                Assert.IsNotNull(bookAnchor);
                string expectedDeletedBookId = bookAnchor.StableId;
                int deletedBookSubtreeSize = openBook.GetComponentsInChildren<Transform>(true).Length;

                Material darkMetal = AssetDatabase.LoadAssetAtPath<Material>(Canal420AssetPaths.GreyboxMaterialPath("M_Metal_Dark.mat"));
                Assert.IsNotNull(darkMetal, "M_Metal_Dark.mat must exist.");

                // 2. Check B3 Replay: modify transform, swap material, delete clutter prop, and test QA-005 orphan detection
                Vector3 targetLocalPos = caboJ.localPosition + new Vector3(0.05f, 0.08f, -0.04f);
                Quaternion targetLocalRot = Quaternion.Euler(10f, 25f, -5f);
                Vector3 targetLocalScale = new Vector3(1.12f, 1.08f, 1.15f);
                caboJ.localPosition = targetLocalPos;
                caboJ.localRotation = targetLocalRot;
                caboJ.localScale = targetLocalScale;
                Renderer caboRenderer = caboJ.GetComponent<Renderer>();
                Assert.IsNotNull(caboRenderer);
                caboRenderer.sharedMaterial = darkMetal;

                Object.DestroyImmediate(openBook.gameObject);

                Transform ashtray = arch.Find("Cinzeiro_MesaCentro");
                Assert.IsNotNull(ashtray);
                ashtray.SetParent(casaBase.transform, worldPositionStays: true);

                Canal420OverrideCaptureTool.CaptureSummary summary =
                    Canal420OverrideCaptureTool.CaptureManualEdits(sample, tempLedger, saveAsset: false, applyToLedger: true);

                Assert.AreEqual(1, summary.transformOverridesCount, "Expected exactly 1 transform override captured (Cabo_J_Curvo).");
                Assert.AreEqual(1, summary.materialOverridesCount, "Expected exactly 1 material override captured (Cabo_J_Curvo).");
                Assert.AreEqual(1, summary.deletionsCount, "Expected exactly 1 deletion tombstone captured (Livro_Aberto_Poltrona).");
                Assert.AreEqual(0, summary.duplicateAnchorIds.Count, "Expected 0 duplicate StableIds.");
                Assert.GreaterOrEqual(summary.orphanedReparentedObjects.Count, 1, "Capture tool must detect reparented Cinzeiro_MesaCentro under Casa_Base (QA-005).");
                ashtray.SetParent(arch, worldPositionStays: true);
                StringAssert.Contains(expectedDeletedBookId, string.Join(",", summary.deletedIds));
                Assert.IsTrue(tempLedger.TryGetEntry("corredor.cabideiro.guarda_chuva.cabo_j", out SceneOverrideEntry caboEntry));
                Assert.IsTrue(caboEntry.hasTransformOverride);
                Assert.IsTrue(caboEntry.hasMaterialOverride);

                // 3. Run 2x full builder regenerations applying tempLedger
                for (int pass = 1; pass <= 2; pass++)
                {
                    Canal420GreyboxBuilder.BuildInActiveSceneWithOverridesForTests(tempLedger);

                    GameObject casaAfter = GameObject.Find("Casa_Base");
                    Transform archAfter = casaAfter.transform.Find(Canal420GreyboxBuilder.VersionMarkerName);
                    Assert.IsNotNull(archAfter, $"Pass {pass}: arch root missing.");

                    Transform caboAfter = archAfter.Find("Cabideiro_Entrada/Guarda_Chuva/Cabo_J_Curvo");
                    Assert.IsNotNull(caboAfter, $"Pass {pass}: Cabo_J_Curvo missing after rebuild.");
                    Assert.Less((caboAfter.localPosition - targetLocalPos).magnitude, 1e-4f, $"Pass {pass}: Cabo_J_Curvo localPosition did not survive.");
                    Assert.Less(Quaternion.Angle(caboAfter.localRotation, targetLocalRot), 0.1f, $"Pass {pass}: Cabo_J_Curvo localRotation did not survive.");
                    Assert.Less((caboAfter.localScale - targetLocalScale).magnitude, 1e-4f, $"Pass {pass}: Cabo_J_Curvo localScale did not survive.");
                    Assert.AreEqual(darkMetal, caboAfter.GetComponent<Renderer>().sharedMaterial, $"Pass {pass}: Cabo_J_Curvo M_Metal_Dark material did not survive.");

                    Assert.IsNull(archAfter.Find("Poltrona_Canto/Livro_Aberto_Poltrona"), $"Pass {pass}: Deleted Livro_Aberto_Poltrona respawned!");

                    var passIds = new HashSet<string>(StringComparer.Ordinal);
                    int passGos = 0;
                    foreach (GameObject rootGo in SceneManager.GetActiveScene().GetRootGameObjects())
                    {
                        if (rootGo == null) continue;
                        foreach (Transform t in rootGo.GetComponentsInChildren<Transform>(true))
                            passGos++;
                        foreach (Canal420AnchorId a in rootGo.GetComponentsInChildren<Canal420AnchorId>(true))
                            Assert.IsTrue(passIds.Add(a.StableId), $"Pass {pass}: Duplicate StableId '{a.StableId}'.");
                    }
                    Assert.AreEqual(totalGosBaseline - deletedBookSubtreeSize, passGos,
                        $"Pass {pass}: Expected exact GO count {totalGosBaseline - deletedBookSubtreeSize} (0 duplicates).");
                }

                // 4. PrepareGameGeometry strips all PropSelectionRoot & Canal420AnchorId across all roots while building Lote_* cleanly
                Canal420GreyboxBuilder.PrepareGameGeometry(SceneManager.GetActiveScene());

                int leakedPropSel = 0;
                int leakedAnchors = 0;
                int loteAfterPrep = 0;
                foreach (GameObject rootGo in SceneManager.GetActiveScene().GetRootGameObjects())
                {
                    if (rootGo == null) continue;
                    leakedPropSel += rootGo.GetComponentsInChildren<PropSelectionRoot>(true).Length;
                    leakedAnchors += rootGo.GetComponentsInChildren<Canal420AnchorId>(true).Length;
                    foreach (Transform t in rootGo.GetComponentsInChildren<Transform>(true))
                    {
                        if (t.name.StartsWith("Lote_", StringComparison.Ordinal))
                            loteAfterPrep++;
                    }
                }
                Assert.AreEqual(0, leakedPropSel, "PrepareGameGeometry must strip all PropSelectionRoot markers.");
                Assert.AreEqual(0, leakedAnchors, "PrepareGameGeometry must strip all Canal420AnchorId markers.");
                Assert.GreaterOrEqual(loteAfterPrep, 125, $"PrepareGameGeometry must build room Lote_* batches cleanly (found {loteAfterPrep}).");
            }
            finally
            {
                Object.DestroyImmediate(tempLedger);
                EditorSceneManager.OpenScene(Canal420AssetPaths.SampleScenePath, OpenSceneMode.Single);
            }
        }

        [Test, Category("B4_02")]
        public void B4_02_PropSelectionRepivotsPortaRuaAndBatchShadowParity()
        {
            Scene sample = EditorSceneManager.OpenScene(Canal420AssetPaths.SampleScenePath, OpenSceneMode.Single);
            GameObject casa = GameObject.Find("Casa_Base");
            Assert.IsNotNull(casa);
            Transform arch = casa.transform.Find(Canal420GreyboxBuilder.VersionMarkerName);
            Assert.IsNotNull(arch, $"Expected {Canal420GreyboxBuilder.VersionMarkerName} under Casa_Base.");

            // 1. GRAYBOX-003: Extended PropSelectionRoot coverage across TV_Sala, Porta_Quarto_Pivot, Props_Dia1..3, & re-pivoted fixtures
            string[] expectedAssemblyNames =
            {
                "TV_Sala",
                "Porta_Quarto_Pivot",
                "Balcao_Cozinha_Sul",
                "Gabinete_Pia_Banheiro",
                "Bancada_Porcelana",
                "Porta_Rua",
                "Secretaria_Eletronica_D1",
                "Quadro_Margaret_D1",
                "Frascos_MesaCentro",
                "Secretaria_Eletronica_D2",
                "Quadro_Margaret_D2",
                "Cadeira_Tombada_Caos",
                "Estimulante_Dia3_Mesa",
                "Caixa_Ferramentas_Banheiro",
                "Secretaria_Eletronica_D3",
                "Cofre_Parede_1009",
                "Quadro_Margaret_Parede"
            };
            for (int i = 0; i < expectedAssemblyNames.Length; i++)
            {
                Transform target = FindInSceneByName(sample, expectedAssemblyNames[i]);
                Assert.IsNotNull(target, $"Expected assembly '{expectedAssemblyNames[i]}' in SampleScene.");
                Assert.IsNotNull(target.GetComponent<PropSelectionRoot>(), $"'{expectedAssemblyNames[i]}' must carry PropSelectionRoot (GRAYBOX-003).");
            }

            Transform coatRack = arch.Find("Cabideiro_Entrada");
            Assert.IsNotNull(coatRack);
            Assert.IsNotNull(coatRack.GetComponent<PropSelectionRoot>(), "Cabideiro_Entrada must carry PropSelectionRoot.");
            Transform umbrella = coatRack.Find("Guarda_Chuva");
            Assert.IsNotNull(umbrella);
            Assert.IsNotNull(umbrella.GetComponent<PropSelectionRoot>(), "Guarda_Chuva must retain its PropSelectionRoot.");
            for (int hk = 0; hk < 4; hk++)
            {
                Transform hook = coatRack.Find($"Gancho_{hk}");
                Assert.IsNotNull(hook, $"Missing Gancho_{hk}.");
                Assert.IsNotNull(hook.GetComponent<PropSelectionOptOut>(), $"Gancho_{hk} must carry PropSelectionOptOut.");
                Assert.IsNull(hook.GetComponent<PropSelectionRoot>(), $"Gancho_{hk} must NOT carry PropSelectionRoot (GRAYBOX-003).");
            }

            // 2. GRAYBOX-004: Grounded non-zero local pivots & < 0.5 mm world-position parity
            string[] repivoted = { "Balcao_Cozinha_Sul", "Gabinete_Pia_Banheiro", "Bancada_Porcelana", "Porta_Rua" };
            for (int i = 0; i < repivoted.Length; i++)
            {
                Transform fx = arch.Find(repivoted[i]);
                Assert.IsNotNull(fx, $"Missing re-pivoted fixture '{repivoted[i]}'.");
                Assert.Greater(fx.localPosition.magnitude, 0.5f, $"'{repivoted[i]}' must no longer sit at local (0,0,0) (GRAYBOX-004).");
            }

            AssertWorldPositionWithinHalfMm(FindInSceneByName(sample, "Gaveta_Utilitaria_Cozinha"), new Vector3(-4.160f, 0.768f, -5.510f), "Gaveta_Utilitaria_Cozinha");
            AssertWorldPositionWithinHalfMm(FindInSceneByName(sample, "Ponto_Saida_Agua"), new Vector3(-4.020f, 0.976f, 5.786f), "Ponto_Saida_Agua");
            AssertWorldPositionWithinHalfMm(FindInSceneByName(sample, "Fita_Cassete_D2"), new Vector3(-3.640f, 0.890f, 5.660f), "Fita_Cassete_D2");
            AssertWorldPositionWithinHalfMm(FindInSceneByName(sample, "Porta_Rua_Folha"), new Vector3(-6.614f, 1.051f, 1.280f), "Porta_Rua_Folha");

            // 3. GRAYBOX-005: Front street door grouped under Porta_Rua
            Transform portaRua = arch.Find("Porta_Rua");
            Assert.IsNotNull(portaRua, "Porta_Rua container must exist under Greybox_Arquitetura_v54.");
            Assert.IsNotNull(portaRua.Find("Porta_Rua_Folha"), "Porta_Rua_Folha must be parented under Porta_Rua.");
            Assert.IsNotNull(portaRua.Find("Corrente_Elo_0"), "Corrente_Elo_0 must be parented under Porta_Rua.");
            Assert.IsNotNull(portaRua.Find("Dobradica_Rua_0"), "Dobradica_Rua_0 must be parented under Porta_Rua.");
            Assert.IsNotNull(portaRua.Find("Porta_Rua_Interagir"), "Porta_Rua_Interagir must be parented under Porta_Rua.");

            // 4. GRAYBOX-006: Zero EditMode-vs-PlayMode shadow drift on unbatched props + 0 leaked markers in processed scene
            var editShadowModes = new Dictionary<string, ShadowCastingMode>(StringComparer.Ordinal);
            foreach (GameObject rootGo in sample.GetRootGameObjects())
            {
                if (rootGo == null) continue;
                foreach (MeshRenderer mr in rootGo.GetComponentsInChildren<MeshRenderer>(true))
                {
                    if (mr != null)
                        editShadowModes[GetTransformPath(mr.transform)] = mr.shadowCastingMode;
                }
            }

            Scene preview = EditorSceneManager.OpenPreviewScene(Canal420AssetPaths.SampleScenePath);
            try
            {
                new Canal420ProcessGameScene().OnProcessScene(preview, null);

                int remainingPropSel = 0;
                int remainingOptOut = 0;
                int remainingAnchors = 0;
                int unbatchedSmallKeepShadow = 0;
                foreach (GameObject rootGo in preview.GetRootGameObjects())
                {
                    if (rootGo == null) continue;
                    remainingPropSel += rootGo.GetComponentsInChildren<PropSelectionRoot>(true).Length;
                    remainingOptOut += rootGo.GetComponentsInChildren<PropSelectionOptOut>(true).Length;
                    remainingAnchors += rootGo.GetComponentsInChildren<Canal420AnchorId>(true).Length;

                    foreach (MeshRenderer mr in rootGo.GetComponentsInChildren<MeshRenderer>(true))
                    {
                        if (mr == null || !mr.enabled || mr.name.StartsWith("Lote_", StringComparison.Ordinal))
                            continue;

                        string path = GetTransformPath(mr.transform);
                        if (editShadowModes.TryGetValue(path, out ShadowCastingMode editMode))
                        {
                            Assert.AreEqual(editMode, mr.shadowCastingMode,
                                $"GRAYBOX-006: Unbatched renderer '{path}' drifted shadowCastingMode ({editMode} -> {mr.shadowCastingMode}).");

                            if (editMode == ShadowCastingMode.On &&
                                mr.sharedMaterial != null &&
                                mr.sharedMaterial.shader != null &&
                                mr.sharedMaterial.shader.name == "Canal420/LowPolyDirtyLit" &&
                                mr.bounds.size.sqrMagnitude < 0.15f * 0.15f)
                            {
                                unbatchedSmallKeepShadow++;
                            }
                        }
                    }
                }

                Assert.AreEqual(0, remainingPropSel, "Processed game scene must strip 100% of PropSelectionRoot.");
                Assert.AreEqual(0, remainingOptOut, "Processed game scene must strip 100% of PropSelectionOptOut.");
                Assert.AreEqual(0, remainingAnchors, "Processed game scene must strip 100% of Canal420AnchorId.");
                Assert.Greater(unbatchedSmallKeepShadow, 0, "Expected at least 1 unbatched small LowPolyDirtyLit prop retaining ShadowCastingMode.On.");
            }
            finally
            {
                foreach (GameObject rootGo in preview.GetRootGameObjects())
                {
                    if (rootGo == null) continue;
                    foreach (MeshFilter filter in rootGo.GetComponentsInChildren<MeshFilter>(true))
                    {
                        if (filter != null && filter.name.StartsWith("Lote_", StringComparison.Ordinal) && !EditorUtility.IsPersistent(filter.sharedMesh))
                            Object.DestroyImmediate(filter.sharedMesh);
                    }
                }
                EditorSceneManager.ClosePreviewScene(preview);
            }

            // 5. GRAYBOX-009: Fast modular helper methods reapply overrides and rebuild lighting without errors
            Canal420SceneOverrides tempLedger = ScriptableObject.CreateInstance<Canal420SceneOverrides>();
            try
            {
                tempLedger.UpsertEntry(new SceneOverrideEntry
                {
                    stableId = "corredor.cabideiro.guarda_chuva.cabo_j",
                    hasTransformOverride = true,
                    localPosition = new Vector3(0.01f, 0.02f, 0.03f),
                    localRotation = Quaternion.identity,
                    localScale = Vector3.one
                });
                Assert.IsTrue(Canal420GreyboxBuilder.ReapplyOverridesOnly(tempLedger));
                Assert.Less((arch.Find("Cabideiro_Entrada/Guarda_Chuva/Cabo_J_Curvo").localPosition - new Vector3(0.01f, 0.02f, 0.03f)).magnitude, 1e-4f);
                Assert.IsTrue(Canal420GreyboxBuilder.RebuildLightingAndProbesOnly());
            }
            finally
            {
                Object.DestroyImmediate(tempLedger);
                EditorSceneManager.OpenScene(Canal420AssetPaths.SampleScenePath, OpenSceneMode.Single);
            }
        }

        private static Transform FindInSceneByName(Scene scene, string exactName)
        {
            foreach (GameObject rootGo in scene.GetRootGameObjects())
            {
                if (rootGo == null) continue;
                Transform found = Canal420TestHelpers.FindChildRecursive(rootGo.transform, exactName);
                if (found != null) return found;
            }
            return null;
        }

        private static void AssertWorldPositionWithinHalfMm(Transform target, Vector3 expectedWorld, string label)
        {
            Assert.IsNotNull(target, $"Missing target '{label}'.");
            float deltaM = Vector3.Distance(target.position, expectedWorld);
            Assert.Less(deltaM, 0.0005f, $"'{label}' drifted by {deltaM * 1000f:F4} mm (expected {expectedWorld:F4}, actual {target.position:F4}).");
        }

        private static string GetTransformPath(Transform t)
        {
            var stack = new Stack<string>();
            for (Transform c = t; c != null; c = c.parent)
                stack.Push(c.name);
            return string.Join("/", stack);
        }

        [Test, Category("B4_03")]
        public void B4_03_ZeroUnboundCharacterAnimCurvesAndPrefabGraduationSlot()
        {
            Scene sample = EditorSceneManager.OpenScene(Canal420AssetPaths.SampleScenePath, OpenSceneMode.Single);
            string[] charNames =
            {
                "Margaret_Jumpscare",
                "Aparicao_Porta_Banheiro_D2",
                "Watcher_Figura_D3",
                "Watcher_Figura_D2",
                "Vulto_Sombra_Negra"
            };

            // 1. HYGIENE-007: Every one of the 5 scene Animator characters has 0 unbound curves across all effective clips
            int checkedClipsTotal = 0;
            for (int c = 0; c < charNames.Length; c++)
            {
                Transform charTr = FindInSceneByName(sample, charNames[c]);
                Assert.IsNotNull(charTr, $"Missing character '{charNames[c]}' in SampleScene.");

                Animator anim = charTr.GetComponent<Animator>();
                Assert.IsNotNull(anim, $"Missing Animator on '{charNames[c]}'.");
                Assert.IsNotNull(anim.runtimeAnimatorController, $"Missing runtimeAnimatorController on '{charNames[c]}'.");

                AnimationClip[] clips = anim.runtimeAnimatorController.animationClips;
                Assert.GreaterOrEqual(clips.Length, 6, $"Expected >= 6 AnimationClips on '{charNames[c]}'.");

                for (int i = 0; i < clips.Length; i++)
                {
                    AnimationClip clip = clips[i];
                    Assert.IsNotNull(clip);
                    checkedClipsTotal++;
                    EditorCurveBinding[] bindings = AnimationUtility.GetCurveBindings(clip);
                    for (int b = 0; b < bindings.Length; b++)
                    {
                        Transform target = string.IsNullOrEmpty(bindings[b].path) ? charTr : charTr.Find(bindings[b].path);
                        Assert.IsNotNull(target,
                            $"HYGIENE-007: Character '{charNames[c]}' clip '{clip.name}' has unbound curve path '{bindings[b].path}' ({bindings[b].propertyName}).");
                    }
                }
            }
            Assert.AreEqual(30, checkedClipsTotal, "Expected 5 characters x 6 clips = 30 bound clip audits.");

            // Verify shipping Canal420SceneOverrides.asset remains clean (0 entries)
            Canal420SceneOverrides diskLedger = Canal420SceneOverrides.LoadOrNull();
            Assert.IsNotNull(diskLedger);
            Assert.AreEqual(0, diskLedger.Count, "Shipping Canal420SceneOverrides.asset must remain empty (0 entries).");

            // 2. GRAYBOX-008: Disposable hero replacementPrefab slot survives 2x full builder regenerations
            string tempPrefabPath = Canal420AssetPaths.SettingsFolder + "/_TempB403HeroGraduation.prefab";
            GameObject tempTemplate = new GameObject("Sofa_Sala_Graduated_Temp");
            Canal420SceneOverrides tempLedger = ScriptableObject.CreateInstance<Canal420SceneOverrides>();
            Canal420SceneOverrides captureLedger = ScriptableObject.CreateInstance<Canal420SceneOverrides>();
            Canal420SceneOverrides emptyTempLedger = ScriptableObject.CreateInstance<Canal420SceneOverrides>();
            try
            {
                GameObject meshChildA = GameObject.CreatePrimitive(PrimitiveType.Cube);
                meshChildA.name = "Hero_Base_Mesh";
                meshChildA.transform.SetParent(tempTemplate.transform, false);
                GameObject meshChildB = GameObject.CreatePrimitive(PrimitiveType.Cube);
                meshChildB.name = "Hero_Cushion_Mesh";
                meshChildB.transform.SetParent(tempTemplate.transform, false);
                meshChildB.transform.localPosition = new Vector3(0f, 0.4f, 0f);

                GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(tempTemplate, tempPrefabPath);
                Assert.IsNotNull(savedPrefab, "Failed to save temporary hero graduation prefab.");

                Transform sofaBefore = FindInSceneByName(sample, "Sofa_Sala");
                Assert.IsNotNull(sofaBefore, "Sofa_Sala missing from SampleScene.");
                Canal420AnchorId sofaAnchor = sofaBefore.GetComponent<Canal420AnchorId>();
                Assert.IsNotNull(sofaAnchor);
                string sofaStableId = sofaAnchor.StableId;
                Vector3 customPos = sofaBefore.localPosition + new Vector3(0.12f, 0f, -0.06f);
                Quaternion customRot = Quaternion.Euler(0f, 15f, 0f);

                tempLedger.UpsertEntry(new SceneOverrideEntry
                {
                    stableId = sofaStableId,
                    replacementPrefab = savedPrefab,
                    replacementPrefabPath = tempPrefabPath,
                    hasTransformOverride = true,
                    localPosition = customPos,
                    localRotation = customRot,
                    localScale = Vector3.one
                });

                for (int pass = 1; pass <= 2; pass++)
                {
                    Canal420GreyboxBuilder.BuildInActiveSceneWithOverridesForTests(tempLedger);

                    Transform graduated = FindInSceneByName(SceneManager.GetActiveScene(), "Sofa_Sala");
                    Assert.IsNotNull(graduated, $"Pass {pass}: Graduated Sofa_Sala prefab missing.");
                    Assert.IsTrue(PrefabUtility.IsAnyPrefabInstanceRoot(graduated.gameObject),
                        $"Pass {pass}: Graduated Sofa_Sala must be a genuine Prefab instance.");
                    Assert.AreSame(savedPrefab, PrefabUtility.GetCorrespondingObjectFromSource(graduated.gameObject),
                        $"Pass {pass}: Graduated Sofa_Sala prefab asset mismatch.");
                    Assert.IsNotNull(graduated.Find("Hero_Cushion_Mesh"), $"Pass {pass}: Graduated prefab child missing.");
                    Assert.IsNotNull(graduated.GetComponent<PropSelectionRoot>(), $"Pass {pass}: Graduated multi-part hero must receive PropSelectionRoot.");
                    Assert.AreEqual(sofaStableId, graduated.GetComponent<Canal420AnchorId>()?.StableId,
                        $"Pass {pass}: Graduated hero must preserve exact StableId.");
                    Assert.Less((graduated.localPosition - customPos).magnitude, 1e-4f,
                        $"Pass {pass}: Graduated hero transform override lost.");

                    DayManager dm = Object.FindAnyObjectByType<DayManager>();
                    Assert.IsNotNull(dm);
                    var soDm = new SerializedObject(dm);
                    Assert.AreSame(graduated, soDm.FindProperty("sofaRootTransform").objectReferenceValue,
                        $"Pass {pass}: DayManager.sofaRootTransform must remap cleanly to graduated prefab!");
                }

                // 2b. GRAYBOX-008 capture check: prefab replacement emits 0 spurious child deletions
                var captureSummary = Canal420OverrideCaptureTool.CaptureManualEdits(
                    SceneManager.GetActiveScene(),
                    captureLedger,
                    saveAsset: false,
                    applyToLedger: true);
                Assert.AreEqual(1, captureSummary.prefabReplacementsCount,
                    "Capturing graduated prefab Sofa_Sala must emit 1 prefab replacement.");
                Assert.AreEqual(0, captureSummary.deletionsCount,
                    "Capturing graduated prefab assembly must emit 0 spurious deleted tombstones for procedural children.");
                Assert.AreEqual(1, captureSummary.transformOverridesCount,
                    "Capturing moved graduated prefab must record its transform override.");
                Assert.AreEqual(1, captureLedger.Count,
                    "Capture ledger must contain exactly 1 entry for graduated Sofa_Sala.");
                Assert.IsTrue(captureLedger.TryGetEntry(sofaStableId, out SceneOverrideEntry capEntry) &&
                              capEntry != null &&
                              !capEntry.deleted &&
                              capEntry.replacementPrefab == savedPrefab,
                    "Captured entry must reference savedPrefab and not be marked deleted.");

                // 2c. ReapplyOverridesOnly with prefabOv > 0 preserves PropSelectionRoot on graduated prefab
                Canal420GreyboxBuilder.BuildInActiveSceneWithOverridesForTests(emptyTempLedger);
                Assert.IsTrue(Canal420GreyboxBuilder.ReapplyOverridesOnly(captureLedger),
                    "ReapplyOverridesOnly must succeed for captured prefab ledger.");
                Transform reappliedGraduated = FindInSceneByName(SceneManager.GetActiveScene(), "Sofa_Sala");
                Assert.IsNotNull(reappliedGraduated);
                Assert.AreSame(savedPrefab, PrefabUtility.GetCorrespondingObjectFromSource(reappliedGraduated.gameObject),
                    "ReapplyOverridesOnly must instantiate replacementPrefab.");
                Assert.IsNotNull(reappliedGraduated.GetComponent<PropSelectionRoot>(),
                    "ReapplyOverridesOnly with prefabOv > 0 must re-mark PropSelectionRoot.");

                // 2d. Reverting graduated hero back to procedural baseline removes replacementPrefab entry cleanly
                Canal420GreyboxBuilder.BuildInActiveSceneWithOverridesForTests(emptyTempLedger);
                var revertSummary = Canal420OverrideCaptureTool.CaptureManualEdits(
                    SceneManager.GetActiveScene(),
                    captureLedger,
                    saveAsset: false,
                    applyToLedger: true);
                Assert.AreEqual(1, revertSummary.revertedEntriesRemovedCount,
                    "Reverting graduated prefab back to procedural baseline must remove the entry.");
                Assert.AreEqual(0, revertSummary.prefabReplacementsCount,
                    "Reverted procedural Sofa_Sala must emit 0 prefab replacements.");
                Assert.AreEqual(0, revertSummary.deletionsCount,
                    "Reverted procedural Sofa_Sala must emit 0 deletions.");
                Assert.AreEqual(0, captureLedger.Count,
                    "Capture ledger must be empty after reverting graduated prefab back to baseline.");

                // Restore graduated prefab via ReapplyOverridesOnly for PrepareGameGeometry check
                Assert.IsTrue(Canal420GreyboxBuilder.ReapplyOverridesOnly(tempLedger));

                // 3. PrepareGameGeometry strips PropSelectionRoot & Canal420AnchorId from graduated prefab too
                Canal420GreyboxBuilder.PrepareGameGeometry(SceneManager.GetActiveScene());
                int leakedPropSel = 0;
                int leakedAnchors = 0;
                foreach (GameObject rootGo in SceneManager.GetActiveScene().GetRootGameObjects())
                {
                    if (rootGo == null) continue;
                    leakedPropSel += rootGo.GetComponentsInChildren<PropSelectionRoot>(true).Length;
                    leakedAnchors += rootGo.GetComponentsInChildren<Canal420AnchorId>(true).Length;
                }
                Assert.AreEqual(0, leakedPropSel, "PrepareGameGeometry must strip PropSelectionRoot from graduated prefab.");
                Assert.AreEqual(0, leakedAnchors, "PrepareGameGeometry must strip Canal420AnchorId from graduated prefab.");
            }
            finally
            {
                Object.DestroyImmediate(tempTemplate);
                Object.DestroyImmediate(tempLedger);
                Object.DestroyImmediate(captureLedger);
                Object.DestroyImmediate(emptyTempLedger);
                if (!string.IsNullOrEmpty(AssetDatabase.AssetPathToGUID(tempPrefabPath)))
                    AssetDatabase.DeleteAsset(tempPrefabPath);
                EditorSceneManager.OpenScene(Canal420AssetPaths.SampleScenePath, OpenSceneMode.Single);
            }
        }
    }
}
