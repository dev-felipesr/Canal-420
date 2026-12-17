using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Canal420.Core;
using Canal420.Interaction;
using Canal420.Player;
using Canal420.UI;
using Canal420.EditorTools;
using Object = UnityEngine.Object;

namespace Canal420.Tests.EditMode
{
    public abstract class Canal420EditModeTestBase
    {
        protected IDisposable testPrefsScope;
        protected string testSaveRootDir;
        protected IDisposable testSaveScope;

        [OneTimeSetUp]
        public void EnsureSampleSceneLoadedForTests()
        {
            if (GameObject.Find("Casa_Base") == null)
            {
                EditorSceneManager.OpenScene(Canal420AssetPaths.SampleScenePath, OpenSceneMode.Single);
            }
        }

        [SetUp]
        public void SetUpTestPreferencesIsolation()
        {
            testPrefsScope = PreferenceStore.OverrideForTests(new InMemoryPreferencesBackend());
            testSaveRootDir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "canal420_em_saves_" + Guid.NewGuid().ToString("N"));
            testSaveScope = Canal420.Core.Persistence.SaveStorageService.OverrideSaveRootForTests(testSaveRootDir);
        }

        [TearDown]
        public void TearDownTestPreferencesIsolation()
        {
            testSaveScope?.Dispose();
            testSaveScope = null;
            if (!string.IsNullOrEmpty(testSaveRootDir) && System.IO.Directory.Exists(testSaveRootDir))
            {
                try { System.IO.Directory.Delete(testSaveRootDir, true); }
                catch { }
            }
            testSaveRootDir = null;

            testPrefsScope?.Dispose();
            testPrefsScope = null;
        }
    }

    internal static class Canal420TestHelpers
    {
        internal static bool IsShadowBoxEnclosureName(string n)
        {
            return n.StartsWith("ShadowBox_") &&
                   (n.EndsWith("_Fundo") || n.EndsWith("_Sup") || n.EndsWith("_Inf") || n.EndsWith("_Min") || n.EndsWith("_Max"));
        }


        internal static void AssertBeamCoverage(Light source, Vector3 point)
        {
            Assert.IsNotNull(source);
            Assert.IsNotNull(source.cookie, source.name);
            Vector3 delta = point - source.transform.position;
            Assert.Less(delta.magnitude, source.range, $"{source.name} range at {point}");
            Assert.Less(Vector3.Angle(source.transform.forward, delta), source.spotAngle * 0.5f - 4f,
                $"{source.name} must clear the penumbra at {point}");
        }

        internal static void AssertCeilingLampState(Light l, bool expectedOn, string context)
        {
            AssertFixtureVisualState(l, expectedOn, "Estado_Ligado", "Estado_Desligado", context);
            Light halo = l.transform.parent.Find("Estado_Ligado")?.GetComponentInChildren<Light>(true);
            Assert.IsNotNull(halo, $"Missing HaloLight under {l.transform.parent.name}");
            Assert.AreEqual(expectedOn, halo.enabled, $"HaloLight enabled mismatch for {context}");
            if (!expectedOn) Assert.AreEqual(0f, halo.intensity, $"HaloLight intensity must be 0 when off ({context})");
            else
            {
                Assert.AreEqual(l.color, halo.color, context);
                Assert.AreEqual(l.intensity * DayManager.CeilingReturn, halo.intensity, 0.00051f, context);
            }
        }

        internal static void AssertFixtureVisualState(Light l, bool expectedOn, string onName, string offName, string context)
        {
            Assert.IsNotNull(l, $"Light missing for {context}");
            Assert.AreEqual(expectedOn, l.enabled, $"Light.enabled mismatch for {context}");
            if (!expectedOn) Assert.AreEqual(0f, l.intensity, $"Light.intensity must be 0 when off ({context})");
            Transform parent = l.transform.parent;
            Assert.IsNotNull(parent);
            Transform onTr = parent.Find(onName);
            Transform offTr = parent.Find(offName);
            Assert.IsNotNull(onTr, $"{parent.name} missing {onName}");
            Assert.IsNotNull(offTr, $"{parent.name} missing {offName}");
            Assert.AreEqual(expectedOn, onTr.gameObject.activeSelf, $"{parent.name}/{onName}.activeSelf mismatch for {context}");
            Assert.AreEqual(!expectedOn, offTr.gameObject.activeSelf, $"{parent.name}/{offName}.activeSelf mismatch for {context}");
        }


        internal static void AssertSubtreeNotBatchingStatic(Transform root, string label)
        {
            Transform[] nodes = root.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < nodes.Length; i++)
            {
                if (nodes[i] == null) continue;
                StaticEditorFlags flags = GameObjectUtility.GetStaticEditorFlags(nodes[i].gameObject);
                Assert.AreEqual(0, (int)(flags & StaticEditorFlags.BatchingStatic),
                    $"{label} child '{nodes[i].name}' must NOT have BatchingStatic flag.");
            }
        }

        internal static Bounds ComputeSafeWorldBoundsForTest(Renderer r)
        {
            if (r == null) return new Bounds(Vector3.zero, Vector3.zero);
            Mesh sharedMesh = null;
            if (r is SkinnedMeshRenderer smr)
            {
                sharedMesh = smr.sharedMesh;
            }
            else
            {
                MeshFilter mf = r.GetComponent<MeshFilter>();
                if (mf != null) sharedMesh = mf.sharedMesh;
            }

            if (sharedMesh != null)
            {
                Vector3[] verts = sharedMesh.vertices;
                Matrix4x4 m = r.transform.localToWorldMatrix;
                if (verts != null && verts.Length > 0)
                {
                    Bounds wb = new Bounds(m.MultiplyPoint3x4(verts[0]), Vector3.zero);
                    for (int i = 1; i < verts.Length; i++)
                    {
                        wb.Encapsulate(m.MultiplyPoint3x4(verts[i]));
                    }
                    return wb;
                }
            }
            return r.bounds;
        }

        internal static void ReferencePsychedelic(float p, float nx, float ny, float t, out float r, out float g, out float b)
        {
            float dx = (nx - 0.5f) * 1.333f;
            float dy = ny - 0.5f;
            float rad = Mathf.Sqrt(dx * dx + dy * dy);
            float ang = Mathf.Atan2(dy, dx);
            float meltY = p * 0.24f * Mathf.Sin(nx * 24f - t * 3.4f) * (0.5f + 0.5f * Mathf.Cos(nx * 9f + t));
            float warpAng = ang + 0.42f * Mathf.Sin(rad * 11f - t * 2.2f);
            float warpRad = rad + meltY + 0.065f * Mathf.Sin(warpAng * 6f + t * 2.8f);
            float blobA = Mathf.Exp(-(((nx - (0.5f + 0.19f * Mathf.Sin(t * 1.4f))) * 3.1f) * ((nx - (0.5f + 0.19f * Mathf.Sin(t * 1.4f))) * 3.1f) +
                                      ((ny - (0.5f + 0.16f * Mathf.Cos(t * 1.1f))) * 3.4f) * ((ny - (0.5f + 0.16f * Mathf.Cos(t * 1.1f))) * 3.4f)));
            float blobB = Mathf.Exp(-(((nx - (0.5f - 0.22f * Mathf.Cos(t * 1.7f))) * 3.4f) * ((nx - (0.5f - 0.22f * Mathf.Cos(t * 1.7f))) * 3.4f) +
                                      ((ny - (0.5f - 0.14f * Mathf.Sin(t * 1.5f))) * 3.0f) * ((ny - (0.5f - 0.14f * Mathf.Sin(t * 1.5f))) * 3.0f)));
            float ring = Mathf.Sin(warpRad * (22f + p * 8f) - t * (3.8f + p * 4.2f) + warpAng * 2f + (blobA - blobB) * 3.2f);
            float ribbon = Mathf.Cos(dx * 11f + Mathf.Sin(dy * 9f - t * 2.5f) * 2.2f + t * 1.9f);
            float oil = 0.5f + 0.5f * Mathf.Sin((ring + ribbon) * 2.0f + (blobA + blobB) * 2.4f + Mathf.Cos(warpAng * 5f - t * 1.7f));
            float hue = Mathf.Repeat(oil * 0.72f + t * 0.18f + rad * 0.52f + blobA * 0.14f, 1f);
            Color acid = Color.HSVToRGB(hue, 0.94f, 0.48f + 0.50f * oil);
            if (p < 0.38f) { r = acid.r; g = acid.g; b = acid.b; return; }
            if (p < 0.76f)
            {
                float rot = Mathf.Lerp(0f, 0.82f, (p - 0.38f) / 0.38f);
                r = Mathf.Lerp(acid.r, acid.r * 0.76f + 0.24f * oil, rot);
                g = Mathf.Lerp(acid.g, acid.g * 0.28f, rot);
                b = Mathf.Lerp(acid.b, acid.b * 0.52f, rot);
                float figureSway = 0.50f + 0.025f * Mathf.Sin(t * 2.1f + ny * 5f);
                float figureWidth = 0.085f + (0.72f - ny) * 0.11f;
                if (ny < 0.78f && Mathf.Abs(nx - figureSway) < figureWidth && rot > 0.25f)
                {
                    float bodyMask = 0.48f * Mathf.Clamp01((rot - 0.25f) / 0.50f);
                    r = Mathf.Lerp(r, 0.04f, bodyMask);
                    g = Mathf.Lerp(g, 0.02f, bodyMask);
                    b = Mathf.Lerp(b, 0.06f, bodyMask);
                }
                float edgeDark = Mathf.SmoothStep(0.38f, 0.86f, rad) * rot * 0.55f;
                r *= (1f - edgeDark);
                g *= (1f - edgeDark);
                b *= (1f - edgeDark);
                return;
            }
            float strobeBeat = Mathf.Repeat(t * 4.0f, 1f);
            if (strobeBeat > 0.88f)
            {
                r = 0.04f; g = 0.02f; b = 0.02f;
                bool openDoor = nx > 0.37f && nx < 0.63f && ny > 0.10f && ny < 0.88f;
                bool doorThreshold = nx > 0.42f && nx < 0.58f && ny > 0.12f && ny < 0.84f;
                bool doorwayShadow = Mathf.Abs(nx - 0.50f) < 0.07f && ny > 0.12f && ny < 0.68f;
                if (doorwayShadow) { r = 0.01f; g = 0.01f; b = 0.02f; }
                else if (doorThreshold) { r = 0.96f; g = 0.16f; b = 0.14f; }
                else if (openDoor) { r = 0.52f; g = 0.08f; b = 0.08f; }
                else if (ny < 0.12f) { r = 0.24f; g = 0.04f; b = 0.04f; }
                return;
            }
            float vortex = Mathf.Pow(oil, 1.55f);
            float pulseWave = 0.5f + 0.5f * Mathf.Sin(t * 7.0f + rad * 11f);
            r = 0.16f + 0.62f * vortex + 0.12f * acid.r;
            g = 0.02f + 0.07f * acid.g;
            b = 0.08f + 0.36f * pulseWave + 0.14f * acid.b;
            float doorWidth = 0.11f + 0.04f * Mathf.Sin(t * 2.6f);
            bool inDoorVoid = Mathf.Abs(nx - 0.50f) < doorWidth && ny > 0.12f && ny < 0.86f;
            if (inDoorVoid)
            {
                float depthShade = Mathf.SmoothStep(0.0f, doorWidth, Mathf.Abs(nx - 0.50f));
                float voidMask = Mathf.Lerp(0.92f, 0.42f, depthShade);
                r = Mathf.Lerp(r, 0.02f, voidMask);
                g = Mathf.Lerp(g, 0.01f, voidMask);
                b = Mathf.Lerp(b, 0.03f, voidMask);
            }
        }


        internal static void AssertMeshAssetAssigned(Transform root, string relativePath, string expectedMeshName)
        {
            Transform tr = root.Find(relativePath);
            if (tr == null)
            {
                string[] parts = relativePath.Split('/');
                Transform cur = FindChildRecursive(root, parts[0]);
                for (int i = 1; i < parts.Length && cur != null; i++)
                {
                    cur = cur.Find(parts[i]);
                }
                tr = cur;
            }
            Assert.IsNotNull(tr, $"Expected upgraded object '{relativePath}' not found under '{root.name}'.");
            MeshFilter mf = tr.GetComponent<MeshFilter>();
            Assert.IsNotNull(mf, $"MeshFilter missing on '{relativePath}'.");
            Assert.IsNotNull(mf.sharedMesh, $"sharedMesh null on '{relativePath}'.");
            Assert.AreEqual(expectedMeshName, mf.sharedMesh.name,
                $"Object '{relativePath}' expected custom mesh '{expectedMeshName}', found '{mf.sharedMesh.name}'.");
        }

        internal static void AssertWorldPosApprox(string objName, Vector3 expectedWorld)
        {
            GameObject go = FindInActiveOrInactive(objName);
            Assert.IsNotNull(go, $"Locked geometry object '{objName}' not found.");
            Assert.LessOrEqual(Vector3.Distance(go.transform.position, expectedWorld), 0.01f,
                $"Geometry '{objName}' shifted unexpectedly! Expected {expectedWorld}, actual {go.transform.position}.");
        }

        internal static GameObject FindInactiveRoot(string name)
        {
            Scene active = SceneManager.GetActiveScene();
            GameObject[] roots = active.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                if (roots[i].name == name) return roots[i];
            }
            return null;
        }


        internal static void AssertEditablePropsAndGameBatches()
        {
            foreach (var renderer in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include))
                Assert.IsFalse(renderer.name.StartsWith("Lote_", StringComparison.Ordinal), renderer.name);
            var umbrella = GameObject.Find("Cabideiro_Entrada")?.transform.Find("Guarda_Chuva");
            Assert.IsNotNull(umbrella);
            Assert.IsNotNull(umbrella.GetComponent<PropSelectionRoot>());
            Assert.IsNotNull(umbrella.Find("Cabo_J_Curvo"));
            Assert.IsNotNull(umbrella.Find("Tecido_Fechado"));
            Assert.IsNotNull(umbrella.Find("Ponteira_Guarda_Chuva"));
            foreach (var part in umbrella.GetComponentsInChildren<MeshRenderer>(true))
                Assert.IsTrue(part.enabled, part.name);

            // Exercise the real processor without touching the editable scene or the user's undo stack.
            Scene preview = EditorSceneManager.OpenPreviewScene(Canal420AssetPaths.SampleScenePath);
            try
            {
                new Canal420ProcessGameScene().OnProcessScene(preview, null);
                AssertGameBatches(preview);
            }
            finally
            {
                foreach (var root in preview.GetRootGameObjects())
                foreach (var filter in root.GetComponentsInChildren<MeshFilter>(true))
                    if (filter.name.StartsWith("Lote_", StringComparison.Ordinal) && !EditorUtility.IsPersistent(filter.sharedMesh))
                        Object.DestroyImmediate(filter.sharedMesh);
                EditorSceneManager.ClosePreviewScene(preview);
            }
        }

        internal static void AssertGameBatches(Scene scene)
        {
            var batchNames = new HashSet<string>(StringComparer.Ordinal);
            foreach (GameObject root in scene.GetRootGameObjects())
            foreach (MeshRenderer renderer in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (!renderer.name.StartsWith("Lote_", StringComparison.Ordinal)) continue;
                Assert.IsTrue(batchNames.Add(renderer.name), $"Duplicate room batch after rebuild: {renderer.name}");
                Assert.IsTrue(renderer.enabled, renderer.name);
                // Converting an exact edge into AABB center +/- extents can round it outwards
                // by a few ULPs. Only the assertion allows a 0.01 mm margin at room boundaries.
                Bounds bounds = renderer.bounds;
                bounds.Expand(-0.00002f);
                string room = Canal420GreyboxBuilder.DecorationRoom(bounds.min);
                Assert.IsNotNull(room, renderer.name);
                Assert.AreEqual(room, Canal420GreyboxBuilder.DecorationRoom(bounds.max), renderer.name);
                StringAssert.StartsWith("Lote_" + room + "_", renderer.name);
                Assert.AreNotEqual(0, (int)(GameObjectUtility.GetStaticEditorFlags(renderer.gameObject) & StaticEditorFlags.BatchingStatic), renderer.name);
                Assert.IsNull(renderer.GetComponent<Collider>(), renderer.name);
                Assert.AreEqual(1, renderer.sharedMaterials.Length, renderer.name);
                var mesh = renderer.GetComponent<MeshFilter>().sharedMesh;
                if (renderer.isPartOfStaticBatch)
                {
                    // Unity packs several renderers into one mesh after scene processing.
                    // Validate this renderer's slice, not the size of that shared buffer.
                    var batch = new SerializedObject(renderer).FindProperty("m_StaticBatchInfo");
                    Assert.IsNotNull(batch, renderer.name);
                    Assert.AreEqual(1, batch.FindPropertyRelative("subMeshCount").intValue, renderer.name);
                    Assert.That(batch.FindPropertyRelative("firstSubMesh").intValue, Is.InRange(0, mesh.subMeshCount - 1), renderer.name);
                }
                else
                {
                    Assert.AreEqual(1, mesh.subMeshCount, renderer.name);
                }
            }
            Assert.Greater(batchNames.Count, 0, "Expected room-local decoration batches.");
        }


        internal static float[] ReadMonoPcm16WavSamples(string filePath, out int sampleRate)
        {
            byte[] bytes = File.ReadAllBytes(filePath);
            Assert.Greater(bytes.Length, 44, $"WAV file too small: {filePath}");
            sampleRate = BitConverter.ToInt32(bytes, 24);
            int channels = BitConverter.ToInt16(bytes, 22);
            int bitsPerSample = BitConverter.ToInt16(bytes, 34);
            Assert.AreEqual(16, bitsPerSample, $"Expected 16-bit PCM WAV: {filePath}");

            // Locate 'data' chunk robustly
            int pos = 12;
            int dataOffset = -1;
            int dataSize = 0;
            while (pos + 8 <= bytes.Length)
            {
                string id = System.Text.Encoding.ASCII.GetString(bytes, pos, 4);
                int chunkSize = BitConverter.ToInt32(bytes, pos + 4);
                if (id == "data")
                {
                    dataOffset = pos + 8;
                    dataSize = Math.Min(chunkSize, bytes.Length - dataOffset);
                    break;
                }
                pos += 8 + chunkSize + (chunkSize & 1);
            }
            Assert.Greater(dataOffset, 0, $"WAV missing data chunk: {filePath}");

            int frameBytes = channels * 2;
            int frameCount = dataSize / frameBytes;
            float[] result = new float[frameCount];
            for (int i = 0; i < frameCount; i++)
            {
                short val = BitConverter.ToInt16(bytes, dataOffset + i * frameBytes);
                result[i] = val / 32768f;
            }
            return result;
        }

        internal static double MeasureGoertzelPower(float[] samples, int sr, double targetHz, int startIdx, int windowLen)
        {
            int n = Math.Min(windowLen, samples.Length - startIdx);
            if (n <= 0) return 0.0;
            double k = Math.Round(n * targetHz / sr);
            double w = (2.0 * Math.PI * k) / n;
            double coeff = 2.0 * Math.Cos(w);
            double s0 = 0.0, s1 = 0.0, s2 = 0.0;
            for (int i = 0; i < n; i++)
            {
                double hann = 0.5 - 0.5 * Math.Cos((2.0 * Math.PI * i) / n);
                s0 = samples[startIdx + i] * hann + coeff * s1 - s2;
                s2 = s1;
                s1 = s0;
            }
            return s1 * s1 + s2 * s2 - coeff * s1 * s2;
        }

        internal static GameObject FindInActiveOrInactive(string name)
        {
            Scene active = SceneManager.GetActiveScene();
            GameObject[] roots = active.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                Transform found = FindChildRecursive(roots[i].transform, name);
                if (found != null) return found.gameObject;
            }
            return null;
        }

        internal static Transform FindChildRecursive(Transform root, string exactName)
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

        internal static Light FindLight(Light[] lights, string nameFragment)
        {
            for (int i = 0; i < lights.Length; i++)
            {
                Light l = lights[i];
                if (l == null) continue;
                string fullName = l.transform.parent != null ? $"{l.transform.parent.name}_{l.name}" : l.name;
                if (fullName.ToLowerInvariant().Contains(nameFragment.ToLowerInvariant()))
                    return l;
            }
            Assert.Fail($"Light matching '{nameFragment}' not found.");
            return null;
        }


        internal static void WarmUpCustomShadersForSrpBatcher(string[] shaderNames)
        {
            RenderTexture prevActive = RenderTexture.active;
            RenderTexture rt = null;
            GameObject camObj = null;
            GameObject lightObj = null;
            var tempObjects = new List<GameObject>();
            var tempMaterials = new List<Material>();
            Mesh quadMesh = null;

            try
            {
                rt = new RenderTexture(64, 64, 24, RenderTextureFormat.ARGB32)
                {
                    hideFlags = HideFlags.HideAndDontSave
                };
                rt.Create();

                camObj = new GameObject("__Test_SRP_Warmup_Cam")
                {
                    hideFlags = HideFlags.HideAndDontSave
                };
                camObj.transform.position = new Vector3(0f, -450f, -4f);
                camObj.transform.rotation = Quaternion.identity;
                Camera cam = camObj.AddComponent<Camera>();
                cam.enabled = false;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = Color.black;
                cam.nearClipPlane = 0.1f;
                cam.farClipPlane = 20f;
                cam.cullingMask = 1;
                cam.targetTexture = rt;

                lightObj = new GameObject("__Test_SRP_Warmup_Light")
                {
                    hideFlags = HideFlags.HideAndDontSave
                };
                lightObj.transform.position = new Vector3(0f, -448f, -3f);
                lightObj.transform.rotation = Quaternion.Euler(35f, 15f, 0f);
                Light dirLight = lightObj.AddComponent<Light>();
                dirLight.type = LightType.Directional;
                dirLight.shadows = LightShadows.Hard;
                dirLight.intensity = 1f;

                quadMesh = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
                if (quadMesh == null)
                {
                    GameObject tmpPrim = GameObject.CreatePrimitive(PrimitiveType.Quad);
                    quadMesh = tmpPrim.GetComponent<MeshFilter>().sharedMesh;
                    Object.DestroyImmediate(tmpPrim);
                }

                for (int i = 0; i < shaderNames.Length; i++)
                {
                    Shader sh = Shader.Find(shaderNames[i]);
                    if (sh == null) continue;

                    Material mat = new Material(sh)
                    {
                        hideFlags = HideFlags.HideAndDontSave
                    };
                    tempMaterials.Add(mat);

                    GameObject quad = new GameObject($"__Test_SRP_Quad_{i}")
                    {
                        hideFlags = HideFlags.HideAndDontSave
                    };
                    quad.layer = 0;
                    quad.transform.position = new Vector3((i - 2.5f) * 0.4f, -450f, 0f);
                    quad.transform.localScale = Vector3.one * 0.35f;
                    MeshFilter mf = quad.AddComponent<MeshFilter>();
                    mf.sharedMesh = quadMesh;
                    MeshRenderer mr = quad.AddComponent<MeshRenderer>();
                    mr.sharedMaterial = mat;
                    mr.shadowCastingMode = ShadowCastingMode.On;
                    mr.receiveShadows = true;
                    tempObjects.Add(quad);
                }

                cam.Render();
            }
            finally
            {
                RenderTexture.active = prevActive;
                if (camObj != null) Object.DestroyImmediate(camObj);
                if (lightObj != null) Object.DestroyImmediate(lightObj);
                for (int i = 0; i < tempObjects.Count; i++)
                {
                    if (tempObjects[i] != null) Object.DestroyImmediate(tempObjects[i]);
                }
                for (int i = 0; i < tempMaterials.Count; i++)
                {
                    if (tempMaterials[i] != null) Object.DestroyImmediate(tempMaterials[i]);
                }
                if (rt != null)
                {
                    rt.Release();
                    Object.DestroyImmediate(rt);
                }
            }
        }

        internal static bool AuditShaderSourceUnityPerMaterialStatic(string shaderSource, string shaderName, out string detail)
        {
            if (string.IsNullOrWhiteSpace(shaderSource))
            {
                detail = "Shader source is empty.";
                return false;
            }

            string stripped = StripHlslComments(shaderSource);
            var includeMacros = new Dictionary<string, string>(StringComparer.Ordinal);
            var includeRawParts = new List<string>();

            var includeMatches = Regex.Matches(stripped, @"\bHLSLINCLUDE\b([\s\S]*?)\bENDHLSL\b");
            for (int i = 0; i < includeMatches.Count; i++)
            {
                string includeBody = includeMatches[i].Groups[1].Value;
                if (!VerifyNoNonPackageIncludes(includeBody, shaderName, "HLSLINCLUDE", out detail))
                    return false;

                string withoutDefines = ExtractMacrosFromHlslBlock(includeBody, includeMacros);
                includeRawParts.Add(withoutDefines);
            }

            var includeCbuffers = new List<string>();
            for (int i = 0; i < includeRawParts.Count; i++)
            {
                string expandedInclude = ExpandHlslMacros(includeRawParts[i], includeMacros);
                ExtractUnityPerMaterialBlocks(expandedInclude, includeCbuffers);
            }

            List<string> passBlocks = ExtractPassBlocks(stripped);
            if (passBlocks.Count == 0)
            {
                detail = $"No Pass blocks found in shader '{shaderName}'.";
                return false;
            }

            List<string> baselineFields = null;
            string baselinePassName = null;

            for (int p = 0; p < passBlocks.Count; p++)
            {
                string passText = passBlocks[p];
                Match nameMatch = Regex.Match(passText, @"\bName\s+""([^""]+)""");
                string passName = nameMatch.Success ? nameMatch.Groups[1].Value : $"Pass#{p}";

                var hlslMatches = Regex.Matches(passText, @"\bHLSLPROGRAM\b([\s\S]*?)\bENDHLSL\b");
                if (hlslMatches.Count == 0)
                {
                    detail = $"Pass '{passName}' in '{shaderName}' has no HLSLPROGRAM/ENDHLSL block.";
                    return false;
                }

                var passMacros = new Dictionary<string, string>(includeMacros, StringComparer.Ordinal);
                var passRawBodies = new List<string>(hlslMatches.Count);
                for (int h = 0; h < hlslMatches.Count; h++)
                {
                    string rawBody = hlslMatches[h].Groups[1].Value;
                    if (!VerifyNoNonPackageIncludes(rawBody, shaderName, passName, out detail))
                        return false;

                    passRawBodies.Add(ExtractMacrosFromHlslBlock(rawBody, passMacros));
                }

                var passCbuffers = new List<string>();
                for (int i = 0; i < includeCbuffers.Count; i++)
                {
                    passCbuffers.Add(ExpandHlslMacros(includeCbuffers[i], passMacros));
                }
                for (int h = 0; h < passRawBodies.Count; h++)
                {
                    string hlslBody = ExpandHlslMacros(passRawBodies[h], passMacros);
                    ExtractUnityPerMaterialBlocks(hlslBody, passCbuffers);
                }

                if (passCbuffers.Count == 0)
                {
                    detail = $"Pass '{passName}' in '{shaderName}' is missing CBUFFER_START(UnityPerMaterial).";
                    return false;
                }

                if (passCbuffers.Count > 1)
                {
                    detail = $"Pass '{passName}' in '{shaderName}' has {passCbuffers.Count} UnityPerMaterial CBUFFER blocks (expected exactly 1).";
                    return false;
                }

                if (!ParseCbufferFieldDeclarations(passCbuffers[0], out List<string> fields, out string parseError))
                {
                    detail = $"Pass '{passName}' in '{shaderName}': {parseError}";
                    return false;
                }

                if (fields.Count == 0)
                {
                    detail = $"Pass '{passName}' in '{shaderName}' has an empty UnityPerMaterial CBUFFER.";
                    return false;
                }

                if (baselineFields == null)
                {
                    baselineFields = fields;
                    baselinePassName = passName;
                }
                else
                {
                    if (baselineFields.Count != fields.Count)
                    {
                        detail = $"Pass '{passName}' in '{shaderName}' has {fields.Count} UnityPerMaterial field(s), while '{baselinePassName}' has {baselineFields.Count}.";
                        return false;
                    }

                    for (int f = 0; f < fields.Count; f++)
                    {
                        if (!string.Equals(baselineFields[f], fields[f], StringComparison.Ordinal))
                        {
                            detail = $"Pass '{passName}' in '{shaderName}' differs at UnityPerMaterial field #{f}: '{fields[f]}' vs '{baselinePassName}' '{baselineFields[f]}'.";
                            return false;
                        }
                    }
                }
            }

            detail = $"Verified {passBlocks.Count} pass(es) with {baselineFields.Count} identical UnityPerMaterial field(s).";
            return true;
        }

        internal static bool VerifyNoNonPackageIncludes(string hlslBlock, string shaderName, string contextName, out string detail)
        {
            var incMatches = Regex.Matches(
                hlslBlock,
                @"^\s*#(?:include|include_with_pragmas)\s+""([^""]+)""",
                RegexOptions.Multiline);
            for (int i = 0; i < incMatches.Count; i++)
            {
                string incPath = incMatches[i].Groups[1].Value.Trim();
                if (!incPath.StartsWith("Packages/", StringComparison.OrdinalIgnoreCase))
                {
                    detail = $"Unresolved project-local #include \"{incPath}\" in '{shaderName}' ({contextName}); static UnityPerMaterial audit rejects non-Packages includes.";
                    return false;
                }
            }
            detail = null;
            return true;
        }

        internal static string StripHlslComments(string src)
        {
            var sb = new StringBuilder(src.Length);
            bool inString = false;
            bool inLineComment = false;
            bool inBlockComment = false;

            for (int i = 0; i < src.Length; i++)
            {
                char c = src[i];
                char next = i + 1 < src.Length ? src[i + 1] : '\0';

                if (inLineComment)
                {
                    if (c == '\r' || c == '\n')
                    {
                        inLineComment = false;
                        sb.Append(c);
                    }
                    continue;
                }

                if (inBlockComment)
                {
                    if (c == '*' && next == '/')
                    {
                        inBlockComment = false;
                        i++;
                    }
                    else if (c == '\r' || c == '\n')
                    {
                        sb.Append(c);
                    }
                    continue;
                }

                if (inString)
                {
                    sb.Append(c);
                    if (c == '\\' && i + 1 < src.Length)
                    {
                        sb.Append(src[++i]);
                    }
                    else if (c == '"')
                    {
                        inString = false;
                    }
                    continue;
                }

                if (c == '"')
                {
                    inString = true;
                    sb.Append(c);
                    continue;
                }

                if (c == '/' && next == '/')
                {
                    inLineComment = true;
                    i++;
                    continue;
                }

                if (c == '/' && next == '*')
                {
                    inBlockComment = true;
                    i++;
                    continue;
                }

                sb.Append(c);
            }

            return sb.ToString();
        }

        internal static string ExtractMacrosFromHlslBlock(string block, Dictionary<string, string> macros)
        {
            string normalized = block.Replace("\r\n", "\n");
            string[] lines = normalized.Split('\n');
            var remaining = new StringBuilder();

            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i];
                Match defMatch = Regex.Match(line, @"^\s*#define\s+([A-Za-z_][A-Za-z0-9_]*)\s*(.*)$");
                if (defMatch.Success)
                {
                    string macroName = defMatch.Groups[1].Value;
                    var body = new StringBuilder();
                    string tail = defMatch.Groups[2].Value;
                    while (true)
                    {
                        string trimmedEnd = tail.TrimEnd();
                        bool continues = trimmedEnd.EndsWith("\\", StringComparison.Ordinal);
                        if (continues)
                        {
                            body.AppendLine(trimmedEnd.Substring(0, trimmedEnd.Length - 1));
                            if (i + 1 < lines.Length)
                            {
                                i++;
                                tail = lines[i];
                                continue;
                            }
                        }
                        else
                        {
                            body.AppendLine(tail);
                        }
                        break;
                    }
                    macros[macroName] = body.ToString();
                }
                else
                {
                    remaining.AppendLine(line);
                }
            }

            return remaining.ToString();
        }

        internal static string ExpandHlslMacros(string hlsl, Dictionary<string, string> macros)
        {
            string expanded = hlsl;
            for (int pass = 0; pass < 3; pass++)
            {
                bool changed = false;
                foreach (var kv in macros)
                {
                    string next = Regex.Replace(expanded, $@"\b{Regex.Escape(kv.Key)}\b", kv.Value);
                    if (!string.Equals(next, expanded, StringComparison.Ordinal))
                    {
                        expanded = next;
                        changed = true;
                    }
                }
                if (!changed) break;
            }
            return expanded;
        }

        internal static void ExtractUnityPerMaterialBlocks(string hlsl, List<string> target)
        {
            var matches = Regex.Matches(hlsl, @"CBUFFER_START\s*\(\s*UnityPerMaterial\s*\)([\s\S]*?)CBUFFER_END");
            for (int i = 0; i < matches.Count; i++)
            {
                target.Add(matches[i].Groups[1].Value);
            }
        }

        internal static List<string> ExtractPassBlocks(string shaderSource)
        {
            var passes = new List<string>();
            var passMatches = Regex.Matches(shaderSource, @"\bPass\b\s*\{");
            for (int i = 0; i < passMatches.Count; i++)
            {
                int openBraceIdx = passMatches[i].Index + passMatches[i].Length - 1;
                int depth = 0;
                int endIdx = -1;
                for (int k = openBraceIdx; k < shaderSource.Length; k++)
                {
                    char c = shaderSource[k];
                    if (c == '{') depth++;
                    else if (c == '}')
                    {
                        depth--;
                        if (depth == 0)
                        {
                            endIdx = k;
                            break;
                        }
                    }
                }

                if (endIdx > openBraceIdx)
                {
                    passes.Add(shaderSource.Substring(openBraceIdx + 1, endIdx - openBraceIdx - 1));
                }
            }
            return passes;
        }

        internal static bool ParseCbufferFieldDeclarations(string cbufferBody, out List<string> fields, out string error)
        {
            fields = new List<string>();
            error = null;

            string normalized = cbufferBody.Replace("\r\n", "\n");
            string[] lines = normalized.Split('\n');
            var cleaned = new StringBuilder(normalized.Length);

            for (int i = 0; i < lines.Length; i++)
            {
                string trimmed = lines[i].Trim();
                if (string.IsNullOrEmpty(trimmed))
                    continue;

                if (trimmed.StartsWith("#", StringComparison.Ordinal))
                {
                    if (Regex.IsMatch(trimmed, @"^#\s*(if|ifdef|ifndef|elif|else|endif)\b"))
                    {
                        error = $"Conditional preprocessor directive '{trimmed}' inside UnityPerMaterial CBUFFER is prohibited.";
                        return false;
                    }
                    continue;
                }

                cleaned.AppendLine(trimmed);
            }

            string[] statements = cleaned.ToString().Split(';');
            for (int i = 0; i < statements.Length; i++)
            {
                string stmt = Regex.Replace(statements[i], @"\s+", " ").Trim();
                if (string.IsNullOrEmpty(stmt))
                    continue;
                fields.Add(stmt);
            }
            return true;
        }


        internal sealed class FakeModalEnvironment : ModalCoordinator.IModalEnvironment
        {
            public int FrameCount { get; set; } = 100;
            public float TimeScale { get; set; } = 1f;
            public bool AudioPaused { get; set; } = false;
            public bool CanMove { get; set; } = true;
            public bool CanLook { get; set; } = true;
            public bool CursorLocked { get; set; } = true;
            public bool IsRestrictedLook { get; set; } = false;
            public float LastSuppressSeconds { get; private set; } = -1f;

            public void CapturePlayerControls(PlayerController player, out bool canMove, out bool canLook, out bool cursorLocked)
            {
                canMove = CanMove;
                canLook = CanLook;
                cursorLocked = CursorLocked;
            }

            public void SetPlayerControlsDisabled(PlayerController player)
            {
                CanMove = false;
                CanLook = false;
                CursorLocked = false;
            }

            public void RestorePlayerControls(PlayerController player, bool savedCanMove, bool savedCanLook, bool savedCursorLocked, bool isTvCutsceneActive)
            {
                CanMove = savedCanMove && !IsRestrictedLook && !isTvCutsceneActive;
                CanLook = savedCanLook;
                CursorLocked = savedCursorLocked || savedCanLook;
            }

            public void SetCursorUnlocked() => CursorLocked = false;
            public void SetCursorLocked() => CursorLocked = true;
            public void SuppressInteractionBriefly(float seconds) => LastSuppressSeconds = seconds;
        }

    }
}
