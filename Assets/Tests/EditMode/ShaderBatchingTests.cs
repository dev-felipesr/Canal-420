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
    public class ShaderBatchingTests : Canal420EditModeTestBase
    {
        [Test]
        public void FaucetSplashParticleSystemBuildsWithoutDurationWarning()
        {
            var go = new GameObject("TempFaucetTest");
            var captured = new List<string>();
            void Handler(string cond, string trace, LogType type)
            {
                if (type == LogType.Warning || type == LogType.Error || type == LogType.Assert || type == LogType.Exception)
                    captured.Add($"{type}: {cond}");
            }

            Application.logMessageReceived += Handler;
            try
            {
                var faucet = go.AddComponent<FaucetWaterController>();
                faucet.BuildSplashParticleSystemForTests();

                ParticleSystem ps = go.GetComponentInChildren<ParticleSystem>(true);
                Assert.IsNotNull(ps, "Splash ParticleSystem should be created.");
                Assert.AreEqual(2.0f, ps.main.duration, 0.001f);
                Assert.IsFalse(ps.main.playOnAwake);

                foreach (string msg in captured)
                {
                    Assert.IsFalse(msg.Contains("Setting the duration"), $"Unexpected ParticleSystem duration warning: {msg}");
                }
            }
            finally
            {
                Application.logMessageReceived -= Handler;
                Object.DestroyImmediate(go);
            }
        }


        [Test]
        public void ProceduralCRTFeedHoistedSamplersPreserveExactPixels()
        {
            var go = new GameObject("TempCRTTest");
            try
            {
                var crt = go.AddComponent<ProceduralCRTFeed>();
                float[] progresses = { 0.20f, 0.55f, 0.85f, 0.89f };
                float[] times = { 0.23f, 1.35f }; // 0.23f*4=0.92 > 0.88 (strobe); 1.35f*4=5.40 -> 0.40 (non-strobe)

                foreach (float p in progresses)
                {
                    crt.SetHauntProgress(p);
                    foreach (float t in times)
                    {
                        for (int py = 12; py < 170; py += 31)
                        {
                            float ny = py / 179f;
                            for (int px = 15; px < 225; px += 41)
                            {
                                float nx = px / 239f;
                                ReferencePsychedelic(p, nx, ny, t, out float er, out float eg, out float eb);
                                crt.SampleChannel420PsychedelicHorrorForTests(px, py, nx, ny, t, out float ar, out float ag, out float ab);
                                Assert.AreEqual(er, ar, 1e-5f, $"Psy R mismatch p={p} t={t} ({px},{py})");
                                Assert.AreEqual(eg, ag, 1e-5f, $"Psy G mismatch p={p} t={t} ({px},{py})");
                                Assert.AreEqual(eb, ab, 1e-5f, $"Psy B mismatch p={p} t={t} ({px},{py})");
                            }
                        }
                    }
                }

                // Verify Bleed against reference blend
                foreach (float t in times)
                {
                    for (int py = 10; py < 175; py += 27)
                    {
                        float ny = py / 179f;
                        for (int px = 20; px < 220; px += 39)
                        {
                            float nx = px / 239f;
                            float bandWave = Mathf.Sin(ny * 34f - t * 15f) + 0.55f * Mathf.Cos(ny * 78f + t * 23f);
                            float bleedPulse = 0.45f + 0.55f * Mathf.Sin(t * 4.8f);
                            float sliceThresh = Mathf.Lerp(0.75f, -0.35f, bleedPulse);
                            ReferencePsychedelic(0.89f, nx, ny, t, out float hr, out float hg, out float hb);
                            crt.SampleNews1994ForTests(px, py, nx, ny, t, out float nr, out float ng, out float nb);
                            float er, eg, eb;
                            if (bandWave > sliceThresh)
                            {
                                float mix = Mathf.Clamp01((bandWave - sliceThresh) * 1.85f);
                                er = mix >= 0.9999f ? hr : Mathf.Lerp(nr, hr, mix);
                                eg = mix >= 0.9999f ? hg : Mathf.Lerp(ng, hg, mix);
                                eb = mix >= 0.9999f ? hb : Mathf.Lerp(nb, hb, mix);
                            }
                            else
                            {
                                er = nr * 0.88f + hr * 0.14f;
                                eg = ng * 0.72f + hg * 0.08f;
                                eb = nb * 0.82f + hb * 0.16f;
                            }

                            crt.SampleCanal420BleedForTests(px, py, nx, ny, t, out float ar, out float ag, out float ab);
                            Assert.AreEqual(er, ar, 1e-5f, $"Bleed R mismatch t={t} ({px},{py})");
                            Assert.AreEqual(eg, ag, 1e-5f, $"Bleed G mismatch t={t} ({px},{py})");
                            Assert.AreEqual(eb, ab, 1e-5f, $"Bleed B mismatch t={t} ({px},{py})");
                        }
                    }
                }

                // Shock frame min visible frames survives while shockMinVisibleFrames > 0
                crt.TriggerShockFrame(0.01f, residualOnly: true);
                Assert.AreEqual(CRTFeedMode.DeadGlassResidualPulse, crt.ActiveMode);
                for (int f = 0; f < 3; f++)
                {
                    crt.UpdateForTests();
                    Assert.AreEqual(CRTFeedMode.DeadGlassResidualPulse, crt.ActiveMode, $"Shock mode cleared too early on frame {f + 1}");
                }
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }


        [Test]
        public void HorrorScreenOverlayFlashStaysVisibleForMinFrames()
        {
            var go = new GameObject("TempOverlayTest");
            try
            {
                var overlay = go.AddComponent<HorrorScreenOverlay>();
                overlay.TriggerSubliminalFlash(SubliminalType.Date1009, 0.095f, 0.42f);
                var img = overlay.SubliminalImageRef;
                Assert.IsNotNull(img);

                // Force timer near zero on frame 2 to simulate a huge dt hitch
                overlay.UpdateForTests();
                Assert.IsTrue(img.enabled, "Flash must render on frame 1.");
                Assert.Greater(img.color.a, 0.30f, "Frame 1 must render near peak intensity before decrementing.");

                overlay.FlashTimerForTests = 0f;
                for (int f = 1; f < 4; f++)
                {
                    overlay.UpdateForTests();
                    Assert.IsTrue(img.enabled, $"Flash must stay visible for minimum frames (frame {f + 1}).");
                }

                overlay.ClearImmediate();
                Assert.IsFalse(img.enabled, "ClearImmediate must disable subliminal image immediately.");

                // Verify TriggerHighContrastStrobeFrame uses subtle static tear (<= 0.25f alpha) and not a 0.78f 2D face mask
                overlay.TriggerHighContrastStrobeFrame(0.085f);
                Texture2D staticTearTex = overlay.TexStaticTearRef;
                Assert.AreSame(staticTearTex, img.texture, "TriggerHighContrastStrobeFrame must bind analog texStaticTear, not a 2D face mask.");
                Assert.LessOrEqual(overlay.FlashMaxAlphaRef, 0.25f);
                overlay.ClearImmediate();

                // Verify Margaret_Jumpscare HumanoidSpasmAnimator keeps upper-body joints kinematically coupled and resets cleanly
                DayManager dm = Object.FindAnyObjectByType<DayManager>();
                GameObject margaretObj = dm != null ? dm.MargaretJumpscareObjectRef : null;
                Assert.IsNotNull(margaretObj, "Margaret_Jumpscare must be wired on DayManager.");
                HumanoidSpasmAnimator spasm = margaretObj.GetComponent<HumanoidSpasmAnimator>();
                Assert.IsNotNull(spasm, "Margaret_Jumpscare must have HumanoidSpasmAnimator.");

                Transform head = margaretObj.transform.Find("Cabeca_Silhueta");
                Transform neck = margaretObj.transform.Find("Pescoco_Inclinado");
                Transform shoulders = margaretObj.transform.Find("Ombros_Curvados");
                Transform mouth = head != null ? head.Find("Boca_Escura") : null;
                Assert.IsNotNull(head);
                Assert.IsNotNull(neck);
                Assert.IsNotNull(shoulders);
                Assert.IsNotNull(mouth);

                Vector3 baseHeadPos = head.localPosition;
                Vector3 baseNeckPos = neck.localPosition;
                Vector3 baseShouldersPos = shoulders.localPosition;
                Vector3 baseMouthScale = mouth.localScale;

                spasm.SetMode(SpasmAnimMode.VisceralImpactSnap);
                spasm.LateUpdateForTests();
                Assert.Greater(shoulders.localPosition.z, baseShouldersPos.z + 0.01f, "Shoulders must translate forward with torso pitch in VisceralImpactSnap.");
                Assert.Greater(neck.localPosition.z, baseNeckPos.z + 0.01f, "Neck must translate forward with torso pitch in VisceralImpactSnap.");
                Assert.Greater(head.localPosition.z, baseHeadPos.z + 0.02f, "Head must translate forward with neck/torso pitch in VisceralImpactSnap.");
                Assert.AreEqual(1.32f, mouth.localScale.y / baseMouthScale.y, 0.005f, "VisceralImpactSnap mouth vertical scale must be 1.32x.");

                spasm.SetMode(SpasmAnimMode.Idle);
                spasm.ResetPose();
                Assert.AreEqual(0f, Vector3.Distance(head.localPosition, baseHeadPos), 0.0001f);
                Assert.AreEqual(0f, Vector3.Distance(neck.localPosition, baseNeckPos), 0.0001f);
                Assert.AreEqual(0f, Vector3.Distance(shoulders.localPosition, baseShouldersPos), 0.0001f);

                // Verify Margaret chiaroscuro rim (1.35f) and face graze (0.035f) lights
                dm.EnsureMargaretChiaroscuroLightsForTests();
                dm.SetMargaretChiaroscuroLightsActiveForTests(true, 1.0f);
                InteriorLightingController lighting = dm.GetComponent<InteriorLightingController>();
                Assert.IsNotNull(lighting);
                Light rimLight = lighting.MargaretFlashLightRef;
                Light grazeLight = lighting.MargaretFaceGrazeLightRef;
                Assert.IsNotNull(rimLight);
                Assert.IsNotNull(grazeLight);
                Assert.IsTrue(rimLight.enabled);
                Assert.IsTrue(grazeLight.enabled);
                Assert.AreNotEqual(LightShadows.None, rimLight.shadows, "Margaret backlight must cast shadows so her silhouette blocks the rim light.");
                Assert.AreEqual(1.35f, rimLight.intensity, 0.001f, "Margaret backlight intensity must be 1.35f.");
                Assert.AreEqual(0.035f, grazeLight.intensity, 0.0005f, "Margaret face graze light intensity must be 0.035f.");
                dm.SetMargaretChiaroscuroLightsActiveForTests(false, 0f);
                Assert.IsFalse(rimLight.enabled);
                Assert.IsFalse(grazeLight.enabled);

                // Verify Day 3 ObjectiveHUD guidance for Phase 1/2 ("entrar_quarto_dia3")
                var hudGo = new GameObject("TempHUDTest");
                try
                {
                    var tempHud = hudGo.AddComponent<ObjectiveHUD>();
                    ObjectiveHUD origHud = dm.ObjectiveHudRef;
                    try
                    {
                        dm.ObjectiveHudRef = tempHud;
                        dm.PopulateObjectivesForDayForTests(GameDay.Day3);

                        Assert.AreEqual("pegar_lanterna_dia3", tempHud.CurrentlyDisplayedIdRef);
                        tempHud.MarkCompleted("pegar_lanterna_dia3", silentCompletion: true);
                        tempHud.SetObjectiveVisible("engolir_capsula_dia3", true);
                        Assert.AreEqual("engolir_capsula_dia3", tempHud.CurrentlyDisplayedIdRef);
                        tempHud.MarkCompleted("engolir_capsula_dia3", silentCompletion: true);
                        tempHud.SetObjectiveVisible("restaurar_energia_dia3", true);
                        Assert.AreEqual("restaurar_energia_dia3", tempHud.CurrentlyDisplayedIdRef);

                        tempHud.MarkCompleted("pegar_fusivel_dia3", silentCompletion: true);
                        tempHud.MarkCompleted("restaurar_energia_dia3", silentCompletion: true);
                        tempHud.SetObjectiveVisible("retrato_margaret_dia3", true);
                        Assert.AreEqual("retrato_margaret_dia3", tempHud.CurrentlyDisplayedIdRef);

                        tempHud.MarkCompleted("retrato_margaret_dia3", silentCompletion: true);
                        tempHud.MarkCompleted("cofre_1009_dia3", silentCompletion: true);
                        tempHud.SetObjectiveVisible("destrancar_porta_dia3", true);
                        Assert.AreEqual("destrancar_porta_dia3", tempHud.CurrentlyDisplayedIdRef);

                        tempHud.MarkCompleted("destrancar_porta_dia3", silentCompletion: true);
                        tempHud.SetObjectiveVisible("entrar_quarto_dia3", true);
                        Assert.AreEqual("entrar_quarto_dia3", tempHud.CurrentlyDisplayedIdRef);
                    }
                    finally
                    {
                        dm.ObjectiveHudRef = origHud;
                    }
                }
                finally
                {
                    Object.DestroyImmediate(hudGo);
                }
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }


        [Test]
        public void ProceduralCRTFeedSingleRenderBurstAndTVDay3MinFrames()
        {
            var goA = new GameObject("TempCRT_Double");
            var goB = new GameObject("TempCRT_Single");
            var goTv = new GameObject("TempTV_Day3");
            try
            {
                var crtA = goA.AddComponent<ProceduralCRTFeed>();
                var crtB = goB.AddComponent<ProceduralCRTFeed>();

                uint initialSeed = crtA.RngStateForTests;

                crtA.SetMode(CRTFeedMode.BroadcastChannel04);
                Assert.AreNotEqual(initialSeed, crtA.RngStateForTests, "SetMode(renderImmediately:true) should advance rngState via RenderFrameNow.");
                crtA.RngStateForTests = initialSeed;
                crtA.TriggerChannelSwitchBurst(0.26f);

                crtB.SetMode(CRTFeedMode.BroadcastChannel04, renderImmediately: false);
                Assert.AreEqual(crtB.RngStateForTests, initialSeed, "SetMode(renderImmediately:false) must skip redundant RenderFrameNow.");
                crtB.TriggerChannelSwitchBurst(0.26f);

                Texture2D texA = crtA.TextureRef;
                Texture2D texB = crtB.TextureRef;
                Assert.IsNotNull(texA);
                Assert.IsNotNull(texB);

                Color32[] pxA = texA.GetPixels32();
                Color32[] pxB = texB.GetPixels32();
                Assert.AreEqual(pxA.Length, pxB.Length);
                for (int i = 0; i < pxA.Length; i += 37)
                {
                    Assert.AreEqual(pxA[i], pxB[i], $"Single-render channel burst diverged at pixel {i}.");
                }

                // Verify TV Day 3 residual flash respects MinDay3ShockVisibleFrames even if timer hits 0
                var tv = goTv.AddComponent<TVController>();
                var lightGo = new GameObject("TempTvLight");
                lightGo.transform.SetParent(goTv.transform);
                Light tvLight = lightGo.AddComponent<Light>();
                tvLight.enabled = true;

                tv.TvGlowLightRef = tvLight;
                tv.Day3ShockFlashTimerForTests = 0f;
                tv.Day3ShockFlashRemainingFramesForTests = 4;

                for (int f = 0; f < 3; f++)
                {
                    tv.UpdateDay3DeadGlassResidualPulseForTests();
                    Assert.IsTrue(tvLight.enabled, $"Day 3 TV flash turned off too early on frame {f + 1}.");
                }

                tv.UpdateDay3DeadGlassResidualPulseForTests();
                Assert.IsFalse(tvLight.enabled, "Day 3 TV flash should turn off after minimum frames and zero timer.");
            }
            finally
            {
                Object.DestroyImmediate(goA);
                Object.DestroyImmediate(goB);
                Object.DestroyImmediate(goTv);
            }
        }


        [Test]
        public void M1VisualShadersCookiesWindowsAndParticlesInvariants()
        {
            // 1. URP PC_RPAsset supports light cookies, HDR, and soft shadows; PC_Renderer has active SSAO
            UniversalRenderPipelineAsset rpAsset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(Canal420AssetPaths.PcRenderPipelineAssetPath);
            Assert.IsNotNull(rpAsset, $"{Canal420AssetPaths.PcRenderPipelineAssetPath} missing.");
            Assert.IsTrue(rpAsset.useRenderingLayers, "Opal returns require URP rendering layers.");
            Assert.AreEqual(8, Shader.GetGlobalVectorArray("_CanalRoomBounds").Length);
            Assert.IsTrue(rpAsset.supportsLightCookies, "PC_RPAsset must have supportsLightCookies enabled for M1 cookies.");
            Assert.IsTrue(rpAsset.supportsHDR, "PC_RPAsset must have HDR enabled.");
            Assert.AreEqual(ColorGradingMode.HighDynamicRange, rpAsset.colorGradingMode, "Prevent quantizing the shadow lift in the LDR LUT.");
            Assert.IsTrue(rpAsset.supportsSoftShadows, "PC_RPAsset must have SoftShadows enabled.");

            UniversalRendererData rendererData = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(Canal420AssetPaths.PcRendererDataAssetPath);
            Assert.IsNotNull(rendererData, $"{Canal420AssetPaths.PcRendererDataAssetPath} missing.");
            bool hasActiveSsao = false;
            foreach (ScriptableRendererFeature feat in rendererData.rendererFeatures)
            {
                if (feat != null && feat.isActive && feat.GetType().Name.Contains("ScreenSpaceAmbientOcclusion"))
                {
                    hasActiveSsao = true;
                    break;
                }
            }
            Assert.IsTrue(hasActiveSsao, "PC_Renderer must have an active ScreenSpaceAmbientOcclusion renderer feature.");

            Assert.IsTrue(rpAsset.useSRPBatcher, "The PC pipeline must keep the SRP Batcher enabled.");
            AssertEditablePropsAndGameBatches();

            // 2. All custom M1 shaders compile, exist, and satisfy SRP Batcher UnityPerMaterial layout invariants
            MethodInfo checkSrp = typeof(ShaderUtil).GetMethod("GetSRPBatcherCompatibilityCode",
                BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic, null, new[] { typeof(Shader), typeof(int) }, null);
            Assert.IsNotNull(checkSrp, "Recheck the shader compatibility API after a Unity upgrade.");
            string[] requiredShaders =
            {
                "Canal420/LowPolyDirtyLit",
                "Canal420/CRTPhosphorDisplay",
                "Canal420/RainyWindowGlass",
                "Canal420/NightWindowBackdrop",
                "Canal420/VolumetricLightCone",
                "Canal420/PlanarMirror"
            };
            var compiledShaders = new Shader[requiredShaders.Length];
            for (int i = 0; i < requiredShaders.Length; i++)
            {
                Shader sh = Shader.Find(requiredShaders[i]);
                Assert.IsNotNull(sh, $"Required custom shader missing: {requiredShaders[i]}");
                Assert.IsFalse(ShaderUtil.ShaderHasError(sh), sh.name);
                compiledShaders[i] = sh;
            }

            bool isNullGraphicsDevice = SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null;
            if (isNullGraphicsDevice)
            {
                Debug.Log("[Canal 420 M1] GraphicsDeviceType.Null (-nographics): executing static HLSL UnityPerMaterial CBUFFER consistency audit only (NOT GPU proof).");
            }
            else
            {
                bool needsWarmup = false;
                for (int i = 0; i < compiledShaders.Length; i++)
                {
                    if ((int)checkSrp.Invoke(null, new object[] { compiledShaders[i], 0 }) != 0)
                    {
                        needsWarmup = true;
                        break;
                    }
                }

                if (needsWarmup)
                {
                    WarmUpCustomShadersForSrpBatcher(requiredShaders);
                }

                for (int i = 0; i < compiledShaders.Length; i++)
                {
                    int srpCode = (int)checkSrp.Invoke(null, new object[] { compiledShaders[i], 0 });
                    Assert.AreEqual(0, srpCode,
                        $"{compiledShaders[i].name} is not SRP Batcher compatible on {SystemInfo.graphicsDeviceType} after GPU warmup (code={srpCode}).");
                }
                Debug.Log($"[Canal 420 M1] Warmed GPU ({SystemInfo.graphicsDeviceType}) verified ShaderUtil.GetSRPBatcherCompatibilityCode == 0 across all {compiledShaders.Length} custom shaders.");
            }

            string projectRoot = Canal420GreyboxBuilder.ResolveProjectRootPath();
            for (int i = 0; i < compiledShaders.Length; i++)
            {
                string shaderAssetPath = AssetDatabase.GetAssetPath(compiledShaders[i]);
                Assert.IsFalse(string.IsNullOrEmpty(shaderAssetPath), $"Missing asset path for shader {compiledShaders[i].name}.");
                string shaderDiskPath = Path.Combine(projectRoot, shaderAssetPath);
                Assert.IsTrue(File.Exists(shaderDiskPath), $"Missing shader file on disk: {shaderDiskPath}");
                string shaderSource = File.ReadAllText(shaderDiskPath);
                bool staticOk = AuditShaderSourceUnityPerMaterialStatic(shaderSource, compiledShaders[i].name, out string staticDetail);
                Assert.IsTrue(staticOk, $"Static HLSL UnityPerMaterial CBUFFER audit failed for {compiledShaders[i].name}: {staticDetail}");
            }

            // 3. Generated M1 light cookies exist
            string[] cookiePaths =
            {
                Canal420LightCookieGenerator.FlashlightCookiePath,
                Canal420LightCookieGenerator.CeilingPlafonCookiePath,
                Canal420LightCookieGenerator.BankerHoodCookiePath,
                Canal420LightCookieGenerator.Folder + "/Tex_Cookie_VanityBar.png",
                Canal420LightCookieGenerator.Folder + "/Tex_Cookie_CRT.png"
            };
            for (int i = 0; i < cookiePaths.Length; i++)
            {
                Texture2D cTex = AssetDatabase.LoadAssetAtPath<Texture2D>(cookiePaths[i]);
                Assert.IsNotNull(cTex, $"Missing M1 light cookie asset: {cookiePaths[i]}");
                Assert.GreaterOrEqual(cTex.width, 128, $"Cookie {cookiePaths[i]} resolution unexpectedly small.");
            }

            // 4. AtmosphericParticlesController present in scene and never caches ParticleSystem module structs across frames
            AtmosphericParticlesController atmo = Object.FindAnyObjectByType<AtmosphericParticlesController>(FindObjectsInactive.Include);
            Assert.IsNotNull(atmo, "AtmosphericParticlesController must exist in SampleScene.");
            foreach (FieldInfo fi in typeof(AtmosphericParticlesController).GetFields(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public))
            {
                Assert.AreNotEqual(typeof(ParticleSystem.EmissionModule), fi.FieldType,
                    $"AtmosphericParticlesController must not cache ParticleSystem.EmissionModule in field '{fi.Name}' (breaks on Hot Reload).");
                Assert.AreNotEqual(typeof(ParticleSystem.MainModule), fi.FieldType,
                    $"AtmosphericParticlesController must not cache ParticleSystem.MainModule in field '{fi.Name}' (breaks on Hot Reload).");
            }

            // 5. Window glass and night backdrop materials use M1 shaders
            foreach (string glassName in new[] { "M_Clear_Glass", "M_Frosted_Glass" })
            {
                Material glass = AssetDatabase.LoadAssetAtPath<Material>(Canal420AssetPaths.GreyboxMaterialPath($"{glassName}.mat"));
                Assert.IsNotNull(glass, glassName);
                Assert.AreEqual(1f, glass.GetFloat("_BlendModePreserveSpecular"), glassName);
                Assert.AreEqual((float)UnityEngine.Rendering.BlendMode.One, glass.GetFloat("_SrcBlend"), glassName);
                Assert.IsTrue(glass.IsKeywordEnabled("_ALPHAPREMULTIPLY_ON"), glassName);
            }

            GameObject casa = GameObject.Find("Casa_Base");
            Assert.IsNotNull(casa, "Casa_Base missing.");
            Transform southGlass = FindChildRecursive(casa.transform, "Vidro_Janela_SalaSul");
            Assert.IsNotNull(southGlass, "Vidro_Janela_SalaSul missing.");
            MeshRenderer glassMr = southGlass.GetComponent<MeshRenderer>();
            Assert.IsNotNull(glassMr?.sharedMaterial, "Vidro_Janela_SalaSul material missing.");
            Assert.AreEqual("Canal420/RainyWindowGlass", glassMr.sharedMaterial.shader.name,
                "Living room window glass must use Canal420/RainyWindowGlass.");

            Transform southSeal = FindChildRecursive(casa.transform, "ShadowBox_SalaSul_Fundo");
            Assert.IsNotNull(southSeal, "ShadowBox_SalaSul_Fundo opaque light-seal missing.");

            Transform southBackdrop = FindChildRecursive(casa.transform, "ShadowBox_SalaSul_Backdrop");
            Assert.IsNotNull(southBackdrop, "ShadowBox_SalaSul_Backdrop missing.");
            MeshRenderer backMr = southBackdrop.GetComponent<MeshRenderer>();
            Assert.IsNotNull(backMr?.sharedMaterial, "ShadowBox_SalaSul_Backdrop material missing.");
            Assert.AreEqual("Canal420/NightWindowBackdrop", backMr.sharedMaterial.shader.name,
                "Window exterior shadowbox backdrop must use Canal420/NightWindowBackdrop.");

            // 6. ProceduralCRTFeed MainMenuStandby renders authentic luminous standby snow
            GameObject crtHost = new GameObject("__Test_CRT_MainMenuStandby");
            try
            {
                ProceduralCRTFeed crt = crtHost.AddComponent<ProceduralCRTFeed>();
                crt.SetMode(CRTFeedMode.MainMenuStandby, renderImmediately: true);
                Assert.AreEqual(CRTFeedMode.MainMenuStandby, crt.ActiveMode);
                Assert.Greater(crt.CurrentBrightness01, 0.08f, "MainMenuStandby CRT feed must emit visible glow.");
                Assert.Greater(crt.DominantFrameColor.b, crt.DominantFrameColor.r,
                    "MainMenuStandby CRT feed should carry cool blue-cyan phosphor cast.");
            }
            finally
            {
                Object.DestroyImmediate(crtHost);
            }
        }


        [Test, Category("B0_01")]
        public void B0_01_PrepareGameGeometryStripsReparentedPropSelectionRootsAndKeeps126Batches()
        {
            Scene sample = EditorSceneManager.OpenScene(Canal420AssetPaths.SampleScenePath, OpenSceneMode.Single);
            try
            {
                GameObject casaBase = GameObject.Find("Casa_Base");
                Assert.IsNotNull(casaBase);
                Transform arch = casaBase.transform.Find(Canal420GreyboxBuilder.VersionMarkerName);
                Assert.IsNotNull(arch);

                Transform ashtray = arch.Find("Cinzeiro_MesaCentro");
                Assert.IsNotNull(ashtray, $"Cinzeiro_MesaCentro must exist under {Canal420GreyboxBuilder.VersionMarkerName}.");
                Assert.IsNotNull(ashtray.GetComponent<PropSelectionRoot>(), "Cinzeiro_MesaCentro should carry PropSelectionRoot in editable scene.");

                // Simulate QA-005 reparenting outside arch/daughters directly under Casa_Base
                ashtray.SetParent(casaBase.transform, worldPositionStays: true);

                Canal420GreyboxBuilder.PrepareGameGeometry(sample);

                int remainingMarkers = 0;
                int loteCount = 0;
                foreach (GameObject rootGo in sample.GetRootGameObjects())
                {
                    remainingMarkers += rootGo.GetComponentsInChildren<PropSelectionRoot>(true).Length;
                    foreach (Transform tr in rootGo.GetComponentsInChildren<Transform>(true))
                    {
                        if (tr.name.StartsWith("Lote_", StringComparison.Ordinal))
                            loteCount++;
                    }
                }

                Assert.AreEqual(0, remainingMarkers, "PrepareGameGeometry must strip all PropSelectionRoot markers across every scene root (QA-005).");
                Assert.AreEqual(127, loteCount, "PrepareGameGeometry must preserve 127 Lote_* room batches (126 v53 baseline + Lote_Copa_M_Formica_Cream_On_1 after B1-05 Lixeira_Cozinha collider fix).");
            }
            finally
            {
                EditorSceneManager.OpenScene(Canal420AssetPaths.SampleScenePath, OpenSceneMode.Single);
            }
        }


        [Test, Category("B0_02")]
        public void B0_02_StaticHlslUnityPerMaterialAuditDetectsMismatchesAndValidatesAllShaders()
        {
            string projectRoot = Canal420GreyboxBuilder.ResolveProjectRootPath();
            string[] shaderFiles =
            {
                Canal420AssetPaths.LowPolyDirtyLitShaderPath,
                Canal420AssetPaths.CrtPhosphorDisplayShaderPath,
                Canal420AssetPaths.RainyWindowGlassShaderPath,
                Canal420AssetPaths.NightWindowBackdropShaderPath,
                Canal420AssetPaths.VolumetricLightConeShaderPath,
                Canal420AssetPaths.PlanarMirrorShaderPath
            };
            for (int i = 0; i < shaderFiles.Length; i++)
            {
                string abs = Path.Combine(projectRoot, shaderFiles[i]);
                Assert.IsTrue(File.Exists(abs), $"Missing shader {abs}");
                string src = File.ReadAllText(abs);
                Assert.IsTrue(AuditShaderSourceUnityPerMaterialStatic(src, shaderFiles[i], out string okDetail),
                    $"Expected valid UnityPerMaterial layout for {shaderFiles[i]}: {okDetail}");
            }

            const string validMacroShader = @"
Shader ""Test/Valid"" {
    SubShader {
        HLSLINCLUDE
            #define DECLARE_TEST_CB \
            CBUFFER_START(UnityPerMaterial) \
                half4 _BaseColor; \
                float _Strength; \
            CBUFFER_END
        ENDHLSL
        Pass { Name ""Fwd"" HLSLPROGRAM DECLARE_TEST_CB ENDHLSL }
        Pass { Name ""Shadow"" HLSLPROGRAM DECLARE_TEST_CB ENDHLSL }
    }
}";
            Assert.IsTrue(AuditShaderSourceUnityPerMaterialStatic(validMacroShader, "Test/Valid", out string validDetail), validDetail);

            const string mismatchExtraField = @"
Shader ""Test/Mismatch"" {
    SubShader {
        HLSLINCLUDE
            #define DECLARE_TEST_CB \
            CBUFFER_START(UnityPerMaterial) \
                half4 _BaseColor; \
                float _Strength; \
            CBUFFER_END
        ENDHLSL
        Pass { Name ""Fwd"" HLSLPROGRAM DECLARE_TEST_CB ENDHLSL }
        Pass {
            Name ""Shadow""
            HLSLPROGRAM
                CBUFFER_START(UnityPerMaterial)
                    half4 _BaseColor;
                    float _Strength;
                    float _ExtraMismatch;
                CBUFFER_END
            ENDHLSL
        }
    }
}";
            Assert.IsFalse(AuditShaderSourceUnityPerMaterialStatic(mismatchExtraField, "Test/Mismatch", out string mismatchDetail));
            Assert.IsTrue(mismatchDetail.Contains("Shadow"), mismatchDetail);

            const string duplicateCbuffer = @"
Shader ""Test/Duplicate"" {
    SubShader {
        HLSLINCLUDE
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
            CBUFFER_END
        ENDHLSL
        Pass { Name ""Fwd"" HLSLPROGRAM float4 x; ENDHLSL }
        Pass {
            Name ""DepthOnly""
            HLSLPROGRAM
                CBUFFER_START(UnityPerMaterial)
                    float _Extra;
                CBUFFER_END
            ENDHLSL
        }
    }
}";
            Assert.IsFalse(AuditShaderSourceUnityPerMaterialStatic(duplicateCbuffer, "Test/Duplicate", out string dupDetail));
            Assert.IsTrue(dupDetail.Contains("DepthOnly"), dupDetail);

            const string missingCbuffer = @"
Shader ""Test/Missing"" {
    SubShader {
        Pass { Name ""Fwd"" HLSLPROGRAM CBUFFER_START(UnityPerMaterial) half4 _BaseColor; CBUFFER_END ENDHLSL }
        Pass { Name ""DepthOnly"" HLSLPROGRAM half4 _Other; ENDHLSL }
    }
}";
            Assert.IsFalse(AuditShaderSourceUnityPerMaterialStatic(missingCbuffer, "Test/Missing", out string missingDetail));
            Assert.IsTrue(missingDetail.Contains("DepthOnly"), missingDetail);

            const string conditionalInsideCbuffer = @"
Shader ""Test/Conditional"" {
    SubShader {
        Pass {
            Name ""Fwd""
            HLSLPROGRAM
                CBUFFER_START(UnityPerMaterial)
                    half4 _BaseColor;
                    #ifdef _EXTRA
                    float _ExtraField;
                    #endif
                CBUFFER_END
            ENDHLSL
        }
        Pass {
            Name ""Shadow""
            HLSLPROGRAM
                CBUFFER_START(UnityPerMaterial)
                    half4 _BaseColor;
                CBUFFER_END
            ENDHLSL
        }
    }
}";
            Assert.IsFalse(AuditShaderSourceUnityPerMaterialStatic(conditionalInsideCbuffer, "Test/Conditional", out string condDetail));
            Assert.IsTrue(condDetail.Contains("Conditional preprocessor directive"), condDetail);

            string localIncludeShader = $@"
Shader ""Test/LocalInclude"" {{
    SubShader {{
        Pass {{
            Name ""Fwd""
            HLSLPROGRAM
                #include ""{Canal420AssetPaths.ShadersFolder}/HiddenCbuffer.hlsl""
                CBUFFER_START(UnityPerMaterial)
                    half4 _BaseColor;
                CBUFFER_END
            ENDHLSL
        }}
    }}
}}";
            Assert.IsFalse(AuditShaderSourceUnityPerMaterialStatic(localIncludeShader, "Test/LocalInclude", out string incDetail));
            Assert.IsTrue(incDetail.Contains("non-Packages"), incDetail);

            const string passLocalDefineMismatch = @"
Shader ""Test/PassLocalDefine"" {
    SubShader {
        HLSLINCLUDE
            #define DECLARE_SHARED_CB \
            CBUFFER_START(UnityPerMaterial) \
                half4 _BaseColor; \
            CBUFFER_END
        ENDHLSL
        Pass {
            Name ""Fwd""
            HLSLPROGRAM
                DECLARE_SHARED_CB
            ENDHLSL
        }
        Pass {
            Name ""Shadow""
            HLSLPROGRAM
                #define DECLARE_SHARED_CB \
                CBUFFER_START(UnityPerMaterial) \
                    half4 _BaseColor; \
                    float _PassOnlyOverride; \
                CBUFFER_END
                DECLARE_SHARED_CB
            ENDHLSL
        }
    }
}";
            Assert.IsFalse(AuditShaderSourceUnityPerMaterialStatic(passLocalDefineMismatch, "Test/PassLocalDefine", out string passDefDetail));
            Assert.IsTrue(passDefDetail.Contains("Shadow"), passDefDetail);
        }


        [Test, Category("B1_03")]
        public void B1_03_WindowBatchingParticleShadersShadowBiasAndNoStandardFallbackInvariants()
        {
            string projectRoot = Canal420GreyboxBuilder.ResolveProjectRootPath();

            string rainySrc = File.ReadAllText(Canal420AssetPaths.ResolveProjectPath(projectRoot, Canal420AssetPaths.RainyWindowGlassShaderPath));
            string nightSrc = File.ReadAllText(Canal420AssetPaths.ResolveProjectPath(projectRoot, Canal420AssetPaths.NightWindowBackdropShaderPath));
            string mirrorSrc = File.ReadAllText(Canal420AssetPaths.ResolveProjectPath(projectRoot, Canal420AssetPaths.PlanarMirrorShaderPath));
            string dirtyLitSrc = File.ReadAllText(Canal420AssetPaths.ResolveProjectPath(projectRoot, Canal420AssetPaths.LowPolyDirtyLitShaderPath));
            string crtSrc = File.ReadAllText(Canal420AssetPaths.ResolveProjectPath(projectRoot, Canal420AssetPaths.CrtPhosphorDisplayShaderPath));

            Assert.IsTrue(Regex.IsMatch(rainySrc, "\"DisableBatching\"\\s*=\\s*\"True\""), "RainyWindowGlass must disable static batching.");
            Assert.IsTrue(Regex.IsMatch(nightSrc, "\"DisableBatching\"\\s*=\\s*\"True\""), "NightWindowBackdrop must disable static batching.");
            Assert.IsFalse(rainySrc.Contains("RenderingLayers.hlsl"), "RainyWindowGlass must not include unused RenderingLayers.hlsl.");
            Assert.IsTrue(nightSrc.Contains("\"LightMode\" = \"DepthNormals\""), "NightWindowBackdrop must provide a DepthNormals pass.");

            Assert.IsFalse(mirrorSrc.Contains("TransformWorldToViewDir"), "PlanarMirror DepthNormals must emit URP 17.5 world-space normals.");
            Assert.IsTrue(mirrorSrc.Contains("_GBUFFER_NORMALS_OCT"), "PlanarMirror DepthNormals must support _GBUFFER_NORMALS_OCT.");
            Assert.IsTrue(mirrorSrc.Contains("return IN.positionCS.z;"), "PlanarMirror DepthOnly must return clip depth.");

            string[] target35Shaders = { rainySrc, nightSrc, dirtyLitSrc, crtSrc };
            foreach (string shSrc in target35Shaders)
            {
                Assert.IsFalse(shSrc.Contains("#pragma target 2.0"), "Shaders upgraded to SM 3.5 must not declare #pragma target 2.0.");
                Assert.IsTrue(shSrc.Contains("#pragma target 3.5"), "Upgraded shaders must declare #pragma target 3.5.");
            }

            // Ensure no runtime script falls back to Built-in RP "Standard" shader
            string scriptsRoot = Canal420AssetPaths.ResolveProjectPath(projectRoot, Canal420AssetPaths.ScriptsFolder);
            string editorScriptsRoot = Path.Combine(scriptsRoot, "Editor");
            foreach (string csFile in Directory.GetFiles(scriptsRoot, "*.cs", SearchOption.AllDirectories))
            {
                if (Path.GetFullPath(csFile).StartsWith(Path.GetFullPath(editorScriptsRoot), StringComparison.OrdinalIgnoreCase))
                    continue;
                string cs = File.ReadAllText(csFile);
                Assert.IsFalse(cs.Contains("Shader.Find(\"Standard\")"), $"Runtime script must not call Shader.Find(\"Standard\"): {csFile}");
            }

            // Ensure SampleScene window/backdrop renderers are excluded from BatchingStatic, particle shaders are wired, and tight-range shadow biases are active
            Scene scene = SceneManager.GetActiveScene();
            if (!scene.IsValid() || !scene.isLoaded || scene.path != Canal420AssetPaths.SampleScenePath)
            {
                scene = EditorSceneManager.OpenScene(Canal420AssetPaths.SampleScenePath, OpenSceneMode.Single);
            }

            string[] windowRendererNames =
            {
                "Vidro_Janela_SalaSul", "ShadowBox_SalaSul_Backdrop",
                "Vidro_Janela_CozinhaOeste", "ShadowBox_CozinhaOeste_Backdrop",
                "Vidro_Janela_QuartoNorte", "ShadowBox_QuartoNorte_Backdrop",
                "Vidro_Janela_QuartoFilhas", "ShadowBox_QuartoFilhas_Backdrop"
            };
            var foundRenderers = new Dictionary<string, GameObject>(StringComparer.Ordinal);
            foreach (GameObject rootGo in scene.GetRootGameObjects())
            {
                foreach (MeshRenderer mr in rootGo.GetComponentsInChildren<MeshRenderer>(true))
                {
                    if (mr != null) foundRenderers[mr.gameObject.name] = mr.gameObject;
                }
            }

            foreach (string rName in windowRendererNames)
            {
                Assert.IsTrue(foundRenderers.TryGetValue(rName, out GameObject go), $"Missing window/backdrop renderer '{rName}' in SampleScene.");
                StaticEditorFlags flags = GameObjectUtility.GetStaticEditorFlags(go);
                Assert.AreEqual(0, (int)(flags & StaticEditorFlags.BatchingStatic),
                    $"Window/backdrop '{rName}' must have BatchingStatic cleared (LIGHT-001).");
            }

            AtmosphericParticlesController atmo = UnityEngine.Object.FindAnyObjectByType<AtmosphericParticlesController>(FindObjectsInactive.Include);
            Assert.IsNotNull(atmo, "AtmosphericParticlesController missing.");
            SerializedObject atmoSo = new SerializedObject(atmo);
            Shader atmoPartShader = atmoSo.FindProperty("particleUnlitShader")?.objectReferenceValue as Shader;
            Assert.IsNotNull(atmoPartShader, "AtmosphericParticlesController.particleUnlitShader must be serialized.");
            Assert.AreEqual("Universal Render Pipeline/Particles/Unlit", atmoPartShader.name);

            FaucetWaterController faucet = UnityEngine.Object.FindAnyObjectByType<FaucetWaterController>(FindObjectsInactive.Include);
            Assert.IsNotNull(faucet, "FaucetWaterController missing.");
            SerializedObject faucetSo = new SerializedObject(faucet);
            Shader faucetPartShader = faucetSo.FindProperty("particleUnlitShader")?.objectReferenceValue as Shader;
            Assert.IsNotNull(faucetPartShader, "FaucetWaterController.particleUnlitShader must be serialized.");
            Assert.AreEqual("Universal Render Pipeline/Particles/Unlit", faucetPartShader.name);
            Shader faucetWaterLitShader = faucetSo.FindProperty("waterLitShader")?.objectReferenceValue as Shader;
            Assert.IsNotNull(faucetWaterLitShader, "FaucetWaterController.waterLitShader must be serialized.");
            Assert.AreEqual("Universal Render Pipeline/Lit", faucetWaterLitShader.name);

            UniversalRenderPipelineAsset pcAsset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(Canal420AssetPaths.PcRenderPipelineAssetPath);
            Assert.IsNotNull(pcAsset, "PC_RPAsset missing.");
            Assert.AreEqual(0.10f, pcAsset.shadowDepthBias, 0.001f, "PC_RPAsset.shadowDepthBias calibrated to 0.10f.");
            Assert.AreEqual(0.18f, pcAsset.shadowNormalBias, 0.001f, "PC_RPAsset.shadowNormalBias calibrated to 0.18f.");

            var expectedCustomBiasLights = new HashSet<string>(StringComparer.Ordinal)
            {
                "Luz_Abajur_Margaret",
                "Luz_Mesa_Escritorio_Circuito",
                "Lanterna_Mao_Pivot"
            };
            int customVerified = 0;
            foreach (GameObject rootGo in scene.GetRootGameObjects())
            {
                foreach (Light l in rootGo.GetComponentsInChildren<Light>(true))
                {
                    if (l == null) continue;
                    UniversalAdditionalLightData uld = l.GetComponent<UniversalAdditionalLightData>();
                    if (uld == null) continue;

                    if (expectedCustomBiasLights.Contains(l.gameObject.name))
                    {
                        Assert.IsFalse(uld.usePipelineSettings, $"{l.gameObject.name} must disable usePipelineSettings (LIGHT-002).");
                        Assert.AreEqual(0.04f, l.shadowBias, 0.001f, $"{l.gameObject.name} shadowBias");
                        Assert.AreEqual(0.12f, l.shadowNormalBias, 0.001f, $"{l.gameObject.name} shadowNormalBias");
                        customVerified++;
                    }
                    else
                    {
                        Assert.IsTrue(uld.usePipelineSettings, $"{l.gameObject.name} should use calibrated pipeline settings.");
                    }
                }
            }
            Assert.AreEqual(expectedCustomBiasLights.Count, customVerified, "Expected custom-bias tight-range lamps missing.");

            // Verify runtime-created FlashlightController spot light uses custom acne-free bias (LIGHT-002)
            GameObject flashHost = new GameObject("__Test_B1_03_FlashlightHost");
            try
            {
                GameObject camGo = new GameObject("Cam");
                camGo.transform.SetParent(flashHost.transform, false);
                camGo.AddComponent<Camera>();
                FlashlightController fc = flashHost.AddComponent<FlashlightController>();
                fc.ResolveCameraAndEnsureRig();
                Transform pivotTr = camGo.transform.Find("Lanterna_Mao_Pivot");
                Assert.IsNotNull(pivotTr, "Lanterna_Mao_Pivot missing from FlashlightController rig.");
                Light flashSpot = pivotTr.GetComponent<Light>();
                Assert.IsNotNull(flashSpot, "Flashlight Spot Light missing.");
                UniversalAdditionalLightData flashUld = flashSpot.GetComponent<UniversalAdditionalLightData>();
                Assert.IsNotNull(flashUld, "Flashlight UniversalAdditionalLightData missing.");
                Assert.IsFalse(flashUld.usePipelineSettings, "Lanterna_Mao_Pivot must disable usePipelineSettings (LIGHT-002).");
                Assert.AreEqual(0.04f, flashSpot.shadowBias, 0.001f, "Lanterna_Mao_Pivot shadowBias");
                Assert.AreEqual(0.12f, flashSpot.shadowNormalBias, 0.001f, "Lanterna_Mao_Pivot shadowNormalBias");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(flashHost);
            }
        }

        [Test]
        public void B3_01_ShadowTieringRendererVariantsAndMsaaDecouplingInvariants()
        {
            // 1. PC_RPAsset tiers = 256 / 512 / 1024, MSAA = 1, m_RendererDataList = [Default, NoSSAO, HalfSSAO]
            UniversalRenderPipelineAsset pcRp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(Canal420AssetPaths.PcRenderPipelineAssetPath);
            Assert.IsNotNull(pcRp, "PC_RPAsset.asset missing.");
            Assert.AreEqual(256, pcRp.additionalLightsShadowResolutionTierLow, "Tier Low must be 256.");
            Assert.AreEqual(512, pcRp.additionalLightsShadowResolutionTierMedium, "Tier Medium must be 512.");
            Assert.AreEqual(1024, pcRp.additionalLightsShadowResolutionTierHigh, "Tier High must be 1024.");
            Assert.AreEqual(1, pcRp.msaaSampleCount, "PC_RPAsset MSAA must be 1x when SMAA is active.");

            SerializedObject rpSo = new SerializedObject(pcRp);
            SerializedProperty rendererListProp = rpSo.FindProperty("m_RendererDataList");
            Assert.IsNotNull(rendererListProp);
            Assert.GreaterOrEqual(rendererListProp.arraySize, 3, "PC_RPAsset must register PC_Renderer, PC_Renderer_NoSSAO, PC_Renderer_HalfSSAO.");

            var rDefault = rendererListProp.GetArrayElementAtIndex(Canal420AssetPaths.RendererIndexDefault).objectReferenceValue as UniversalRendererData;
            var rNoSsao = rendererListProp.GetArrayElementAtIndex(Canal420AssetPaths.RendererIndexNoSsao).objectReferenceValue as UniversalRendererData;
            var rHalfSsao = rendererListProp.GetArrayElementAtIndex(Canal420AssetPaths.RendererIndexHalfSsao).objectReferenceValue as UniversalRendererData;
            Assert.IsNotNull(rDefault, "Index 0 must be PC_Renderer.");
            Assert.IsNotNull(rNoSsao, "Index 1 must be PC_Renderer_NoSSAO.");
            Assert.IsNotNull(rHalfSsao, "Index 2 must be PC_Renderer_HalfSSAO.");
            Assert.AreEqual("PC_Renderer", rDefault.name);
            Assert.AreEqual("PC_Renderer_NoSSAO", rNoSsao.name);
            Assert.AreEqual("PC_Renderer_HalfSSAO", rHalfSsao.name);

            bool foundNoSsaoDisabled = false;
            foreach (var feat in rNoSsao.rendererFeatures)
            {
                if (feat != null && feat.GetType().Name == "ScreenSpaceAmbientOcclusion")
                {
                    Assert.IsFalse(feat.isActive, "PC_Renderer_NoSSAO must disable SSAO feature.");
                    foundNoSsaoDisabled = true;
                }
            }
            Assert.IsTrue(foundNoSsaoDisabled, "PC_Renderer_NoSSAO must contain disabled ScreenSpaceAmbientOcclusion feature.");

            bool foundHalfSsaoConfigured = false;
            foreach (var feat in rHalfSsao.rendererFeatures)
            {
                if (feat != null && feat.GetType().Name == "ScreenSpaceAmbientOcclusion")
                {
                    Assert.IsTrue(feat.isActive, "PC_Renderer_HalfSSAO must keep SSAO active.");
                    SerializedObject fso = new SerializedObject(feat);
                    Assert.IsTrue(fso.FindProperty("m_Settings.Downsample").boolValue, "PC_Renderer_HalfSSAO must enable Downsample (half-res).");
                    Assert.AreEqual(1, fso.FindProperty("m_Settings.BlurQuality").intValue, "PC_Renderer_HalfSSAO must use Gaussian blur (1).");
                    foundHalfSsaoConfigured = true;
                }
            }
            Assert.IsTrue(foundHalfSsaoConfigured, "PC_Renderer_HalfSSAO must configure Downsample=true Gaussian SSAO.");

            // 2. Scene lights use shadowTier=1 on small-range lamps, tier=2 on wide rooms/TV, tier=0 on fill
            var tier1Lights = new HashSet<string>(StringComparer.Ordinal)
            {
                "Luz_Abajur_Margaret",
                "Luz_Luminaria_Coluna_Sala",
                "Luz_Arandela_Banheiro",
                "Luz_Mesa_Escritorio_Circuito",
                "Luz_Corredor_Oeste",
                "Luz_Corredor_Leste"
            };
            var tier2Lights = new HashSet<string>(StringComparer.Ordinal)
            {
                "Luz_Quarto_Cian_SpotLight",
                "Luz_Banheiro_SpotLight",
                "Luz_Corredor_Centro_SpotLight",
                "Luz_Cozinha_SpotLight",
                "Luz_Sala_Estar_SpotLight",
                "Luz_Escritorio_SpotLight",
                "Luz_QuartoFilhas_SpotLight",
                "Spot_Light_TV"
            };
            Scene scene = SceneManager.GetActiveScene();
            int checkedTier1 = 0;
            int checkedTier2 = 0;
            foreach (GameObject rootGo in scene.GetRootGameObjects())
            {
                foreach (Light l in rootGo.GetComponentsInChildren<Light>(true))
                {
                    if (l == null || l.shadows == LightShadows.None) continue;
                    UniversalAdditionalLightData uld = l.GetComponent<UniversalAdditionalLightData>();
                    Assert.IsNotNull(uld, $"Shadow-casting light '{l.name}' missing UniversalAdditionalLightData.");
                    if (tier1Lights.Contains(l.name) || tier1Lights.Contains(l.name.Replace("_SpotLight", "")))
                    {
                        Assert.AreEqual(1, uld.additionalLightsShadowResolutionTier, $"Small-range lamp '{l.name}' must use shadowTier 1 (512px).");
                        checkedTier1++;
                    }
                    else if (tier2Lights.Contains(l.name))
                    {
                        Assert.AreEqual(2, uld.additionalLightsShadowResolutionTier, $"Wide/hero light '{l.name}' must keep shadowTier 2 (1024px).");
                        checkedTier2++;
                    }
                    else if (l.name == "Fill_Spill_ArcoCozinha_Sala")
                    {
                        Assert.AreEqual(0, uld.additionalLightsShadowResolutionTier, "Fill_Spill_ArcoCozinha_Sala must use shadowTier 0 (256px).");
                    }
                }
            }
            Assert.AreEqual(tier1Lights.Count, checkedTier1, "All 6 small-range tier-1 lamps must be verified.");
            Assert.AreEqual(tier2Lights.Count, checkedTier2, "All 8 wide/TV tier-2 lights must be verified.");

            // 3. GameSettingsUI decouples MSAA from Desligado/FXAA/SMAA and maps Baixo/Medio/Alto/Ultra renderers
            RenderPipelineAsset savedPipe = QualitySettings.renderPipeline;
            Camera mainCam = Camera.main;
            Assert.IsNotNull(mainCam, "Main Camera missing.");
            UniversalAdditionalCameraData camData = mainCam.GetComponent<UniversalAdditionalCameraData>();
            Assert.IsNotNull(camData, "Main Camera missing UniversalAdditionalCameraData.");
            int savedRendererIndex = new SerializedObject(camData).FindProperty("m_RendererIndex").intValue;
            AntialiasingMode savedAa = camData.antialiasing;

            GameObject tempHost = new GameObject("__Test_B3_01_Settings");
            try
            {
                QualitySettings.renderPipeline = pcRp;
                GameSettingsUI settings = tempHost.AddComponent<GameSettingsUI>();

                int[] expectedRenderers =
                {
                    Canal420AssetPaths.RendererIndexNoSsao,
                    Canal420AssetPaths.RendererIndexHalfSsao,
                    Canal420AssetPaths.RendererIndexDefault,
                    Canal420AssetPaths.RendererIndexDefault
                };
                for (int tier = 0; tier <= 3; tier++)
                {
                    settings.CurrentQualityTierForTests = tier;
                    settings.ApplyQualitySettingForTests();
                    var activeUrp = QualitySettings.renderPipeline as UniversalRenderPipelineAsset;
                    Assert.IsNotNull(activeUrp);
                    Assert.AreEqual(1, activeUrp.msaaSampleCount, $"Tier {tier} must not stack MSAA with post-process/Desligado AA.");
                    int rendererIdx = new SerializedObject(camData).FindProperty("m_RendererIndex").intValue;
                    Assert.AreEqual(expectedRenderers[tier], rendererIdx, $"Quality tier {tier} must assign expected URP renderer index.");
                }

                settings.CurrentQualityTierForTests = 3;
                settings.ApplyQualitySettingForTests();
                for (int aa = 0; aa <= 2; aa++)
                {
                    settings.CurrentAntiAliasingForTests = aa;
                    settings.ApplyAntiAliasingSettingForTests();
                    var activeUrp = QualitySettings.renderPipeline as UniversalRenderPipelineAsset;
                    Assert.AreEqual(1, activeUrp.msaaSampleCount, $"AA mode {aa} must keep MSAA disabled (1x).");
                }
                Assert.AreEqual(AntialiasingMode.SubpixelMorphologicalAntiAliasing, camData.antialiasing);
                settings.CurrentAntiAliasingForTests = 0;
                settings.ApplyAntiAliasingSettingForTests();
                Assert.AreEqual(AntialiasingMode.None, camData.antialiasing, "Desligado AA must disable post-process AA too.");
            }
            finally
            {
                camData.SetRenderer(savedRendererIndex);
                camData.antialiasing = savedAa;
                QualitySettings.renderPipeline = savedPipe;
                UnityEngine.Object.DestroyImmediate(tempHost);
            }
        }

        [Test, Category("B3_02")]
        public void B3_02_TextureCompressionCookieAtlasCameraAndShaderStrippingInvariants()
        {
            // 1. All Details PNGs use BC7 (CompressedHQ), npotScale=None, anisoLevel=4
            string[] detailGuids = AssetDatabase.FindAssets("t:Texture2D", new[] { Canal420AssetPaths.DetailTexturesFolder });
            Assert.GreaterOrEqual(detailGuids.Length, 35, "Expected all generated Details PNGs.");
            foreach (string guid in detailGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                TextureImporter ti = AssetImporter.GetAtPath(path) as TextureImporter;
                Assert.IsNotNull(ti, $"Missing TextureImporter for {path}");
                Assert.AreEqual(TextureImporterCompression.CompressedHQ, ti.textureCompression, $"{path} must use CompressedHQ (BC7).");
                Assert.AreEqual(TextureImporterNPOTScale.None, ti.npotScale, $"{path} must keep npotScale=None.");
                Assert.AreEqual(4, ti.anisoLevel, $"{path} must use anisoLevel=4.");
                Texture2D loadedTex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                Assert.IsNotNull(loadedTex, $"Failed to load {path}");
                Assert.AreEqual(TextureFormat.BC7, loadedTex.format, $"{path} must actually import as TextureFormat.BC7 (got {loadedTex.format}).");
            }

            // 2. All RetroSurface linear slope maps MUST remain Uncompressed with anisoLevel=4 (never compressed!)
            string[] retroGuids = AssetDatabase.FindAssets("t:Texture2D", new[] { Canal420AssetPaths.RetroSurfaceTexturesFolder });
            Assert.AreEqual(13, retroGuids.Length, "Expected all 13 RetroSurface PNGs.");
            foreach (string guid in retroGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                TextureImporter ti = AssetImporter.GetAtPath(path) as TextureImporter;
                Assert.IsNotNull(ti, $"Missing TextureImporter for {path}");
                Assert.AreEqual(TextureImporterCompression.Uncompressed, ti.textureCompression, $"{path} linear slope map MUST remain Uncompressed.");
                Assert.IsFalse(ti.sRGBTexture, $"{path} linear slope map must keep sRGBTexture=false.");
                Assert.AreEqual(4, ti.anisoLevel, $"{path} must use anisoLevel=4.");
            }

            // 3. KENOMA.png capped at 1024px, no mipmaps, CompressedHQ
            TextureImporter kenomaTi = AssetImporter.GetAtPath(Canal420AssetPaths.KenomaAssetPath) as TextureImporter;
            Assert.IsNotNull(kenomaTi, "KENOMA.png TextureImporter missing.");
            Assert.AreEqual(1024, kenomaTi.maxTextureSize, "KENOMA.png maxTextureSize must be 1024.");
            Assert.IsFalse(kenomaTi.mipmapEnabled, "KENOMA.png must disable mipmaps.");
            Assert.AreEqual(TextureImporterCompression.CompressedHQ, kenomaTi.textureCompression, "KENOMA.png must use CompressedHQ.");

            // 4. PC_RPAsset Cookie Atlas <= 2 MB (1024x1024 GrayscaleHigh R16 or GrayscaleLow R8), shadowDistance 18m, unused features stripped
            UniversalRenderPipelineAsset pcRp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(Canal420AssetPaths.PcRenderPipelineAssetPath);
            Assert.IsNotNull(pcRp);
            Assert.AreEqual(18f, pcRp.shadowDistance, 0.001f);
            using (var rpSo = new SerializedObject(pcRp))
            {
                int cookieRes = rpSo.FindProperty("m_AdditionalLightsCookieResolution").intValue;
                int cookieFmt = rpSo.FindProperty("m_AdditionalLightsCookieFormat").intValue;
                Assert.AreEqual(1024, cookieRes, "Cookie Atlas resolution must be 1024.");
                Assert.LessOrEqual(cookieFmt, (int)LightCookieFormat.GrayscaleHigh, "Cookie Atlas must use GrayscaleLow (R8) or GrayscaleHigh (R16).");
                int bytesPerPx = cookieFmt == (int)LightCookieFormat.GrayscaleLow ? 1 : 2;
                long atlasBytes = (long)cookieRes * cookieRes * bytesPerPx;
                Assert.LessOrEqual(atlasBytes, 2L * 1024L * 1024L, "Cookie Atlas must stay <= 2 MB.");
                Assert.AreEqual(0, rpSo.FindProperty("m_SupportsTerrainHoles").intValue, "Terrain holes must be stripped.");
                Assert.AreEqual(0, rpSo.FindProperty("m_MainLightShadowsSupported").intValue, "Main light shadows must be stripped.");
                Assert.AreEqual(0, rpSo.FindProperty("m_MixedLightingSupported").intValue, "Mixed lighting must be stripped.");
                Assert.AreEqual(0, rpSo.FindProperty("m_SupportDataDrivenLensFlare").intValue, "Data-driven lens flare must be stripped.");
                Assert.AreEqual(0, rpSo.FindProperty("m_SupportScreenSpaceLensFlare").intValue, "Screen-space lens flare must be stripped.");
            }

            // 5. GraphicsSettings shader stripping + GraphicsStateCollection assigned; URP global terrain stripped
            UnityEngine.Object[] gsObjs = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset");
            Assert.IsTrue(gsObjs != null && gsObjs.Length > 0, "GraphicsSettings.asset missing.");
            using (var gsSo = new SerializedObject(gsObjs[0]))
            {
                var gsc = gsSo.FindProperty("m_GraphicsStateCollection").objectReferenceValue as GraphicsStateCollection;
                Assert.IsNotNull(gsc, "m_GraphicsStateCollection must be assigned to Canal420.graphicsstate.");
                Assert.Greater(gsc.variantCount, 0, "GraphicsStateCollection must contain traced shader variants.");
                Assert.Greater(gsc.totalGraphicsStateCount, 0, "GraphicsStateCollection must contain traced graphics states.");
                Assert.AreEqual(2, gsSo.FindProperty("m_CollectionStartupAction").intValue, "GraphicsStateCollection startup action must be Warmup (2).");
                Assert.AreEqual(1, gsSo.FindProperty("m_FogStripping").intValue);
                Assert.IsFalse(gsSo.FindProperty("m_FogKeepLinear").boolValue);
                Assert.IsFalse(gsSo.FindProperty("m_FogKeepExp").boolValue);
                Assert.IsTrue(gsSo.FindProperty("m_FogKeepExp2").boolValue);
                Assert.AreEqual(0, gsSo.FindProperty("m_VideoShadersIncludeMode").intValue);
            }

            // 6. Camera farClipPlane == 28f, DepthPrimingMode == Disabled (verified slower under Forward+ TBDR), and _CanalPortalBounds uploaded
            Camera mainCam = Camera.main;
            Assert.IsNotNull(mainCam);
            Assert.AreEqual(28f, mainCam.farClipPlane, 0.001f, "Main Camera farClipPlane must be 28m.");

            UniversalRendererData pcRenderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(Canal420AssetPaths.PcRendererDataAssetPath);
            Assert.IsNotNull(pcRenderer);
            Assert.AreEqual(DepthPrimingMode.Disabled, pcRenderer.depthPrimingMode, "DepthPrimingMode must remain Disabled (rejected after A/B benchmark on Forward+ TBDR).");

            InteriorLightingController.UploadRoomBounds();
            Vector4[] portalBounds = Shader.GetGlobalVectorArray("_CanalPortalBounds");
            Assert.IsNotNull(portalBounds);
            Assert.AreEqual(4, portalBounds.Length);
            Assert.AreEqual(3f, Shader.GetGlobalFloat("_CanalPortalCount"), 0.001f);

            string shaderText = File.ReadAllText(Canal420AssetPaths.ResolveProjectPath(Canal420AssetPaths.LowPolyDirtyLitShaderPath));
            Assert.IsTrue(shaderText.Contains("_CanalPortalBounds"), "LowPolyDirtyLit.shader must read uploaded _CanalPortalBounds.");
            Assert.IsTrue(shaderText.Contains("bool directLit = dot(inputData.normalWS, local.direction) > 0"), "LowPolyDirtyLit.shader must skip GetAdditionalLight shadow/cookie sampling when !directLit.");
        }

        [Test]
        [Category("B3_04")]
        public void B3_04_ProceduralCRTFeedNativeArrayAndLivingRoomBounds()
        {
            Assert.IsTrue(InteriorLightingController.IsPositionInLivingRoomOrArch(new Vector3(-0.73f, 0f, -2.73f)),
                "Living Room center must be classified inside LivingRoomOrArch.");
            Assert.IsTrue(InteriorLightingController.IsPositionInLivingRoomOrArch(new Vector3(-0.60f, 0f, 0.45f)),
                "Living Room-Corridor arch must be classified inside LivingRoomOrArch.");
            Assert.IsFalse(InteriorLightingController.IsPositionInLivingRoomOrArch(new Vector3(-5.00f, 0f, 4.10f)),
                "Banheiro must NOT be classified inside LivingRoomOrArch.");
            Assert.IsFalse(InteriorLightingController.IsPositionInLivingRoomOrArch(new Vector3(4.20f, 0f, 3.30f)),
                "Quarto_Filhas must NOT be classified inside LivingRoomOrArch.");

            var crtGo = new GameObject("TempCRT_B3_04");
            try
            {
                ProceduralCRTFeed crt = crtGo.AddComponent<ProceduralCRTFeed>();
                int before = crt.RenderFrameCountForTests;
                crt.SetMode(CRTFeedMode.BroadcastChannel04, renderImmediately: true);
                Assert.Greater(crt.RenderFrameCountForTests, before, "RenderFrameCountForTests must increment on active render.");
                Assert.IsNotNull(crt.TextureRef, "TextureRef must remain valid and readable.");
                Color32[] pixels = crt.TextureRef.GetPixels32();
                Assert.AreEqual(240 * 180, pixels.Length);
                Assert.Greater(crt.CurrentBrightness01, 0f, "Active BroadcastChannel04 frame must compute luminance via GetRawTextureData.");
            }
            finally
            {
                Object.DestroyImmediate(crtGo);
            }
        }
    }
}
