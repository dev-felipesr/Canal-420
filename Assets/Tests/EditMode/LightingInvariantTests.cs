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
    public class LightingInvariantTests : Canal420EditModeTestBase
    {
        [Test, Category("ReadOnly")]
        public void ZeroExternalLightAndZeroSkyboxInScene()
        {
            GameObject casa = GameObject.Find("Casa_Base");
            Assert.IsNotNull(casa, "Casa_Base missing from active scene.");
            Assert.IsNotNull(casa.transform.Find(Canal420GreyboxBuilder.VersionMarkerName), $"SampleScene is not yet rebuilt to {Canal420GreyboxBuilder.VersionMarkerName}.");

            Assert.IsNull(RenderSettings.skybox, "RenderSettings.skybox must be null in closed indoor horror scene.");
            Assert.IsNull(RenderSettings.sun, "RenderSettings.sun must be null.");
            Assert.AreEqual(DefaultReflectionMode.Custom, RenderSettings.defaultReflectionMode, "Default reflection mode must be Custom.");
            Assert.IsNotNull(RenderSettings.customReflectionTexture, "Custom dark interior reflection cubemap fallback must be assigned.");
            Assert.AreEqual(AmbientMode.Trilight, RenderSettings.ambientMode, "Ambient mode must be Trilight for non-flat indoor lighting.");
            Assert.IsTrue(RenderSettings.fog, "Atmospheric internal fog must be enabled.");
            Assert.AreEqual(FogMode.ExponentialSquared, RenderSettings.fogMode);

            GameObject dirObj = GameObject.Find("Directional Light");
            if (dirObj != null && dirObj.TryGetComponent<Light>(out Light dirLight))
            {
                Assert.IsFalse(dirLight.enabled, "Exterior Directional Light must be disabled.");
                Assert.LessOrEqual(dirLight.intensity, 0.0001f, "Exterior Directional Light intensity must be zero.");
            }

            Camera mainCam = Camera.main;
            Assert.IsNotNull(mainCam, "Main Camera not found.");
            Assert.AreEqual(CameraClearFlags.SolidColor, mainCam.clearFlags, "Main Camera must use SolidColor clearFlags, never Skybox.");
            Assert.IsNull(mainCam.transform.Find("Luz_Adaptacao_Escuro"), "Camera headlight Luz_Adaptacao_Escuro must be removed.");

            GameObject qFilhas = FindInactiveRoot("Quarto_Filhas");
            Assert.IsNotNull(qFilhas, "Quarto_Filhas missing.");
            Assert.IsNull(FindChildRecursive(qFilhas.transform, "Luz_Fresta_JanelaFilhas"), "Exterior window slit fake light Luz_Fresta_JanelaFilhas must be removed.");

            GameObject propsDia3 = FindInactiveRoot("Props_Dia3");
            Assert.IsNotNull(propsDia3, "Props_Dia3 missing.");
            Assert.IsNull(FindChildRecursive(propsDia3.transform, "Luz_Destaque_RetratoMargaret"), "Unmotivated red floating point light Luz_Destaque_RetratoMargaret must be removed.");
        }


        [Test, Category("ReadOnly")]
        public void AllMotivatedLightsCastContainedShadowsAndLowSaturation()
        {
            DayManager dm = Object.FindAnyObjectByType<DayManager>();
            Assert.IsNotNull(dm);
            InteriorLightingController lighting = dm.GetComponent<InteriorLightingController>();
            Assert.IsNotNull(lighting, "InteriorLightingController missing on GameManager.");

            Light[] roomLights = lighting.HouseInteriorLights;
            Light deskLight = lighting.Day3RestoredCircuitLight;
            Light[] secondaryLights = lighting.SecondaryMotivatedLights;
            Light[] fillLights = lighting.ArchitecturalFillLights;

            Assert.IsNotNull(roomLights);
            Assert.AreEqual(9, roomLights.Length, "Expected 9 ceiling room lamps (8 main house + Quarto_Filhas).");
            Assert.IsNotNull(deskLight, "day3RestoredCircuitLight must be wired.");
            Assert.IsNotNull(secondaryLights);
            Assert.AreEqual(3, secondaryLights.Length, "Expected 3 true secondary fixture lights (abajur, floor lamp, vanity sconce — zero unmotivated doorway floats).");
            Assert.IsNotNull(fillLights);
            Assert.AreEqual(1, fillLights.Length, "Expected only motivated kitchen-arch doorway spill (zero unmotivated air rim/bounce floats).");

            for (int i = 0; i < roomLights.Length; i++)
            {
                Light l = roomLights[i];
                Assert.IsNotNull(l);
                Assert.AreEqual(LightType.Spot, l.type, $"{l.name} must be a Spot light.");
                Assert.AreNotEqual(LightShadows.None, l.shadows, $"{l.name} must cast shadows.");
                Assert.LessOrEqual(l.range, 6.0f, $"{l.name} range exceeds room bounds.");
                Assert.LessOrEqual(l.spotAngle, 142f, $"{l.name} spotAngle too wide.");
                Assert.LessOrEqual(l.shadowNearPlane, 0.12f, $"{l.name} shadowNearPlane too large.");
                Assert.LessOrEqual(Vector3.Angle(l.transform.forward, Vector3.down), 9.0f,
                    $"{l.name} ceiling plafon tilt exceeds realistic downward limit (9 deg).");

                Transform fixtureRoot = l.transform.parent;
                Assert.IsNotNull(fixtureRoot);
                Transform onState = fixtureRoot.Find("Estado_Ligado");
                Transform offState = fixtureRoot.Find("Estado_Desligado");
                Assert.IsNotNull(onState, $"{fixtureRoot.name} missing Estado_Ligado visual variant.");
                Assert.IsNotNull(offState, $"{fixtureRoot.name} missing Estado_Desligado visual variant.");

                Transform cupula = onState.Find("Cupula_Fosca");
                Assert.IsNotNull(cupula, $"{fixtureRoot.name} missing Cupula_Fosca inside Estado_Ligado.");
                Assert.LessOrEqual(Vector3.Distance(l.transform.position, cupula.position), 0.05f,
                    $"{l.name} must sit inside Cupula_Fosca, not floating below it.");

                Light halo = onState.GetComponentInChildren<Light>(true);
                Assert.IsNotNull(halo, $"{fixtureRoot.name} missing HaloLight inside Estado_Ligado.");
                Assert.AreEqual(LightShadows.None, halo.shadows, $"{halo.name} ceiling halo must stay shadowless.");
                Assert.AreEqual(LightType.Point, halo.type);
                Assert.AreEqual(1, onState.GetComponentsInChildren<Light>(true).Length, fixtureRoot.name);
                Vector3 offset = l.transform.position - halo.transform.position;
                Assert.Less(new Vector2(offset.x, offset.z).magnitude, 0.001f, "Keep the diffuse return under its own dome.");
                Assert.That(offset.y, Is.InRange(0.1f, 0.35f));
                Assert.That(halo.range, Is.InRange(2f, 3.5f));
                uint mask = halo.GetComponent<UniversalAdditionalLightData>().renderingLayers;
                Assert.AreEqual(0u, mask & 1u, "The diffuse proxy must not illuminate Default.");
                Assert.AreEqual(DayManager.CeilingReturnMask(l.transform.position), mask, halo.name);
                Assert.AreEqual(DayManager.CeilingSourceMask(l.transform.position),
                    (uint)l.GetComponent<UniversalAdditionalLightData>().renderingLayers, l.name);

                Color.RGBToHSV(l.color, out _, out float sat, out _);
                Assert.LessOrEqual(sat, 0.45f, $"{l.name} saturation {sat:F2} exceeds natural low-key cap (0.45).");
            }

            // Check the actual emitters (including their offsets), not the ceiling anchors.
            Light center = FindLight(roomLights, "luz_corredor_centro");
            AssertBeamCoverage(center, new Vector3(2.503f, 1.48f, 1.28f));
            AssertBeamCoverage(center, new Vector3(2.50f, 1.69f, 1.07f));
            AssertBeamCoverage(center, new Vector3(2.50f, 0f, 1.28f));
            Light daughters = FindLight(roomLights, "luz_quartofilhas");
            AssertBeamCoverage(daughters, new Vector3(3.04f, 1.42f, 0.548f));
            AssertBeamCoverage(daughters, new Vector3(3.48f, 1.46f, 0.548f));

            // Desk lamp tucked under hood with ON/OFF versions
            Assert.AreEqual(LightType.Spot, deskLight.type);
            Assert.AreNotEqual(LightShadows.None, deskLight.shadows);
            Transform deskOn = deskLight.transform.parent.Find("Estado_Ligado_Luminaria");
            Transform deskOff = deskLight.transform.parent.Find("Estado_Desligado_Luminaria");
            Assert.IsNotNull(deskOn, "Mesa_Escritorio missing Estado_Ligado_Luminaria.");
            Assert.IsNotNull(deskOff, "Mesa_Escritorio missing Estado_Desligado_Luminaria.");
            Transform deskGlass = deskOn.Find("Luminaria_Vidro_Verde");
            Assert.IsNotNull(deskGlass);
            Assert.LessOrEqual(Vector3.Distance(deskLight.transform.position, deskGlass.position), 0.05f,
                "Luz_Mesa_Escritorio_Circuito must be tucked under banker diffuser.");

            // Secondary lights inside physical bulbs/shades
            for (int i = 0; i < secondaryLights.Length; i++)
            {
                Light sec = secondaryLights[i];
                Assert.IsNotNull(sec);
                Assert.AreNotEqual(LightShadows.None, sec.shadows, $"{sec.name} must cast shadows.");
                Assert.IsNotNull(sec.cookie, sec.name);
                if (sec.type == LightType.Point)
                {
                    var shade = sec.cookie as Cubemap;
                    Assert.IsNotNull(shade, sec.name);
                    int mid = shade.width / 2;
                    Vector2 flux = sec.name.Contains("Abajur") ? AtmosphericParticlesController.BedsideTransmission
                        : AtmosphericParticlesController.FloorTransmission;
                    Assert.AreEqual(flux.x, shade.GetPixel(CubemapFace.NegativeY, mid, mid).r, 0.005f, sec.name);
                    Assert.AreEqual(flux.y, shade.GetPixel(CubemapFace.PositiveY, mid, mid).r, 0.005f, sec.name);
                    Assert.Less(shade.GetPixel(CubemapFace.PositiveX, mid, mid).r, Mathf.Min(flux.x, flux.y), sec.name);
                }
                string sn = sec.name.ToLowerInvariant();
                Transform onState = sec.transform.parent.Find("Estado_Ligado");
                Transform offState = sec.transform.parent.Find("Estado_Desligado");
                Assert.IsNotNull(onState, $"{sec.transform.parent.name} missing Estado_Ligado.");
                Assert.IsNotNull(offState, $"{sec.transform.parent.name} missing Estado_Desligado.");

                if (sn.Contains("abajur_margaret"))
                {
                    Assert.AreEqual(LightType.Point, sec.type, "Abajur_Margaret must radiate omni light inside open shade.");
                    Transform bulb = onState.Find("Bulbo_Abajur_Aceso");
                    Assert.LessOrEqual(Vector3.Distance(sec.transform.position, bulb.position), 0.02f);
                }
                else if (sn.Contains("luminaria_coluna_sala"))
                {
                    Assert.AreEqual(LightType.Point, sec.type, "Luminaria_Coluna_Sala must radiate omni light centered in shade.");
                    Transform bulb = onState.Find("Bulbo_Coluna_Aceso");
                    Assert.LessOrEqual(Vector3.Distance(sec.transform.position, bulb.position), 0.02f);
                }
                else if (sn.Contains("arandela_banheiro"))
                {
                    Assert.AreEqual(LightType.Spot, sec.type);
                    Transform tube = onState.Find("Tubo_Arandela_Aceso");
                    Assert.LessOrEqual(Vector3.Distance(sec.transform.position, tube.position), 0.03f);
                }

                Color.RGBToHSV(sec.color, out _, out float sat, out _);
                Assert.LessOrEqual(sat, 0.45f, $"{sec.name} saturation {sat:F2} too high.");
            }

            TVController tv = Object.FindAnyObjectByType<TVController>();
            Assert.IsNotNull(tv);
            Light tvLight = tv.TvGlowLightRef;
            Assert.IsNotNull(tvLight);
            Assert.AreEqual(LightType.Spot, tvLight.type);
            Assert.AreNotEqual(LightShadows.None, tvLight.shadows);

            for (int i = 0; i < fillLights.Length; i++)
            {
                Light fill = fillLights[i];
                Assert.IsNotNull(fill);
                Assert.AreEqual(LightType.Spot, fill.type, $"Architectural fill {fill.name} must be an inward-aimed Spot.");
                Assert.AreNotEqual(LightShadows.None, fill.shadows, $"Architectural fill {fill.name} must cast shadows so archway walls and furniture occlude spill.");
                Assert.LessOrEqual(fill.spotAngle, 76f, $"Architectural fill {fill.name} cone too wide for archway aperture.");
                Color.RGBToHSV(fill.color, out _, out float sat, out _);
                Assert.LessOrEqual(sat, 0.35f);
            }
        }


        [Test, Category("ReadOnly")]
        public void InternalBoxProjectedReflectionProbesConfigured()
        {
            DayManager dm = Object.FindAnyObjectByType<DayManager>();
            Assert.IsNotNull(dm);
            InteriorLightingController lighting = dm.GetComponent<InteriorLightingController>();
            Assert.IsNotNull(lighting, "InteriorLightingController missing on GameManager.");

            ReflectionProbe[] probes = lighting.InteriorReflectionProbes;
            Assert.IsNotNull(probes);
            Assert.AreEqual(8, probes.Length, "Expected 8 box-projected internal room ReflectionProbes.");

            for (int i = 0; i < probes.Length; i++)
            {
                ReflectionProbe p = probes[i];
                Assert.IsNotNull(p);
                Assert.IsTrue(p.boxProjection, $"{p.name} must enable boxProjection.");
                Assert.AreEqual(ReflectionProbeClearFlags.SolidColor, p.clearFlags, $"{p.name} must clear with dark SolidColor, never Skybox.");
                Assert.AreEqual(ReflectionProbeMode.Realtime, p.mode, $"{p.name} should update dynamically across day/circuit state.");
                Assert.Greater(p.size.x, 1.0f);
                Assert.Greater(p.size.y, 2.0f);
                Assert.Greater(p.size.z, 1.0f);
                Assert.AreEqual(0, p.cullingMask & ~AtmosphericParticlesController.ReflectionMask, p.name);
                Assert.Greater(p.blendDistance, 0f, p.name);
            }

            // URP's box weight is the nearest distance to a face divided by the blend distance.
            float Weight(string id, Vector3 point)
            {
                ReflectionProbe p = Array.Find(probes, item => item.name == "Probe_" + id);
                Assert.IsNotNull(p, id);
                Vector3 offset = p.transform.InverseTransformPoint(point) - p.center;
                Vector3 inset = p.size * 0.5f - new Vector3(Mathf.Abs(offset.x), Mathf.Abs(offset.y), Mathf.Abs(offset.z));
                return Mathf.Clamp01(Mathf.Min(inset.x, inset.y, inset.z) / p.blendDistance);
            }
            for (int i = -12; i <= 12; i++)
            {
                Vector3 kitchenArch = new Vector3(-2.86f + i * 0.01f, 0f, -2.66f);
                Vector3 hallArch = new Vector3(-0.7f, 0f, 0.46f + i * 0.01f);
                Vector3 bend = new Vector3(1.78f, 0f, 1.98f + i * 0.01f);
                Assert.GreaterOrEqual(Weight("Cozinha", kitchenArch) + Weight("Sala", kitchenArch), 0.99f);
                Assert.GreaterOrEqual(Weight("Sala", hallArch) + Weight("Corredor_Principal", hallArch), 0.99f);
                Assert.GreaterOrEqual(Weight("Corredor_Principal", bend) + Weight("Corredor_AlaNorte", bend), 0.99f);
            }
            Assert.AreEqual(0f, Weight("Corredor_AlaNorte", new Vector3(2.50f, 1.48f, 1.28f)));
        }


        [Test]
        public void AllDaysPreserveIndoorRulesAndBlackoutProgression()
        {
            DayManager dm = Object.FindAnyObjectByType<DayManager>();
            Assert.IsNotNull(dm);

            // Using internal test seams on DayManager.

            InteriorLightingController lighting = dm.GetComponent<InteriorLightingController>();
            Assert.IsNotNull(lighting, "InteriorLightingController missing on GameManager.");
            Light mainLight = lighting.HouseMainLight;
            Light[] roomLights = lighting.HouseInteriorLights;
            Light deskLight = lighting.Day3RestoredCircuitLight;
            Light[] secondaryLights = lighting.SecondaryMotivatedLights;
            Light[] fillLights = lighting.ArchitecturalFillLights;
            TVController tv = Object.FindAnyObjectByType<TVController>();
            Light tvLight = tv.TvGlowLightRef;

            try
            {
                InventoryState.ClearAll();

                // Day 1..4 atmospheric rules: zero exaggerated blue cast or heavy opaque fog
                foreach (GameDay day in new[] { GameDay.Day1, GameDay.Day2, GameDay.Day3, GameDay.Day4_Prelude })
                {
                    dm.ApplyAtmosphericLightingForDayForTests(day);
                    Assert.AreEqual(day == GameDay.Day4_Prelude ? 1f : 0f, Shader.GetGlobalFloat("_Canal420DawnFactor"), 0.001f,
                        $"_Canal420DawnFactor mismatch on {day}.");
                    if (day == GameDay.Day1 || day == GameDay.Day2)
                    {
                        Light spill = fillLights[0];
                        Assert.AreEqual(FindLight(roomLights, "luz_cozinha").color, spill.color);
                        Assert.AreEqual(day == GameDay.Day1 ? 0.15f : 0.11f, spill.intensity, 0.001f);

                        // Room 1 (Master Bedroom v50) chiaroscuro overhead vs Margaret bedside vigil at 50% brightness
                        Assert.AreEqual(day == GameDay.Day1 ? 1.34f * 0.64f : 0.90f * 0.56f,
                            FindLight(roomLights, "luz_quarto_cian").intensity, 0.001f,
                            $"Master bedroom overhead intensity mismatch on {day}.");
                        Assert.AreEqual(day == GameDay.Day1 ? 0.62f : 0.44f,
                            FindLight(secondaryLights, "luz_abajur_margaret").intensity, 0.001f,
                            $"Margaret bedside lamp intensity mismatch on {day}.");

                        // Room 3 (Corridor & East Wing v51) 3-pool chiaroscuro calibration at 50% brightness
                        Assert.AreEqual(day == GameDay.Day1 ? 1.34f * 0.68f : 0.90f * 0.60f,
                            FindLight(roomLights, "luz_corredor_oeste").intensity, 0.001f,
                            $"West corridor intensity mismatch on {day}.");
                        Assert.AreEqual(day == GameDay.Day1 ? 1.34f * 0.56f : 0.90f * 0.48f,
                            FindLight(roomLights, "luz_corredor_centro").intensity, 0.001f,
                            $"Center corridor intensity mismatch on {day}.");
                        Assert.AreEqual(day == GameDay.Day1 ? 0.48f : 0.36f,
                            FindLight(roomLights, "luz_corredor_leste").intensity, 0.001f,
                            $"East corridor intensity mismatch on {day}.");
                    }
                    if (day == GameDay.Day2)
                    {
                        Light ceiling = FindLight(roomLights, "luz_sala_estar");
                        var originalDay = dm.CurrentDay;
                        try
                        {
                            dm.SetCurrentDayForTests(day);
                            Assert.AreEqual(0.504f, ceiling.intensity, 0.001f);
                            dm.SetBroadcastCeilingDip(0.5f);
                            Assert.AreEqual(0.342f, ceiling.intensity, 0.001f);
                            dm.SetBroadcastCeilingDip(1f);
                            Assert.AreEqual(0.18f, ceiling.intensity, 0.001f);
                            Assert.AreEqual(0.11f, fillLights[0].intensity, 0.001f);
                        }
                        finally { dm.SetCurrentDayForTests(originalDay); }
                    }
                    Assert.IsNull(RenderSettings.skybox, $"Skybox must stay null on {day}.");
                    Assert.IsNull(RenderSettings.sun, $"No external sun on {day}.");
                    foreach (Light fixture in Object.FindObjectsByType<Light>(FindObjectsInactive.Include))
                    {
                        Color.RGBToHSV(fixture.color, out _, out float saturation, out _);
                        Assert.LessOrEqual(saturation, 0.45f, $"{fixture.name} exceeds the saturation budget on {day}.");
                    }
                    Assert.AreEqual(AmbientMode.Trilight, RenderSettings.ambientMode, $"Trilight ambient required on {day}.");
                    Assert.GreaterOrEqual(RenderSettings.ambientEquatorColor.maxColorComponent, 0.045f, $"Ambient too dark (black crush risk) on {day}.");
                    Assert.LessOrEqual(RenderSettings.ambientEquatorColor.b,
                        Mathf.Max(RenderSettings.ambientEquatorColor.r, RenderSettings.ambientEquatorColor.g) * 1.08f,
                        $"Ambient on {day} still has exaggerated blue bias.");
                    Assert.LessOrEqual(RenderSettings.fogDensity, 0.015f, $"Indoor fog too thick/opaque on {day}.");
                    Assert.LessOrEqual(RenderSettings.fogColor.b,
                        Mathf.Max(RenderSettings.fogColor.r, RenderSettings.fogColor.g) + 0.005f,
                        $"Fog on {day} still tinted blue.");
                    if (mainLight != null)
                    {
                        Assert.IsFalse(mainLight.enabled, $"houseMainLight must remain disabled on {day}.");
                        Assert.AreEqual(0f, mainLight.intensity, $"houseMainLight intensity must remain 0 on {day}.");
                    }
                }

                dm.ApplyMainMenuShowcaseLightingOverlayForTests(1f);
                Assert.IsFalse(fillLights[0].enabled, "The menu must not light the living room from the kitchen.");
                Assert.AreEqual(0f, fillLights[0].intensity);

                // Day 3 Total Blackout (Apagão Geral): ALL room & secondary lamps strictly OFF before breaker restore
                dm.ApplyAtmosphericLightingForDayForTests(GameDay.Day3);
                AssertFixtureVisualState(deskLight, expectedOn: false, onName: "Estado_Ligado_Luminaria", offName: "Estado_Desligado_Luminaria", "Desk lamp during Day 3 total blackout");
                AssertCeilingLampState(FindLight(roomLights, "luz_corredor_centro"), expectedOn: false, "Corridor center during Day 3 total blackout");
                AssertCeilingLampState(FindLight(roomLights, "luz_corredor_leste"), expectedOn: false, "Corridor east during Day 3 total blackout");
                AssertCeilingLampState(FindLight(roomLights, "luz_sala_estar"), expectedOn: false, "Living room during Day 3 total blackout");
                AssertCeilingLampState(FindLight(roomLights, "luz_escritorio"), expectedOn: false, "Office during Day 3 total blackout");
                AssertCeilingLampState(FindLight(roomLights, "luz_cozinha"), expectedOn: false, "Kitchen during Day 3 total blackout");
                AssertCeilingLampState(FindLight(roomLights, "luz_banheiro"), expectedOn: false, "Bathroom during Day 3 total blackout");
                AssertCeilingLampState(FindLight(roomLights, "luz_quarto_cian"), expectedOn: false, "Bedroom during Day 3 total blackout");
                AssertFixtureVisualState(FindLight(secondaryLights, "luz_luminaria_coluna_sala"), expectedOn: false, "Estado_Ligado", "Estado_Desligado", "Floor lamp during Day 3 total blackout");
                AssertFixtureVisualState(FindLight(secondaryLights, "luz_abajur_margaret"), expectedOn: false, "Estado_Ligado", "Estado_Desligado", "Margaret bedside lamp during Day 3 total blackout");
                AssertFixtureVisualState(FindLight(secondaryLights, "luz_arandela_banheiro"), expectedOn: false, "Estado_Ligado", "Estado_Desligado", "Bathroom sconce during Day 3 total blackout");
                Assert.IsFalse(FindLight(fillLights, "fill_spill_arcocozinha").enabled, "Kitchen doorway spill must stay OFF during Day 3 total blackout.");

                // Day 3 Breaker Restore: restored fixtures switch to Estado_Ligado & transmit light
                InventoryState.AddItem("energia_corredor_ativa");
                dm.SetDay3CircuitLightsStateForTests(true, 1f);
                AssertFixtureVisualState(deskLight, expectedOn: true, onName: "Estado_Ligado_Luminaria", offName: "Estado_Desligado_Luminaria", "Desk lamp after Day 3 breaker restore");
                AssertCeilingLampState(FindLight(roomLights, "luz_corredor_centro"), expectedOn: true, "Corridor center after Day 3 breaker restore");
                AssertCeilingLampState(FindLight(roomLights, "luz_escritorio"), expectedOn: true, "Office after Day 3 breaker restore");
                AssertCeilingLampState(FindLight(roomLights, "luz_cozinha"), expectedOn: true, "Kitchen after Day 3 breaker restore");
                AssertCeilingLampState(FindLight(roomLights, "luz_banheiro"), expectedOn: true, "Bathroom after Day 3 breaker restore");
                AssertFixtureVisualState(FindLight(secondaryLights, "luz_abajur_margaret"), expectedOn: true, "Estado_Ligado", "Estado_Desligado", "Abajur after Day 3 breaker restore");
                Assert.AreEqual(0.62f * 0.34f, FindLight(roomLights, "luz_quarto_cian").intensity, 0.001f, "Bedroom overhead intensity after Day 3 breaker restore.");
                Assert.AreEqual(0.68f, FindLight(secondaryLights, "luz_abajur_margaret").intensity, 0.001f, "Margaret bedside lamp intensity after Day 3 breaker restore.");
                Assert.AreEqual(0.48f, FindLight(roomLights, "luz_corredor_oeste").intensity, 0.001f, "West corridor intensity after Day 3 breaker restore.");
                Assert.AreEqual(0.56f, FindLight(roomLights, "luz_corredor_centro").intensity, 0.001f, "Center corridor intensity after Day 3 breaker restore.");
                Assert.AreEqual(0.46f, FindLight(roomLights, "luz_corredor_leste").intensity, 0.001f, "East corridor intensity after Day 3 breaker restore.");
                AssertFixtureVisualState(FindLight(secondaryLights, "luz_arandela_banheiro"), expectedOn: true, "Estado_Ligado", "Estado_Desligado", "Bathroom sconce after Day 3 breaker restore");
                Assert.IsTrue(FindLight(fillLights, "fill_spill_arcocozinha").enabled, "Kitchen spill must turn ON after Day 3 breaker restore.");
                Assert.AreEqual(FindLight(roomLights, "luz_cozinha").color, fillLights[0].color);
                Assert.AreEqual(0.10f, fillLights[0].intensity, 0.001f);

                // Day 3 Safe Unlocked Brownout: peripheral rooms dim into brownout but remain enabled & navigable (> 0.10f)
                dm.SetCurrentDayForTests(GameDay.Day3);
                dm.Day3SafeUnlockedForTests = true;
                dm.ApplyAtmosphericLightingForDayForTests(GameDay.Day3);
                AssertCeilingLampState(FindLight(roomLights, "luz_cozinha"), expectedOn: true, "Kitchen during Day 3 safe-unlocked brownout");
                AssertCeilingLampState(FindLight(roomLights, "luz_banheiro"), expectedOn: true, "Bathroom during Day 3 safe-unlocked brownout");
                AssertCeilingLampState(FindLight(roomLights, "luz_quarto_cian"), expectedOn: true, "Bedroom during Day 3 safe-unlocked brownout");
                AssertCeilingLampState(FindLight(roomLights, "luz_corredor_oeste"), expectedOn: true, "West corridor during Day 3 safe-unlocked brownout");
                AssertCeilingLampState(FindLight(roomLights, "luz_escritorio"), expectedOn: true, "Office during Day 3 safe-unlocked brownout");
                AssertFixtureVisualState(deskLight, expectedOn: true, onName: "Estado_Ligado_Luminaria", offName: "Estado_Desligado_Luminaria", "Desk lamp during Day 3 safe-unlocked brownout");
                AssertFixtureVisualState(FindLight(secondaryLights, "luz_abajur_margaret"), expectedOn: true, "Estado_Ligado", "Estado_Desligado", "Abajur during Day 3 safe-unlocked brownout");
                AssertFixtureVisualState(FindLight(secondaryLights, "luz_arandela_banheiro"), expectedOn: true, "Estado_Ligado", "Estado_Desligado", "Bathroom sconce during Day 3 safe-unlocked brownout");
                Assert.AreEqual(0.76f * 0.28f, FindLight(roomLights, "luz_cozinha").intensity, 0.001f, "Kitchen brownout exact multiplier at 50% brightness.");
                Assert.AreEqual(0.76f * 0.22f, FindLight(roomLights, "luz_banheiro").intensity, 0.001f, "Bathroom brownout exact multiplier at 50% brightness.");
                Assert.AreEqual(0.62f * 0.22f, FindLight(roomLights, "luz_quarto_cian").intensity, 0.001f, "Bedroom brownout exact multiplier at 50% brightness.");
                Assert.AreEqual(0.18f, FindLight(roomLights, "luz_corredor_oeste").intensity, 0.001f, "West corridor brownout exact multiplier at 50% brightness.");
                Assert.AreEqual(0.56f * 0.42f, FindLight(roomLights, "luz_corredor_centro").intensity, 0.001f, "Center corridor brownout exact multiplier at 50% brightness.");
                Assert.AreEqual(0.14f, FindLight(roomLights, "luz_escritorio").intensity, 0.001f, "Office brownout exact multiplier at 50% brightness.");
                Assert.AreEqual(0.42f, deskLight.intensity, 0.001f, "Office banker lamp brownout exact multiplier at 50% brightness.");
                Assert.AreEqual(0.26f, FindLight(secondaryLights, "luz_abajur_margaret").intensity, 0.001f, "Abajur brownout exact multiplier at 50% brightness.");
                Assert.AreEqual(0.24f, FindLight(secondaryLights, "luz_arandela_banheiro").intensity, 0.001f, "Bathroom sconce brownout exact multiplier at 50% brightness.");
                Assert.AreEqual(0.09f, FindLight(fillLights, "fill_spill_arcocozinha").intensity, 0.001f, "Kitchen spill brownout exact multiplier at 50% brightness.");

                // Adjusting user brightness while day3SafeUnlocked == true must preserve exact brownout ratios scaled by lampMult/ambMult
                dm.SetUserBrightnessNormalized(0.75f);
                float lampMult75 = Mathf.Lerp(1.0f, 1.70f, 0.5f);
                float ambMult75 = Mathf.Lerp(1.0f, 2.42f, 0.5f);
                Assert.AreEqual(0.76f * 0.28f * lampMult75, FindLight(roomLights, "luz_cozinha").intensity, 0.001f, "Kitchen brownout scaled at 75% brightness.");
                Assert.AreEqual(0.42f * lampMult75, deskLight.intensity, 0.001f, "Banker lamp brownout scaled at 75% brightness.");
                Assert.AreEqual(0.09f * ambMult75, FindLight(fillLights, "fill_spill_arcocozinha").intensity, 0.001f, "Kitchen spill brownout scaled at 75% brightness.");
                dm.SetUserBrightnessNormalized(0.50f);
                dm.Day3SafeUnlockedForTests = false;
                dm.SetCurrentDayForTests(GameDay.Day1);

                // Day 4 Daughters Room: only QuartoFilhas ON; all others strictly OFF
                dm.ApplyAtmosphericLightingForDayForTests(GameDay.Day4_Prelude);
                AssertCeilingLampState(FindLight(roomLights, "luz_quartofilhas"), expectedOn: true, "QuartoFilhas lamp in Day 4");
                AssertCeilingLampState(FindLight(roomLights, "luz_cozinha"), expectedOn: false, "Kitchen in Day 4");
                AssertFixtureVisualState(FindLight(secondaryLights, "luz_abajur_margaret"), expectedOn: false, "Estado_Ligado", "Estado_Desligado", "Abajur in Day 4");
                Assert.IsFalse(FindLight(fillLights, "fill_spill_arcocozinha").enabled, "Kitchen spill must turn off in Day 4.");

                // Jumpscare Total Blackout
                dm.SetJumpscareBlackoutLightingForTests();
                AssertCeilingLampState(FindLight(roomLights, "luz_cozinha"), expectedOn: false, "Kitchen during jumpscare blackout");
                AssertCeilingLampState(FindLight(roomLights, "luz_banheiro"), expectedOn: false, "Bathroom during jumpscare blackout");
                AssertFixtureVisualState(FindLight(secondaryLights, "luz_abajur_margaret"), expectedOn: false, "Estado_Ligado", "Estado_Desligado", "Abajur during jumpscare blackout");

                // Quality tiers: Low (false -> Hard) vs High (true -> Soft), NEVER LightShadows.None on primary lights
                dm.ApplyShadowQualityToInteriorLights(false);
                for (int i = 0; i < roomLights.Length; i++)
                    Assert.AreEqual(LightShadows.Hard, roomLights[i].shadows, $"{roomLights[i].name} must cast Hard shadows on Low quality.");
                Assert.AreEqual(LightShadows.Hard, fillLights[0].shadows, "Kitchen doorway spill must cast Hard shadows on Low quality.");
                Assert.AreEqual(LightShadows.Hard, tvLight.shadows, "TV light must cast Hard shadows on Low quality.");

                dm.ApplyShadowQualityToInteriorLights(true);
                for (int i = 0; i < roomLights.Length; i++)
                    Assert.AreEqual(LightShadows.Soft, roomLights[i].shadows, $"{roomLights[i].name} must cast Soft shadows on Medium..Ultra quality.");
                Assert.AreEqual(LightShadows.Soft, fillLights[0].shadows, "Kitchen doorway spill must cast Soft shadows on Medium..Ultra quality.");
                Assert.AreEqual(LightShadows.Soft, tvLight.shadows, "TV light must cast Soft shadows on Medium..Ultra quality.");
            }
            finally
            {
                dm.Day3SafeUnlockedForTests = false;
                InventoryState.ClearAll();
                dm.ApplyAtmosphericLightingForDayForTests(GameDay.Day1);
                dm.ApplyShadowQualityToInteriorLights(true);
            }
        }


        [Test, Category("ReadOnly")]
        public void SanityEffectsPreventsCrushedBlacksAndProfileIsValid()
        {
            SanityEffects sanity = Object.FindAnyObjectByType<SanityEffects>();
            Assert.IsNotNull(sanity);

            float bLift = sanity.BurnoutShadowLiftRef;
            float dLift = sanity.DepressantShadowLiftRef;
            float hLift = sanity.HallucinogenShadowLiftRef;
            float pLift = sanity.PreludeShadowLiftRef;

            Assert.GreaterOrEqual(bLift, 0.0008f);
            Assert.Greater(dLift, bLift);
            Assert.Greater(hLift, dLift);
            Assert.LessOrEqual(hLift, 0.005f, "Shadow lift must stay subtle (<= 0.005) so shadows never turn into opaque grey haze.");
            Assert.GreaterOrEqual(pLift, 0.0008f);

            Color bFilter = sanity.BurnoutColorFilterRef;
            Color dFilter = sanity.DepressantColorFilterRef;
            Color hFilter = sanity.HallucinogenColorFilterRef;
            Color pFilter = sanity.PreludeColorFilterRef;
            Assert.LessOrEqual(bFilter.b, Mathf.Max(bFilter.r, bFilter.g) + 0.015f, "Day 1 ColorFilter must not have exaggerated blue shift.");
            Assert.LessOrEqual(dFilter.b, Mathf.Max(dFilter.r, dFilter.g) + 0.015f, "Day 2 ColorFilter must not have exaggerated blue shift.");
            Assert.LessOrEqual(hFilter.b, Mathf.Max(hFilter.r, hFilter.g) + 0.015f, "Day 3 ColorFilter must not have exaggerated blue shift.");
            Assert.LessOrEqual(pFilter.b, Mathf.Max(pFilter.r, pFilter.g) + 0.015f, "Day 4 ColorFilter must not have exaggerated blue shift.");

            Assert.LessOrEqual(sanity.BurnoutContrastRef, 12f);
            Assert.LessOrEqual(sanity.HallucinogenContrastRef, 14f);
            Assert.GreaterOrEqual(sanity.HallucinogenExposureRef, -0.10f);

            Volume vol = sanity.GlobalVolumeRef;
            Assert.IsNotNull(vol);
            Assert.IsNotNull(vol.sharedProfile);
            foreach (VolumeComponent comp in vol.sharedProfile.components)
            {
                Assert.IsNotNull(comp, "VolumeProfile contains a null/unpersisted VolumeComponent sub-asset.");
            }
            Assert.IsTrue(vol.sharedProfile.TryGet<Tonemapping>(out _), "VolumeProfile missing Tonemapping.");
            Assert.IsTrue(vol.sharedProfile.TryGet<Bloom>(out Bloom bloomComp), "VolumeProfile missing Bloom.");
            Assert.GreaterOrEqual(bloomComp.threshold.value, 1.10f, "Bloom threshold must stay >= 1.10 so regular surfaces never fog/wash out.");
            Assert.IsTrue(bloomComp.highQualityFiltering.value);
            Assert.AreEqual(Color.white, bloomComp.tint.value);
            Assert.AreEqual(1.28f, bloomComp.threshold.value, 0.001f);
            Assert.IsTrue(vol.sharedProfile.TryGet<FilmGrain>(out FilmGrain grain));
            Assert.AreEqual(FilmGrainLookup.Medium3, grain.type.value);
            Assert.AreEqual(0.16f, grain.intensity.value, 0.001f);
            Assert.AreEqual(0.76f, grain.response.value, 0.001f);
            Assert.IsTrue(vol.sharedProfile.TryGet<ColorAdjustments>(out var grade), "VolumeProfile missing ColorAdjustments.");
            Assert.AreEqual(SanityEffects.ReferenceExposureEV + sanity.BurnoutExposureRef,
                grade.postExposure.value, 0.001f, "Day 1 preview and gameplay at 50% must match.");
            Assert.AreEqual(sanity.BurnoutContrastRef, grade.contrast.value, 0.001f);
            Assert.IsTrue(vol.sharedProfile.TryGet<LiftGammaGain>(out LiftGammaGain lggComp), "VolumeProfile missing LiftGammaGain.");
            Assert.LessOrEqual(lggComp.lift.value.z, lggComp.lift.value.x + 0.005f, "VolumeProfile LiftGammaGain.lift must not boost blue shadow haze.");
            Assert.LessOrEqual(Mathf.Abs(lggComp.gamma.value.w), 0.005f, "VolumeProfile LiftGammaGain.gamma.w must stay neutral (no milky wash).");
            Assert.IsTrue(vol.sharedProfile.TryGet<Vignette>(out _), "VolumeProfile missing Vignette.");

            Camera mainCam = Camera.main;
            Assert.IsNotNull(mainCam, "Main Camera missing.");
            UniversalAdditionalCameraData camData = mainCam.GetComponent<UniversalAdditionalCameraData>();
            Assert.IsNotNull(camData, "Main Camera missing UniversalAdditionalCameraData.");
            Assert.IsTrue(mainCam.allowHDR && camData.dithering, "Preserve dark gradations in the gameplay camera.");
            Assert.IsTrue(camData.renderPostProcessing, "Main Camera UniversalAdditionalCameraData.renderPostProcessing must be true so Day 1-4 SanityEffects render.");
        }


        [Test]
        public void SafeVisorLightOnlyLitWhenRevealedAndPowered()
        {
            SafeBoxPuzzle safe = Object.FindAnyObjectByType<SafeBoxPuzzle>(FindObjectsInactive.Include);
            Assert.IsNotNull(safe, "SafeBoxPuzzle not found.");

            Light visorLight = safe.DigitalVisorLightRef;
            Assert.IsNotNull(visorLight, "Safe visor light Luz_Visor_Cofre must be wired.");

            try
            {
                InventoryState.ClearAll();
                safe.ResetSafeState();
                Assert.IsFalse(visorLight.enabled, "Visor light must stay OFF before safe is revealed.");

                safe.SetRevealed(true);
                Assert.IsFalse(visorLight.enabled, "Visor light must stay OFF without circuit power.");

                InventoryState.AddItem("energia_corredor_ativa");
                safe.Refresh3DVisorGlowForTests();
                Assert.IsTrue(visorLight.enabled, "Visor light must turn ON when revealed and powered.");
                Assert.LessOrEqual(visorLight.range, 0.80f, "Visor light range must remain strictly localized to keypad.");
                Assert.AreEqual(LightType.Spot, visorLight.type);
                Assert.Less(visorLight.transform.position.x + visorLight.range, 2.68f, "Spill behind the safe reaches the daughters' room.");
                Transform firstKey = visorLight.transform.parent.Find("Tecla_Cofre_0_1");
                Assert.IsNotNull(firstKey);
                Assert.Less(Vector3.Angle(visorLight.transform.forward, firstKey.position - visorLight.transform.position),
                    visorLight.spotAngle * 0.5f, "Display must light the keypad.");
                safe.CutDisplayPower();
                safe.Refresh3DVisorGlowForTests();
                Assert.IsFalse(visorLight.enabled, "Late keypad updates must respect the trap blackout.");
                Assert.AreEqual(0f, visorLight.intensity);
            }
            finally
            {
                InventoryState.ClearAll();
                safe.ResetSafeState();
                safe.SetRevealed(false);
            }
        }


        [Test]
        public void BrightShadowsAndFullBrightnessSettingsWorkSelectively()
        {
            Assert.AreEqual(1.00f, GameSettingsUI.MaxBrightness, 0.0001f, "MaxBrightness must allow up to 100%.");

            DayManager dm = Object.FindAnyObjectByType<DayManager>();
            SanityEffects sanity = Object.FindAnyObjectByType<SanityEffects>();
            Assert.IsNotNull(dm, "DayManager missing.");
            Assert.IsNotNull(sanity, "SanityEffects missing.");
            InteriorLightingController lighting = dm.GetComponent<InteriorLightingController>();
            Assert.IsNotNull(lighting, "InteriorLightingController missing.");

            Light[] roomLights = lighting.HouseInteriorLights;
            Light livingLamp = FindLight(roomLights, "luz_sala_estar");
            Light kitchenLamp = FindLight(roomLights, "luz_cozinha");

            try
            {
                InventoryState.ClearAll();

                // 100% brightness reaches 1.0f without being capped at 0.80f
                dm.SetBrightShadowsEnabled(false);
                dm.SetUserBrightnessNormalized(1.00f);
                sanity.SetUserBrightnessNormalized(1.00f, applyImmediately: false);
                Assert.AreEqual(1.00f, lighting.UserBrightnessNormalizedRef, 0.001f);
                Assert.AreEqual(1.00f, sanity.UserBrightnessNormalizedRef, 0.001f);
                Assert.AreEqual(1.85f, sanity.UserExposureOffsetEVRef, 0.02f);

                // Reset to default 50% and test "Sombras claras" selectivity across Day 1 and Day 3 blackout
                dm.SetUserBrightnessNormalized(0.50f);
                dm.ApplyAtmosphericLightingForDayForTests(GameDay.Day1);
                float day1LampBefore = livingLamp.intensity;
                float day1KitchenBefore = kitchenLamp.intensity;
                float day1EqBefore = RenderSettings.ambientEquatorColor.grayscale;
                float day1GroundBefore = RenderSettings.ambientGroundColor.grayscale;

                dm.SetBrightShadowsEnabled(true);
                float day1LampAfter = livingLamp.intensity;
                float day1KitchenAfter = kitchenLamp.intensity;
                float day1EqAfter = RenderSettings.ambientEquatorColor.grayscale;
                float day1GroundAfter = RenderSettings.ambientGroundColor.grayscale;

                Assert.AreEqual(day1LampBefore, day1LampAfter, 0.0001f, "Sombras claras must NOT boost direct ceiling lamps on lit surfaces.");
                Assert.AreEqual(day1KitchenBefore, day1KitchenAfter, 0.0001f, "Sombras claras must NOT boost direct ceiling lamps.");
                Assert.Greater(day1EqAfter, day1EqBefore * 2.0f, "Sombras claras must lift unlit corner ambient bounce noticeably.");
                Assert.Greater(day1GroundAfter, day1GroundBefore * 2.5f, "Sombras claras must lift shadowed lower corners/crevices.");
                Assert.GreaterOrEqual(RenderSettings.reflectionIntensity, 0.45f, "Sombras claras must lift indirect specular corner definition.");
                Assert.LessOrEqual(RenderSettings.ambientEquatorColor.b,
                    Mathf.Max(RenderSettings.ambientEquatorColor.r, RenderSettings.ambientEquatorColor.g) * 1.08f,
                    "Sombras claras ambient must remain warm-neutral without blue tint.");

                // Day 3 blackout: dark corners still lift cleanly while keeping scene contrast
                dm.SetBrightShadowsEnabled(false);
                dm.ApplyAtmosphericLightingForDayForTests(GameDay.Day3);
                float day3EqBefore = RenderSettings.ambientEquatorColor.grayscale;
                dm.SetBrightShadowsEnabled(true);
                float day3EqAfter = RenderSettings.ambientEquatorColor.grayscale;
                Assert.Greater(day3EqAfter, day3EqBefore * 2.5f, "Sombras claras must keep Day 3 dark corners distinguishable.");

                sanity.SetBrightShadowsEnabled(true, applyImmediately: false);
                Assert.IsTrue(sanity.BrightShadowsEnabledRef);
            }
            finally
            {
                InventoryState.ClearAll();
                dm.SetBrightShadowsEnabled(false);
                dm.SetUserBrightnessNormalized(0.50f);
                sanity.SetBrightShadowsEnabled(false, applyImmediately: false);
                sanity.SetUserBrightnessNormalized(0.50f, applyImmediately: false);
                dm.ApplyAtmosphericLightingForDayForTests(GameDay.Day1);
            }
        }


        [Test, Category("B0_04")]
        public void B0_04_UrpSettingsAssetsCleanAndLayers30And31Named()
        {
            Assert.AreEqual("VolumetricFX", LayerMask.LayerToName(30));
            Assert.AreEqual("InventoryPreview3D", LayerMask.LayerToName(31));

            const string expectedDefaultProfileGuid = "ab09877e2e707104187f6f83e2f62510";
            const string expectedPcRendererGuid = "f288ae1f4751b564a96ac7587541f7a2";
            Assert.AreEqual(expectedDefaultProfileGuid,
                AssetDatabase.AssetPathToGUID(Canal420AssetPaths.DefaultVolumeProfileAssetPath));
            Assert.AreEqual(expectedPcRendererGuid,
                AssetDatabase.AssetPathToGUID(Canal420AssetPaths.PcRendererDataAssetPath));

            var defaultProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(Canal420AssetPaths.DefaultVolumeProfileAssetPath);
            Assert.IsNotNull(defaultProfile);
            Assert.AreEqual(19, defaultProfile.components.Count);
            foreach (VolumeComponent comp in defaultProfile.components)
                Assert.IsNotNull(comp);

            Object[] allDefaultProfileObjects = AssetDatabase.LoadAllAssetsAtPath(Canal420AssetPaths.DefaultVolumeProfileAssetPath);
            Assert.AreEqual(20, allDefaultProfileObjects.Length);
            foreach (Object subAsset in allDefaultProfileObjects)
                Assert.IsNotNull(subAsset, "DefaultVolumeProfile.asset must contain zero missing-script sub-assets.");

            var pcRenderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(Canal420AssetPaths.PcRendererDataAssetPath);
            Assert.IsNotNull(pcRenderer);
            Assert.AreEqual(RenderingMode.ForwardPlus, pcRenderer.renderingMode);
            Assert.IsTrue(pcRenderer.rendererFeatures.Count >= 1 && pcRenderer.rendererFeatures[0] != null);

            string settingsDir = Canal420AssetPaths.ResolveProjectPath(Canal420AssetPaths.SettingsFolder);
            string[] assetFiles = Directory.GetFiles(settingsDir, "*.asset", SearchOption.AllDirectories);
            Assert.GreaterOrEqual(assetFiles.Length, 8);

            var guidRegex = new Regex(@"guid:\s*([0-9a-f]{32})", RegexOptions.Compiled);
            foreach (string assetFile in assetFiles)
            {
                string yaml = File.ReadAllText(assetFile);
                Assert.IsFalse(yaml.Contains("m_Script: {fileID: 0}"),
                    $"Missing script entry found in '{assetFile}'.");

                foreach (Match m in guidRegex.Matches(yaml))
                {
                    string guid = m.Groups[1].Value;
                    if (guid.StartsWith("0000000000000000", StringComparison.Ordinal))
                        continue;

                    string resolvedPath = AssetDatabase.GUIDToAssetPath(guid);
                    Assert.IsFalse(string.IsNullOrEmpty(resolvedPath),
                        $"Broken external GUID '{guid}' in '{assetFile}'.");
                }
            }

            string globalSettingsYaml = File.ReadAllText(Path.Combine(settingsDir, "UniversalRenderPipelineGlobalSettings.asset"));
            StringAssert.Contains(expectedDefaultProfileGuid, globalSettingsYaml);
            string pcRpYaml = File.ReadAllText(Path.Combine(settingsDir, "PC_RPAsset.asset"));
            StringAssert.Contains(expectedPcRendererGuid, pcRpYaml);
        }


        [Test, Category("B2_01")]
        public void B2_01_InteriorLightingControllerRolesSerializedRefsAndDayManagerFacadeParity()
        {
            DayManager dm = Object.FindAnyObjectByType<DayManager>();
            Assert.IsNotNull(dm, "DayManager missing.");
            InteriorLightingController lighting = dm.GetComponent<InteriorLightingController>();
            Assert.IsNotNull(lighting, "InteriorLightingController missing on GameManager.");
            Assert.AreSame(lighting, dm.LightingControllerRef,
                "DayManager.lightingController must reference the InteriorLightingController on GameManager.");

            if (lighting.HouseMainLight != null)
            {
                Assert.IsFalse(lighting.HouseMainLight.enabled, "HouseMainLight must remain disabled.");
                Assert.AreEqual(0f, lighting.HouseMainLight.intensity, 0.0001f);
            }
            Assert.IsNotNull(lighting.HouseInteriorLights);
            Assert.AreEqual(9, lighting.HouseInteriorLights.Length);
            Assert.IsNotNull(lighting.Day3RestoredCircuitLight);
            Assert.IsNotNull(lighting.SecondaryMotivatedLights);
            Assert.AreEqual(3, lighting.SecondaryMotivatedLights.Length);
            Assert.IsNotNull(lighting.ArchitecturalFillLights);
            Assert.AreEqual(1, lighting.ArchitecturalFillLights.Length);
            Assert.IsNotNull(lighting.InteriorReflectionProbes);
            Assert.AreEqual(8, lighting.InteriorReflectionProbes.Length);

            lighting.CacheRoomLights();
            var expectedRoles = new HashSet<RoomLightRole>
            {
                RoomLightRole.Sala,
                RoomLightRole.Cozinha,
                RoomLightRole.Escritorio,
                RoomLightRole.Banheiro,
                RoomLightRole.QuartoCian,
                RoomLightRole.CorredorOeste,
                RoomLightRole.CorredorCentro,
                RoomLightRole.CorredorLeste,
                RoomLightRole.QuartoFilhas
            };
            var observedRoles = new HashSet<RoomLightRole>();
            for (int i = 0; i < lighting.HouseInteriorLights.Length; i++)
            {
                Light l = lighting.HouseInteriorLights[i];
                RoomLightRole role = lighting.GetRoomLightRole(l);
                Assert.AreNotEqual(RoomLightRole.Unknown, role, $"Room light '{l.name}' must resolve to a specific RoomLightRole.");
                observedRoles.Add(role);
            }
            Assert.AreEqual(expectedRoles.Count, observedRoles.Count, "All 9 room light roles must be cached uniquely.");
            Assert.AreEqual(9, lighting.RoomLightRoleCache.Count);
            Assert.IsNotNull(lighting.FindSecondaryLight(SecondaryLightRole.AbajurMargaret));
            Assert.IsNotNull(lighting.FindSecondaryLight(SecondaryLightRole.LuminariaColunaSala));
            Assert.IsNotNull(lighting.FindSecondaryLight(SecondaryLightRole.ArandelaBanheiro));

            // Facade parity + ARCH-009 / ARCH-001 LOC reduction guard
            Vector3 salaSample = new Vector3(-0.6f, 1.0f, -2.0f);
            Assert.AreEqual(InteriorLightingController.InteriorRoom(salaSample), DayManager.InteriorRoom(salaSample));
            Assert.AreEqual(InteriorLightingController.CeilingReturnMask(salaSample), DayManager.CeilingReturnMask(salaSample));
            Assert.AreEqual(InteriorLightingController.CeilingSourceMask(salaSample), DayManager.CeilingSourceMask(salaSample));
            Assert.AreEqual(InteriorLightingController.ComputeCeilingEmissionWeight(1.34f), DayManager.ComputeCeilingEmissionWeight(1.34f), 0.0001f);

            string dayMgrPath = Canal420AssetPaths.ResolveProjectPath(Canal420AssetPaths.ScriptsFolder + "/Core/DayManager.cs");
            string dayMgrSrc = File.ReadAllText(dayMgrPath);
            int lineCount = dayMgrSrc.Split('\n').Length;
            Assert.LessOrEqual(lineCount, 4960, $"DayManager.cs must shrink by >= 1,700 LOC from 6,659 (current ~{lineCount}).");
            StringAssert.DoesNotContain("GetLampIdentifier", dayMgrSrc, "GetLampIdentifier string allocation helper must not remain in DayManager.cs.");
        }

    }
}
