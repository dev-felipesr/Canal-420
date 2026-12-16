Shader "Canal420/VolumetricLightCone"
{
    Properties
    {
        _Color("Linear scattered radiance", Vector) = (0.035, 0.026, 0.017, 1)
        _Profile("Aperture, halo, double opening, flashlight", Vector) = (0.14, 0.3, 0, 0)
        _Fixture("Lower and upper flux, support height, opal dome", Vector) = (1, 1, -1, 0)
        _ScatterParams("Mie g, dust turbulence, near fade m, axial power", Vector) = (0.38, 0.16, 0.28, 1.45)
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent-10" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "VolumetricCone"
            Tags { "LightMode"="UniversalForward" }
            // Only the exit face. The eye can be inside the volume. The opaque
            // depth below clips the integral, including when the exit is hidden.
            Cull Front
            ZTest Always
            ZWrite Off
            Blend One One
            ColorMask RGB

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex ConeVert
            #pragma fragment ConeFrag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float4 _Profile;
                float4 _ScatterParams;
                float4 _Fixture;
            CBUFFER_END

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 exitOS : TEXCOORD0;
                float3 eyeOS : TEXCOORD1;
                float3 rayWS : TEXCOORD2;
                float eyeDepth : TEXCOORD3;
                half3 axisWS : TEXCOORD4;
            };

            float3 BeamSpace(float3 p) { return p * float3(2,2,1) + float3(0,0,0.5); }

            Varyings ConeVert(float4 positionOS : POSITION)
            {
                Varyings o;
                VertexPositionInputs pos = GetVertexPositionInputs(positionOS.xyz);
                o.positionCS = pos.positionCS;
                o.exitOS = BeamSpace(positionOS.xyz);
                o.eyeOS = BeamSpace(TransformWorldToObject(GetCameraPositionWS()));
                o.rayWS = pos.positionWS - GetCameraPositionWS();
                o.eyeDepth = -pos.positionVS.z;
                o.axisWS = TransformObjectToWorldDir(float3(0,0,1));
                return o;
            }

            // Exact integral of (1-r^2)^2 over the visible chord of an ellipsoid.
            // Smooth finite support gives soft shafts without a march, shell
            // silhouette, screen noise, or a singularity looking along the axis.
            float Primitive(float t)
            {
                float t2 = t * t;
                return t * (1.0 + t2 * (-0.66666667 + t2 * 0.2));
            }

            float Chord(float3 origin, float3 ray, float endT, float z, float radius, float halfLength, out float midT)
            {
                float3 scale = rcp(float3(radius, radius, halfLength));
                float3 p = (origin - float3(0, 0, z)) * scale;
                float3 v = ray * scale;
                float invSpeed = rsqrt(max(dot(v, v), 1e-9));
                float3 axis = v * invSpeed;
                float closest = -dot(p, axis);
                float3 perp = p + axis * closest;
                float h2 = saturate(1.0 - dot(perp, perp));
                float invH = rsqrt(max(h2, 1e-9));
                float h = h2 * invH;
                float nearU = clamp(-closest * invH, -1.0, 1.0);
                float farU = clamp((endT / invSpeed - closest) * invH, -1.0, 1.0);
                float midS = closest + 0.5 * (nearU + farU) * h;
                midT = clamp(midS * invSpeed, 0.0, endT);
                return h2 * h2 * h * invSpeed * (Primitive(farU) - Primitive(nearU));
            }

            // Integrate a continuous widening beam. With radius R linear in z,
            // projecting xy/R maps the ray to a line whose differential already
            // includes 1/R^2 attenuation. Clip to the disc, then integrate its
            // quartic radial falloff exactly. Only axial fades use the midpoint.
            float Shaft(float3 origin, float3 ray, float endT, float aperture, float axialPower, out float midT)
            {
                midT = 0.5 * endT;
                float invZ = rcp(abs(ray.z) < 1e-6 ? 1e-6 : ray.z);
                float2 caps = (float2(0, 1) - origin.z) * invZ;
                float start = max(0.0, min(caps.x, caps.y));
                float stop = min(endT, max(caps.x, caps.y));
                if (start >= stop) return 0.0;

                float3 a = origin + start * ray;
                float3 b = origin + stop * ray;
                float2 radii = lerp(aperture, 1.0, saturate(float2(a.z, b.z)));
                float2 u = a.xy / radii.x;
                float2 stepUV = b.xy / radii.y - u;
                float invLen2 = rcp(max(dot(stepUV, stepUV), 1e-10));
                float t = -dot(u, stepUV) * invLen2;
                float2 nearest = u + stepUV * t;
                float span = sqrt(saturate(1.0 - dot(nearest, nearest)) * invLen2);
                float2 interval = saturate(t + float2(-span, span));
                float mid = 0.5 * (interval.x + interval.y);
                float width = interval.y - interval.x;
                if (width <= 1e-5) return 0.0;

                float2 centre = u + stepUV * mid;
                float2 delta = stepUV * (0.5 * width);
                float c = 1.0 - dot(centre, centre);
                float d = 2.0 * dot(centre, delta);
                float e = dot(delta, delta);
                float integral = c*c + (d*d - 2.0*c*e) / 3.0 + e*e / 5.0;
                float zFrac = mid * radii.x / max(lerp(radii.y, radii.x, mid), 1e-5);
                float z = lerp(a.z, b.z, zFrac);
                midT = lerp(start, stop, zFrac);
                float endFade = pow(saturate(1.0 - smoothstep(0.30, 1.0, z)), max(0.75, axialPower));
                float originFade = smoothstep(0.0, 0.042, z);
                return integral * width * (stop - start) * endFade * originFade
                    * (0.10 / (radii.x * radii.y));
            }

            // Henyey-Greenstein Mie phase (unit spherical average) for indoor dust Tyndall response.
            float MiePhase(float mu, float g)
            {
                float g2 = g * g;
                float denom = max(1.0 + g2 - 2.0 * g * mu, 0.10);
                return (1.0 - g2) / (denom * sqrt(denom));
            }

            // Low-frequency drifting 3D dust density field so shafts breathe like suspended air, not solid geometry.
            float DustDrift3D(float3 worldPos)
            {
                float t = _Time.y * 0.085;
                float3 p = worldPos * 2.35 + float3(t * 0.72, -t * 0.44, t * 0.53);
                float w1 = sin(p.x + cos(p.y * 1.31 + t * 0.55)) * cos(p.z * 1.17 - p.y * 0.73);
                float3 q = worldPos * 4.65 - float3(t * 0.38, t * 0.62, -t * 0.34);
                float w2 = sin(q.y + sin(q.x * 1.23 + q.z * 0.91));
                return saturate(0.5 + 0.34 * w1 + 0.16 * w2);
            }

            half4 ConeFrag(Varyings i) : SV_Target
            {
                float2 uv = GetNormalizedScreenSpaceUV(i.positionCS);
                float depth = LinearEyeDepth(SampleSceneDepth(uv), _ZBufferParams);
                float endT = saturate(depth / max(i.eyeDepth, 0.0001));
                float3 ray = i.exitOS - i.eyeOS;
                // Reject a foreground wall before evaluating any optical profiles.
                float3 invRay = rcp(max(abs(ray), 1e-6));
                float3 entry = (abs(i.eyeOS - float3(0,0,0.5)) - float3(1,1,0.5)) * invRay;
                float entryT = max(max(entry.x, entry.y), entry.z);
                if (entryT >= endT) return 0;

                // Scene depth clips the viewer's ray. Also clip the illuminated
                // medium against its supporting furniture, even from below.
                float startT = 0.0;
                if (_Fixture.z >= 0.0)
                {
                    float dy = i.rayWS.y;
                    float toPlane = _Fixture.z - GetCameraPositionWS().y;
                    if (dy < -1e-6) endT = min(endT, toPlane / dy);
                    else if (dy > 1e-6) startT = max(startT, toPlane / dy);
                    else if (toPlane > 0.0) return 0;
                    if (endT <= max(startT, entryT)) return 0;
                    i.eyeOS += ray * startT;
                    endT -= startT;
                }

                float aperture = _Profile.x;
                float haloGain = _Profile.y;
                float twin = _Profile.z;
                float handheld = _Profile.w;
                float mieG = clamp(_ScatterParams.x, 0.0, 0.68);
                float dustMod = saturate(_ScatterParams.y);
                float nearFadeDist = max(0.10, _ScatterParams.z);
                float axialPower = max(0.75, _ScatterParams.w);

                float metres = length(i.rayWS);
                float cosTheta = dot(normalize((float3)i.axisWS), i.rayWS / max(metres, 0.001));
                // Scattering angle cosine between light propagation (+axisWS) and photon-to-eye (-rayDirWS).
                float mu = -cosTheta;

                float haze = 0.0;
                float glow = 0.0;
                float midT = 0.5 * endT;
                float glowMidT = 0.5 * endT;
                if (_Fixture.w > 0.5)
                {
                    // A diffuse dome has no narrow shaft. Integrate its soft skirt
                    // below the glass, plus the near field of the 32 cm aperture.
                    haze = Chord(i.eyeOS, ray, endT, 0.41, 1.0, 0.41, midT);
                    haze *= 0.30 + 0.10 * min(MiePhase(mu, mieG), 2.4);
                    glow = Chord(i.eyeOS, ray, endT, 0.15, aperture * 1.95, 0.15, glowMidT);
                }
                else if (twin > 0.5)
                {
                    // Circular shade screens the waist; upper and lower openings feed the suspended air.
                    float lowMidT, highMidT;
                    float lowLobe = _Fixture.x * Chord(i.eyeOS, ray, endT, 0.275, 0.88, 0.235, lowMidT);
                    float highLobe = _Fixture.y * Chord(i.eyeOS, ray, endT, 0.735, 0.84, 0.230, highMidT);
                    haze = lowLobe + highLobe;
                    midT = (lowLobe * lowMidT + highLobe * highMidT) / max(haze, 1e-5);

                    // Subtle view-angle Tyndall response across both vertical escape cones.
                    float verticalMu = abs(cosTheta);
                    float twinPhase = 0.72 + 0.36 * MiePhase(verticalMu * 0.65, mieG * 0.85);
                    haze *= min(twinPhase, 1.55);

                    glow = Chord(i.eyeOS, ray, endT, 0.50, 0.58, aperture * 0.48, glowMidT);
                }
                else
                {
                    haze = Shaft(i.eyeOS, ray, endT, aperture, axialPower, midT);
                    if (handheld > 0.5)
                    {
                        // Looking along the torch means backscatter. Use the actual
                        // phase here so dust remains visible without a constant white veil.
                        haze *= min(MiePhase(mu, mieG), 2.2);
                        glow = 0.0;
                    }
                    else
                    {
                        // Fixed luminaire: forward Tyndall scatter peaks cleanly when looking toward the source;
                        // anchor the soft optical halo directly at the fixture exit rather than floating below it.
                        float hg = min(MiePhase(mu, mieG), 2.8);
                        haze *= 0.56 + 0.46 * hg;
                        float glowRadius = min(aperture * 1.30 + 0.08, 0.55);
                        glow = Chord(i.eyeOS, ray, endT, 0.032, glowRadius, 0.040, glowMidT);
                    }
                }

                // The proxy box also covers empty corners. Skip the drifting
                // density field and tint there, especially in the hallway.
                if (haze <= 0.0 && glow <= 0.0) return 0;
                midT += startT;
                glowMidT += startT;
                float3 camWS = GetCameraPositionWS();
                float3 midWS = camWS + i.rayWS * midT;
                float dust = 1.0 + (DustDrift3D(midWS) - 0.5) * (2.0 * dustMod);
                float nearFade = smoothstep(0.04, nearFadeDist, midT * metres);
                float glowNearFade = smoothstep(0.04, nearFadeDist * 0.85, glowMidT * metres);
                haze *= dust * nearFade;
                glow *= glowNearFade;

                // Preserve luminaire chromatic identity: cool lights keep cool optical halation;
                // warm tungsten picks up only a restrained amber air skirt.
                half maxC = max(_Color.r, max(_Color.g, _Color.b));
                half3 normC = _Color.rgb / max(maxC, 0.0001h);
                half warmth = saturate((normC.r - normC.b) * 1.65h);
                half3 haloTint = lerp(half3(0.95h, 0.98h, 1.00h), half3(1.00h, 0.89h, 0.77h), warmth);

                half3 gain = (half)(metres * haze) + haloTint * (half)(metres * glow * haloGain);
                return half4(_Color.rgb * gain, 0);
            }
            ENDHLSL
        }
    }
}
