using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Canal420.Core;
using Canal420.Core.Campaign;
using Canal420.Effects;
using Canal420.Interaction;

namespace Canal420.EditorTools
{
    public static class Canal420CampaignAssetGenerator
    {
        [MenuItem("Canal 420/Gerar Assets de Campanha (Dias 1-4)", priority = 25)]
        public static void MenuGenerateCampaignAssets()
        {
            CampaignCatalogSO catalog = EnsureDays1To4CampaignAssets();
            AssetDatabase.SaveAssets();
            Debug.Log($"[Canal 420 Campaign] Assets de campanha gerados/sincronizados em '{Canal420AssetPaths.ResourcesCampaignFolder}' ({catalog.days.Count} dias, {catalog.itemCatalog.Count} itens, {catalog.documentCatalog.Count} documentos).");
        }

        public static CampaignCatalogSO EnsureDays1To4CampaignAssets()
        {
            Canal420AssetPaths.EnsureFolderExists(Canal420AssetPaths.ResourcesCampaignFolder);
            Canal420AssetPaths.EnsureFolderExists(Canal420AssetPaths.ResourcesCampaignItemsFolder);
            Canal420AssetPaths.EnsureFolderExists(Canal420AssetPaths.ResourcesCampaignDocumentsFolder);

            var moods = new LightingMoodPresetSO[4];
            moods[0] = UpsertLightingMood(1, "day_01_burnout",
                InteriorLightingController.DayOneSky,
                InteriorLightingController.DayOneEquator,
                InteriorLightingController.DayOneGround,
                InteriorLightingController.DayOneFog,
                InteriorLightingController.DayOneFogDensity,
                InteriorLightingController.DayOneProbeIntensity,
                0f, PsychologicalState.Day1_Burnout, false);

            moods[1] = UpsertLightingMood(2, "day_02_depressant",
                new Color(0.060f, 0.062f, 0.066f),
                new Color(0.056f, 0.058f, 0.062f),
                new Color(0.025f, 0.026f, 0.028f),
                new Color(0.020f, 0.022f, 0.025f),
                0.0085f, 0.56f, 0f, PsychologicalState.Day2_Depressant, false);

            moods[2] = UpsertLightingMood(3, "day_03_blackout",
                new Color(0.044f, 0.046f, 0.050f),
                new Color(0.046f, 0.048f, 0.052f),
                new Color(0.022f, 0.023f, 0.025f),
                new Color(0.015f, 0.016f, 0.018f),
                0.0115f, 0.42f, 0f, PsychologicalState.Day3_Hallucinogen, true);

            moods[3] = UpsertLightingMood(4, "day_04_dawn",
                new Color(0.072f, 0.076f, 0.082f),
                new Color(0.068f, 0.072f, 0.076f),
                new Color(0.032f, 0.034f, 0.036f),
                new Color(0.024f, 0.026f, 0.028f),
                0.0065f, 0.54f, 1f, PsychologicalState.Day4_MelancholicPrelude, false);

            var items = new List<ItemDefinitionSO>
            {
                UpsertItem("chave_escritorio", "Chave do Escritório", "Chave pequena com fita azul desbotada.", "Chave_Escritorio_Mesh",
                    "Chave simples presa a um pedaço de fita adesiva azul. Abre a porta do escritório no corredor.", true, 1),
                UpsertItem("pilhas_controle", "Pilhas AA", "Par de pilhas alcalinas para o controle da TV.", "Pilhas_AA_Visual",
                    "Duas pilhas AA gastas na carcaça, mas ainda com carga suficiente para o controle remoto da sala.", true, 1),
                UpsertItem("fita_secretaria", "Microfita Cassete", "Fita da secretária eletrônica encontrada no banheiro.", "Fita_Cassete_Mesh",
                    "Microcassete sem etiqueta com a fita magnética parcialmente frouxa. Encaixa na secretária eletrônica do corredor.", true, 2),
                UpsertItem("lanterna_dia3", "Lanterna de Mão", "Lanterna pesada de emergência. [F] Ligar  |  [V] Foco.", "Lanterna_Sem_Tampa",
                    "Lanterna metálica antiga guardada na gaveta da cozinha. O filamento falha perto de interferências elétricas.", true, 3),
                UpsertItem("fusivel_reserva", "Fusível de Louça", "Fusível cerâmico intacto de 20A.", "Fusivel_Ceramico_D3",
                    "Fusível reserva de porcelana encontrado na caixa de ferramentas do banheiro. Compatível com o quadro de força da cozinha.", true, 3),
                UpsertItem("energia_corredor_ativa", "Circuito do Corredor Religado", "Energia restaurada no circuito Leste.", "",
                    "Estado elétrico do sobrado: o fusível novo restabeleceu energia parcial para a tomada do cofre no corredor.", false, 3),
                UpsertItem("chave_arquivo_pessoal", "Chave do Arquivo", "Chave pequena achada no bolso do casaco cinza.", "Chaveiro_Portao",
                    "Chave prateada de gaveteiro metálico escondida no forro do casaco de lã cinza de Margaret.", true, 3),
                UpsertItem(InventoryState.SafeCorridorKeyId, "Chave de Latão", "Chave pesada guardada dentro do cofre CR-90.", "Chave_Latao_Detalhada",
                    "Chave de latão fria e pesada. Abre a porta trancada no fim do corredor leste.", true, 3)
            };

            var docs = new List<DocumentDefinitionSO>
            {
                UpsertDoc("olhar_papeis", "DEMONSTRATIVOS — OUTUBRO/95",
                    "Fechamento trimestral pendente — assinatura Cian Nabs / Tavares & Associados.",
                    DocumentStyle.CorporateMemo, 1, "", "", "", false),
                UpsertDoc("frascos_calmantes_dia2", "RECEITUÁRIO ESPECIAL B1 — CLONAZEPAM",
                    "Prescrição datada de 24/10/1994.",
                    DocumentStyle.MedicalPrescription, 2, "frascos_calmantes_dia2", "Receituário B1 — Clonazepam",
                    "Receita datada de 24/10/1994 junto a frascos vazios sobre a mesa de centro.", false),
                UpsertDoc("agenda_margaret_dia3_opc", "AGENDA DE MARGARET — 10/09",
                    "Folha de Sábado, 10 de Setembro.",
                    DocumentStyle.HandwrittenNote, 3, "agenda_margaret_dia3_opc", "Agenda de Margaret (10/09)",
                    "Anotação de Sábado, 10 de Setembro. A data 10/09 retorna em cada canto da casa.", true),
                UpsertDoc("bilhete_margaret_dia3_opc", "BILHETE DOBRADO — MARGARET",
                    "Refeição deixada no forno, 23h30, meninas dormindo no quarto dos fundos.",
                    DocumentStyle.HandwrittenNote, 3, "bilhete_margaret_dia3_opc", "Bilhete de Margaret",
                    "Refeição deixada no forno, 23h30, meninas dormindo no quarto dos fundos.", true),
                UpsertDoc("arquivo_metalico_opc", "JORNAL DA BAIXADA — 11/09/1994",
                    "Edição de 11/09/1994: ocorrência em 10/09 na Rua das Acácias, 420, Santos/SP.",
                    DocumentStyle.NewspaperClipping, 3, "arquivo_metalico_opc", "Jornal da Baixada (11/09/1994)",
                    "Matéria sobre o sábado, 10 de setembro, às 22h30: quarto infantil trancado pelo lado de fora.", true)
            };

            var days = new List<DayDefinitionSO>
            {
                UpsertDay(1, GameDay.Day1, "DIA 1", "29/10/1995", "Spawn_Dia1", "Props_Dia1", false, false, false, moods[0],
                    new[] { "lavar_rosto", "checar_secretaria", "olhar_papeis", "checar_calendario" },
                    FilterDocs(docs, 1), FilterItems(items, 1)),
                UpsertDay(2, GameDay.Day2, "DIA 2", "Segunda-feira", "Spawn_Dia2", "Props_Dia2", false, false, false, moods[1],
                    new[] { "frascos_calmantes_dia2", "secretaria_fita_dia2", "sussurros_porta_trancada", "assistir_plantao_dia2" },
                    FilterDocs(docs, 2), FilterItems(items, 2)),
                UpsertDay(3, GameDay.Day3, "DIA 3", "03:12", "Spawn_Dia3", "Props_Dia3", true, true, false, moods[2],
                    new[] { "pegar_lanterna_dia3", "pegar_fusivel_dia3", "restaurar_energia_dia3", "retrato_margaret_dia3", "cofre_1009_dia3", "destrancar_porta_dia3", "entrar_quarto_dia3" },
                    FilterDocs(docs, 3), FilterItems(items, 3)),
                UpsertDay(4, GameDay.Day4_Prelude, "EPÍLOGO", "Amanhecer", "Spawn_Dia4_QuartoFilhas", "Quarto_Filhas", false, false, true, moods[3],
                    new string[0],
                    FilterDocs(docs, 4), FilterItems(items, 4))
            };

            string catalogPath = Canal420AssetPaths.CampaignCatalogAssetPath;
            CampaignCatalogSO catalog = AssetDatabase.LoadAssetAtPath<CampaignCatalogSO>(catalogPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<CampaignCatalogSO>();
                AssetDatabase.CreateAsset(catalog, catalogPath);
            }
            catalog.catalogId = "canal420_main";
            catalog.days = days;
            catalog.itemCatalog = items;
            catalog.documentCatalog = docs;
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            return catalog;
        }

        private static LightingMoodPresetSO UpsertLightingMood(
            int dayNumber, string moodId, Color sky, Color eq, Color ground, Color fog,
            float fogDensity, float probeIntensity, float dawnFactor, PsychologicalState state, bool blackout)
        {
            string path = Canal420AssetPaths.CampaignLightingAssetPath(dayNumber);
            LightingMoodPresetSO asset = AssetDatabase.LoadAssetAtPath<LightingMoodPresetSO>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<LightingMoodPresetSO>();
                AssetDatabase.CreateAsset(asset, path);
            }
            asset.moodId = moodId;
            asset.ambientSkyColor = sky;
            asset.ambientEquatorColor = eq;
            asset.ambientGroundColor = ground;
            asset.fogColor = fog;
            asset.fogDensity = fogDensity;
            asset.reflectionIntensity = probeIntensity;
            asset.probeIntensity = probeIntensity;
            asset.dawnFactor = dawnFactor;
            asset.dayAmbienceMood = dayNumber;
            asset.psychologicalState = state;
            asset.startsInBlackout = blackout;
            EditorUtility.SetDirty(asset);
            return asset;
        }

        private static ItemDefinitionSO UpsertItem(
            string id, string displayName, string subtitle, string targetName, string desc, bool isKey, int dayAcquired)
        {
            string path = Canal420AssetPaths.CampaignItemAssetPath(id);
            ItemDefinitionSO asset = AssetDatabase.LoadAssetAtPath<ItemDefinitionSO>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<ItemDefinitionSO>();
                AssetDatabase.CreateAsset(asset, path);
            }
            asset.itemId = id;
            asset.displayName = displayName;
            asset.subtitleHint = subtitle;
            asset.inspectTargetName = targetName;
            asset.description = desc;
            asset.isKeyItem = isKey;
            asset.dayAcquired = dayAcquired;
            EditorUtility.SetDirty(asset);
            return asset;
        }

        private static DocumentDefinitionSO UpsertDoc(
            string id, string title, string body, DocumentStyle style, int dayIndex,
            string clueId, string clueTitle, string clueDetail, bool isOptional)
        {
            string path = Canal420AssetPaths.CampaignDocumentAssetPath(id);
            DocumentDefinitionSO asset = AssetDatabase.LoadAssetAtPath<DocumentDefinitionSO>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<DocumentDefinitionSO>();
                AssetDatabase.CreateAsset(asset, path);
            }
            asset.documentId = id;
            asset.title = title;
            asset.body = body;
            asset.style = style;
            asset.dayIndex = dayIndex;
            asset.clueId = clueId;
            asset.clueTitle = clueTitle;
            asset.clueDetail = clueDetail;
            asset.isOptionalLore = isOptional;
            EditorUtility.SetDirty(asset);
            return asset;
        }

        private static DayDefinitionSO UpsertDay(
            int dayNum, GameDay gameDay, string title, string subtitle, string spawnName, string propsRoot,
            bool requiresFlashlight, bool blackout, bool isEpilogue, LightingMoodPresetSO mood,
            string[] reqTasks, List<DocumentDefinitionSO> docs, List<ItemDefinitionSO> items)
        {
            string path = Canal420AssetPaths.CampaignDayAssetPath(dayNum);
            DayDefinitionSO asset = AssetDatabase.LoadAssetAtPath<DayDefinitionSO>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<DayDefinitionSO>();
                AssetDatabase.CreateAsset(asset, path);
            }
            asset.dayNumber = dayNum;
            asset.gameDay = gameDay;
            asset.displayTitle = title;
            asset.displaySubtitle = subtitle;
            asset.spawnPointName = spawnName;
            asset.scenePropsRootName = propsRoot;
            asset.requiresFlashlight = requiresFlashlight;
            asset.startsInBlackout = blackout;
            asset.isEpilogueOrFinale = isEpilogue;
            asset.lightingMood = mood;
            asset.requiredTaskIds = new List<string>(reqTasks);
            asset.dayDocuments = docs;
            asset.dayItems = items;
            EditorUtility.SetDirty(asset);
            return asset;
        }

        private static List<DocumentDefinitionSO> FilterDocs(List<DocumentDefinitionSO> all, int day)
        {
            var res = new List<DocumentDefinitionSO>();
            for (int i = 0; i < all.Count; i++)
                if (all[i].dayIndex == day) res.Add(all[i]);
            return res;
        }

        private static List<ItemDefinitionSO> FilterItems(List<ItemDefinitionSO> all, int day)
        {
            var res = new List<ItemDefinitionSO>();
            for (int i = 0; i < all.Count; i++)
                if (all[i].dayAcquired == day) res.Add(all[i]);
            return res;
        }
    }
}
