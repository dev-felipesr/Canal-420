#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Rendering;
using Canal420.Core;
using Canal420.Events;

namespace Canal420.EditorTools
{
    public static partial class Canal420GreyboxBuilder
    {
        private const string CharacterTexFolder = Canal420AssetPaths.CharacterTexturesFolder;
        private const string CharacterModelsFolder = Canal420AssetPaths.CharacterModelsFolder;
        private const string CharacterAnimsFolder = Canal420AssetPaths.CharacterAnimationsFolder;
        private const string CharacterAnimatorControllerPath = Canal420AssetPaths.CharacterAnimatorControllerPath;

        private struct CharacterMaterials
        {
            public Material margaretFace;
            public Material childFace;
            public Material cianFace;
            public Material hairDark;
            public Material nightgownCloth;
            public Material childGownCloth;
        }

        private class SkinnedMeshAccumulator
        {
            public readonly List<Vector3> verts = new List<Vector3>(1600);
            public readonly List<Vector2> uvs = new List<Vector2>(1600);
            public readonly List<Color> colors = new List<Color>(1600);
            public readonly List<BoneWeight> weights = new List<BoneWeight>(1600);
            public readonly List<List<int>> submeshTris = new List<List<int>>();

            public SkinnedMeshAccumulator(int submeshCount)
            {
                for (int i = 0; i < submeshCount; i++)
                {
                    submeshTris.Add(new List<int>(1024));
                }
            }

            public int AddVertex(Vector3 pos, Vector2 uv, Color col, BoneWeight bw)
            {
                int idx = verts.Count;
                verts.Add(pos);
                uvs.Add(uv);
                colors.Add(col);
                weights.Add(NormalizeBoneWeight(bw));
                return idx;
            }

            public void AddTri(int submesh, int i0, int i1, int i2)
            {
                submeshTris[submesh].Add(i0);
                submeshTris[submesh].Add(i1);
                submeshTris[submesh].Add(i2);
            }
        }

        private static BoneWeight MakeBoneWeight(int b0, float w0, int b1 = 0, float w1 = 0f, int b2 = 0, float w2 = 0f)
        {
            return NormalizeBoneWeight(new BoneWeight
            {
                boneIndex0 = b0,
                weight0 = Mathf.Max(0f, w0),
                boneIndex1 = b1,
                weight1 = Mathf.Max(0f, w1),
                boneIndex2 = b2,
                weight2 = Mathf.Max(0f, w2),
                boneIndex3 = 0,
                weight3 = 0f
            });
        }

        private static BoneWeight NormalizeBoneWeight(BoneWeight bw)
        {
            float sum = bw.weight0 + bw.weight1 + bw.weight2 + bw.weight3;
            if (sum <= 1e-5f)
            {
                bw.boneIndex0 = 0;
                bw.weight0 = 1f;
                bw.weight1 = 0f;
                bw.weight2 = 0f;
                bw.weight3 = 0f;
                return bw;
            }
            float inv = 1f / sum;
            bw.weight0 *= inv;
            bw.weight1 *= inv;
            bw.weight2 *= inv;
            bw.weight3 *= inv;
            return bw;
        }

        private static void EnsureCharacterAssetFolders()
        {
            Canal420AssetPaths.EnsureFolderExists(CharacterTexFolder);
            Canal420AssetPaths.EnsureFolderExists(CharacterAnimsFolder);
        }

        private static int cachedCharacterMaterialsFrame = -1;
        private static CharacterMaterials cachedCharacterMaterials;

        private static CharacterMaterials EnsureCharacterMaterials(GreyboxPalette pal)
        {
            int curFrame = Time.frameCount;
            if (cachedCharacterMaterialsFrame == curFrame &&
                cachedCharacterMaterials.margaretFace != null &&
                cachedCharacterMaterials.childFace != null &&
                cachedCharacterMaterials.cianFace != null &&
                cachedCharacterMaterials.hairDark != null &&
                cachedCharacterMaterials.nightgownCloth != null &&
                cachedCharacterMaterials.childGownCloth != null)
            {
                return cachedCharacterMaterials;
            }

            EnsureCharacterAssetFolders();

            Shader litShader = AssetDatabase.LoadAssetAtPath<Shader>(Canal420AssetPaths.LowPolyDirtyLitShaderPath);
            if (litShader == null) litShader = Shader.Find("Universal Render Pipeline/Lit");
            if (litShader == null) litShader = Shader.Find("Standard");
            Shader texShader = Shader.Find("Universal Render Pipeline/Lit");
            if (texShader == null) texShader = litShader;

            Texture2D margFaceTex = CreateOrLoadPS1FaceTexture("Tex_Char_Margaret_Face.png",
                skinBase: new Color(0.76f, 0.72f, 0.68f),
                socketDark: new Color(0.11f, 0.09f, 0.10f),
                lipTint: new Color(0.36f, 0.27f, 0.27f),
                cheekHollow: 0.24f,
                seed: 4211);

            Texture2D childFaceTex = CreateOrLoadPS1FaceTexture("Tex_Char_Child_Face.png",
                skinBase: new Color(0.74f, 0.71f, 0.68f),
                socketDark: new Color(0.13f, 0.11f, 0.12f),
                lipTint: new Color(0.42f, 0.34f, 0.34f),
                cheekHollow: 0.14f,
                seed: 4212);

            Texture2D cianFaceTex = CreateOrLoadPS1FaceTexture("Tex_Char_Cian_Face.png",
                skinBase: new Color(0.68f, 0.62f, 0.57f),
                socketDark: new Color(0.16f, 0.13f, 0.13f),
                lipTint: new Color(0.38f, 0.30f, 0.29f),
                cheekHollow: 0.22f,
                seed: 4213);

            Texture2D hairTex = CreateOrLoadSimpleStripeTexture("Tex_Char_Hair_Dark.png",
                baseCol: new Color(0.07f, 0.06f, 0.06f),
                streakCol: new Color(0.14f, 0.12f, 0.11f),
                seed: 4214);

            Texture2D gownTex = CreateOrLoadSimpleClothTexture("Tex_Char_Nightgown_PS1.png",
                baseCol: new Color(0.56f, 0.55f, 0.53f),
                foldCol: new Color(0.34f, 0.33f, 0.32f),
                seed: 4215);

            Texture2D childGownTex = CreateOrLoadSimpleClothTexture("Tex_Char_ChildGown_PS1.png",
                baseCol: new Color(0.52f, 0.50f, 0.52f),
                foldCol: new Color(0.33f, 0.31f, 0.33f),
                seed: 4216);

            cachedCharacterMaterials = new CharacterMaterials
            {
                margaretFace = CreateOrUpdateCharacterMaterial("M_Char_Margaret_Face", texShader, margFaceTex, Color.white, 0.12f),
                childFace = CreateOrUpdateCharacterMaterial("M_Char_Child_Face", texShader, childFaceTex, Color.white, 0.12f),
                cianFace = CreateOrUpdateCharacterMaterial("M_Char_Cian_Face", texShader, cianFaceTex, Color.white, 0.14f),
                hairDark = CreateOrUpdateCharacterMaterial("M_Char_Hair_Dark", texShader, hairTex, Color.white, 0.16f),
                nightgownCloth = CreateOrUpdateCharacterMaterial("M_Char_Nightgown_PS1", texShader, gownTex, Color.white, 0.08f),
                childGownCloth = CreateOrUpdateCharacterMaterial("M_Char_ChildGown_PS1", texShader, childGownTex, Color.white, 0.08f)
            };
            cachedCharacterMaterialsFrame = curFrame;
            return cachedCharacterMaterials;
        }

        private static Material CreateOrUpdateCharacterMaterial(string matName, Shader sh, Texture2D tex, Color tint, float smoothness)
        {
            string path = $"{MaterialsFolder}/{matName}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(sh) { name = matName };
                AssetDatabase.CreateAsset(mat, path);
            }
            else if (mat.shader != sh)
            {
                mat.shader = sh;
            }

            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
            mat.mainTexture = tex;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", tint);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", tint);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        /// <summary>
        /// Aged 256x256 face texture mapped onto the sculpted cranium UV
        /// (u=0.5 front center, v=0..1 chin to crown). Sunken shaded sockets, pale lips, zero cartoon shapes.
        /// </summary>
        private static Texture2D CreateOrLoadPS1FaceTexture(
            string fileName, Color skinBase, Color socketDark, Color lipTint, float cheekHollow, int seed)
        {
            string assetPath = $"{CharacterTexFolder}/{fileName}";
            string fullPath = Path.Combine(Directory.GetCurrentDirectory(), assetPath);

            const int size = 256;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color32[] px = new Color32[size * size];
            var rng = new System.Random(seed);

            for (int y = 0; y < size; y++)
            {
                float v = y / (float)(size - 1);
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)(size - 1);

                    float frontDist = Mathf.Abs(u - 0.5f);
                    float frontMask = 1f - SmoothStep01(0.18f, 0.34f, frontDist);

                    Color col = Color.Lerp(skinBase * 0.62f, skinBase, frontMask);

                    // Recessed dark eye sockets around u = 0.5 +- 0.068, v = 0.545
                    float dxL = (u - 0.432f) / 0.036f;
                    float dxR = (u - 0.568f) / 0.036f;
                    float dyEye = (v - 0.545f) / 0.048f;
                    float sockL = Mathf.Exp(-(dxL * dxL + dyEye * dyEye) * 1.45f);
                    float sockR = Mathf.Exp(-(dxR * dxR + dyEye * dyEye) * 1.45f);
                    float sockets = Mathf.Clamp01(sockL + sockR);

                    // Deep eyelid crease (zero glowing white dots or cartoon shapes)
                    float lidL = Mathf.Exp(-(((u - 0.432f) / 0.024f) * ((u - 0.432f) / 0.024f) + ((v - 0.540f) / 0.012f) * ((v - 0.540f) / 0.012f)));
                    float lidR = Mathf.Exp(-(((u - 0.568f) / 0.024f) * ((u - 0.568f) / 0.024f) + ((v - 0.540f) / 0.012f) * ((v - 0.540f) / 0.012f)));
                    float lids = Mathf.Clamp01(lidL + lidR);

                    // Subtle brow ridge overhang shadow above sockets
                    float browL = Mathf.Exp(-(((u - 0.432f) / 0.042f) * ((u - 0.432f) / 0.042f) + ((v - 0.605f) / 0.016f) * ((v - 0.605f) / 0.016f)));
                    float browR = Mathf.Exp(-(((u - 0.568f) / 0.042f) * ((u - 0.568f) / 0.042f) + ((v - 0.605f) / 0.016f) * ((v - 0.605f) / 0.016f)));
                    float brows = Mathf.Clamp01(browL + browR);

                    // Nasal bridge subtle shadow on sides
                    float noseSide = (Mathf.Exp(-(((u - 0.478f) / 0.014f) * ((u - 0.478f) / 0.014f)))
                                    + Mathf.Exp(-(((u - 0.522f) / 0.014f) * ((u - 0.522f) / 0.014f))))
                                    * Mathf.Exp(-(((v - 0.455f) / 0.065f) * ((v - 0.455f) / 0.065f)));

                    // Gaunt cheek hollows
                    float cheekL = Mathf.Exp(-(((u - 0.415f) / 0.042f) * ((u - 0.415f) / 0.042f) + ((v - 0.375f) / 0.068f) * ((v - 0.375f) / 0.068f)));
                    float cheekR = Mathf.Exp(-(((u - 0.585f) / 0.042f) * ((u - 0.585f) / 0.042f) + ((v - 0.375f) / 0.068f) * ((v - 0.375f) / 0.068f)));
                    float cheeks = Mathf.Clamp01(cheekL + cheekR) * cheekHollow;

                    // Pale somber mouth shadow at v = 0.285
                    float mx = (u - 0.50f) / 0.044f;
                    float my = (v - 0.285f) / 0.016f;
                    float mouth = Mathf.Exp(-(mx * mx + my * my) * 1.8f);

                    float scalpMask = SmoothStep01(0.76f, 0.88f, v);
                    float backHair = SmoothStep01(0.24f, 0.36f, frontDist);

                    col = Color.Lerp(col, socketDark, Mathf.Clamp01(sockets * 0.78f + lids * 0.58f + brows * 0.22f));
                    col = Color.Lerp(col, col * 0.74f, Mathf.Clamp01(noseSide * 0.32f + cheeks));
                    // Muted limbal ring, lower lid and lip line. These remain legible at close range
                    // without an emissive catchlight in a dark room.
                    float orbit = (frontDist - 0.064f) / 0.033f;
                    float lidHeight = 0.544f + 0.0035f * orbit + 0.002f * Mathf.Sign(u - 0.5f);
                    float lidDistance = (v - lidHeight) / 0.015f;
                    float aperture = 1f - SmoothStep01(0.46f, 1.12f, orbit * orbit + lidDistance * lidDistance);
                    float iris = 1f - SmoothStep01(0.65f, 1.12f, 6.2f * orbit * orbit + 0.6f * lidDistance * lidDistance);
                    Color eye = Color.Lerp(new Color(0.49f, 0.43f, 0.38f), socketDark * 0.28f, iris);
                    col = Color.Lerp(col, eye, aperture * 0.92f);
                    float lowerLid = Mathf.Exp(-Mathf.Pow((v - lidHeight + 0.022f) / 0.008f, 2f) - 2f * orbit * orbit);
                    col = Color.Lerp(col, skinBase, lowerLid * 0.46f);
                    float nostril = Mathf.Exp(-Mathf.Pow((frontDist - 0.018f) / 0.009f, 2f) - Mathf.Pow((v - 0.405f) / 0.010f, 2f));
                    float lipLine = Mathf.Exp(-Mathf.Pow((v - 0.289f + 0.014f * mx * mx) / 0.007f, 2f) - 0.8f * mx * mx);
                    col = Color.Lerp(col, lipTint, mouth * 0.82f);
                    col = Color.Lerp(col, socketDark, 0.58f * nostril + 0.78f * lipLine);
                    col = Color.Lerp(col, new Color(0.08f, 0.07f, 0.07f), Mathf.Clamp01(scalpMask * 0.90f + backHair * 0.78f));

                    // Oclusão pintada também funciona no Lit do rosto, que ignora COLOR.
                    float underEye = Mathf.Exp(-Mathf.Pow((frontDist - 0.068f) / 0.042f, 2f) - Mathf.Pow((v - 0.483f) / 0.034f, 2f));
                    float temple = Mathf.Exp(-Mathf.Pow((frontDist - 0.142f) / 0.06f, 2f) - Mathf.Pow((v - 0.57f) / 0.16f, 2f));
                    col = Color.Lerp(col, new Color(0.26f, 0.205f, 0.20f), 0.27f * underEye + 0.17f * temple);
                    col *= Mathf.Lerp(0.72f, 1f, SmoothStep01(0.08f, 0.29f, v));
                    float grain = ((float)rng.NextDouble() - 0.5f) * 0.038f;
                    col.r = Mathf.Clamp01(col.r + grain);
                    col.g = Mathf.Clamp01(col.g + grain);
                    col.b = Mathf.Clamp01(col.b + grain);
                    col.a = 1f;
                    px[y * size + x] = col;
                }
            }

            tex.SetPixels32(px);
            tex.Apply(false, false);
            File.WriteAllBytes(fullPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Default;
                importer.filterMode = FilterMode.Bilinear;
                importer.mipmapEnabled = true;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
        }

        private static Texture2D CreateOrLoadSimpleStripeTexture(string fileName, Color baseCol, Color streakCol, int seed)
        {
            string assetPath = $"{CharacterTexFolder}/{fileName}";
            string fullPath = Path.Combine(Directory.GetCurrentDirectory(), assetPath);

            const int size = 64;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color32[] px = new Color32[size * size];
            var rng = new System.Random(seed);

            float[] colWeights = new float[size];
            for (int x = 0; x < size; x++)
                colWeights[x] = (float)rng.NextDouble();

            for (int y = 0; y < size; y++)
            {
                float v = y / (float)(size - 1);
                float tipDark = Mathf.Lerp(0.75f, 1.0f, v);
                for (int x = 0; x < size; x++)
                {
                    float w = colWeights[x] * 0.7f + (float)rng.NextDouble() * 0.3f;
                    Color c = Color.Lerp(baseCol, streakCol, w) * tipDark;
                    c.a = 1f;
                    px[y * size + x] = c;
                }
            }

            tex.SetPixels32(px);
            tex.Apply(false, false);
            File.WriteAllBytes(fullPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer != null)
            {
                importer.filterMode = FilterMode.Bilinear;
                importer.wrapMode = TextureWrapMode.Repeat;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
        }

        private static Texture2D CreateOrLoadSimpleClothTexture(string fileName, Color baseCol, Color foldCol, int seed)
        {
            string assetPath = $"{CharacterTexFolder}/{fileName}";
            string fullPath = Path.Combine(Directory.GetCurrentDirectory(), assetPath);

            const int size = 64;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color32[] px = new Color32[size * size];
            var rng = new System.Random(seed);

            for (int y = 0; y < size; y++)
            {
                float v = y / (float)(size - 1);
                float hemShade = Mathf.Lerp(0.74f, 1.0f, SmoothStep01(0f, 0.38f, v));
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)(size - 1);
                    float bias = 0.65f * Mathf.Cos(u * 12.56637f - 3.1f * v);
                    float fold = 0.54f + 0.29f * Mathf.Sin(u * Mathf.PI * 8f + bias)
                        + 0.17f * Mathf.Sin(u * Mathf.PI * 14f + 2.1f * v + bias);
                    float stitch = Mathf.Exp(-Mathf.Pow((v - 0.041f) / 0.014f, 2f));
                    fold *= 1f - stitch * 0.85f;
                    float weave = ((x + y) % 2 == 0 ? 0.02f : -0.02f) + ((float)rng.NextDouble() - 0.5f) * 0.05f;
                    Color c = Color.Lerp(foldCol, baseCol, 0.35f + fold * 0.65f) * hemShade;
                    c.r = Mathf.Clamp01(c.r + weave);
                    c.g = Mathf.Clamp01(c.g + weave);
                    c.b = Mathf.Clamp01(c.b + weave);
                    c.a = 1f;
                    px[y * size + x] = c;
                }
            }

            tex.SetPixels32(px);
            tex.Apply(false, false);
            File.WriteAllBytes(fullPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer != null)
            {
                importer.filterMode = FilterMode.Bilinear;
                importer.wrapMode = TextureWrapMode.Repeat;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
        }

        // =========================================================================
        // REAL SKELETAL ANIMATION CLIPS + ANIMATOR CONTROLLER (Assets/Models/Characters/)
        // =========================================================================

        private static int lastControllerBuiltFrame = -1;
        private static AnimatorController cachedBuiltController;

        // Reuse a valid graph so rebuilding geometry never churns embedded state or transition IDs.
        private static bool MatchesHumanoidGraph(AnimatorController controller, AnimationClip[] clips)
        {
            if (controller == null || controller.layers.Length != 1 || controller.parameters.Length != 1 ||
                controller.parameters[0].name != "AnimMode" || controller.parameters[0].type != AnimatorControllerParameterType.Int)
                return false;
            AnimatorStateMachine machine = controller.layers[0].stateMachine;
            if (machine == null || machine.defaultState == null || machine.defaultState.motion != clips[0] ||
                machine.states.Length != clips.Length || machine.anyStateTransitions.Length != clips.Length) return false;
            string[] names = { "Idle", "LurkPeek", "RunRetreat", "FrenziedLunge", "DeadStillBrokenNeck", "VisceralAttackLunge" };
            float[] durations = { 0.08f, 0.10f, 0.05f, 0.05f, 0.06f, 0.04f };
            var transitions = machine.anyStateTransitions;
            for (int i = 0; i < clips.Length; ++i)
            {
                var tr = transitions[i];
                if (tr == null || tr.destinationState == null || tr.destinationState.name != names[i] ||
                    tr.destinationState.motion != clips[i] || tr.canTransitionToSelf || tr.hasExitTime ||
                    !Mathf.Approximately(tr.duration, durations[i]) || tr.conditions.Length != 1) return false;
                var condition = tr.conditions[0];
                if (condition.parameter != "AnimMode" || condition.mode != AnimatorConditionMode.Equals ||
                    condition.threshold != i) return false;
            }
            return true;
        }

        private static AnimatorController EnsureHumanoidAnimatorController()
        {
            if (cachedBuiltController != null && lastControllerBuiltFrame == Time.frameCount)
            {
                return cachedBuiltController;
            }

            EnsureCharacterAssetFolders();

            AnimationClip clipIdle = CreateOrUpdateHumanoidClip("Anim_Char_Idle", loop: true, duration: 2.4f, BuildIdleClipCurves);
            AnimationClip clipLurk = CreateOrUpdateHumanoidClip("Anim_Char_LurkPeek", loop: true, duration: 3.2f, BuildLurkPeekClipCurves);
            AnimationClip clipRun = CreateOrUpdateHumanoidClip("Anim_Char_RunRetreat", loop: true, duration: 0.44f, BuildRunRetreatClipCurves);
            AnimationClip clipFrenzy = CreateOrUpdateHumanoidClip("Anim_Char_FrenziedLunge", loop: true, duration: 0.40f, BuildFrenziedLungeClipCurves);
            AnimationClip clipBrokenNeck = CreateOrUpdateHumanoidClip("Anim_Char_BrokenNeckStill", loop: true, duration: 2.0f, BuildBrokenNeckStillClipCurves);
            AnimationClip clipAttackLunge = CreateOrUpdateHumanoidClip("Anim_Char_VisceralAttackLunge", loop: false, duration: 0.22f, BuildVisceralAttackLungeClipCurves);

            AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(CharacterAnimatorControllerPath);
            if (MatchesHumanoidGraph(controller, new[] { clipIdle, clipLurk, clipRun, clipFrenzy, clipBrokenNeck, clipAttackLunge }))
            {
                EnsureArchetypeOverrideController(controller, SilhouetteArchetype.SlumpedCian);
                EnsureArchetypeOverrideController(controller, SilhouetteArchetype.ShadowDash);
                lastControllerBuiltFrame = Time.frameCount;
                return cachedBuiltController = controller;
            }
            if (controller == null)
            {
                controller = AnimatorController.CreateAnimatorControllerAtPath(CharacterAnimatorControllerPath);
            }
            else
            {
                // Update in-place without deleting asset so GUID stays intact across rebuilds and multiple character bindings
                while (controller.parameters.Length > 0)
                {
                    controller.RemoveParameter(0);
                }
                if (controller.layers.Length == 0)
                {
                    controller.AddLayer("Base Layer");
                }
                AnimatorStateMachine existingSm = controller.layers[0].stateMachine;
                AnimatorStateTransition[] oldTransitions = existingSm.anyStateTransitions;
                for (int i = 0; i < oldTransitions.Length; i++)
                {
                    if (oldTransitions[i] != null)
                    {
                        existingSm.RemoveAnyStateTransition(oldTransitions[i]);
                    }
                }
                ChildAnimatorState[] oldStates = existingSm.states;
                for (int i = 0; i < oldStates.Length; i++)
                {
                    existingSm.RemoveState(oldStates[i].state);
                }
                Object[] subAssets = AssetDatabase.LoadAllAssetsAtPath(CharacterAnimatorControllerPath);
                for (int i = 0; i < subAssets.Length; i++)
                {
                    if (subAssets[i] is AnimatorStateTransition orphanTr)
                    {
                        Object.DestroyImmediate(orphanTr, true);
                    }
                }
            }

            controller.AddParameter("AnimMode", AnimatorControllerParameterType.Int);

            AnimatorStateMachine sm = controller.layers[0].stateMachine;
            AnimatorState stIdle = sm.AddState("Idle");
            stIdle.motion = clipIdle;
            sm.defaultState = stIdle;

            AnimatorState stLurk = sm.AddState("LurkPeek");
            stLurk.motion = clipLurk;

            AnimatorState stRun = sm.AddState("RunRetreat");
            stRun.motion = clipRun;

            AnimatorState stFrenzy = sm.AddState("FrenziedLunge");
            stFrenzy.motion = clipFrenzy;

            AnimatorState stBrokenNeck = sm.AddState("DeadStillBrokenNeck");
            stBrokenNeck.motion = clipBrokenNeck;

            AnimatorState stAttackLunge = sm.AddState("VisceralAttackLunge");
            stAttackLunge.motion = clipAttackLunge;

            AddAnyStateModeTransition(sm, stIdle, (int)SpasmAnimMode.Idle, 0.08f);
            AddAnyStateModeTransition(sm, stLurk, (int)SpasmAnimMode.LurkPeek, 0.10f);
            AddAnyStateModeTransition(sm, stRun, (int)SpasmAnimMode.TwitchDash, 0.05f);
            AddAnyStateModeTransition(sm, stFrenzy, (int)SpasmAnimMode.FrenziedLunge, 0.05f);
            AddAnyStateModeTransition(sm, stBrokenNeck, (int)SpasmAnimMode.DeadStillBrokenNeck, 0.06f);
            AddAnyStateModeTransition(sm, stAttackLunge, (int)SpasmAnimMode.VisceralImpactSnap, 0.04f);

            EditorUtility.SetDirty(controller);
            EnsureArchetypeOverrideController(controller, SilhouetteArchetype.SlumpedCian);
            EnsureArchetypeOverrideController(controller, SilhouetteArchetype.ShadowDash);
            cachedBuiltController = controller;
            lastControllerBuiltFrame = Time.frameCount;
            return controller;
        }

        private static RuntimeAnimatorController EnsureArchetypeOverrideController(
            AnimatorController baseController,
            SilhouetteArchetype archetype)
        {
            if (archetype != SilhouetteArchetype.SlumpedCian && archetype != SilhouetteArchetype.ShadowDash)
                return baseController;

            bool isCian = archetype == SilhouetteArchetype.SlumpedCian;
            string assetPath = isCian
                ? Canal420AssetPaths.CharacterSlumpedCianOverrideControllerPath
                : Canal420AssetPaths.CharacterShadowDashOverrideControllerPath;
            string suffix = isCian ? "SlumpedCian" : "ShadowDash";
            string bone16Path = isCian ? "Torso_Esguio/Gravata_Frouxa" : "Bone_Hips/Bone_Secondary";

            AnimationClip baseLurk = AssetDatabase.LoadAssetAtPath<AnimationClip>($"{CharacterAnimsFolder}/Anim_Char_LurkPeek.anim");
            AnimationClip baseRun = AssetDatabase.LoadAssetAtPath<AnimationClip>($"{CharacterAnimsFolder}/Anim_Char_RunRetreat.anim");
            AnimationClip baseBrokenNeck = AssetDatabase.LoadAssetAtPath<AnimationClip>($"{CharacterAnimsFolder}/Anim_Char_BrokenNeckStill.anim");
            AnimationClip baseAttack = AssetDatabase.LoadAssetAtPath<AnimationClip>($"{CharacterAnimsFolder}/Anim_Char_VisceralAttackLunge.anim");

            AnimationClip ovLurk = CreateOrUpdateHumanoidClip($"Anim_Char_LurkPeek_{suffix}", true, 3.2f, (c, d) => BuildLurkPeekClipCurves(c, d, bone16Path));
            AnimationClip ovRun = CreateOrUpdateHumanoidClip($"Anim_Char_RunRetreat_{suffix}", true, 0.44f, (c, d) => BuildRunRetreatClipCurves(c, d, bone16Path));
            AnimationClip ovBrokenNeck = CreateOrUpdateHumanoidClip($"Anim_Char_BrokenNeckStill_{suffix}", true, 2.0f, (c, d) => BuildBrokenNeckStillClipCurves(c, d, bone16Path));
            AnimationClip ovAttack = CreateOrUpdateHumanoidClip($"Anim_Char_VisceralAttackLunge_{suffix}", false, 0.22f, (c, d) => BuildVisceralAttackLungeClipCurves(c, d, bone16Path));

            AnimatorOverrideController aoc = AssetDatabase.LoadAssetAtPath<AnimatorOverrideController>(assetPath);
            if (aoc == null)
            {
                aoc = new AnimatorOverrideController(baseController);
                AssetDatabase.CreateAsset(aoc, assetPath);
            }
            else if (aoc.runtimeAnimatorController != baseController)
            {
                aoc.runtimeAnimatorController = baseController;
            }

            var overrides = new List<KeyValuePair<AnimationClip, AnimationClip>>(4);
            if (baseLurk != null) overrides.Add(new KeyValuePair<AnimationClip, AnimationClip>(baseLurk, ovLurk));
            if (baseRun != null) overrides.Add(new KeyValuePair<AnimationClip, AnimationClip>(baseRun, ovRun));
            if (baseBrokenNeck != null) overrides.Add(new KeyValuePair<AnimationClip, AnimationClip>(baseBrokenNeck, ovBrokenNeck));
            if (baseAttack != null) overrides.Add(new KeyValuePair<AnimationClip, AnimationClip>(baseAttack, ovAttack));
            aoc.ApplyOverrides(overrides);
            EditorUtility.SetDirty(aoc);
            return aoc;
        }

        private static void AddAnyStateModeTransition(AnimatorStateMachine sm, AnimatorState targetState, int modeValue, float duration)
        {
            AnimatorStateTransition tr = sm.AddAnyStateTransition(targetState);
            tr.hasExitTime = false;
            tr.exitTime = 0f;
            tr.duration = duration;
            tr.canTransitionToSelf = false;
            tr.AddCondition(AnimatorConditionMode.Equals, modeValue, "AnimMode");
        }

        private static AnimationClip CreateOrUpdateHumanoidClip(
            string clipName,
            bool loop,
            float duration,
            System.Action<AnimationClip, float> populateCurves)
        {
            string assetPath = $"{CharacterAnimsFolder}/{clipName}.anim";
            AnimationClip clip = new AnimationClip { name = clipName, frameRate = 30f };
            populateCurves(clip, duration);
            clip.EnsureQuaternionContinuity();
            clip.wrapMode = loop ? WrapMode.Loop : WrapMode.ClampForever;

            AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = loop;
            settings.stopTime = duration;
            AnimationUtility.SetAnimationClipSettings(clip, settings);

            AnimationClip existing = AssetDatabase.LoadAssetAtPath<AnimationClip>(assetPath);
            if (existing != null)
            {
                EditorUtility.CopySerialized(clip, existing);
                Object.DestroyImmediate(clip);
                EditorUtility.SetDirty(existing);
                return existing;
            }

            AssetDatabase.CreateAsset(clip, assetPath);
            EditorUtility.SetDirty(clip);
            return clip;
        }

        private static void AddQuatTrack(AnimationClip clip, string relativePath, params (float t, Vector3 euler)[] keys)
        {
            var cx = new AnimationCurve();
            var cy = new AnimationCurve();
            var cz = new AnimationCurve();
            var cw = new AnimationCurve();

            Quaternion prev = Quaternion.identity;
            for (int i = 0; i < keys.Length; i++)
            {
                Quaternion q = Quaternion.Euler(keys[i].euler);
                if (i > 0 && Quaternion.Dot(prev, q) < 0f)
                {
                    q = new Quaternion(-q.x, -q.y, -q.z, -q.w);
                }
                prev = q;
                float t = keys[i].t;
                cx.AddKey(t, q.x);
                cy.AddKey(t, q.y);
                cz.AddKey(t, q.z);
                cw.AddKey(t, q.w);
            }

            clip.SetCurve(relativePath, typeof(Transform), "m_LocalRotation.x", cx);
            clip.SetCurve(relativePath, typeof(Transform), "m_LocalRotation.y", cy);
            clip.SetCurve(relativePath, typeof(Transform), "m_LocalRotation.z", cz);
            clip.SetCurve(relativePath, typeof(Transform), "m_LocalRotation.w", cw);
        }

        private static void AddScaleTrack(AnimationClip clip, string relativePath, params (float t, Vector3 scale)[] keys)
        {
            var cx = new AnimationCurve();
            var cy = new AnimationCurve();
            var cz = new AnimationCurve();
            for (int i = 0; i < keys.Length; i++)
            {
                cx.AddKey(keys[i].t, keys[i].scale.x);
                cy.AddKey(keys[i].t, keys[i].scale.y);
                cz.AddKey(keys[i].t, keys[i].scale.z);
            }
            clip.SetCurve(relativePath, typeof(Transform), "m_LocalScale.x", cx);
            clip.SetCurve(relativePath, typeof(Transform), "m_LocalScale.y", cy);
            clip.SetCurve(relativePath, typeof(Transform), "m_LocalScale.z", cz);
        }

        private static void BuildIdleClipCurves(AnimationClip clip, float d)
        {
            float m = d * 0.5f;
            AddQuatTrack(clip, "Torso_Esguio", (0f, Vector3.zero), (m, new Vector3(1.0f, 0f, 0f)), (d, Vector3.zero));
            AddQuatTrack(clip, "Ombros_Curvados", (0f, Vector3.zero), (m, new Vector3(0.6f, 0f, 0f)), (d, Vector3.zero));
            AddQuatTrack(clip, "Pescoco_Inclinado", (0f, Vector3.zero), (m, new Vector3(0.5f, 0f, 0f)), (d, Vector3.zero));
            AddQuatTrack(clip, "Cabeca_Silhueta", (0f, new Vector3(2f, 0f, -2f)), (m, new Vector3(2.8f, 0f, -2.4f)), (d, new Vector3(2f, 0f, -2f)));
            AddQuatTrack(clip, "Braco_Esq", (0f, new Vector3(2f, 0f, -4f)), (d, new Vector3(2f, 0f, -4f)));
            AddQuatTrack(clip, "Braco_Esq/Antebraco_Esq", (0f, new Vector3(-8f, 0f, 0f)), (d, new Vector3(-8f, 0f, 0f)));
            AddQuatTrack(clip, "Braco_Dir", (0f, new Vector3(2f, 0f, 4f)), (d, new Vector3(2f, 0f, 4f)));
            AddQuatTrack(clip, "Braco_Dir/Antebraco_Dir", (0f, new Vector3(-8f, 0f, 0f)), (d, new Vector3(-8f, 0f, 0f)));
            AddQuatTrack(clip, "Perna_Esq", (0f, Vector3.zero), (d, Vector3.zero));
            AddQuatTrack(clip, "Perna_Esq/Canela_Esq", (0f, Vector3.zero), (d, Vector3.zero));
            AddQuatTrack(clip, "Perna_Dir", (0f, Vector3.zero), (d, Vector3.zero));
            AddQuatTrack(clip, "Perna_Dir/Canela_Dir", (0f, Vector3.zero), (d, Vector3.zero));
            AddScaleTrack(clip, "Cabeca_Silhueta/Boca_Escura", (0f, Vector3.one), (d, Vector3.one));
        }

        private static void BuildLurkPeekClipCurves(AnimationClip clip, float d)
            => BuildLurkPeekClipCurves(clip, d, "Cabeca_Silhueta/Cabelo_Caido_Esq");

        private static void BuildLurkPeekClipCurves(AnimationClip clip, float d, string bone16Path)
        {
            float q1 = d * 0.25f, q2 = d * 0.50f, q3 = d * 0.75f;
            AddQuatTrack(clip, "Torso_Esguio",
                (0f, new Vector3(1.5f, 0f, -0.5f)), (q2, new Vector3(2.8f, 0f, 0.5f)), (d, new Vector3(1.5f, 0f, -0.5f)));
            AddQuatTrack(clip, "Ombros_Curvados",
                (0f, new Vector3(0.5f, 0f, -1f)), (q2, new Vector3(1.8f, 0f, -0.5f)), (d, new Vector3(0.5f, 0f, -1f)));
            AddQuatTrack(clip, "Pescoco_Inclinado",
                (0f, new Vector3(2.0f, 0f, -2.5f)), (q2, new Vector3(2.5f, 0f, -3.5f)), (d, new Vector3(2.0f, 0f, -2.5f)));
            AddQuatTrack(clip, "Cabeca_Silhueta",
                (0f, new Vector3(3.5f, 0f, -6.0f)), (q1, new Vector3(4.2f, 0.6f, -7.2f)), (q2, new Vector3(3.0f, -0.5f, -5.2f)), (q3, new Vector3(4.0f, 0.2f, -6.8f)), (d, new Vector3(3.5f, 0f, -6.0f)));
            AddQuatTrack(clip, "Braco_Esq", (0f, new Vector3(3f, 0f, -5f)), (q2, new Vector3(5f, 0f, -5.5f)), (d, new Vector3(3f, 0f, -5f)));
            AddQuatTrack(clip, "Braco_Esq/Antebraco_Esq", (0f, new Vector3(-14f, 0f, 0f)), (q2, new Vector3(-16f, 0f, 0f)), (d, new Vector3(-14f, 0f, 0f)));
            AddQuatTrack(clip, "Braco_Dir", (0f, new Vector3(3f, 0f, 5f)), (q2, new Vector3(5f, 0f, 5.5f)), (d, new Vector3(3f, 0f, 5f)));
            AddQuatTrack(clip, "Braco_Dir/Antebraco_Dir", (0f, new Vector3(-14f, 0f, 0f)), (q2, new Vector3(-16f, 0f, 0f)), (d, new Vector3(-14f, 0f, 0f)));
            AddQuatTrack(clip, "Perna_Esq", (0f, Vector3.zero), (d, Vector3.zero));
            AddQuatTrack(clip, "Perna_Esq/Canela_Esq", (0f, Vector3.zero), (d, Vector3.zero));
            AddQuatTrack(clip, "Perna_Dir", (0f, Vector3.zero), (d, Vector3.zero));
            AddQuatTrack(clip, "Perna_Dir/Canela_Dir", (0f, Vector3.zero), (d, Vector3.zero));
            AddQuatTrack(clip, bone16Path, (0f, new Vector3(1f, 0f, -2f)), (q2, new Vector3(2.2f, 0f, -3.5f)), (d, new Vector3(1f, 0f, -2f)));
            AddScaleTrack(clip, "Cabeca_Silhueta/Boca_Escura", (0f, Vector3.one), (d, Vector3.one));
        }

        private static void BuildRunRetreatClipCurves(AnimationClip clip, float d)
            => BuildRunRetreatClipCurves(clip, d, "Cabeca_Silhueta/Cabelo_Caido_Esq");

        private static void BuildRunRetreatClipCurves(AnimationClip clip, float d, string bone16Path)
        {
            float q1 = d * 0.25f, q2 = d * 0.50f, q3 = d * 0.75f;
            // Genuine brisk running stride: hips/torso lean forward, knees bend backward (+X), thighs & arms counter-swing
            AddQuatTrack(clip, "Bone_Hips",
                (0f, new Vector3(4f, -6f, -2f)), (q2, new Vector3(4f, 6f, 2f)), (d, new Vector3(4f, -6f, -2f)));
            AddQuatTrack(clip, "Torso_Esguio",
                (0f, new Vector3(13f, 6f, 2f)), (q1, new Vector3(15f, 0f, 0f)), (q2, new Vector3(13f, -6f, -2f)), (q3, new Vector3(15f, 0f, 0f)), (d, new Vector3(13f, 6f, 2f)));
            AddQuatTrack(clip, "Ombros_Curvados",
                (0f, new Vector3(5f, 4f, 0f)), (q2, new Vector3(5f, -4f, 0f)), (d, new Vector3(5f, 4f, 0f)));
            AddQuatTrack(clip, "Pescoco_Inclinado",
                (0f, new Vector3(6f, 0f, -3f)), (q2, new Vector3(8f, 0f, -3f)), (d, new Vector3(6f, 0f, -3f)));
            AddQuatTrack(clip, "Cabeca_Silhueta",
                (0f, new Vector3(4f, 0f, -4f)), (q1, new Vector3(7f, 0f, -3f)), (q2, new Vector3(4f, 0f, -4f)), (q3, new Vector3(7f, 0f, -3f)), (d, new Vector3(4f, 0f, -4f)));

            // Left leg forward (-X) at t=0, trailing (+X) at t=q2; knee bends (+X) when trailing/lifting
            AddQuatTrack(clip, "Perna_Esq",
                (0f, new Vector3(-36f, 0f, 0f)), (q1, new Vector3(4f, 0f, 0f)), (q2, new Vector3(34f, 0f, 0f)), (q3, new Vector3(-8f, 0f, 0f)), (d, new Vector3(-36f, 0f, 0f)));
            AddQuatTrack(clip, "Perna_Esq/Canela_Esq",
                (0f, new Vector3(14f, 0f, 0f)), (q1, new Vector3(12f, 0f, 0f)), (q2, new Vector3(56f, 0f, 0f)), (q3, new Vector3(62f, 0f, 0f)), (d, new Vector3(14f, 0f, 0f)));

            // Right leg opposite phase
            AddQuatTrack(clip, "Perna_Dir",
                (0f, new Vector3(34f, 0f, 0f)), (q1, new Vector3(-8f, 0f, 0f)), (q2, new Vector3(-36f, 0f, 0f)), (q3, new Vector3(4f, 0f, 0f)), (d, new Vector3(34f, 0f, 0f)));
            AddQuatTrack(clip, "Perna_Dir/Canela_Dir",
                (0f, new Vector3(56f, 0f, 0f)), (q1, new Vector3(62f, 0f, 0f)), (q2, new Vector3(14f, 0f, 0f)), (q3, new Vector3(12f, 0f, 0f)), (d, new Vector3(56f, 0f, 0f)));

            // Arms counter-swinging opposite legs with bent elbows (-X)
            AddQuatTrack(clip, "Braco_Esq",
                (0f, new Vector3(24f, 0f, -6f)), (q2, new Vector3(-42f, 0f, -6f)), (d, new Vector3(24f, 0f, -6f)));
            AddQuatTrack(clip, "Braco_Esq/Antebraco_Esq",
                (0f, new Vector3(-36f, 0f, 0f)), (q2, new Vector3(-68f, 0f, 0f)), (d, new Vector3(-36f, 0f, 0f)));

            AddQuatTrack(clip, "Braco_Dir",
                (0f, new Vector3(-42f, 0f, 6f)), (q2, new Vector3(24f, 0f, 6f)), (d, new Vector3(-42f, 0f, 6f)));
            AddQuatTrack(clip, "Braco_Dir/Antebraco_Dir",
                (0f, new Vector3(-68f, 0f, 0f)), (q2, new Vector3(-36f, 0f, 0f)), (d, new Vector3(-68f, 0f, 0f)));

            AddQuatTrack(clip, bone16Path, (0f, new Vector3(-12f, 0f, 4f)), (q2, new Vector3(-16f, 0f, -4f)), (d, new Vector3(-12f, 0f, 4f)));
            AddScaleTrack(clip, "Cabeca_Silhueta/Boca_Escura", (0f, Vector3.one), (d, Vector3.one));
        }

        private static void BuildFrenziedLungeClipCurves(AnimationClip clip, float d)
        {
            float q1 = d * 0.25f, q2 = d * 0.50f, q3 = d * 0.75f;
            AddQuatTrack(clip, "Torso_Esguio",
                (0f, new Vector3(11f, 0f, -2f)), (q2, new Vector3(14f, 0f, 2f)), (d, new Vector3(11f, 0f, -2f)));
            AddQuatTrack(clip, "Ombros_Curvados",
                (0f, new Vector3(6f, 0f, -3f)), (q2, new Vector3(8f, 0f, 3f)), (d, new Vector3(6f, 0f, -3f)));
            AddQuatTrack(clip, "Pescoco_Inclinado",
                (0f, new Vector3(-4f, 0f, -5f)), (q2, new Vector3(-6f, 0f, 4f)), (d, new Vector3(-4f, 0f, -5f)));
            AddQuatTrack(clip, "Cabeca_Silhueta",
                (0f, new Vector3(-6f, -5f, -14f)), (q1, new Vector3(4f, 5f, 10f)), (q2, new Vector3(-8f, -4f, -12f)), (q3, new Vector3(2f, 6f, 8f)), (d, new Vector3(-6f, -5f, -14f)));
            AddQuatTrack(clip, "Braco_Esq", (0f, new Vector3(-70f, -12f, -10f)), (q2, new Vector3(-84f, -10f, -8f)), (d, new Vector3(-70f, -12f, -10f)));
            AddQuatTrack(clip, "Braco_Esq/Antebraco_Esq", (0f, new Vector3(-34f, 0f, 0f)), (q2, new Vector3(-22f, 0f, 0f)), (d, new Vector3(-34f, 0f, 0f)));
            AddQuatTrack(clip, "Braco_Dir", (0f, new Vector3(-82f, 12f, 10f)), (q2, new Vector3(-68f, 10f, 8f)), (d, new Vector3(-82f, 12f, 10f)));
            AddQuatTrack(clip, "Braco_Dir/Antebraco_Dir", (0f, new Vector3(-22f, 0f, 0f)), (q2, new Vector3(-36f, 0f, 0f)), (d, new Vector3(-22f, 0f, 0f)));
            AddScaleTrack(clip, "Cabeca_Silhueta/Boca_Escura",
                (0f, new Vector3(1.14f, 1.55f, 1f)), (q2, new Vector3(1.18f, 1.80f, 1f)), (d, new Vector3(1.14f, 1.55f, 1f)));
        }

        private static void BuildBrokenNeckStillClipCurves(AnimationClip clip, float d)
            => BuildBrokenNeckStillClipCurves(clip, d, "Cabeca_Silhueta/Cabelo_Caido_Esq");

        private static void BuildBrokenNeckStillClipCurves(AnimationClip clip, float d, string bone16Path)
        {
            float q1 = d * 0.25f, q2 = d * 0.50f, q3 = d * 0.75f;
            AddQuatTrack(clip, "Torso_Esguio",
                (0f, new Vector3(4.5f, 0f, -2.5f)), (q2, new Vector3(5.2f, 0f, -2.8f)), (d, new Vector3(4.5f, 0f, -2.5f)));
            AddQuatTrack(clip, "Ombros_Curvados",
                (0f, new Vector3(4.5f, 0f, -4.5f)), (q2, new Vector3(5.0f, 0f, -5.0f)), (d, new Vector3(4.5f, 0f, -4.5f)));
            AddQuatTrack(clip, "Pescoco_Inclinado",
                (0f, new Vector3(5.5f, 0f, -6.5f)), (q2, new Vector3(6.0f, 0f, -7.0f)), (d, new Vector3(5.5f, 0f, -6.5f)));
            AddQuatTrack(clip, "Cabeca_Silhueta",
                (0f, new Vector3(9.0f, -4.0f, -22.0f)), (q1, new Vector3(9.4f, -4.2f, -22.8f)), (q2, new Vector3(8.8f, -3.8f, -21.6f)), (q3, new Vector3(9.3f, -4.1f, -22.6f)), (d, new Vector3(9.0f, -4.0f, -22.0f)));
            AddQuatTrack(clip, "Braco_Esq", (0f, new Vector3(-22f, -4f, -5f)), (q2, new Vector3(-24f, -4f, -5.5f)), (d, new Vector3(-22f, -4f, -5f)));
            AddQuatTrack(clip, "Braco_Esq/Antebraco_Esq", (0f, new Vector3(-26f, 0f, 0f)), (q2, new Vector3(-28f, 0f, 0f)), (d, new Vector3(-26f, 0f, 0f)));
            AddQuatTrack(clip, "Braco_Dir", (0f, new Vector3(-18f, 4f, 6f)), (q2, new Vector3(-20f, 4f, 6.5f)), (d, new Vector3(-18f, 4f, 6f)));
            AddQuatTrack(clip, "Braco_Dir/Antebraco_Dir", (0f, new Vector3(-22f, 0f, 0f)), (q2, new Vector3(-24f, 0f, 0f)), (d, new Vector3(-22f, 0f, 0f)));
            AddQuatTrack(clip, "Perna_Esq", (0f, new Vector3(-4f, 0f, 0f)), (d, new Vector3(-4f, 0f, 0f)));
            AddQuatTrack(clip, "Perna_Esq/Canela_Esq", (0f, new Vector3(6f, 0f, 0f)), (d, new Vector3(6f, 0f, 0f)));
            AddQuatTrack(clip, "Perna_Dir", (0f, new Vector3(5f, 0f, 0f)), (d, new Vector3(5f, 0f, 0f)));
            AddQuatTrack(clip, "Perna_Dir/Canela_Dir", (0f, new Vector3(4f, 0f, 0f)), (d, new Vector3(4f, 0f, 0f)));
            AddQuatTrack(clip, bone16Path, (0f, new Vector3(4f, 0f, -10f)), (q2, new Vector3(4.5f, 0f, -11f)), (d, new Vector3(4f, 0f, -10f)));
            AddScaleTrack(clip, "Cabeca_Silhueta/Boca_Escura",
                (0f, new Vector3(1.04f, 1.24f, 1f)), (q2, new Vector3(1.05f, 1.30f, 1f)), (d, new Vector3(1.04f, 1.24f, 1f)));
        }

        private static void BuildVisceralAttackLungeClipCurves(AnimationClip clip, float d)
            => BuildVisceralAttackLungeClipCurves(clip, d, "Cabeca_Silhueta/Cabelo_Caido_Esq");

        private static void BuildVisceralAttackLungeClipCurves(AnimationClip clip, float d, string bone16Path)
        {
            float tMid = d * 0.42f;
            // Fluid skeletal attack lunge: coil -> violent torso pitch + arms lunging outward with flexing elbows + head/jaw snap
            AddQuatTrack(clip, "Bone_Hips",
                (0f, new Vector3(4f, 0f, 0f)), (tMid, new Vector3(10f, 0f, 0f)), (d, new Vector3(12f, 0f, 0f)));
            AddQuatTrack(clip, "Torso_Esguio",
                (0f, new Vector3(5f, 0f, -2f)), (tMid, new Vector3(14f, 0f, 1f)), (d, new Vector3(16f, 0f, 2f)));
            AddQuatTrack(clip, "Ombros_Curvados",
                (0f, new Vector3(4f, 0f, -3f)), (tMid, new Vector3(9f, 0f, 1.5f)), (d, new Vector3(11f, 0f, 2.5f)));
            AddQuatTrack(clip, "Pescoco_Inclinado",
                (0f, new Vector3(6f, 0f, -6f)), (tMid, new Vector3(12f, 0f, -4f)), (d, new Vector3(14f, 0f, -3f)));
            AddQuatTrack(clip, "Cabeca_Silhueta",
                (0f, new Vector3(8f, -3f, -20f)), (tMid, new Vector3(-6f, 2f, -12f)), (d, new Vector3(-10f, 3f, -10f)));

            // Arms launch forward (-X) toward the player lens while elbows extend smoothly
            AddQuatTrack(clip, "Braco_Esq",
                (0f, new Vector3(-24f, -4f, -6f)), (tMid, new Vector3(-68f, -12f, -12f)), (d, new Vector3(-86f, -14f, -8f)));
            AddQuatTrack(clip, "Braco_Esq/Antebraco_Esq",
                (0f, new Vector3(-34f, 0f, 0f)), (tMid, new Vector3(-40f, 0f, 0f)), (d, new Vector3(-18f, 0f, 0f)));
            AddQuatTrack(clip, "Braco_Esq/Antebraco_Esq/Mao_Esq",
                (0f, Vector3.zero), (d, new Vector3(-18f, 0f, -8f)));

            AddQuatTrack(clip, "Braco_Dir",
                (0f, new Vector3(-20f, 4f, 6f)), (tMid, new Vector3(-72f, 12f, 12f)), (d, new Vector3(-90f, 14f, 8f)));
            AddQuatTrack(clip, "Braco_Dir/Antebraco_Dir",
                (0f, new Vector3(-30f, 0f, 0f)), (tMid, new Vector3(-38f, 0f, 0f)), (d, new Vector3(-16f, 0f, 0f)));
            AddQuatTrack(clip, "Braco_Dir/Antebraco_Dir/Mao_Dir",
                (0f, Vector3.zero), (d, new Vector3(-18f, 0f, 8f)));

            // Stride drive through legs/skirt hem
            AddQuatTrack(clip, "Perna_Esq", (0f, new Vector3(-6f, 0f, 0f)), (d, new Vector3(-28f, 0f, 0f)));
            AddQuatTrack(clip, "Perna_Esq/Canela_Esq", (0f, new Vector3(8f, 0f, 0f)), (d, new Vector3(24f, 0f, 0f)));
            AddQuatTrack(clip, "Perna_Dir", (0f, new Vector3(6f, 0f, 0f)), (d, new Vector3(26f, 0f, 0f)));
            AddQuatTrack(clip, "Perna_Dir/Canela_Dir", (0f, new Vector3(6f, 0f, 0f)), (d, new Vector3(36f, 0f, 0f)));

            // Secondary bone 16 (hair / tie / shadow secondary) trails behind head/torso snap
            AddQuatTrack(clip, bone16Path,
                (0f, new Vector3(4f, 0f, -8f)), (tMid, new Vector3(-16f, 0f, 6f)), (d, new Vector3(-24f, 0f, 10f)));

            AddScaleTrack(clip, "Cabeca_Silhueta/Boca_Escura",
                (0f, new Vector3(1.04f, 1.24f, 1f)), (tMid, new Vector3(1.16f, 1.32f, 1f)), (d, new Vector3(1.18f, 1.32f, 1f)));
        }

        // =========================================================================
        // WATERTIGHT SKINNED MESH APPENDERS (All vertices built in character root space)
        // =========================================================================

        private enum GarmentPart { Body, Arm, Sleeve, Skirt }

        private static void AppendSculptedLoftToSkinned(
            SkinnedMeshAccumulator acc,
            int submesh,
            int sides,
            (float y, float cx, float cz, float rx, float rz, float foldAmp, BoneWeight bw)[] rings,
            GarmentPart part = GarmentPart.Body)
        {
            int startBase = acc.verts.Count;
            float minY = rings[0].y;
            float maxY = rings[rings.Length - 1].y;
            float invH = 1f / Mathf.Max(0.001f, maxY - minY);
            int stride = sides + 1;

            for (int r = 0; r < rings.Length; r++)
            {
                var ring = rings[r];
                float v = (ring.y - minY) * invH;
                for (int s = 0; s <= sides; s++)
                {
                    float u = s / (float)sides;
                    float ang = (s == sides) ? 0f : u * Mathf.PI * 2f;
                    // Pregas longas no tecido. Menos lóbulos nos membros estreitos
                    // evita aliasing nos anéis de oito segmentos.
                    float frequency = Mathf.Min(5f, Mathf.Floor(sides * 0.35f));
                    float crease = Mathf.Sin(ang * frequency + v * 1.35f + 0.4f * Mathf.Sin(ang * 2f));
                    float fold = ring.foldAmp * (0.85f * crease + 0.38f * Mathf.Cos(ang * 2f - v * 1.8f));
                    float x = ring.cx + Mathf.Sin(ang) * (ring.rx + fold);
                    float z = ring.cz + Mathf.Cos(ang) * (ring.rz + fold * 0.85f);
                    float y = ring.y;
                    // Reuse the existing weighted rings. Round the shoulder over the deltoid,
                    // roll the sleeve seam towards the chest and curl the fingers inwards.
                    float lateral = Mathf.Sin(ang) * Mathf.Sign(ring.cx);
                    if (part == GarmentPart.Sleeve)
                    {
                        if (r == rings.Length - 1)
                            y -= ring.rx * (0.28f + 0.52f * lateral);
                        if (r == 0) y += ring.rx * (0.19f * Mathf.Cos(ang) + 0.08f * crease);
                    }
                    else if (part == GarmentPart.Arm && r < 3)
                    {
                        float thumb = Mathf.Max(0f, Mathf.Cos(ang) - 0.3f * lateral);
                        if (r == 1) z += ring.rz * 0.28f * thumb * thumb;
                        if (r == 0) y += ring.rz * (0.42f * Mathf.Abs(Mathf.Cos(ang)) - 0.11f);
                        x -= Mathf.Sign(ring.cx) * ring.rx * (r == 0 ? 0.95f : 0.18f);
                    }
                    else if (part == GarmentPart.Skirt)
                    {
                        y += (1f - v) * ring.foldAmp * (0.84f * crease + 0.53f * Mathf.Cos(ang));
                        x += Mathf.Sin(v * Mathf.PI) * ring.rx * 0.047f;
                    }
                    float ao = Mathf.Lerp(0.74f, 1.0f, SmoothStep01(0f, 0.35f, v));
                    ao *= 1f - 0.16f * Mathf.Clamp01(-fold / Mathf.Max(0.002f, ring.foldAmp));
                    acc.AddVertex(new Vector3(x, y, z), new Vector2(u * 2f, v), new Color(ao, ao, ao, 1f), ring.bw);
                }
            }

            // Side wall quads: outward winding
            for (int r = 0; r < rings.Length - 1; r++)
            {
                for (int s = 0; s < sides; s++)
                {
                    int i0 = startBase + r * stride + s;
                    int i1 = i0 + 1;
                    int i2 = startBase + (r + 1) * stride + s;
                    int i3 = i2 + 1;
                    acc.AddTri(submesh, i0, i1, i2);
                    acc.AddTri(submesh, i1, i3, i2);
                }
            }

            // Split bottom cap (-Y normal)
            int botCapStart = acc.verts.Count;
            for (int s = 0; s <= sides; s++)
            {
                int src = startBase + s;
                acc.AddVertex(acc.verts[src], new Vector2(0.5f, 0f), new Color(0.58f, 0.58f, 0.58f, 1f), rings[0].bw);
            }
            int botCenter = acc.AddVertex(
                new Vector3(rings[0].cx, rings[0].y, rings[0].cz),
                new Vector2(0.5f, 0f),
                new Color(0.55f, 0.55f, 0.55f, 1f),
                rings[0].bw);
            for (int s = 0; s < sides; s++)
            {
                acc.AddTri(submesh, botCenter, botCapStart + s + 1, botCapStart + s);
            }

            // Split top cap (+Y normal)
            int topRingSrc = startBase + (rings.Length - 1) * stride;
            int topCapStart = acc.verts.Count;
            for (int s = 0; s <= sides; s++)
            {
                int src = topRingSrc + s;
                acc.AddVertex(acc.verts[src], new Vector2(0.5f, 1f), Color.white, rings[rings.Length - 1].bw);
            }
            int topCenter = acc.AddVertex(
                new Vector3(rings[rings.Length - 1].cx, maxY + (part == GarmentPart.Sleeve ? rings[rings.Length - 1].rx * 0.23f : 0f), rings[rings.Length - 1].cz),
                new Vector2(0.5f, 1f),
                Color.white,
                rings[rings.Length - 1].bw);
            for (int s = 0; s < sides; s++)
            {
                acc.AddTri(submesh, topCenter, topCapStart + s, topCapStart + s + 1);
            }
        }

        private static void AppendSculptedFootOrShoeToSkinned(
            SkinnedMeshAccumulator acc,
            int submesh,
            Vector3 heelCenter,
            float halfW,
            float height,
            float length,
            float yawDeg,
            BoneWeight bw)
        {
            const int sides = 8;
            Quaternion yawRot = Quaternion.Euler(0f, yawDeg, 0f);
            (float y, float zOff, float rx, float rz)[] profile =
            {
                (0.000f,          0.018f * (length / 0.16f), halfW * 0.94f, length * 0.48f),
                (height * 0.35f,  0.014f * (length / 0.16f), halfW * 1.00f, length * 0.50f),
                (height * 0.78f,  0.002f,                    halfW * 0.88f, length * 0.42f),
                (height,         -0.012f * (length / 0.16f), halfW * 0.68f, length * 0.28f)
            };

            int startBase = acc.verts.Count;
            int stride = sides + 1;
            for (int r = 0; r < profile.Length; r++)
            {
                var p = profile[r];
                float v = r / (float)(profile.Length - 1);
                for (int s = 0; s <= sides; s++)
                {
                    float u = s / (float)sides;
                    float ang = (s == sides) ? 0f : u * Mathf.PI * 2f;
                    Vector3 local = new Vector3(Mathf.Sin(ang) * p.rx, p.y, Mathf.Cos(ang) * p.rz + p.zOff);
                    Vector3 pos = heelCenter + yawRot * local;
                    float ao = Mathf.Lerp(0.72f, 0.96f, v);
                    acc.AddVertex(pos, new Vector2(u, v), new Color(ao, ao, ao, 1f), bw);
                }
            }

            for (int r = 0; r < profile.Length - 1; r++)
            {
                for (int s = 0; s < sides; s++)
                {
                    int i0 = startBase + r * stride + s;
                    int i1 = i0 + 1;
                    int i2 = startBase + (r + 1) * stride + s;
                    int i3 = i2 + 1;
                    acc.AddTri(submesh, i0, i1, i2);
                    acc.AddTri(submesh, i1, i3, i2);
                }
            }

            // Bottom cap
            int botStart = acc.verts.Count;
            for (int s = 0; s <= sides; s++)
                acc.AddVertex(acc.verts[startBase + s], new Vector2(0.5f, 0f), new Color(0.55f, 0.55f, 0.55f, 1f), bw);
            int botCenter = acc.AddVertex(heelCenter + yawRot * new Vector3(0f, profile[0].y, profile[0].zOff), new Vector2(0.5f, 0f), new Color(0.55f, 0.55f, 0.55f, 1f), bw);
            for (int s = 0; s < sides; s++)
                acc.AddTri(submesh, botCenter, botStart + s + 1, botStart + s);

            // Top cap
            int topSrc = startBase + (profile.Length - 1) * stride;
            int topStart = acc.verts.Count;
            for (int s = 0; s <= sides; s++)
                acc.AddVertex(acc.verts[topSrc + s], new Vector2(0.5f, 1f), Color.white, bw);
            int topCenter = acc.AddVertex(heelCenter + yawRot * new Vector3(0f, profile[profile.Length - 1].y, profile[profile.Length - 1].zOff), new Vector2(0.5f, 1f), Color.white, bw);
            for (int s = 0; s < sides; s++)
                acc.AddTri(submesh, topCenter, topStart + s, topStart + s + 1);
        }

        private static void AppendSculptedHeadToSkinned(
            SkinnedMeshAccumulator acc,
            int submesh,
            Vector3 headCenter,
            float rx,
            float ry,
            float rz,
            int headBoneIdx,
            int jawBoneIdx,
            bool useCianJaw)
        {
            const int rings = 12;
            const int segs = 16;

            int startBase = acc.verts.Count;
            for (int r = 1; r < rings; r++)
            {
                float v = r / (float)rings;
                float phi = (v - 0.5f) * Mathf.PI;
                float cosPhi = Mathf.Cos(phi);
                float sinPhi = Mathf.Sin(phi);

                for (int s = 0; s <= segs; s++)
                {
                    float u = s / (float)segs;
                    float theta = (s == segs) ? -Mathf.PI : (u - 0.5f) * Mathf.PI * 2f;
                    float sinT = Mathf.Sin(theta);
                    float cosT = Mathf.Cos(theta);

                    float jawTaperX = v < 0.45f ? Mathf.Lerp(0.64f, 1.0f, v / 0.45f) : Mathf.Lerp(1.0f, 0.96f, (v - 0.45f) / 0.55f);
                    float backSkullZ = cosT < 0f && v > 0.35f ? 1.10f : 1.0f;

                    float x = sinT * cosPhi * rx * jawTaperX;
                    float y = sinPhi * ry;
                    float z = cosT * cosPhi * rz * backSkullZ;

                    float jawWeight = 0f;
                    float socketAO = 1f;
                    if (cosT > 0.2f)
                    {
                        float frontWeight = SmoothStep01(0.2f, 0.7f, cosT);

                        float brow = Mathf.Exp(-((v - 0.62f) * (v - 0.62f)) / 0.0045f) * frontWeight;
                        z += brow * rz * 0.10f;

                        float eyeL = Mathf.Exp(-(((u - 0.432f) / 0.042f) * ((u - 0.432f) / 0.042f) + ((v - 0.545f) / 0.055f) * ((v - 0.545f) / 0.055f)));
                        float eyeR = Mathf.Exp(-(((u - 0.568f) / 0.042f) * ((u - 0.568f) / 0.042f) + ((v - 0.545f) / 0.055f) * ((v - 0.545f) / 0.055f)));
                        socketAO -= 0.23f * Mathf.Clamp01(eyeL + eyeR);
                        z -= Mathf.Clamp01(eyeL + eyeR) * rz * 0.18f;
                        // Continuidade do dorso nasal e depressão abaixo do zigoma.
                        float bridge = Mathf.Exp(-Mathf.Pow((u - 0.5f) / 0.032f, 2f) - Mathf.Pow((v - 0.51f) / 0.115f, 2f));
                        float hollow = Mathf.Exp(-Mathf.Pow((Mathf.Abs(u - 0.5f) - 0.105f) / 0.056f, 2f) - Mathf.Pow((v - 0.34f) / 0.070f, 2f));
                        z += rz * (0.09f * bridge - 0.067f * hollow);
                        x *= 1f - 0.05f * hollow;

                        float nose = Mathf.Exp(-(((u - 0.50f) / 0.026f) * ((u - 0.50f) / 0.026f) + ((v - 0.44f) / 0.068f) * ((v - 0.44f) / 0.068f)));
                        z += nose * rz * 0.18f;

                        float cheek = (Mathf.Exp(-(((u - 0.40f) / 0.045f) * ((u - 0.40f) / 0.045f)))
                                     + Mathf.Exp(-(((u - 0.60f) / 0.045f) * ((u - 0.60f) / 0.045f))))
                                     * Mathf.Exp(-(((v - 0.44f) / 0.055f) * ((v - 0.44f) / 0.055f)));
                        x *= (1f + cheek * 0.07f);
                        z += cheek * rz * 0.05f;

                        // Subtle mouth cavity recess + jaw bone weight for attack lunge mouth opening
                        float mouthRecess = Mathf.Exp(-(((u - 0.50f) / 0.048f) * ((u - 0.50f) / 0.048f) + ((v - 0.285f) / 0.032f) * ((v - 0.285f) / 0.032f)));
                        z -= mouthRecess * rz * 0.07f;

                        float chin = Mathf.Exp(-(((u - 0.50f) / 0.06f) * ((u - 0.50f) / 0.06f) + ((v - 0.15f) / 0.065f) * ((v - 0.15f) / 0.065f)));
                        z += chin * rz * 0.09f;

                        if (cosT > 0.55f && v < 0.35f)
                        {
                            jawWeight = Mathf.Clamp01((mouthRecess * 0.55f + chin * 0.35f) * frontWeight) * 0.55f;
                        }
                    }

                    // The two male rigs share a softer, hand-weighted jaw. Keep the original
                    // mask in ring/column space so reshaping the cheeks cannot repaint the skin.
                    if (useCianJaw)
                    {
                        int distance = Mathf.Abs(s - segs / 2);
                        jawWeight = (r, distance) switch
                        {
                            (1, 0) => 0.0470627323f, (1, 1) => 0.0157140568f,
                            (2, 0) => 0.126175895f,  (2, 1) => 0.0421295837f,
                            (3, 0) => 0.0766511038f, (3, 1) => 0.0158288348f,
                            (4, 0) => 0.0216765217f,
                            _ => 0f
                        };
                    }
                    BoneWeight bw = jawWeight > 0.01f
                        ? MakeBoneWeight(headBoneIdx, 1f - jawWeight, jawBoneIdx, jawWeight)
                        : MakeBoneWeight(headBoneIdx, 1f);

                    float ao = socketAO * Mathf.Lerp(0.76f, 1.0f, SmoothStep01(0f, 0.35f, v));
                    acc.AddVertex(headCenter + new Vector3(x, y, z), new Vector2(u, v), new Color(ao, ao, ao, 1f), bw);
                }
            }

            int stride = segs + 1;
            int innerRingCount = rings - 1;
            for (int r = 0; r < innerRingCount - 1; r++)
            {
                for (int s = 0; s < segs; s++)
                {
                    int i0 = startBase + r * stride + s;
                    int i1 = i0 + 1;
                    int i2 = startBase + (r + 1) * stride + s;
                    int i3 = i2 + 1;
                    acc.AddTri(submesh, i0, i1, i2);
                    acc.AddTri(submesh, i1, i3, i2);
                }
            }

            BoneWeight headOnly = MakeBoneWeight(headBoneIdx, 1f);
            int botPole = acc.AddVertex(headCenter + new Vector3(0f, -ry, 0f), new Vector2(0.5f, 0f), new Color(0.74f, 0.74f, 0.74f, 1f), headOnly);
            for (int s = 0; s < segs; s++)
                acc.AddTri(submesh, botPole, startBase + s + 1, startBase + s);

            int topRingStart = startBase + (innerRingCount - 1) * stride;
            int topPole = acc.AddVertex(headCenter + new Vector3(0f, ry, 0f), new Vector2(0.5f, 1f), Color.white, headOnly);
            for (int s = 0; s < segs; s++)
                acc.AddTri(submesh, topPole, topRingStart + s, topRingStart + s + 1);
        }

        private static void AppendSculptedHairCurtainToSkinned(
            SkinnedMeshAccumulator acc,
            int submesh,
            Vector3 headCenter,
            float headRx,
            float headRy,
            float headRz,
            float dropLength,
            int rings,
            int segs,
            int headBoneIdx,
            int hairSwayBoneIdx)
        {
            const float shellThick = 0.011f;

            Vector3[,] outerPos = new Vector3[rings + 1, segs + 1];
            Vector3[,] innerPos = new Vector3[rings + 1, segs + 1];
            Vector2[,] gridUv = new Vector2[rings + 1, segs + 1];
            Color[,] gridCol = new Color[rings + 1, segs + 1];
            BoneWeight[,] gridBw = new BoneWeight[rings + 1, segs + 1];

            for (int r = 0; r <= rings; r++)
            {
                float t = r / (float)rings;
                float yOut = t < 0.35f
                    ? Mathf.Lerp(headRy * 1.09f, headRy * 0.20f, t / 0.35f)
                    : Mathf.Lerp(headRy * 0.20f, -dropLength, (t - 0.35f) / 0.65f);
                float yIn = yOut - (t < 0.25f ? Mathf.Lerp(0.009f, 0.002f, t / 0.25f) : 0f);

                float radScale = t < 0.35f
                    ? Mathf.Lerp(0.24f, 1.15f, Mathf.Pow(Mathf.Sin((t / 0.35f) * Mathf.PI * 0.5f), 0.67f))
                    : Mathf.Lerp(1.15f, 1.44f, (t - 0.35f) / 0.65f);

                float halfGapDeg = t < 0.20f ? Mathf.Lerp(10f, 24f, t / 0.20f) : Mathf.Lerp(24f, 44f, (t - 0.20f) / 0.80f);
                float startAng = halfGapDeg * Mathf.Deg2Rad;
                float endAng = (360f - halfGapDeg) * Mathf.Deg2Rad;

                float drapeBlend = SmoothStep01(0.32f, 0.92f, t);
                BoneWeight rowBw = hairSwayBoneIdx != headBoneIdx && drapeBlend > 0.01f
                    ? MakeBoneWeight(headBoneIdx, 1f - drapeBlend, hairSwayBoneIdx, drapeBlend)
                    : MakeBoneWeight(headBoneIdx, 1f);

                for (int s = 0; s <= segs; s++)
                {
                    float su = s / (float)segs;
                    float ang = Mathf.Lerp(startAng, endAng, su)
                        + Mathf.Lerp(0.24f, -0.12f, t) + 0.04f * Mathf.Sin(su * 12.56637f + t * 4f);
                    float sinA = Mathf.Sin(ang);
                    float cosA = Mathf.Cos(ang);
                    float wave = drapeBlend * (0.010f * Mathf.Sin(su * Mathf.PI * 6f + t * 2.5f)
                        + 0.004f * Mathf.Cos(su * Mathf.PI * 10f - t));
                    float tip = drapeBlend * drapeBlend * Mathf.Min(dropLength, 0.34f)
                        * (0.12f * Mathf.Sin(su * 19f) + 0.046f * Mathf.Cos(su * 31f) + 0.06f * Mathf.Sin(ang));
                    float zBackFactor = cosA < 0f ? 1.14f : 1.04f;
                    float drapeBackZ = t > 0.45f ? -((t - 0.45f) / 0.55f) * 0.032f : 0f;

                    float rxOut = headRx * radScale + wave;
                    float rzOut = headRz * radScale * zBackFactor + wave;
                    float rxIn = Mathf.Max(0.008f, rxOut - shellThick);
                    float rzIn = Mathf.Max(0.008f, rzOut - shellThick);

                    outerPos[r, s] = headCenter + new Vector3(sinA * rxOut, yOut + tip, cosA * rzOut + drapeBackZ);
                    innerPos[r, s] = headCenter + new Vector3(sinA * rxIn, yIn + tip, cosA * rzIn + drapeBackZ);
                    gridUv[r, s] = new Vector2(su * 2f, 1f - t);
                    float ao = Mathf.Lerp(0.95f, 0.68f, t);
                    gridCol[r, s] = new Color(ao, ao, ao, 1f);
                    gridBw[r, s] = rowBw;
                }
            }

            int stride = segs + 1;
            int outBase = acc.verts.Count;
            for (int r = 0; r <= rings; r++)
                for (int s = 0; s <= segs; s++)
                    acc.AddVertex(outerPos[r, s], gridUv[r, s], gridCol[r, s], gridBw[r, s]);
            for (int r = 0; r < rings; r++)
                for (int s = 0; s < segs; s++)
                {
                    int o00 = outBase + r * stride + s;
                    int o01 = o00 + 1;
                    int o10 = outBase + (r + 1) * stride + s;
                    int o11 = o10 + 1;
                    acc.AddTri(submesh, o00, o10, o01);
                    acc.AddTri(submesh, o01, o10, o11);
                }

            int inBase = acc.verts.Count;
            for (int r = 0; r <= rings; r++)
                for (int s = 0; s <= segs; s++)
                    acc.AddVertex(innerPos[r, s], gridUv[r, s], gridCol[r, s] * 0.78f, gridBw[r, s]);
            for (int r = 0; r < rings; r++)
                for (int s = 0; s < segs; s++)
                {
                    int i00 = inBase + r * stride + s;
                    int i01 = i00 + 1;
                    int i10 = inBase + (r + 1) * stride + s;
                    int i11 = i10 + 1;
                    acc.AddTri(submesh, i00, i01, i10);
                    acc.AddTri(submesh, i01, i11, i10);
                }

            void AddRimQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 uv, Color col, BoneWeight bwA, BoneWeight bwB, BoneWeight bwC, BoneWeight bwD)
            {
                int idx = acc.verts.Count;
                acc.AddVertex(a, uv, col, bwA);
                acc.AddVertex(b, uv, col, bwB);
                acc.AddVertex(c, uv, col, bwC);
                acc.AddVertex(d, uv, col, bwD);
                acc.AddTri(submesh, idx, idx + 1, idx + 2);
                acc.AddTri(submesh, idx, idx + 2, idx + 3);
            }

            for (int s = 0; s < segs; s++)
                AddRimQuad(outerPos[0, s], outerPos[0, s + 1], innerPos[0, s + 1], innerPos[0, s], gridUv[0, s], gridCol[0, s], gridBw[0, s], gridBw[0, s + 1], gridBw[0, s + 1], gridBw[0, s]);

            for (int s = 0; s < segs; s++)
                AddRimQuad(outerPos[rings, s + 1], outerPos[rings, s], innerPos[rings, s], innerPos[rings, s + 1], gridUv[rings, s], gridCol[rings, s], gridBw[rings, s + 1], gridBw[rings, s], gridBw[rings, s], gridBw[rings, s + 1]);

            for (int r = 0; r < rings; r++)
                AddRimQuad(outerPos[r + 1, 0], outerPos[r, 0], innerPos[r, 0], innerPos[r + 1, 0], gridUv[r, 0], gridCol[r, 0], gridBw[r + 1, 0], gridBw[r, 0], gridBw[r, 0], gridBw[r + 1, 0]);

            for (int r = 0; r < rings; r++)
                AddRimQuad(outerPos[r, segs], outerPos[r + 1, segs], innerPos[r + 1, segs], innerPos[r, segs], gridUv[r, segs], gridCol[r, segs], gridBw[r, segs], gridBw[r + 1, segs], gridBw[r + 1, segs], gridBw[r, segs]);
        }

        // Six sections use the same 24 weighted vertices as the original tie. Follow the
        // shirt from the loose knot to the flared blade without extending into the neck.
        private static void AppendOfficeTie(SkinnedMeshAccumulator acc, float baseY, float scale)
        {
            var profile = new (float y, float x, float z, float halfWidth, float depth)[]
            {
                (0.079f, -0.019f, 0.110f, 0.002f, 0.003f),
                (0.104f, -0.017f, 0.111f, 0.027f, 0.003f),
                (0.263f, -0.009f, 0.124f, 0.019f, 0.003f),
                (0.384f, -0.003f, 0.116f, 0.012f, 0.003f),
                (0.398f, -0.002f, 0.115f, 0.014f, 0.009f),
                (0.438f,  0.000f, 0.092f, 0.022f, 0.012f)
            };
            BoneWeight weight = MakeBoneWeight(16, 0.85f, 1, 0.15f);
            int start = acc.verts.Count;
            foreach (var row in profile)
            {
                int first = acc.verts.Count;
                for (int i = 0; i < 4; ++i)
                {
                    float x = row.x + (i < 2 ? -row.halfWidth : row.halfWidth);
                    float z = row.z + (i == 1 || i == 2 ? row.depth : -row.depth);
                    acc.AddVertex(Vector3.up * baseY + new Vector3(x, row.y, z) * scale,
                        new Vector2(i < 2 ? 0f : 1f, row.y * 2f), Color.white, weight);
                }
                if (first == start) continue;
                for (int i = 0; i < 4; ++i)
                {
                    int a = first + i, b = first + (i + 1) % 4;
                    acc.AddTri(4, a - 4, b - 4, a);
                    acc.AddTri(4, b - 4, b, a);
                }
            }
            int top = acc.verts.Count - 4;
            acc.AddTri(4, start, start + 2, start + 1);
            acc.AddTri(4, start, start + 3, start + 2);
            acc.AddTri(4, top, top + 1, top + 2);
            acc.AddTri(4, top, top + 2, top + 3);
        }

        private static Mesh FinalizeAndSaveSkinnedMesh(
            SkinnedMeshAccumulator acc,
            string assetName,
            Matrix4x4[] bindposes,
            float yGroundShift)
        {
            if (Mathf.Abs(yGroundShift) > 1e-6f)
            {
                for (int i = 0; i < acc.verts.Count; i++)
                {
                    Vector3 v = acc.verts[i];
                    v.y += yGroundShift;
                    acc.verts[i] = v;
                }
            }

            Mesh m = new Mesh { name = assetName };
            m.subMeshCount = acc.submeshTris.Count;
            m.SetVertices(acc.verts);
            m.SetUVs(0, acc.uvs);
            m.SetColors(acc.colors);
            m.boneWeights = acc.weights.ToArray();
            for (int sm = 0; sm < acc.submeshTris.Count; sm++)
            {
                m.SetTriangles(acc.submeshTris[sm], sm);
            }
            m.RecalculateNormals();

            // Guarantee zero flipped normals across all submeshes (AuditCustomMeshesWatertightness invariant)
            Vector3[] vArr = m.vertices;
            Vector3[] nArr = m.normals;
            // A costura longitudinal de UV mantém dois índices com a mesma
            // normal. Não atravesse as arestas duras das tampas ou dos sapatos.
            var seam = new Dictionary<Vector3, int>();
            for (int i = 0; i < vArr.Length; i++)
            {
                if (seam.TryGetValue(vArr[i], out int other) &&
                    Mathf.Abs(acc.uvs[i].x - acc.uvs[other].x) >= 0.99f && Vector3.Dot(nArr[i], nArr[other]) > 0.45f)
                    nArr[i] = nArr[other] = (nArr[i] + nArr[other]).normalized;
                else seam[vArr[i]] = i;
            }
            // Keep the vertex layout and all rig weights intact even at a sharp folded hem.
            // Constrain only the normals pointing outside an incident face's visible hemisphere.
            bool AdjustNormal(int index, Vector3 face)
            {
                Vector3 n = nArr[index];
                float alignment = Vector3.Dot(n, face);
                if (alignment >= 0.01f) return false;
                nArr[index] = (n + (0.035f - alignment) * face).normalized;
                return true;
            }

            for (int pass = 0; pass < 8; ++pass)
            {
                bool changed = false;
                foreach (List<int> indices in acc.submeshTris)
                {
                    for (int t = 0; t < indices.Count; t += 3)
                    {
                        int i = indices[t], j = indices[t + 1], k = indices[t + 2];
                        Vector3 cross = Vector3.Cross((vArr[j] - vArr[i]) * 1000f, (vArr[k] - vArr[i]) * 1000f);
                        if (cross.sqrMagnitude <= 1e-12f) continue;
                        Vector3 face = cross.normalized;
                        changed |= AdjustNormal(i, face);
                        changed |= AdjustNormal(j, face);
                        changed |= AdjustNormal(k, face);
                    }
                }
                if (!changed) break;
            }
            m.normals = nArr;
            m.bindposes = bindposes;
            m.RecalculateBounds();

            EnsureCharacterAssetFolders();
            string path = $"{CharacterModelsFolder}/{assetName}.asset";
            Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null)
            {
                existing.Clear(false);
                existing.vertices = m.vertices;
                existing.normals = m.normals;
                existing.colors = m.colors;
                existing.uv = m.uv;
                existing.boneWeights = acc.weights.ToArray();
                existing.bindposes = m.bindposes;
                existing.subMeshCount = m.subMeshCount;
                for (int sm = 0; sm < m.subMeshCount; ++sm)
                    existing.SetTriangles(m.GetTriangles(sm), sm, false);
                existing.bounds = m.bounds;
                Object.DestroyImmediate(m);
                EditorUtility.SetDirty(existing);
                return existing;
            }

            AssetDatabase.CreateAsset(m, path);
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>
        /// Builds a real skeletal rigged PS1/VHS low-poly 3D humanoid (~2,000 triangles) using
        /// a unified SkinnedMeshRenderer (17 articulated bones with smooth multi-bone weights),
        /// a saved AnimatorController, and 6 real .anim AnimationClip assets in Assets/Models/Characters/.
        /// Grounded cleanly at exact local Y = 0.000f.
        /// </summary>
        private static GameObject BuildSculptedPS1Humanoid(
            Transform parent,
            string name,
            SilhouetteArchetype archetype,
            Material overrideGarmentMat,
            Material overrideSkinMat,
            GreyboxPalette pal)
        {
            CharacterMaterials cm = EnsureCharacterMaterials(pal);
            AnimatorController controller = EnsureHumanoidAnimatorController();

            bool isChild = archetype == SilhouetteArchetype.ChildWatcher;
            bool isShadow = archetype == SilhouetteArchetype.ShadowDash;
            bool isMargaret = archetype == SilhouetteArchetype.Margaret;
            bool isSlumpedCian = archetype == SilhouetteArchetype.SlumpedCian;

            Material faceMat = isShadow
                ? pal.shadowBlack
                : (isChild ? cm.childFace : (isSlumpedCian ? cm.cianFace : cm.margaretFace));
            Material skinMat = isShadow ? pal.shadowBlack : (overrideSkinMat != null ? overrideSkinMat : pal.margaretPallor);
            Material garmentMat = isShadow
                ? pal.shadowBlack
                : (isChild ? cm.childGownCloth : (isMargaret ? cm.nightgownCloth : (overrideGarmentMat != null ? overrideGarmentMat : pal.cianShirtWrinkled)));
            Material hairMat = isShadow ? pal.shadowBlack : cm.hairDark;
            Material lowerGarmentMat = isShadow ? pal.shadowBlack : (isSlumpedCian ? pal.cianTrousersDark : garmentMat);
            Material accentMat = isShadow ? pal.shadowBlack : (isSlumpedCian ? pal.bookSlateBlue : hairMat);

            float scale = isChild ? 0.68f : (isSlumpedCian ? 1.02f : 1.0f);

            // Key anatomical heights (grounded at Y = 0.000m)
            float hipsY = 0.86f * scale;
            float kneeY = 0.44f * scale;
            float torsoBaseY = (isMargaret || isChild) ? 0.92f * scale : 0.86f * scale;
            float shoulderY = torsoBaseY + 0.43f * scale;
            float elbowY = shoulderY - 0.27f * scale;
            float wristY = shoulderY - 0.51f * scale;
            float neckY = shoulderY + 0.042f * scale;
            float headRx = (isChild ? 0.080f : 0.092f) * (isChild ? 1f : scale);
            float headRy = (isChild ? 0.094f : 0.118f) * (isChild ? 1f : scale);
            float headRz = (isChild ? 0.088f : 0.104f) * (isChild ? 1f : scale);
            float headCenterY = neckY + 0.074f * scale + headRy * 0.86f;
            float armX = 0.196f * scale;
            float legX = 0.088f * scale;

            // 1. Construct exact 17-bone skeletal rig under root
            GameObject root = CreateContainer(parent, name);

            Transform boneHips = CreateContainer(root.transform, "Bone_Hips").transform;
            boneHips.localPosition = new Vector3(0f, hipsY, 0f);

            Transform boneTorso = CreateContainer(root.transform, "Torso_Esguio").transform;
            boneTorso.localPosition = new Vector3(0f, torsoBaseY, 0f);

            Transform boneShoulders = CreateContainer(root.transform, "Ombros_Curvados").transform;
            boneShoulders.localPosition = new Vector3(0f, shoulderY, 0.008f * scale);

            Transform boneNeck = CreateContainer(root.transform, "Pescoco_Inclinado").transform;
            boneNeck.localPosition = new Vector3(0f, neckY, 0.014f * scale);

            Transform boneHead = CreateContainer(root.transform, "Cabeca_Silhueta").transform;
            boneHead.localPosition = new Vector3(0f, headCenterY, 0.020f * scale);

            Transform boneMouth = CreateContainer(boneHead, "Boca_Escura").transform;
            boneMouth.localPosition = new Vector3(0f, -headRy * 0.44f, headRz * 0.84f);
            boneMouth.localScale = Vector3.one;

            Transform boneArmL = CreateContainer(root.transform, "Braco_Esq").transform;
            boneArmL.localPosition = new Vector3(-armX, shoulderY - 0.014f * scale, 0.008f * scale);
            Transform boneForearmL = CreateContainer(boneArmL, "Antebraco_Esq").transform;
            boneForearmL.localPosition = new Vector3(0f, elbowY - (shoulderY - 0.014f * scale), 0.004f * scale);
            Transform boneHandL = CreateContainer(boneForearmL, "Mao_Esq").transform;
            boneHandL.localPosition = new Vector3(0f, wristY - elbowY, 0.008f * scale);

            Transform boneArmR = CreateContainer(root.transform, "Braco_Dir").transform;
            boneArmR.localPosition = new Vector3(armX, shoulderY - 0.014f * scale, 0.008f * scale);
            Transform boneForearmR = CreateContainer(boneArmR, "Antebraco_Dir").transform;
            boneForearmR.localPosition = new Vector3(0f, elbowY - (shoulderY - 0.014f * scale), 0.004f * scale);
            Transform boneHandR = CreateContainer(boneForearmR, "Mao_Dir").transform;
            boneHandR.localPosition = new Vector3(0f, wristY - elbowY, 0.008f * scale);

            Transform boneLegL = CreateContainer(root.transform, "Perna_Esq").transform;
            boneLegL.localPosition = new Vector3(-legX, hipsY, 0f);
            Transform boneShinL = CreateContainer(boneLegL, "Canela_Esq").transform;
            boneShinL.localPosition = new Vector3(0f, kneeY - hipsY, 0.006f * scale);

            Transform boneLegR = CreateContainer(root.transform, "Perna_Dir").transform;
            boneLegR.localPosition = new Vector3(legX, hipsY, 0f);
            Transform boneShinR = CreateContainer(boneLegR, "Canela_Dir").transform;
            boneShinR.localPosition = new Vector3(0f, kneeY - hipsY, 0.006f * scale);

            Transform boneSecondary;
            if (isMargaret || isChild)
            {
                boneSecondary = CreateContainer(boneHead, "Cabelo_Caido_Esq").transform;
                boneSecondary.localPosition = new Vector3(0f, -headRy * 0.35f, -headRz * 0.25f);
            }
            else if (isSlumpedCian)
            {
                boneSecondary = CreateContainer(boneTorso, "Gravata_Frouxa").transform;
                boneSecondary.localPosition = new Vector3(0f, 0.26f * scale, 0.108f * scale);
            }
            else
            {
                boneSecondary = CreateContainer(boneHips, "Bone_Secondary").transform;
                boneSecondary.localPosition = Vector3.zero;
            }

            Transform[] bones =
            {
                boneHips,      // 0
                boneTorso,     // 1
                boneShoulders, // 2
                boneNeck,      // 3
                boneHead,      // 4
                boneMouth,     // 5
                boneArmL,      // 6
                boneForearmL,  // 7
                boneHandL,     // 8
                boneArmR,      // 9
                boneForearmR,  // 10
                boneHandR,     // 11
                boneLegL,      // 12
                boneShinL,     // 13
                boneLegR,      // 14
                boneShinR,     // 15
                boneSecondary  // 16
            };

            // 2. Build unified watertight low-poly PS1 skinned geometry (~2,000 tris)
            // Submeshes: 0=Face, 1=Skin(Neck/Forearms/Hands/Feet), 2=UpperGarment, 3=LowerGarment/Shoes, 4=Hair/Tie
            var acc = new SkinnedMeshAccumulator(submeshCount: 5);

            // 2A. Continuous Anatomical Torso + Shoulders + Neck Collar (Submesh 2 = UpperGarment)
            AppendSculptedLoftToSkinned(acc, submesh: 2, sides: 14, new[]
            {
                (torsoBaseY - 0.03f * scale, 0f, 0.000f,        0.130f * scale, 0.092f * scale, 0.002f * scale, MakeBoneWeight(0, 0.65f, 1, 0.35f)),
                (torsoBaseY + 0.07f * scale, 0f, 0.002f * scale, 0.124f * scale, 0.088f * scale, 0.003f * scale, MakeBoneWeight(0, 0.25f, 1, 0.75f)),
                (torsoBaseY + 0.18f * scale, 0f, 0.006f * scale, 0.146f * scale, 0.104f * scale, 0.004f * scale, MakeBoneWeight(1, 0.85f, 2, 0.15f)),
                (torsoBaseY + 0.29f * scale, 0f, 0.008f * scale, 0.168f * scale, 0.108f * scale, 0.003f * scale, MakeBoneWeight(1, 0.45f, 2, 0.55f)),
                (torsoBaseY + 0.38f * scale, 0f, 0.008f * scale, 0.192f * scale, 0.099f * scale, 0.003f * scale, MakeBoneWeight(1, 0.15f, 2, 0.85f)),
                (shoulderY + 0.005f * scale, 0f, 0.008f * scale, 0.187f * scale, 0.083f * scale, 0.002f * scale, MakeBoneWeight(2, 1.00f)),
                (shoulderY + 0.044f * scale, 0f, 0.011f * scale, 0.124f * scale, 0.070f * scale, 0.001f * scale, MakeBoneWeight(2, 0.65f, 3, 0.35f)),
                (neckY + 0.010f * scale,     0f, 0.013f * scale, 0.064f * scale, 0.060f * scale, 0f,             MakeBoneWeight(2, 0.35f, 3, 0.65f))
            });

            // 2B. Anatomical Neck (Submesh 1 = Skin) smoothly blending Shoulders -> Neck -> Head
            AppendSculptedLoftToSkinned(acc, submesh: 1, sides: 10, new[]
            {
                (neckY - 0.018f * scale, 0f, 0.012f * scale, 0.056f * scale, 0.056f * scale, 0f, MakeBoneWeight(2, 0.35f, 3, 0.65f)),
                (neckY + 0.030f * scale, 0f, 0.015f * scale, 0.046f * scale, 0.048f * scale, 0f, MakeBoneWeight(3, 0.85f, 4, 0.15f)),
                (neckY + 0.082f * scale, 0f, 0.018f * scale, 0.044f * scale, 0.046f * scale, 0f, MakeBoneWeight(3, 0.35f, 4, 0.65f)),
                (headCenterY - headRy * 0.40f, 0f, 0.020f * scale, 0.048f * scale, 0.050f * scale, 0f, MakeBoneWeight(4, 1.00f))
            });

            // 2C. Lower Body: Pleated Flowing Nightgown + Bare Feet (Margaret/Child) OR Articulated Legs + Shoes (Cian/Shadow)
            if (isMargaret || isChild)
            {
                // Grounded bare feet peeking cleanly beneath the gown hem (Y = 0.000m)
                AppendSculptedFootOrShoeToSkinned(acc, submesh: 1, new Vector3(-0.072f * scale, 0f, 0.016f * scale), 0.036f * scale, 0.044f * scale, 0.152f * scale, -6f, MakeBoneWeight(13, 1f));
                AppendSculptedFootOrShoeToSkinned(acc, submesh: 1, new Vector3( 0.072f * scale, 0f, 0.012f * scale), 0.036f * scale, 0.044f * scale, 0.152f * scale,  5f, MakeBoneWeight(15, 1f));

                // Continuous pleated nightgown from ankles to under-bust with natural stride sway weights
                AppendSculptedLoftToSkinned(acc, submesh: 3, sides: 16, new[]
                {
                    (0.036f * scale, 0f, -0.010f * scale, 0.218f * scale, 0.168f * scale, 0.016f * scale, MakeBoneWeight(0, 0.52f, 12, 0.24f, 14, 0.24f)),
                    (0.180f * scale, 0f, -0.008f * scale, 0.206f * scale, 0.156f * scale, 0.015f * scale, MakeBoneWeight(0, 0.62f, 12, 0.19f, 14, 0.19f)),
                    (0.360f * scale, 0f, -0.006f * scale, 0.192f * scale, 0.144f * scale, 0.013f * scale, MakeBoneWeight(0, 0.76f, 12, 0.12f, 14, 0.12f)),
                    (0.560f * scale, 0f, -0.003f * scale, 0.174f * scale, 0.130f * scale, 0.011f * scale, MakeBoneWeight(0, 0.88f, 1, 0.12f)),
                    (0.760f * scale, 0f, -0.001f * scale, 0.154f * scale, 0.114f * scale, 0.008f * scale, MakeBoneWeight(0, 0.72f, 1, 0.28f)),
                    (0.920f * scale, 0f,  0.002f * scale, 0.134f * scale, 0.098f * scale, 0.005f * scale, MakeBoneWeight(0, 0.30f, 1, 0.70f)),
                    (1.080f * scale, 0f,  0.005f * scale, 0.148f * scale, 0.106f * scale, 0.003f * scale, MakeBoneWeight(1, 1.00f))
                }, GarmentPart.Skirt);
            }
            else
            {
                // Pelvis trousers cap connecting both thighs smoothly
                AppendSculptedLoftToSkinned(acc, submesh: 3, sides: 12, new[]
                {
                    (0.74f * scale, 0f, 0.000f, 0.148f * scale, 0.100f * scale, 0.002f * scale, MakeBoneWeight(0, 1.00f)),
                    (0.84f * scale, 0f, 0.002f, 0.144f * scale, 0.098f * scale, 0.002f * scale, MakeBoneWeight(0, 0.80f, 1, 0.20f)),
                    (0.94f * scale, 0f, 0.004f, 0.134f * scale, 0.092f * scale, 0.001f * scale, MakeBoneWeight(0, 0.40f, 1, 0.60f))
                });

                // Articulated Left & Right Trousers + Knees + Shoes (with smooth thigh-to-shin skinning!)
                for (int side = -1; side <= 1; side += 2)
                {
                    int thighBone = side < 0 ? 12 : 14;
                    int shinBone = side < 0 ? 13 : 15;
                    float lx = side * legX;
                    AppendSculptedLoftToSkinned(acc, submesh: 3, sides: 10, new[]
                    {
                        (0.044f * scale, lx, 0.002f * scale, 0.046f * scale, 0.052f * scale, 0.002f * scale, MakeBoneWeight(shinBone, 1.00f)),
                        (0.240f * scale, lx, 0.000f,         0.054f * scale, 0.058f * scale, 0.002f * scale, MakeBoneWeight(shinBone, 1.00f)),
                        (0.390f * scale, lx, 0.006f * scale, 0.058f * scale, 0.062f * scale, 0.002f * scale, MakeBoneWeight(shinBone, 0.72f, thighBone, 0.28f)),
                        (0.450f * scale, lx, 0.009f * scale, 0.060f * scale, 0.064f * scale, 0.002f * scale, MakeBoneWeight(shinBone, 0.35f, thighBone, 0.65f)),
                        (0.640f * scale, lx, 0.004f * scale, 0.072f * scale, 0.076f * scale, 0.003f * scale, MakeBoneWeight(thighBone, 0.90f, 0, 0.10f)),
                        (0.840f * scale, lx, 0.000f,         0.084f * scale, 0.086f * scale, 0.002f * scale, MakeBoneWeight(thighBone, 0.65f, 0, 0.35f))
                    });

                    AppendSculptedFootOrShoeToSkinned(
                        acc, submesh: 4,
                        new Vector3(lx, 0f, 0.022f * scale),
                        0.042f * scale, 0.050f * scale, 0.178f * scale,
                        side * 4f,
                        MakeBoneWeight(shinBone, 1f));
                }

                if (isSlumpedCian)
                {
                    // Sculpted loose office tie weighted to Gravata_Frouxa bone (bone 16)
                    AppendOfficeTie(acc, torsoBaseY, scale);
                }
            }

            // 2D. Articulated Left & Right Arms (Continuous shoulder->bicep->elbow->forearm->wrist->hand + sleeves)
            for (int side = -1; side <= 1; side += 2)
            {
                int upperBone = side < 0 ? 6 : 9;
                int foreBone = side < 0 ? 7 : 10;
                int handBone = side < 0 ? 8 : 11;
                float ax = side * armX;
                float sFlare = side * 0.011f * scale;

                // Continuous skinned arm + hand (Submesh 1 = Skin)
                AppendSculptedLoftToSkinned(acc, submesh: 1, sides: 10, new[]
                {
                    (wristY - 0.112f * scale, ax + sFlare * 0.92f, 0.065f * scale, 0.013f * scale, 0.029f * scale, 0f, MakeBoneWeight(handBone, 1.00f)),
                    (wristY - 0.052f * scale, ax + sFlare * 1.10f, 0.055f * scale, 0.024f * scale, 0.038f * scale, 0f, MakeBoneWeight(handBone, 0.85f, foreBone, 0.15f)),
                    (wristY + 0.004f * scale, ax + sFlare * 1.02f, 0.049f * scale, 0.024f * scale, 0.026f * scale, 0f, MakeBoneWeight(foreBone, 0.70f, handBone, 0.30f)),
                    (elbowY - 0.120f * scale, ax + sFlare * 0.82f, 0.024f * scale, 0.032f * scale, 0.034f * scale, 0f, MakeBoneWeight(foreBone, 1.00f)),
                    (elbowY - 0.020f * scale, ax + sFlare * 0.60f, 0.010f * scale, 0.037f * scale, 0.039f * scale, 0f, MakeBoneWeight(foreBone, 0.68f, upperBone, 0.32f)),
                    (elbowY + 0.030f * scale, ax + sFlare * 0.45f, 0.009f * scale, 0.039f * scale, 0.041f * scale, 0f, MakeBoneWeight(foreBone, 0.25f, upperBone, 0.75f)),
                    (shoulderY - 0.130f * scale, ax + sFlare * 0.20f, 0.008f * scale, 0.044f * scale, 0.046f * scale, 0f, MakeBoneWeight(upperBone, 0.90f, 2, 0.10f)),
                    (shoulderY - 0.010f * scale, ax * 0.84f,          0.008f * scale, 0.035f * scale, 0.039f * scale, 0f, MakeBoneWeight(upperBone, 0.55f, 2, 0.45f))
                }, GarmentPart.Arm);

                // Draped Sleeve over upper arm (Submesh 2 = UpperGarment)
                AppendSculptedLoftToSkinned(acc, submesh: 2, sides: 10, new[]
                {
                    (elbowY - 0.035f * scale,    ax + sFlare * 0.65f, 0.010f * scale, 0.048f * scale, 0.050f * scale, 0.003f * scale, MakeBoneWeight(foreBone, 0.55f, upperBone, 0.45f)),
                    (shoulderY - 0.080f * scale, ax * 0.985f,         0.008f * scale, 0.057f * scale, 0.060f * scale, 0.005f * scale, MakeBoneWeight(upperBone, 0.88f, 2, 0.12f)),
                    (shoulderY + 0.012f * scale, ax * 0.84f,          0.008f * scale, 0.056f * scale, 0.051f * scale, 0.002f * scale, MakeBoneWeight(upperBone, 0.50f, 2, 0.50f))
                }, GarmentPart.Sleeve);
            }

            // 2E. Sculpted Anatomical PS1 Head (Submesh 0 = Face) + Volumetric Draped Hair (Submesh 4 = Hair)
            Vector3 headCenter = new Vector3(0f, headCenterY, 0.020f * scale);
            AppendSculptedHeadToSkinned(acc, submesh: 0, headCenter, headRx, headRy, headRz, headBoneIdx: 4, jawBoneIdx: 5,
                useCianJaw: isSlumpedCian || isShadow);

            if (isMargaret || isChild)
            {
                float hairDrop = isChild ? 0.23f : 0.39f;
                AppendSculptedHairCurtainToSkinned(
                    acc, submesh: 4, headCenter, headRx, headRy, headRz, hairDrop,
                    rings: 8, segs: 12, headBoneIdx: 4, hairSwayBoneIdx: 16);
            }
            else
            {
                AppendSculptedHairCurtainToSkinned(
                    acc, submesh: 4, headCenter, headRx, headRy, headRz, dropLength: 0.038f * scale,
                    rings: 5, segs: 12, headBoneIdx: 4, hairSwayBoneIdx: 4);
            }

            // 3. Guarantee exact Y = 0.000m floor grounding on both mesh vertices and bones before computing bindposes
            float minMeshY = float.MaxValue;
            for (int i = 0; i < acc.verts.Count; i++)
            {
                if (acc.verts[i].y < minMeshY) minMeshY = acc.verts[i].y;
            }
            float yShift = (minMeshY < float.MaxValue) ? -minMeshY : 0f;
            if (Mathf.Abs(yShift) > 1e-6f)
            {
                for (int b = 0; b < bones.Length; b++)
                {
                    if (bones[b].parent == root.transform)
                    {
                        Vector3 lp = bones[b].localPosition;
                        lp.y += yShift;
                        bones[b].localPosition = lp;
                    }
                }
            }

            // 4. Create SkinnedMeshRenderer holder directly at root origin and compute exact bindposes
            GameObject skinnedGo = CreateContainer(root.transform, "Corpo_Humanoide_Skinned");
            Matrix4x4 meshLocalToWorld = skinnedGo.transform.localToWorldMatrix;
            Matrix4x4[] bindposes = new Matrix4x4[bones.Length];
            for (int b = 0; b < bones.Length; b++)
            {
                bindposes[b] = bones[b].worldToLocalMatrix * meshLocalToWorld;
            }

            string meshAssetName = isMargaret
                ? "Mesh_Rigged_Margaret"
                : (isChild ? "Mesh_Rigged_ChildWatcher" : (isSlumpedCian ? "Mesh_Rigged_SlumpedCian" : "Mesh_Rigged_ShadowDash"));

            Mesh riggedMesh = FinalizeAndSaveSkinnedMesh(acc, meshAssetName, bindposes, yShift);

            SkinnedMeshRenderer smr = skinnedGo.AddComponent<SkinnedMeshRenderer>();
            smr.sharedMesh = riggedMesh;
            smr.bones = bones;
            smr.rootBone = boneHips;
            smr.sharedMaterials = new[] { faceMat, skinMat, garmentMat, lowerGarmentMat, isSlumpedCian ? accentMat : hairMat };
            if (isSlumpedCian)
            {
                // Submesh 4 has both shoes/tie/short hair; use dark hairMat (dark charcoal) so shoes, tie, and hair read cleanly without tint clash
                smr.sharedMaterials = new[] { faceMat, skinMat, garmentMat, lowerGarmentMat, hairMat };
            }
            smr.shadowCastingMode = ShadowCastingMode.On;
            smr.receiveShadows = true;
            smr.updateWhenOffscreen = true;
            smr.localBounds = new Bounds(new Vector3(0f, 0.90f * scale, 0.08f * scale), new Vector3(1.10f * scale, 2.05f * scale, 1.35f * scale));

            // 5. Wire real Unity Animator + saved AnimatorController / archetype OverrideController
            Animator animator = GetOrAdd<Animator>(root);
            animator.runtimeAnimatorController = EnsureArchetypeOverrideController(controller, archetype);
            animator.applyRootMotion = false;
            animator.updateMode = AnimatorUpdateMode.Normal;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

            GetOrAdd<HumanoidSpasmAnimator>(root);
            EditorUtility.SetDirty(root);
            return root;
        }
    }
}
#endif
