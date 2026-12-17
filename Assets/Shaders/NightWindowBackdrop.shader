Shader "Canal420/NightWindowBackdrop"
{
    Properties
    {
        _SkyTopColor("Sky Top Color", Color) = (0.012, 0.016, 0.026, 1)
        _HorizonFogColor("Horizon Mist Color", Color) = (0.036, 0.042, 0.052, 1)
        _SodiumBokehColor("Sodium Bokeh Color", Color) = (0.55, 0.34, 0.14, 1)
        _SilhouetteColor("Distant Silhouette Color", Color) = (0.015, 0.017, 0.022, 1)
        _BokehIntensity("Bokeh Intensity", Range(0.0, 1.0)) = 0.42
        _MistDensity("Coastal Mist Density", Range(0.0, 1.0)) = 0.65
        _ParallaxStrength("Parallax Depth", Range(0.0, 0.25)) = 0.10
        _RainShimmer("Rain Mist Shimmer", Range(0.0, 1.0)) = 0.25
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "Queue" = "Geometry"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
            "DisableBatching" = "True"
        }
        LOD 150

        HLSLINCLUDE
            #define DECLARE_NIGHT_BACKDROP_CBUFFER \
            CBUFFER_START(UnityPerMaterial) \
                half4 _SkyTopColor; \
                half4 _HorizonFogColor; \
                half4 _SodiumBokehColor; \
                half4 _SilhouetteColor; \
                half _BokehIntensity; \
                half _MistDensity; \
                half _ParallaxStrength; \
                half _RainShimmer; \
            CBUFFER_END
            // Scene-wide controls driven by DayManager, never material overrides (preserves SRP Batcher).
            float _Canal420TrapBlackout;
            float _Canal420DawnFactor;
        ENDHLSL

        Pass
        {
            Name "UniversalForward"
            Tags
            {
                "LightMode" = "UniversalForward"
            }

            Blend One Zero
            ZWrite On
            Cull Back

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex NightBackdropVert
            #pragma fragment NightBackdropFrag

            #pragma multi_compile_instancing
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            DECLARE_NIGHT_BACKDROP_CBUFFER

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv         : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                half   fogFactor  : TEXCOORD2;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            half Hash11(float p)
            {
                p = frac(p * 0.1031);
                p *= p + 33.33;
                p *= p + p;
                return (half)frac(p);
            }

            Varyings NightBackdropVert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                VertexPositionInputs vpi = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = vpi.positionCS;
                output.positionWS = vpi.positionWS;
                output.uv = input.uv;
                output.fogFactor = ComputeFogFactor(vpi.positionCS.z);
                return output;
            }

            half4 NightBackdropFrag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                float3 viewDirWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
                float3 viewDirOS = normalize(TransformWorldToObjectDir(viewDirWS));
                float2 parallaxDir = viewDirOS.xy / max(0.35, abs(viewDirOS.z));

                float3 objOrigin = UNITY_MATRIX_M._m03_m13_m23;
                float seed = frac(sin(dot(objOrigin.xz, float2(12.9898, 78.233))) * 43758.5453);

                half dawn = saturate((half)_Canal420DawnFactor);
                half3 skyTop = lerp(_SkyTopColor.rgb, half3(0.13h, 0.175h, 0.23h), dawn);
                half3 horizonFog = lerp(_HorizonFogColor.rgb, half3(0.24h, 0.29h, 0.34h), dawn);
                half3 silhouetteCol = lerp(_SilhouetteColor.rgb, half3(0.065h, 0.078h, 0.095h), dawn);

                // Layer 0: Distant coastal overcast sky & horizon mist gradient
                float2 uvSky = input.uv - parallaxDir * (1.0 * (float)_ParallaxStrength);
                half skyGrad = saturate((half)((uvSky.y - 0.24) / 0.56));
                half3 col = lerp(horizonFog, skyTop, pow(skyGrad, 0.78h));

                // Subtle night/dawn cloud strata
                float cloudWave = sin(uvSky.x * 7.5 + seed * 6.283 + _Time.y * 0.03) * 0.5
                                + sin(uvSky.x * 16.0 - seed * 3.14 + _Time.y * 0.05) * 0.35;
                half cloudBand = smoothstep(0.32h, 0.85h, (half)uvSky.y) * (half)saturate(cloudWave * 0.5 + 0.5);
                col = lerp(col, horizonFog * 0.85h, cloudBand * 0.22h);

                // Layer 1: Distant Santos rooftops / port crane silhouette & drifting mist
                float2 uvMid = input.uv - parallaxDir * (0.65 * (float)_ParallaxStrength);
                float bIdx = floor(uvMid.x * 7.0 + seed * 13.0);
                float roofH = 0.20 + 0.14 * (float)Hash11(bIdx + seed * 19.0);
                float slopeRoof = (frac(uvMid.x * 7.0 + seed * 13.0) > 0.55) ? 0.025 : 0.0;
                half buildingMask = step((half)uvMid.y, (half)(roofH + slopeRoof));
                col = lerp(col, silhouetteCol, buildingMask * 0.88h);

                // Distant port crane / utility mast silhouette
                float craneX = frac(0.28 + seed * 0.44);
                float craneMast = step(abs(uvMid.x - craneX), 0.006) * step(0.18, uvMid.y) * step(uvMid.y, 0.54);
                float craneBoom = step(abs(uvMid.y - (0.50 + (uvMid.x - craneX) * 0.16)), 0.005)
                                * step(craneX - 0.08, uvMid.x) * step(uvMid.x, craneX + 0.14);
                col = lerp(col, silhouetteCol, saturate((half)(craneMast + craneBoom)) * 0.80h);

                // Drifting coastal mist band near the horizon
                float mistWave = 0.5 + 0.5 * sin(uvMid.x * 9.0 + _Time.y * 0.08 + seed * 6.283);
                half mistHeight = (half)(uvMid.y - 0.34) / 0.14h;
                half mistBand = exp(-mistHeight * mistHeight) * (half)(0.65 + 0.35 * mistWave);
                col = lerp(col, horizonFog * 1.15h, mistBand * _MistDensity * 0.55h);

                // Layer 2: Out-of-focus sodium-amber streetlight bokeh (extinguished at Day 4 dawn) + utility wire
                float2 uvNear = input.uv - parallaxDir * (0.35 * (float)_ParallaxStrength);
                half3 bokehAccum = half3(0.0h, 0.0h, 0.0h);

                [unroll]
                for (int i = 0; i < 4; i++)
                {
                    float fi = (float)i;
                    float bx = frac(0.14 + fi * 0.24 + seed * (0.37 + fi * 0.19));
                    float by = 0.27 + 0.15 * (float)Hash11(fi * 7.3 + seed * 31.0);
                    float radius = lerp(0.042, 0.072, (float)Hash11(fi * 11.7 + seed * 17.0));
                    // Two depths of street lamps behind the glass, with soft sodium halation.
                    float2 lens = (lerp(uvMid, uvNear, frac(fi * 0.61)) - float2(bx, by)) * float2(1.0, 1.15) / radius;
                    half r2 = (half)min(48.0, dot(lens, lens));
                    half disc = 1.0h - smoothstep(0.27h, 1.12h, r2);
                    half halo = exp2(-0.46h * r2) * 0.30h;
                    half shimmer = 1.0h + _RainShimmer * 0.14h * (half)sin(_Time.y * (2.1 + fi * 0.65) + fi * 1.9 + seed * 6.28);
                    half weight = (0.55h + 0.45h * Hash11(fi * 5.1 + seed * 23.0));
                    bokehAccum += _SodiumBokehColor.rgb * (disc * 0.72h + halo) * shimmer * weight;
                }

                // Subtle sodium glow keeps bokeh muted below neutral bloom threshold (1.18); off at dawn.
                col += bokehAccum * _BokehIntensity * (1.0h - dawn);

                // Faint sagging overhead power wire silhouette
                float wireY = 0.68 - 0.045 * sin(saturate(uvNear.x) * 3.14159);
                half wireMask = 1.0h - smoothstep(0.002h, 0.006h, (half)abs(uvNear.y - wireY));
                col = lerp(col, silhouetteCol, wireMask * 0.75h);

                // Clamped fog contribution keeps distant horizon readable even on Day 3
                half3 fogged = MixFog(col, input.fogFactor);
                col = lerp(col, fogged, 0.35h);

                return half4(col * (1.0h - _Canal420TrapBlackout), 1.0h);
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags
            {
                "LightMode" = "DepthOnly"
            }

            ZWrite On
            ColorMask R
            Cull Back

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex DepthVert
            #pragma fragment DepthFrag
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            DECLARE_NIGHT_BACKDROP_CBUFFER

            struct Attributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings DepthVert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                return output;
            }

            half DepthFrag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                return input.positionCS.z;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags
            {
                "LightMode" = "DepthNormals"
            }

            ZWrite On
            Cull Back

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex DepthNormalsVert
            #pragma fragment DepthNormalsFrag
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            DECLARE_NIGHT_BACKDROP_CBUFFER

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half3  normalWS   : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings DepthNormalsVert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                VertexNormalInputs normalInput = GetVertexNormalInputs(input.normalOS);
                output.normalWS = half3(normalInput.normalWS);
                return output;
            }

            void DepthNormalsFrag(
                Varyings input
                , out half4 outNormalWS : SV_Target0
            #ifdef _WRITE_RENDERING_LAYERS
                , out uint outRenderingLayers : SV_Target1
            #endif
            )
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                #if defined(_GBUFFER_NORMALS_OCT)
                    float3 normalWS = normalize(input.normalWS);
                    float2 octNormalWS = PackNormalOctQuadEncode(normalWS);
                    float2 remappedOctNormalWS = saturate(octNormalWS * 0.5 + 0.5);
                    half3 packedNormalWS = PackFloat2To888(remappedOctNormalWS);
                    outNormalWS = half4(packedNormalWS, 0.0);
                #else
                    outNormalWS = half4(NormalizeNormalPerPixel(input.normalWS), 0.0);
                #endif

                #ifdef _WRITE_RENDERING_LAYERS
                    outRenderingLayers = EncodeMeshRenderingLayer();
                #endif
            }
            ENDHLSL
        }
    }

    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
