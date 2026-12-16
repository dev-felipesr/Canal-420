Shader "Canal420/RainyWindowGlass"
{
    Properties
    {
        _BaseColor("Glass Tint & Alpha", Color) = (0.76, 0.84, 0.88, 0.24)
        _FrostColor("Condensation Edge Color", Color) = (0.68, 0.74, 0.78, 1.0)
        _Smoothness("Glass Smoothness", Range(0.0, 1.0)) = 0.92
        _FrostEdgeWidth("Edge Condensation Width", Range(0.02, 0.45)) = 0.18
        _FrostStrength("Edge Condensation Strength", Range(0.0, 0.8)) = 0.38
        _RainTileScale("Rain Grid World Scale", Range(1.0, 16.0)) = 6.5
        _RainSpeed("Rain Drop Fall Speed", Range(0.1, 3.0)) = 0.85
        _RainNormalStrength("Rain Refraction/Normal Strength", Range(0.0, 2.0)) = 0.85
        _RainStreakAlpha("Rain Streak Specular Alpha", Range(0.0, 0.6)) = 0.22
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
        }
        LOD 200

        HLSLINCLUDE
            #define DECLARE_RAINY_GLASS_CBUFFER \
            CBUFFER_START(UnityPerMaterial) \
                half4 _BaseColor; \
                half4 _FrostColor; \
                half _Smoothness; \
                half _FrostEdgeWidth; \
                half _FrostStrength; \
                half _RainTileScale; \
                half _RainSpeed; \
                half _RainNormalStrength; \
                half _RainStreakAlpha; \
            CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags
            {
                "LightMode" = "UniversalForward"
            }

            // Physical premultiplied glass: diffuse transmittance scales by alpha while Fresnel
            // specular highlights and wet raindrop glints preserve full radiance.
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex RainyGlassVert
            #pragma fragment RainyGlassFrag

            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ EVALUATE_SH_MIXED EVALUATE_SH_VERTEX
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_ATLAS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _LIGHT_COOKIES
            #pragma multi_compile _ _LIGHT_LAYERS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #include_with_pragmas "Packages/com.unity.render-pipelines.core/ShaderLibrary/FoveatedRenderingKeywords.hlsl"
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #pragma multi_compile_instancing

            #define _SURFACE_TYPE_TRANSPARENT 1
            #define _ALPHAPREMULTIPLY_ON 1
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            DECLARE_RAINY_GLASS_CBUFFER

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3  normalWS   : TEXCOORD1;
                float2 paneUV     : TEXCOORD2;
                half   fogFactor  : TEXCOORD3;
                DECLARE_LIGHTMAP_OR_SH(staticLightmapUV, vertexSH, 4);
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            float Hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float ValueNoise2D(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float a = Hash21(i);
                float b = Hash21(i + float2(1.0, 0.0));
                float c = Hash21(i + float2(0.0, 1.0));
                float d = Hash21(i + float2(1.0, 1.0));
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            // Returns (height, trailMask) for a scrolling raindrop streak layer
            float2 RainStreakLayer(float2 uv, float timeVal)
            {
                float2 aspect = float2(1.0, 0.28);
                float2 gridUV = uv * aspect;
                gridUV.y += timeVal * 0.22;

                float2 id = floor(gridUV);
                float2 gv = frac(gridUV) - 0.5;

                float n = Hash21(id);
                float t = timeVal * (0.75 + n * 0.45) + n * 6.2831;

                // Meandering vertical streak path
                float w = (uv.y * 4.5 + n * 6.283);
                float x = (n - 0.5) * 0.55;
                float wave = sin(w);
                float wave2 = wave * wave;
                x += (0.4 - abs(x)) * sin(3.0 * w) * (wave2 * wave2 * wave2) * 0.42;

                float y = -sin(t + sin(t + sin(t) * 0.5)) * 0.40;
                y -= (gv.x - x) * (gv.x - x);

                float2 dropPos = (gv - float2(x, y)) / aspect;
                float drop = smoothstep(0.055, 0.012, length(dropPos));

                // Vertical fading wet wake behind the drop
                float2 trailPos = (gv - float2(x, timeVal * 0.22)) / aspect;
                trailPos.y = (frac(trailPos.y * 8.0) - 0.5) / 8.0;
                float trail = smoothstep(0.030, 0.008, length(trailPos));
                float trailMask = smoothstep(-0.05, 0.05, gv.y - y) * smoothstep(0.45, -0.05, gv.y - y);
                trail *= trailMask * 0.55;

                float wakeLine = smoothstep(0.022, 0.0, abs(gv.x - x)) * trailMask * 0.35;
                float heightVal = saturate(drop + trail + wakeLine);
                return float2(heightVal, saturate(drop * 0.9 + wakeLine * 0.6));
            }

            // Fine static/slow condensation micro-beads
            float MicroBeadLayer(float2 uv, float timeVal)
            {
                float2 g = uv * 2.4;
                float2 id = floor(g);
                float2 gv = frac(g) - 0.5;
                float n = Hash21(id + 17.3);
                float2 jitter = float2(Hash21(id + 3.1) - 0.5, Hash21(id + 9.7) - 0.5) * 0.45;
                float d = length(gv - jitter);
                float present = step(0.32, n);
                float r = lerp(0.06, 0.16, Hash21(id + 29.1));
                float pulse = 0.85 + 0.15 * sin(timeVal * 0.4 + n * 6.28);
                return smoothstep(r, r * 0.25, d) * present * pulse;
            }

            Varyings RainyGlassVert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                VertexPositionInputs vpi = GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs vni = GetVertexNormalInputs(input.normalOS);

                output.positionCS = vpi.positionCS;
                output.positionWS = vpi.positionWS;
                output.normalWS = half3(vni.normalWS);

                // Orientation-invariant pane UV [0..1]^2 across both X-facing and Z-facing Cube panes
                float uAxis = abs(input.normalOS.x) > 0.5 ? input.positionOS.z : input.positionOS.x;
                output.paneUV = float2(uAxis, input.positionOS.y) + 0.5;

                output.fogFactor = ComputeFogFactor(vpi.positionCS.z);
                OUTPUT_SH(vni.normalWS, output.vertexSH);
                return output;
            }

            half4 RainyGlassFrag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                half3 baseNormalWS = NormalizeNormalPerPixel(input.normalWS);
                float3 tangentWS = abs(baseNormalWS.x) > 0.5h ? float3(0.0, 0.0, 1.0) : float3(1.0, 0.0, 0.0);
                float3 bitangentWS = float3(0.0, 1.0, 0.0);

                float2 rainCoord = float2(
                    abs(baseNormalWS.x) > 0.5h ? input.positionWS.z : input.positionWS.x,
                    input.positionWS.y) * (float)_RainTileScale;

                float t = _Time.y * (float)_RainSpeed;

                float2 layerA0 = RainStreakLayer(rainCoord, t);
                float2 layerB0 = RainStreakLayer(rainCoord * 1.45 + float2(7.3, 2.1), t * 0.72 + 11.4);
                float bead0 = MicroBeadLayer(rainCoord * 2.2, t) * 0.45;
                float h0 = layerA0.x * 0.75 + layerB0.x * 0.50 + bead0;

                // Solve the screen-to-pane Jacobian once, instead of sampling all drops three times.
                float2 dx = ddx(rainCoord), dy = ddy(rainCoord);
                float det = dx.x * dy.y - dx.y * dy.x;
                float2 dh = float2(ddx(h0), ddy(h0));
                float inv = sign(det) / max(abs(det), 1e-8);
                float2 slope = float2(dh.x * dy.y - dh.y * dx.y, dh.y * dx.x - dh.x * dy.x) * inv;
                float fade = 1.0 - smoothstep(0.0003, 0.0036, max(dot(dx, dx), dot(dy, dy)));
                slope = clamp(slope, -32.0, 32.0) * fade;
                half3 perturbedNormalWS = normalize(baseNormalWS - (half3)(tangentWS * slope.x + bitangentWS * slope.y) * (_RainNormalStrength * 0.35h));
                half dropMask = saturate((half)(layerA0.y + layerB0.y * 0.65 + bead0 * 0.4));

                // Edge condensation frost
                float edgeDist = max(abs(input.paneUV.x - 0.5), abs(input.paneUV.y - 0.5)) * 2.0;
                float frostNoise = ValueNoise2D(rainCoord * 1.6) * 0.55 + ValueNoise2D(rainCoord * 4.2) * 0.45;
                half frost = smoothstep(1.0h - _FrostEdgeWidth, 1.0h, (half)edgeDist + (half)((frostNoise - 0.5) * 0.14));
                frost *= saturate((half)(0.75 + 0.35 * frostNoise));

                half3 viewDirWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
                half fresnel = pow(1.0h - saturate(dot(perturbedNormalWS, viewDirWS)), 3.2h);

                InputData inputData = (InputData)0;
                inputData.positionWS = input.positionWS;
                inputData.normalWS = perturbedNormalWS;
                inputData.viewDirectionWS = viewDirWS;
                inputData.fogCoord = InitializeInputDataFog(float4(input.positionWS, 1.0), input.fogFactor);
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                inputData.bakedGI = SAMPLE_GI(input.staticLightmapUV, input.vertexSH, perturbedNormalWS);

                SurfaceData surfaceData = (SurfaceData)0;
                surfaceData.albedo = lerp(_BaseColor.rgb, _FrostColor.rgb, frost * 0.75h);
                surfaceData.metallic = 0.04h;
                surfaceData.specular = half3(0.35h, 0.35h, 0.35h);
                surfaceData.smoothness = lerp(_Smoothness, 0.38h, frost * 0.85h);
                surfaceData.normalTS = half3(0.0h, 0.0h, 1.0h);
                surfaceData.occlusion = 1.0h;
                surfaceData.alpha = saturate(_BaseColor.a + frost * _FrostStrength + dropMask * _RainStreakAlpha + fresnel * 0.28h);

                half4 color = UniversalFragmentPBR(inputData, surfaceData);
                color.rgb = MixFogColor(color.rgb, half3(unity_FogColor.rgb) * color.a, inputData.fogCoord);
                return color;
            }
            ENDHLSL
        }
    }

    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
