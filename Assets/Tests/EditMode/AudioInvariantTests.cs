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
    public class AudioInvariantTests : Canal420EditModeTestBase
    {
        [Test, Category("ReadOnly")]
        public void AudioAssetsAllHavePreloadAudioDataEnabled()
        {
            string audioRoot = Canal420AssetPaths.ResolveProjectPath(Canal420AssetPaths.AudioFolder);
            Assert.IsTrue(Directory.Exists(audioRoot), $"{Canal420AssetPaths.AudioFolder} directory must exist.");

            string[] metaFiles = Directory.GetFiles(audioRoot, "*.meta", SearchOption.AllDirectories);
            int checkedClips = 0;
            foreach (string metaPath in metaFiles)
            {
                if (!metaPath.EndsWith(".wav.meta", StringComparison.OrdinalIgnoreCase) &&
                    !metaPath.EndsWith(".mp3.meta", StringComparison.OrdinalIgnoreCase))
                    continue;

                checkedClips++;
                string content = File.ReadAllText(metaPath);
                Assert.IsTrue(
                    content.Contains("preloadAudioData: 1"),
                    $"Audio clip meta must have preloadAudioData: 1 to prevent main-thread decode stalls: {metaPath}");
            }

            Assert.GreaterOrEqual(checkedClips, 60, "Expected at least 60 audio clip .meta files under Assets/Audio.");
        }


        [Test]
        public void M2AudioBusesLimiterRainDesyncSpectrumAndSilenceInvariants()
        {
            // 1. All 8 AudioBus enum channels exist
            Assert.AreEqual(8, Enum.GetValues(typeof(AudioBus)).Length, "Expected all 8 AudioBus channels.");

            // 2. Rain WAV file exists, has natural smooth non-tonal waveform, low crest factor, and seamless loop wrap
            string rainPath = Canal420AssetPaths.ResolveProjectPath(Canal420AssetPaths.RainWindowLoopAudioPath);
            Assert.IsTrue(File.Exists(rainPath), $"{Canal420AssetPaths.RainWindowLoopAudioPath} missing.");
            float[] rainSamples = ReadMonoPcm16WavSamples(rainPath, out int rainSr);
            Assert.AreEqual(44100, rainSr, "rain_window_loop.wav must be 44100 Hz.");
            Assert.GreaterOrEqual(rainSamples.Length, 44100 * 8, "rain_window_loop.wav should be at least 8 seconds long.");

            double sumSq = 0.0, sum = 0.0;
            float peak = 0f;
            for (int i = 0; i < rainSamples.Length; i++)
            {
                float s = rainSamples[i];
                sum += s;
                sumSq += s * s;
                float a = Mathf.Abs(s);
                if (a > peak) peak = a;
            }
            float rms = (float)Math.Sqrt(sumSq / rainSamples.Length);
            float dc = (float)(sum / rainSamples.Length);
            float crest = peak / Mathf.Max(0.0001f, rms);
            float wrapDiff = Mathf.Abs(rainSamples[0] - rainSamples[rainSamples.Length - 1]);

            Assert.Greater(rms, 0.08f, "rain_window_loop.wav RMS too quiet.");
            Assert.Less(rms, 0.30f, "rain_window_loop.wav RMS too hot.");
            Assert.Less(Mathf.Abs(dc), 0.005f, $"rain_window_loop.wav has excess DC offset ({dc:F5}).");
            Assert.Less(crest, 4.8f, $"rain_window_loop.wav has unnatural harsh spike crest factor ({crest:F2}; old buggy clip was 6.37).");
            Assert.Less(wrapDiff, 0.002f, $"rain_window_loop.wav has audible loop seam discontinuity ({wrapDiff:F5}).");

            // Check that no tonal resonant sine spike dominates the spectrum (old buggy clip had 85x peaks at 883/1033/3036 Hz)
            double e883 = MeasureGoertzelPower(rainSamples, 44100, 883.0, 4096, 4096);
            double e950 = MeasureGoertzelPower(rainSamples, 44100, 950.0, 4096, 4096);
            double e1033 = MeasureGoertzelPower(rainSamples, 44100, 1033.0, 4096, 4096);
            double e3036 = MeasureGoertzelPower(rainSamples, 44100, 3036.0, 4096, 4096);
            double e2850 = MeasureGoertzelPower(rainSamples, 44100, 2850.0, 4096, 4096);
            Assert.Less(e883 / (e950 + 1e-9), 12.0, "rain_window_loop.wav still has narrowband 883 Hz tonal ping artifact.");
            Assert.Less(e1033 / (e950 + 1e-9), 12.0, "rain_window_loop.wav still has narrowband 1033 Hz tonal ping artifact.");
            Assert.Less(e3036 / (e2850 + 1e-9), 12.0, "rain_window_loop.wav still has narrowband 3036 Hz tonal ping artifact.");

            // Check natural tactile glass/sill raindrop patter contrast (10ms p99/p50) & organic gust modulation (100ms CV)
            int w10 = 441;
            var r10 = new List<float>(rainSamples.Length / w10);
            for (int i = 0; i + w10 <= rainSamples.Length; i += w10)
            {
                double segSq = 0.0;
                for (int j = 0; j < w10; j++) segSq += rainSamples[i + j] * rainSamples[i + j];
                r10.Add((float)Math.Sqrt(segSq / w10));
            }
            r10.Sort();
            float patterRatio = r10[(int)(r10.Count * 0.99f)] / Mathf.Max(0.0001f, r10[r10.Count / 2]);
            Assert.GreaterOrEqual(patterRatio, 1.50f,
                $"rain_window_loop.wav lacks tactile raindrop patter micro-dynamics (10ms p99/p50={patterRatio:F2}, flat static was 1.29).");

            int w100 = 4410;
            var r100 = new List<float>(rainSamples.Length / w100);
            double sum100 = 0.0;
            for (int i = 0; i + w100 <= rainSamples.Length; i += w100)
            {
                double segSq = 0.0;
                for (int j = 0; j < w100; j++) segSq += rainSamples[i + j] * rainSamples[i + j];
                float v = (float)Math.Sqrt(segSq / w100);
                r100.Add(v);
                sum100 += v;
            }
            double mean100 = sum100 / Math.Max(1, r100.Count);
            double var100 = 0.0;
            for (int i = 0; i < r100.Count; i++) var100 += (r100[i] - mean100) * (r100[i] - mean100);
            double cv100 = Math.Sqrt(var100 / Math.Max(1, r100.Count)) / Math.Max(1e-6, mean100);
            Assert.GreaterOrEqual(cv100, 0.09,
                $"rain_window_loop.wav lacks natural rain squall/breeze modulation (100ms CV={cv100:F3}).");

            // 3. Fridge & ballast loops wrap cleanly without 2nd-derivative step clicks
            string[] humLoops = { Canal420AssetPaths.FridgeHumLoopAudioPath, Canal420AssetPaths.BallastBuzzLoopAudioPath };
            for (int h = 0; h < humLoops.Length; h++)
            {
                string p = Canal420AssetPaths.ResolveProjectPath(humLoops[h]);
                Assert.IsTrue(File.Exists(p), $"Missing ambience loop: {humLoops[h]}");
                float[] hs = ReadMonoPcm16WavSamples(p, out _);
                float d2Wrap = Mathf.Abs((hs[0] - hs[hs.Length - 1]) - (hs[hs.Length - 1] - hs[hs.Length - 2]));
                Assert.Less(d2Wrap, 0.015f, $"{humLoops[h]} has loop-wrap slope click (d2={d2Wrap:F5}).");
            }

            // 4. Procedural CreateRainWindowLoop fallback produces smooth non-zero audio with low crest factor
            AudioClip fallbackRain = Canal420AudioManager.CreateRainWindowLoopForTests(new System.Random(4207));
            try
            {
                Assert.IsNotNull(fallbackRain);
                float[] fb = new float[fallbackRain.samples];
                Assert.IsTrue(fallbackRain.GetData(fb, 0));
                float fbPeak = 0f;
                double fbSq = 0.0;
                for (int i = 0; i < fb.Length; i++)
                {
                    float a = Mathf.Abs(fb[i]);
                    if (a > fbPeak) fbPeak = a;
                    fbSq += fb[i] * fb[i];
                }
                float fbRms = (float)Math.Sqrt(fbSq / fb.Length);
                Assert.Greater(fbRms, 0.03f, "Fallback rain clip is nearly silent.");
                Assert.Less(fbPeak / Mathf.Max(0.0001f, fbRms), 5.5f, "Fallback rain clip still has harsh impulse clicks.");
            }
            finally
            {
                if (fallbackRain != null) Object.DestroyImmediate(fallbackRain);
            }

            // 5. AudioManager scene instance has customRainWindow, customFridgeHum, customBallastBuzz, customDay4Bed wired
            Canal420AudioManager audioMgr = Object.FindAnyObjectByType<Canal420AudioManager>();
            Assert.IsNotNull(audioMgr, "Canal420AudioManager missing.");
            Assert.IsNotNull(audioMgr.CustomRainWindowRef, "customRainWindow not assigned.");
            Assert.IsNotNull(audioMgr.CustomFridgeHumRef, "customFridgeHum not assigned.");
            Assert.IsNotNull(audioMgr.CustomBallastBuzzRef, "customBallastBuzz not assigned.");
            Assert.IsNotNull(audioMgr.CustomDay4BedRef, "customDay4Bed not assigned.");

            // 6. ApplySmoothZeroTailRolloff empirically verified via GetCustomCurve & serialized rolloffCustomCurve
            GameObject rolloffHost = new GameObject("__Test_Rolloff_M2");
            try
            {
                AudioSource testSrc = rolloffHost.AddComponent<AudioSource>();

                // Empirically verify Unity 6's own freshly-created AudioSource (default maxDistance=500) uses normalized [0..1] rolloffCustomCurve
                using (SerializedObject defaultSo = new SerializedObject(testSrc))
                {
                    AnimationCurve defaultSerCurve = defaultSo.FindProperty("rolloffCustomCurve")?.animationCurveValue;
                    Assert.IsNotNull(defaultSerCurve, "Default AudioSource rolloffCustomCurve missing.");
                    Assert.GreaterOrEqual(defaultSerCurve.length, 2);
                    Assert.AreEqual(0f, defaultSerCurve.keys[0].time, 0.002f, "Default AudioSource rolloffCustomCurve must start at t=0.");
                    Assert.AreEqual(1f, defaultSerCurve.keys[defaultSerCurve.length - 1].time, 0.002f,
                        $"Unity 6 default AudioSource (maxDistance={testSrc.maxDistance}) rolloffCustomCurve must end at normalized t=1.0.");
                }

                (float minD, float maxD, string tag)[] rolloffCases =
                {
                    (1.35f, 8.50f, "RainWindow_SalaSul"),
                    (0.65f, 8.20f, "FridgeHum")
                };

                for (int c = 0; c < rolloffCases.Length; c++)
                {
                    float minD = rolloffCases[c].minD;
                    float maxD = rolloffCases[c].maxD;
                    string tag = rolloffCases[c].tag;

                    Canal420AudioManager.ApplySmoothZeroTailRolloff(testSrc, minD, maxD);
                    Assert.AreEqual(AudioRolloffMode.Custom, testSrc.rolloffMode, $"{tag} rolloffMode must be Custom.");
                    Assert.AreEqual(minD, testSrc.minDistance, 0.001f, $"{tag} minDistance mismatch.");
                    Assert.AreEqual(maxD, testSrc.maxDistance, 0.001f, $"{tag} maxDistance mismatch.");

                    AnimationCurve apiCurve = testSrc.GetCustomCurve(AudioSourceCurveType.CustomRolloff);
                    Assert.IsNotNull(apiCurve, $"{tag} GetCustomCurve returned null.");
                    Assert.GreaterOrEqual(apiCurve.length, 5, $"{tag} GetCustomCurve expected at least 5 keyframes.");

                    SerializedObject srcSo = new SerializedObject(testSrc);
                    SerializedProperty rolloffProp = srcSo.FindProperty("rolloffCustomCurve");
                    Assert.IsNotNull(rolloffProp, $"{tag} serialized rolloffCustomCurve missing.");
                    AnimationCurve serCurve = rolloffProp.animationCurveValue;
                    Assert.IsNotNull(serCurve, $"{tag} serialized rolloffCustomCurve is null.");
                    Assert.GreaterOrEqual(serCurve.length, 5, $"{tag} serialized rolloffCustomCurve expected >= 5 keyframes.");

                    // Internal serialized rolloffCustomCurve MUST live strictly on normalized [0..1] over [0..maxDistance]
                    float tMin = minD / maxD;
                    float tNear = Mathf.Lerp(tMin, 1f, 0.30f);
                    float tFar = Mathf.Lerp(tMin, 1f, 0.64f);
                    string serKeyDump = string.Join(", ", System.Array.ConvertAll(serCurve.keys, k => $"({k.time:F4}:{k.value:F3} in={k.inTangent:F2} out={k.outTangent:F2})"));
                    string apiKeyDump = string.Join(", ", System.Array.ConvertAll(apiCurve.keys, k => $"({k.time:F4}:{k.value:F3} in={k.inTangent:F2} out={k.outTangent:F2})"));

                    Assert.AreEqual(0f, serCurve.keys[0].time, 0.002f, $"{tag} serialized curve start time wrong. ser=[{serKeyDump}] api=[{apiKeyDump}]");
                    Assert.AreEqual(1f, serCurve.keys[serCurve.length - 1].time, 0.002f, $"{tag} serialized curve must end at normalized t=1.0! ser=[{serKeyDump}] api=[{apiKeyDump}]");
                    Assert.AreEqual(1f, serCurve.Evaluate(0f), 0.005f, $"{tag} ser(0) != 1. ser=[{serKeyDump}]");
                    Assert.AreEqual(1f, serCurve.Evaluate(tMin), 0.005f, $"{tag} ser(tMin) != 1. ser=[{serKeyDump}]");
                    Assert.AreEqual(0.44f, serCurve.Evaluate(tNear), 0.015f, $"{tag} ser(tNear) != 0.44. ser=[{serKeyDump}]");
                    Assert.AreEqual(0.14f, serCurve.Evaluate(tFar), 0.015f, $"{tag} ser(tFar) != 0.14. ser=[{serKeyDump}]");
                    Assert.AreEqual(0f, serCurve.Evaluate(1f), 0.002f, $"{tag} ser(1) != 0. ser=[{serKeyDump}]");

                    // Interior knots must have smooth negative slopes (no flat 0-tangent shelves)
                    Assert.Less(serCurve.keys[2].inTangent, -0.1f, $"{tag} tNear inTangent is flat! ser=[{serKeyDump}]");
                    Assert.Less(serCurve.keys[2].outTangent, -0.1f, $"{tag} tNear outTangent is flat! ser=[{serKeyDump}]");
                    Assert.Less(serCurve.keys[3].inTangent, -0.1f, $"{tag} tFar inTangent is flat! ser=[{serKeyDump}]");
                    Assert.Less(serCurve.keys[3].outTangent, -0.1f, $"{tag} tFar outTangent is flat! ser=[{serKeyDump}]");

                    // Verify strict monotonicity and zero overshoot/undershoot across 64 samples of BOTH serCurve and apiCurve
                    float prevSer = serCurve.Evaluate(0f);
                    for (int s = 1; s <= 64; s++)
                    {
                        float u = s / 64f;
                        float val = serCurve.Evaluate(u);
                        Assert.LessOrEqual(val, 1.0005f, $"{tag} serCurve overshot 1.0 at u={u:F3}: {val:F4}");
                        Assert.GreaterOrEqual(val, -0.0005f, $"{tag} serCurve undershot 0.0 at u={u:F3}: {val:F4}");
                        Assert.LessOrEqual(val, prevSer + 0.0005f, $"{tag} serCurve is non-monotonic at u={u:F3}: prev={prevSer:F4} cur={val:F4}");
                        if (u > tMin + 0.02f)
                        {
                            Assert.Less(val, prevSer, $"{tag} serCurve stalled/flat-shelved past minDistance at u={u:F3}: prev={prevSer:F4} cur={val:F4}");
                        }
                        prevSer = val;
                    }

                    float apiEnd = apiCurve.keys[apiCurve.length - 1].time;
                    Assert.IsTrue(Mathf.Abs(apiEnd - 1f) < 0.002f || Mathf.Abs(apiEnd - maxD) < 0.005f,
                        $"{tag} apiCurve end time ({apiEnd:F4}) must be normalized 1.0 or maxDistance {maxD:F2}. api=[{apiKeyDump}]");
                    Assert.Less(apiCurve.keys[2].inTangent, -0.05f, $"{tag} apiCurve tNear inTangent flat! api=[{apiKeyDump}]");
                    Assert.Less(apiCurve.keys[2].outTangent, -0.05f, $"{tag} apiCurve tNear outTangent flat! api=[{apiKeyDump}]");
                    Assert.Less(apiCurve.keys[3].inTangent, -0.02f, $"{tag} apiCurve tFar inTangent flat! api=[{apiKeyDump}]");
                    Assert.Less(apiCurve.keys[3].outTangent, -0.02f, $"{tag} apiCurve tFar outTangent flat! api=[{apiKeyDump}]");
                    float apiMinT = tMin * apiEnd;
                    Assert.AreEqual(1f, apiCurve.Evaluate(0f), 0.005f, $"{tag} api(0) != 1. api=[{apiKeyDump}]");
                    Assert.AreEqual(1f, apiCurve.Evaluate(apiMinT), 0.005f, $"{tag} api(min) != 1. api=[{apiKeyDump}]");
                    Assert.AreEqual(0.44f, apiCurve.Evaluate(tNear * apiEnd), 0.015f, $"{tag} api(midNear) != 0.44. api=[{apiKeyDump}]");
                    Assert.AreEqual(0.14f, apiCurve.Evaluate(tFar * apiEnd), 0.015f, $"{tag} api(midFar) != 0.14. api=[{apiKeyDump}]");
                    Assert.AreEqual(0f, apiCurve.Evaluate(apiEnd), 0.002f, $"{tag} api(end) != 0. api=[{apiKeyDump}]");
                    float prevApi = apiCurve.Evaluate(0f);
                    for (int s = 1; s <= 64; s++)
                    {
                        float t = (s / 64f) * apiEnd;
                        float val = apiCurve.Evaluate(t);
                        Assert.LessOrEqual(val, 1.0005f, $"{tag} apiCurve overshot 1.0 at t={t:F3}: {val:F4}");
                        Assert.GreaterOrEqual(val, -0.0005f, $"{tag} apiCurve undershot 0.0 at t={t:F3}: {val:F4}");
                        Assert.LessOrEqual(val, prevApi + 0.0005f, $"{tag} apiCurve non-monotonic at t={t:F3}");
                        prevApi = val;
                    }
                }
            }
            finally
            {
                Object.DestroyImmediate(rolloffHost);
            }

            // 7. Rain window acoustic occlusion raycasts: unobstructed inside own room (standing & crouched = 0.0) & occluded across rooms (>= 1.0)
            Physics.SyncTransforms();
            Vector3[] rainWins = Canal420AudioManager.RainWindowWorldPositions;
            Assert.AreEqual(4, rainWins.Length, "Expected 4 rain window world positions.");

            (Vector3 listenerPos, int winIdx, float maxDist, string label)[] unobstructedChecks =
            {
                (MainMenuUI.ShowcaseCameraPosition, 0, 8.5f, "MainMenuShowcase -> SalaSul"),
                (new Vector3(-0.84f, 1.60f, -3.50f), 0, 8.5f, "SalaCenter -> SalaSul"),
                (new Vector3(-0.84f, 1.30f, -2.14f), 0, 8.5f, "SalaSofa -> SalaSul"),
                (new Vector3(-2.40f, 1.50f, -5.50f), 0, 8.5f, "SalaSouthWestOblique -> SalaSul"),
                (new Vector3(-0.20f, 0.96f, -4.90f), 0, 8.5f, "SalaCrouchedNearWindow -> SalaSul"),
                (new Vector3(-2.22f, 1.60f, 4.20f),  1, 7.8f, "QuartoSpawnDia1 -> QuartoNorte"),
                (new Vector3(0.30f,  1.60f, 5.50f),  1, 7.8f, "QuartoMargaretSide -> QuartoNorte"),
                (new Vector3(-0.50f, 1.50f, 5.85f),  1, 7.8f, "QuartoNorthWallOblique -> QuartoNorte"),
                (new Vector3(-2.20f, 0.96f, 5.10f),  1, 7.8f, "QuartoCrouchedNearWindow -> QuartoNorte"),
                (new Vector3(-4.74f, 1.60f, -2.95f), 2, 7.8f, "CozinhaCenter -> CozinhaOeste"),
                (new Vector3(-5.60f, 1.60f, -5.00f), 2, 7.8f, "CozinhaFridge -> CozinhaOeste"),
                (new Vector3(-6.30f, 1.50f, -4.80f), 2, 7.8f, "CozinhaWestWallOblique -> CozinhaOeste"),
                (new Vector3(-5.80f, 0.96f, -3.10f), 2, 7.8f, "CozinhaCrouchedNearWindow -> CozinhaOeste"),
                (new Vector3(3.18f,  1.32f, 3.29f),  3, 8.0f, "QuartoFilhasSpawnD4 -> QuartoFilhas"),
                (new Vector3(4.20f,  1.60f, 5.00f),  3, 8.0f, "QuartoFilhasBed1 -> QuartoFilhas"),
                (new Vector3(5.40f,  0.96f, 3.29f),  3, 8.0f, "QuartoFilhasCrouchedNearWindow -> QuartoFilhas")
            };
            for (int i = 0; i < unobstructedChecks.Length; i++)
            {
                var c = unobstructedChecks[i];
                float w = audioMgr.ComputeOcclusionWeight(c.listenerPos, rainWins[c.winIdx], c.maxDist);
                Assert.AreEqual(0f, w, 0.001f, $"Rain window falsely self-occluded for '{c.label}' (weight={w:F2}).");
            }

            (Vector3 listenerPos, int winIdx, float maxDist, string label)[] occludedChecks =
            {
                (new Vector3(4.00f,  1.60f, -2.50f), 0, 8.5f, "Office -> SalaSul"),
                (new Vector3(-4.80f, 1.60f, 4.00f),  1, 7.8f, "Bathroom -> QuartoNorte"),
                (new Vector3(-2.22f, 1.60f, 4.20f),  0, 12f,  "MasterBedroom -> SalaSul"),
                (new Vector3(-0.84f, 1.60f, -3.00f), 1, 12f,  "LivingRoom -> QuartoNorte"),
                (new Vector3(1.78f,  1.60f, 3.20f),  3, 8.0f, "EastCorridor -> QuartoFilhas")
            };
            for (int i = 0; i < occludedChecks.Length; i++)
            {
                var c = occludedChecks[i];
                float w = audioMgr.ComputeOcclusionWeight(c.listenerPos, rainWins[c.winIdx], c.maxDist);
                Assert.GreaterOrEqual(w, 1.0f, $"Cross-room rain window must be occluded for '{c.label}' (weight={w:F2}).");
            }
        }

        [Test]
        [Category("B3_05")]
        public void B3_05_TestAud02_MasterLimiterSampleRateNormalizationAndLazyPhoneSynth()
        {
            // 1. 48 kHz coefficients stay bit-exact with calibrated reference (0.03f / 0.0004f)
            Canal420MasterLimiter.ComputeCoefficientsForSampleRate(48000, out float atk48, out float rel48);
            Assert.AreEqual(0.03f, atk48, 1e-6f);
            Assert.AreEqual(0.0004f, rel48, 1e-7f);

            // 2. TEST-AUD-02: Identical 10ms 1.8f overdrive impulse + 70ms 0.5f tone across 44.1 kHz, 48 kHz, 96 kHz
            int[] sampleRates = { 44100, 48000, 96000 };
            float[][] checkpointGains = new float[sampleRates.Length][];
            int[] checkpointMs = { 5, 15, 35, 65 };

            for (int r = 0; r < sampleRates.Length; r++)
            {
                int sr = sampleRates[r];
                var host = new GameObject($"TempLimiter_{sr}");
                try
                {
                    Canal420MasterLimiter limiter = host.AddComponent<Canal420MasterLimiter>();
                    int totalFrames = Mathf.RoundToInt(sr * 0.080f);
                    int burstFrames = Mathf.RoundToInt(sr * 0.010f);
                    const int channels = 2;
                    float[] buf = new float[totalFrames * channels];
                    for (int f = 0; f < totalFrames; f++)
                    {
                        float amp = f < burstFrames ? 1.8f : 0.5f;
                        buf[f * 2] = amp;
                        buf[f * 2 + 1] = -amp;
                    }

                    limiter.ProcessBufferForTests(buf, channels, sr);

                    float maxOut = 0f;
                    for (int i = 0; i < buf.Length; i++)
                    {
                        Assert.IsTrue(float.IsFinite(buf[i]), $"Non-finite sample at sr={sr}, idx={i}.");
                        float a = Mathf.Abs(buf[i]);
                        if (a > maxOut) maxOut = a;
                    }
                    Assert.LessOrEqual(maxOut, 0.98f, $"Limiter ceiling exceeded at sr={sr}: {maxOut:F4}");

                    checkpointGains[r] = new float[checkpointMs.Length];
                    for (int c = 0; c < checkpointMs.Length; c++)
                    {
                        int frameIdx = Mathf.Clamp(Mathf.RoundToInt(sr * (checkpointMs[c] / 1000f)), 0, totalFrames - 1);
                        checkpointGains[r][c] = Mathf.Abs(buf[frameIdx * channels]);
                    }
                }
                finally
                {
                    Object.DestroyImmediate(host);
                }
            }

            // All 3 sample rates must produce equivalent millisecond decay envelopes (44.1k & 96k match 48k within 0.025)
            for (int c = 0; c < checkpointMs.Length; c++)
            {
                float ref48 = checkpointGains[1][c];
                Assert.AreEqual(ref48, checkpointGains[0][c], 0.025f,
                    $"44.1 kHz limiter envelope diverged from 48 kHz at t={checkpointMs[c]}ms ({checkpointGains[0][c]:F4} vs {ref48:F4}).");
                Assert.AreEqual(ref48, checkpointGains[2][c], 0.025f,
                    $"96 kHz limiter envelope diverged from 48 kHz at t={checkpointMs[c]}ms ({checkpointGains[2][c]:F4} vs {ref48:F4}).");
            }

            // 3. Lazy PhoneHalfRingAborted: not synthesized eagerly on Awake, still synthesizable for tests
            var audioHost = new GameObject("TempAudio_B3_05");
            try
            {
                Canal420AudioManager mgr = audioHost.AddComponent<Canal420AudioManager>();
                typeof(Canal420AudioManager).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(mgr, null);

                var foleyDict = typeof(Canal420AudioManager).GetField("foleyClips", BindingFlags.Instance | BindingFlags.NonPublic)?.GetValue(mgr) as Dictionary<FoleySoundId, AudioClip>;
                Assert.IsNotNull(foleyDict);
                Assert.IsFalse(foleyDict.ContainsKey(FoleySoundId.PhoneHalfRingAborted),
                    "PhoneHalfRingAborted must NOT be synthesized eagerly on Awake (AUDIO-006 / ADR-005).");

                Assert.IsNotNull(mgr.Foley2DPoolRef);
                Assert.AreEqual(6, mgr.Foley2DPoolRef.Length, "foley2DPool must have 6 dedicated gameplay 2D slots (AUDIO-004).");
                Assert.IsNotNull(mgr.UIPoolRef);
                Assert.AreEqual(2, mgr.UIPoolRef.Length, "uiPool must have 2 dedicated UI slots (AUDIO-004).");
                for (int i = 0; i < mgr.UIPoolRef.Length; i++)
                {
                    Assert.IsTrue(mgr.UIPoolRef[i].ignoreListenerPause);
                    Assert.IsTrue(mgr.UIPoolRef[i].bypassReverbZones);
                }
                Assert.IsNotNull(mgr.DreadProximitySourceRef);
                Assert.IsFalse(mgr.DreadProximitySourceRef.isPlaying, "dreadProximitySource must remain stopped when silent (AUDIO-002).");
            }
            finally
            {
                Object.DestroyImmediate(audioHost);
            }
        }
    }
}
