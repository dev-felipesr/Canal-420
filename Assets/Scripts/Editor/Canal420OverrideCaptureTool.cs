#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Text;
using Canal420.Core;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Canal420.EditorTools
{
    public static class Canal420OverrideCaptureTool
    {
        private const float PositionEpsilonSq = 1e-8f;
        private const float ScaleEpsilonSq = 1e-8f;
        private const float RotationEpsilonDeg = 0.05f;

        internal sealed class CaptureSummary
        {
            public int transformOverridesCount;
            public int materialOverridesCount;
            public int deletionsCount;
            public int prefabReplacementsCount;
            public int revertedEntriesRemovedCount;

            public readonly List<string> transformIds = new List<string>();
            public readonly List<string> materialIds = new List<string>();
            public readonly List<string> deletedIds = new List<string>();
            public readonly List<string> prefabIds = new List<string>();
            public readonly List<string> duplicateAnchorIds = new List<string>();
            public readonly List<string> orphanedReparentedObjects = new List<string>();
            public readonly List<SceneOverrideEntry> capturedEntries = new List<SceneOverrideEntry>();
            public readonly List<string> revertedIds = new List<string>();

            public bool HasAnyChanges =>
                transformOverridesCount > 0 ||
                materialOverridesCount > 0 ||
                deletionsCount > 0 ||
                prefabReplacementsCount > 0 ||
                revertedEntriesRemovedCount > 0;

            public bool HasAnyAnomalies =>
                duplicateAnchorIds.Count > 0 ||
                orphanedReparentedObjects.Count > 0;

            public string FormatChecklistSummary()
            {
                var sb = new StringBuilder();
                sb.AppendLine("[Canal 420] Resumo de Captura de Edições Manuais:");
                sb.AppendLine($"  - Transformações alteradas: {transformOverridesCount}");
                AppendSampleList(sb, transformIds);
                sb.AppendLine($"  - Materiais alterados: {materialOverridesCount}");
                AppendSampleList(sb, materialIds);
                sb.AppendLine($"  - Prefabs graduados (replacementPrefab): {prefabReplacementsCount}");
                AppendSampleList(sb, prefabIds);
                sb.AppendLine($"  - Objetos removidos (tombstones): {deletionsCount}");
                AppendSampleList(sb, deletedIds);
                sb.AppendLine($"  - Entradas revertidas ao baseline: {revertedEntriesRemovedCount}");
                AppendSampleList(sb, revertedIds);
                sb.AppendLine($"  - IDs duplicados detectados: {duplicateAnchorIds.Count}");
                AppendSampleList(sb, duplicateAnchorIds);
                sb.AppendLine($"  - Órfãos/reparentados sob Casa_Base (QA-005): {orphanedReparentedObjects.Count}");
                AppendSampleList(sb, orphanedReparentedObjects);
                return sb.ToString();
            }

            private static void AppendSampleList(StringBuilder sb, List<string> items)
            {
                int limit = Mathf.Min(items.Count, 8);
                for (int i = 0; i < limit; i++)
                    sb.AppendLine($"      • {items[i]}");
                if (items.Count > limit)
                    sb.AppendLine($"      • ... (+{items.Count - limit} mais)");
            }
        }

        [MenuItem("Canal 420/Capturar Edições Manuais", priority = 2)]
        public static void MenuCaptureManualEdits()
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogWarning("[Canal 420] Saia do Play Mode antes de capturar edições manuais.");
                return;
            }

            Scene activeScene = SceneManager.GetActiveScene();
            if (!activeScene.IsValid() || !activeScene.isLoaded)
            {
                Debug.LogError("[Canal 420] Nenhuma cena válida carregada para captura.");
                return;
            }

            Canal420SceneOverrides ledger = Canal420SceneOverrides.LoadOrCreateAsset();
            CaptureSummary preview = CaptureManualEdits(activeScene, ledger, saveAsset: false, applyToLedger: false);
            string summaryText = preview.FormatChecklistSummary();
            Debug.Log(summaryText);

            if (!preview.HasAnyChanges && !preview.HasAnyAnomalies)
            {
                EditorUtility.DisplayDialog(
                    "Canal 420 — Capturar Edições Manuais",
                    "Nenhuma diferença manual ou anomalia estrutural encontrada em relação ao baseline.",
                    "OK");
                return;
            }

            bool apply = EditorUtility.DisplayDialog(
                "Canal 420 — Capturar Edições Manuais",
                summaryText + "\nDeseja gravar estas alterações em Canal420SceneOverrides.asset?",
                "Gravar Overrides",
                "Cancelar");

            if (!apply)
                return;

            CaptureSummary committed = CaptureManualEdits(activeScene, ledger, saveAsset: true, applyToLedger: true);
            Debug.Log($"[Canal 420] Overrides gravados em {Canal420AssetPaths.SceneOverridesAssetPath}: " +
                      $"{committed.transformOverridesCount} transform, {committed.materialOverridesCount} material, " +
                      $"{committed.deletionsCount} deleted, {committed.revertedEntriesRemovedCount} reverted.");
        }

        internal static CaptureSummary CaptureManualEdits(
            Scene openScene,
            Canal420SceneOverrides targetLedger,
            bool saveAsset = true,
            bool applyToLedger = true)
        {
            if (!openScene.IsValid() || !openScene.isLoaded)
                throw new ArgumentException("Open scene must be valid and loaded.", nameof(openScene));

            var summary = new CaptureSummary();
            Scene previousActive = default;
            Scene previewScene = default;

            try
            {
                previewScene = Canal420GreyboxBuilder.BuildDryRunBaselinePreviewScene(out previousActive);

                Dictionary<string, Canal420AnchorId> baselineMap = CollectAnchorMap(previewScene, null);
                Dictionary<string, Canal420AnchorId> openMap = CollectAnchorMap(openScene, summary.duplicateAnchorIds);

                DetectCasaBaseOrphans(openScene, previewScene, summary.orphanedReparentedObjects);

                foreach (KeyValuePair<string, Canal420AnchorId> kvp in baselineMap)
                {
                    string stableId = kvp.Key;
                    Canal420AnchorId baseAnchor = kvp.Value;
                    if (baseAnchor == null)
                        continue;

                    if (!openMap.TryGetValue(stableId, out Canal420AnchorId liveAnchor) || liveAnchor == null)
                    {
                        if (!HasMissingOrPrefabAncestor(baseAnchor.transform, openMap))
                        {
                            var entry = new SceneOverrideEntry { stableId = stableId };
                            entry.deleted = true;
                            entry.hasTransformOverride = false;
                            entry.hasMaterialOverride = false;
                            entry.materialOverrides = Array.Empty<Material>();
                            entry.materialPaths = Array.Empty<string>();
                            summary.capturedEntries.Add(entry);
                            summary.deletedIds.Add(stableId);
                            summary.deletionsCount++;
                        }
                        continue;
                    }

                    bool txChanged = HasTransformDelta(liveAnchor.transform, baseAnchor.transform);
                    GameObject livePrefabSource = PrefabUtility.IsAnyPrefabInstanceRoot(liveAnchor.gameObject)
                        ? PrefabUtility.GetCorrespondingObjectFromSource(liveAnchor.gameObject)
                        : null;
                    Material[] liveMats = Array.Empty<Material>();
                    string[] liveMatPaths = Array.Empty<string>();
                    bool matChanged = livePrefabSource == null &&
                        HasMaterialDelta(liveAnchor.gameObject, baseAnchor.gameObject, out liveMats, out liveMatPaths);

                    SceneOverrideEntry existing = null;
                    bool hadExisting = targetLedger != null && targetLedger.TryGetEntry(stableId, out existing);
                    bool hasPrefabOverride = livePrefabSource != null;

                    if (txChanged || matChanged || hasPrefabOverride)
                    {
                        var entry = new SceneOverrideEntry { stableId = stableId };
                        if (livePrefabSource != null)
                        {
                            entry.replacementPrefab = livePrefabSource;
                            entry.replacementPrefabPath = AssetDatabase.GetAssetPath(livePrefabSource);
                            summary.prefabIds.Add(stableId);
                            summary.prefabReplacementsCount++;
                        }
                        entry.deleted = false;
                        entry.hasTransformOverride = txChanged;
                        if (txChanged)
                        {
                            entry.localPosition = liveAnchor.transform.localPosition;
                            entry.localRotation = liveAnchor.transform.localRotation;
                            entry.localScale = liveAnchor.transform.localScale;
                            summary.transformIds.Add(stableId);
                            summary.transformOverridesCount++;
                        }

                        entry.hasMaterialOverride = matChanged;
                        if (matChanged)
                        {
                            entry.materialOverrides = liveMats;
                            entry.materialPaths = liveMatPaths;
                            summary.materialIds.Add(stableId);
                            summary.materialOverridesCount++;
                        }
                        else
                        {
                            entry.materialOverrides = Array.Empty<Material>();
                            entry.materialPaths = Array.Empty<string>();
                        }

                        summary.capturedEntries.Add(entry);
                    }
                    else if (hadExisting)
                    {
                        summary.revertedIds.Add(stableId);
                        summary.revertedEntriesRemovedCount++;
                    }
                }

                if (applyToLedger && targetLedger != null)
                {
                    for (int i = 0; i < summary.revertedIds.Count; i++)
                        targetLedger.RemoveEntry(summary.revertedIds[i]);

                    for (int i = 0; i < summary.capturedEntries.Count; i++)
                        targetLedger.UpsertEntry(summary.capturedEntries[i]);

                    if (saveAsset && EditorUtility.IsPersistent(targetLedger))
                        AssetDatabase.SaveAssets();
                }
            }
            finally
            {
                Canal420GreyboxBuilder.CloseDryRunBaselinePreviewScene(previewScene, previousActive);
            }

            if (summary.HasAnyAnomalies)
            {
                Debug.LogWarning(summary.FormatChecklistSummary());
            }

            return summary;
        }

        private static Dictionary<string, Canal420AnchorId> CollectAnchorMap(Scene scene, List<string> duplicateOut)
        {
            var map = new Dictionary<string, Canal420AnchorId>(StringComparer.Ordinal);
            foreach (GameObject rootGo in scene.GetRootGameObjects())
            {
                if (rootGo == null)
                    continue;

                Canal420AnchorId[] anchors = rootGo.GetComponentsInChildren<Canal420AnchorId>(true);
                for (int i = 0; i < anchors.Length; i++)
                {
                    Canal420AnchorId anchor = anchors[i];
                    if (anchor == null)
                        continue;

                    string id = Canal420AnchorId.NormalizeId(anchor.StableId);
                    if (string.IsNullOrEmpty(id))
                        continue;

                    if (map.ContainsKey(id))
                    {
                        duplicateOut?.Add($"{id} ({GetHierarchyPath(anchor.transform)})");
                    }
                    else
                    {
                        map.Add(id, anchor);
                    }
                }
            }

            return map;
        }

        private static bool HasMissingOrPrefabAncestor(Transform baselineTransform, Dictionary<string, Canal420AnchorId> openMap)
        {
            for (Transform cur = baselineTransform.parent; cur != null; cur = cur.parent)
            {
                if (cur.TryGetComponent(out Canal420AnchorId parentAnchor))
                {
                    string parentId = Canal420AnchorId.NormalizeId(parentAnchor.StableId);
                    if (!string.IsNullOrEmpty(parentId))
                    {
                        if (!openMap.TryGetValue(parentId, out Canal420AnchorId openAncestor) || openAncestor == null)
                            return true;

                        if (PrefabUtility.IsAnyPrefabInstanceRoot(openAncestor.gameObject) ||
                            PrefabUtility.GetCorrespondingObjectFromSource(openAncestor.gameObject) != null)
                        {
                            return true;
                        }
                    }
                }
            }

            return false;
        }

        private static bool HasTransformDelta(Transform live, Transform baseline)
        {
            if ((live.localPosition - baseline.localPosition).sqrMagnitude > PositionEpsilonSq)
                return true;
            if (Quaternion.Angle(live.localRotation, baseline.localRotation) > RotationEpsilonDeg)
                return true;
            if ((live.localScale - baseline.localScale).sqrMagnitude > ScaleEpsilonSq)
                return true;
            return false;
        }

        private static bool HasMaterialDelta(
            GameObject liveGo,
            GameObject baselineGo,
            out Material[] liveMaterials,
            out string[] liveMaterialPaths)
        {
            liveMaterials = Array.Empty<Material>();
            liveMaterialPaths = Array.Empty<string>();

            bool hasLive = liveGo.TryGetComponent(out Renderer liveRenderer);
            bool hasBase = baselineGo.TryGetComponent(out Renderer baseRenderer);
            if (!hasLive || !hasBase)
                return false;

            Material[] a = liveRenderer.sharedMaterials ?? Array.Empty<Material>();
            Material[] b = baseRenderer.sharedMaterials ?? Array.Empty<Material>();
            bool differs = a.Length != b.Length;
            if (!differs)
            {
                for (int i = 0; i < a.Length; i++)
                {
                    if (a[i] != b[i])
                    {
                        differs = true;
                        break;
                    }
                }
            }

            if (!differs)
                return false;

            liveMaterials = (Material[])a.Clone();
            liveMaterialPaths = new string[liveMaterials.Length];
            for (int i = 0; i < liveMaterials.Length; i++)
                liveMaterialPaths[i] = liveMaterials[i] != null ? AssetDatabase.GetAssetPath(liveMaterials[i]) : string.Empty;

            return true;
        }

        private static void DetectCasaBaseOrphans(Scene openScene, Scene previewScene, List<string> orphansOut)
        {
            GameObject openCasa = FindRootByName(openScene, "Casa_Base");
            GameObject baseCasa = FindRootByName(previewScene, "Casa_Base");
            if (openCasa == null || baseCasa == null)
                return;

            var allowedDirectNames = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < baseCasa.transform.childCount; i++)
            {
                Transform ch = baseCasa.transform.GetChild(i);
                if (ch != null)
                    allowedDirectNames.Add(ch.name);
            }

            for (int i = 0; i < openCasa.transform.childCount; i++)
            {
                Transform child = openCasa.transform.GetChild(i);
                if (child == null)
                    continue;

                bool suspiciousName = !allowedDirectNames.Contains(child.name);
                bool misplacedAnchor = child.TryGetComponent(out Canal420AnchorId anchor) &&
                    !string.IsNullOrEmpty(anchor.StableId) &&
                    anchor.StableId.StartsWith("arch.", StringComparison.Ordinal);

                if (suspiciousName || misplacedAnchor)
                {
                    orphansOut.Add(GetHierarchyPath(child));
                }
            }
        }

        private static GameObject FindRootByName(Scene scene, string exactName)
        {
            foreach (GameObject rootGo in scene.GetRootGameObjects())
            {
                if (rootGo != null && string.Equals(rootGo.name, exactName, StringComparison.Ordinal))
                    return rootGo;
            }

            return null;
        }

        private static string GetHierarchyPath(Transform t)
        {
            var stack = new Stack<string>();
            for (Transform cur = t; cur != null; cur = cur.parent)
                stack.Push(cur.name);
            return string.Join("/", stack);
        }
    }
}
#endif
