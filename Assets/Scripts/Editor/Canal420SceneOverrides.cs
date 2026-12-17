#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using Canal420.Core;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Canal420.EditorTools
{
    [Serializable]
    public sealed class SceneOverrideEntry
    {
        public string stableId = string.Empty;
        public bool hasTransformOverride;
        public Vector3 localPosition;
        public Quaternion localRotation = Quaternion.identity;
        public Vector3 localScale = Vector3.one;
        public bool hasMaterialOverride;
        public Material[] materialOverrides = Array.Empty<Material>();
        public string[] materialPaths = Array.Empty<string>();
        public bool deleted;
        public GameObject replacementPrefab;
        public string replacementPrefabPath = string.Empty;

        public bool IsEmpty =>
            !deleted &&
            !hasTransformOverride &&
            !hasMaterialOverride &&
            replacementPrefab == null &&
            string.IsNullOrWhiteSpace(replacementPrefabPath);
    }

    public sealed class Canal420SceneOverrides : ScriptableObject
    {
        [SerializeField] private List<SceneOverrideEntry> entries = new List<SceneOverrideEntry>();

        public IReadOnlyList<SceneOverrideEntry> Entries => entries;
        public int Count => entries != null ? entries.Count : 0;

        public static Canal420SceneOverrides LoadOrNull()
        {
            return AssetDatabase.LoadAssetAtPath<Canal420SceneOverrides>(Canal420AssetPaths.SceneOverridesAssetPath);
        }

        public static Canal420SceneOverrides LoadOrCreateAsset()
        {
            Canal420SceneOverrides existing = LoadOrNull();
            if (existing != null)
                return existing;

            Canal420AssetPaths.EnsureFolderExists(Canal420AssetPaths.SettingsFolder);
            Canal420SceneOverrides created = CreateInstance<Canal420SceneOverrides>();
            AssetDatabase.CreateAsset(created, Canal420AssetPaths.SceneOverridesAssetPath);
            AssetDatabase.SaveAssets();
            return created;
        }

        public bool TryGetEntry(string stableId, out SceneOverrideEntry entry)
        {
            string normalized = Canal420AnchorId.NormalizeId(stableId);
            if (entries != null && !string.IsNullOrEmpty(normalized))
            {
                for (int i = 0; i < entries.Count; i++)
                {
                    SceneOverrideEntry candidate = entries[i];
                    if (candidate != null && string.Equals(Canal420AnchorId.NormalizeId(candidate.stableId), normalized, StringComparison.Ordinal))
                    {
                        entry = candidate;
                        return true;
                    }
                }
            }

            entry = null;
            return false;
        }

        public void UpsertEntry(SceneOverrideEntry entry)
        {
            if (entry == null)
                return;

            string normalized = Canal420AnchorId.NormalizeId(entry.stableId);
            if (string.IsNullOrEmpty(normalized))
                return;

            entry.stableId = normalized;
            entries ??= new List<SceneOverrideEntry>();

            if (entry.IsEmpty)
            {
                RemoveEntry(normalized);
                return;
            }

            for (int i = 0; i < entries.Count; i++)
            {
                SceneOverrideEntry existing = entries[i];
                if (existing != null && string.Equals(Canal420AnchorId.NormalizeId(existing.stableId), normalized, StringComparison.Ordinal))
                {
                    entries[i] = entry;
                    EditorUtility.SetDirty(this);
                    return;
                }
            }

            entries.Add(entry);
            EditorUtility.SetDirty(this);
        }

        public bool RemoveEntry(string stableId)
        {
            if (entries == null)
                return false;

            string normalized = Canal420AnchorId.NormalizeId(stableId);
            if (string.IsNullOrEmpty(normalized))
                return false;

            for (int i = entries.Count - 1; i >= 0; i--)
            {
                SceneOverrideEntry existing = entries[i];
                if (existing == null || string.Equals(Canal420AnchorId.NormalizeId(existing.stableId), normalized, StringComparison.Ordinal))
                {
                    entries.RemoveAt(i);
                    EditorUtility.SetDirty(this);
                    return true;
                }
            }

            return false;
        }

        public void ClearAll()
        {
            if (entries == null || entries.Count == 0)
                return;

            entries.Clear();
            EditorUtility.SetDirty(this);
        }

        public int ApplyOverrides(Scene scene, out int deletedCount, out int transformCount, out int materialCount)
        {
            return ApplyOverrides(scene, out deletedCount, out transformCount, out materialCount, out _);
        }

        public int ApplyOverrides(Scene scene, out int deletedCount, out int transformCount, out int materialCount, out int prefabCount)
        {
            deletedCount = 0;
            transformCount = 0;
            materialCount = 0;
            prefabCount = 0;

            if (!scene.IsValid() || !scene.isLoaded || entries == null || entries.Count == 0)
                return 0;

            var anchorMap = new Dictionary<string, Canal420AnchorId>(StringComparer.Ordinal);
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
                    if (!string.IsNullOrEmpty(id) && !anchorMap.ContainsKey(id))
                        anchorMap.Add(id, anchor);
                }
            }

            int appliedEntries = 0;
            for (int i = 0; i < entries.Count; i++)
            {
                SceneOverrideEntry entry = entries[i];
                if (entry == null)
                    continue;

                string id = Canal420AnchorId.NormalizeId(entry.stableId);
                if (string.IsNullOrEmpty(id))
                    continue;

                if (!anchorMap.TryGetValue(id, out Canal420AnchorId anchor) || anchor == null)
                    continue;

                if (entry.deleted)
                {
                    UnityEngine.Object.DestroyImmediate(anchor.gameObject);
                    anchorMap.Remove(id);
                    deletedCount++;
                    appliedEntries++;
                    continue;
                }

                GameObject targetGo = anchor.gameObject;
                bool entryApplied = false;

                GameObject prefabAsset = ResolveReplacementPrefab(entry);
                if (prefabAsset != null)
                {
                    GameObject replacedGo = ApplyReplacementPrefab(scene, targetGo, prefabAsset, id);
                    if (replacedGo != null)
                    {
                        targetGo = replacedGo;
                        anchor = targetGo.GetComponent<Canal420AnchorId>();
                        anchorMap[id] = anchor;
                        prefabCount++;
                        entryApplied = true;
                    }
                }

                if (entry.hasTransformOverride)
                {
                    Transform t = targetGo.transform;
                    t.localPosition = entry.localPosition;
                    t.localRotation = entry.localRotation;
                    t.localScale = entry.localScale;
                    EditorUtility.SetDirty(t);
                    transformCount++;
                    entryApplied = true;
                }

                if (entry.hasMaterialOverride && targetGo.TryGetComponent<Renderer>(out Renderer renderer))
                {
                    Material[] resolved = ResolveMaterials(entry);
                    if (resolved != null && resolved.Length > 0)
                    {
                        renderer.sharedMaterials = resolved;
                        EditorUtility.SetDirty(renderer);
                        materialCount++;
                        entryApplied = true;
                    }
                }

                if (entryApplied)
                    appliedEntries++;
            }

            return appliedEntries;
        }

        internal static GameObject ResolveReplacementPrefab(SceneOverrideEntry entry)
        {
            if (entry == null)
                return null;
            if (entry.replacementPrefab != null)
                return entry.replacementPrefab;
            if (!string.IsNullOrWhiteSpace(entry.replacementPrefabPath))
                return AssetDatabase.LoadAssetAtPath<GameObject>(entry.replacementPrefabPath);
            return null;
        }

        private static GameObject ApplyReplacementPrefab(Scene scene, GameObject oldGo, GameObject prefabAsset, string stableId)
        {
            if (oldGo == null || prefabAsset == null)
                return null;

            Transform oldTr = oldGo.transform;
            Transform parent = oldTr.parent;
            int siblingIndex = oldTr.GetSiblingIndex();
            string originalName = oldGo.name;
            bool wasActive = oldGo.activeSelf;
            int originalLayer = oldGo.layer;
            Vector3 localPos = oldTr.localPosition;
            Quaternion localRot = oldTr.localRotation;
            Vector3 localScale = oldTr.localScale;

            GameObject instance = PrefabUtility.IsPartOfPrefabAsset(prefabAsset)
                ? PrefabUtility.InstantiatePrefab(prefabAsset, parent) as GameObject
                : UnityEngine.Object.Instantiate(prefabAsset, parent);

            if (instance == null)
                return null;

            instance.name = originalName;
            instance.SetActive(wasActive);
            if (instance.layer == 0 && originalLayer != 0)
                instance.layer = originalLayer;

            Transform newTr = instance.transform;
            if (parent != null)
                newTr.SetSiblingIndex(siblingIndex);
            newTr.localPosition = localPos;
            newTr.localRotation = localRot;
            newTr.localScale = localScale;

            Canal420AnchorId newAnchor = instance.GetComponent<Canal420AnchorId>();
            if (newAnchor == null)
                newAnchor = instance.AddComponent<Canal420AnchorId>();
            newAnchor.StableId = stableId;

            // Preserve missing colliders if the graduated visual prefab has no colliders of its own
            if (instance.GetComponentsInChildren<Collider>(true).Length == 0)
            {
                Collider[] oldColliders = oldGo.GetComponents<Collider>();
                for (int c = 0; c < oldColliders.Length; c++)
                {
                    if (oldColliders[c] == null) continue;
                    Component copied = instance.AddComponent(oldColliders[c].GetType());
                    EditorUtility.CopySerialized(oldColliders[c], copied);
                }
            }

            // Preserve missing gameplay MonoBehaviours (e.g., InspectableObject, DoorInteractable) when graduating visual-only prefabs
            MonoBehaviour[] oldBehaviours = oldGo.GetComponents<MonoBehaviour>();
            for (int b = 0; b < oldBehaviours.Length; b++)
            {
                MonoBehaviour oldMb = oldBehaviours[b];
                if (oldMb == null || oldMb is Canal420AnchorId || oldMb is PropSelectionRoot || oldMb is PropSelectionOptOut)
                    continue;
                if (instance.GetComponent(oldMb.GetType()) == null)
                {
                    Component copied = instance.AddComponent(oldMb.GetType());
                    EditorUtility.CopySerialized(oldMb, copied);
                }
            }

            RemapSceneObjectReferences(scene, oldGo, instance);
            EditorUtility.SetDirty(instance);
            UnityEngine.Object.DestroyImmediate(oldGo);
            return instance;
        }

        private static void RemapSceneObjectReferences(Scene scene, GameObject oldGo, GameObject newGo)
        {
            if (!scene.IsValid() || oldGo == null || newGo == null)
                return;

            var remap = new Dictionary<UnityEngine.Object, UnityEngine.Object>
            {
                { oldGo, newGo },
                { oldGo.transform, newGo.transform }
            };

            Component[] oldComps = oldGo.GetComponents<Component>();
            for (int i = 0; i < oldComps.Length; i++)
            {
                Component oc = oldComps[i];
                if (oc == null || oc is Transform || oc is Canal420AnchorId || oc is PropSelectionRoot || oc is PropSelectionOptOut)
                    continue;
                Component nc = newGo.GetComponent(oc.GetType());
                if (nc != null && !remap.ContainsKey(oc))
                    remap.Add(oc, nc);
            }

            foreach (GameObject rootGo in scene.GetRootGameObjects())
            {
                if (rootGo == null) continue;
                MonoBehaviour[] allMbs = rootGo.GetComponentsInChildren<MonoBehaviour>(true);
                for (int m = 0; m < allMbs.Length; m++)
                {
                    MonoBehaviour mb = allMbs[m];
                    if (mb == null || mb.gameObject == oldGo) continue;

                    var so = new SerializedObject(mb);
                    SerializedProperty it = so.GetIterator();
                    bool modified = false;
                    while (it.Next(true))
                    {
                        if (it.propertyType != SerializedPropertyType.ObjectReference || it.objectReferenceValue == null)
                            continue;
                        if (remap.TryGetValue(it.objectReferenceValue, out UnityEngine.Object replacement))
                        {
                            it.objectReferenceValue = replacement;
                            modified = true;
                        }
                    }

                    if (modified)
                    {
                        so.ApplyModifiedPropertiesWithoutUndo();
                        EditorUtility.SetDirty(mb);
                    }
                }
            }
        }

        internal static Material[] ResolveMaterials(SceneOverrideEntry entry)
        {
            if (entry == null)
                return Array.Empty<Material>();

            int count = Mathf.Max(
                entry.materialOverrides != null ? entry.materialOverrides.Length : 0,
                entry.materialPaths != null ? entry.materialPaths.Length : 0);
            if (count == 0)
                return Array.Empty<Material>();

            var result = new Material[count];
            for (int i = 0; i < count; i++)
            {
                Material mat = entry.materialOverrides != null && i < entry.materialOverrides.Length
                    ? entry.materialOverrides[i]
                    : null;

                if (mat == null && entry.materialPaths != null && i < entry.materialPaths.Length && !string.IsNullOrWhiteSpace(entry.materialPaths[i]))
                    mat = AssetDatabase.LoadAssetAtPath<Material>(entry.materialPaths[i]);

                result[i] = mat;
            }

            return result;
        }
    }
}
#endif
