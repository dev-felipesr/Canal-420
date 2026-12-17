Shader "Canal420/LowPolyDirtyLit"
{
    Properties
    {
        [MainColor] _BaseColor("Color", Color) = (1, 1, 1, 1)
        _Smoothness("Smoothness", Range(0.0, 1.0)) = 0.25
        _Metallic("Metallic", Range(0.0, 1.0)) = 0.0
        _SpecColor("Specular", Color) = (0.2, 0.2, 0.2, 1)
        [HDR] _EmissionColor("Emission Color", Color) = (0, 0, 0, 1)
        [HideInInspector] _DiffuserMode("Diffuser", Float) = 0
        [HideInInspector] _DiffuserCenter("Optical centre", Vector) = (0,0,0,0)
        [HideInInspector] _DiffuserScale("Inverse half size", Vector) = (0,0,0,0)
        _Cutoff("Alpha Cutoff", Range(0.0, 1.0)) = 0.5

        [ToggleOff] _SpecularHighlights("Specular Highlights", Float) = 1.0
        [ToggleOff] _EnvironmentReflections("Environment Reflections", Float) = 1.0
        [ToggleUI] _ReceiveShadows("Receive Shadows", Float) = 1.0
        _Cull("Cull", Float) = 2.0

        [Header(Canal 420 Procedural Grime and Low Poly)]
        _DampFloorHeight("Floor Damp Height (m)", Range(0.05, 1.0)) = 0.38
        _DampCeilingStart("Ceiling Grime Start (m)", Range(1.5, 2.74)) = 2.46
        _DampCeilingEnd("Ceiling Grime End (m)", Range(1.8, 3.0)) = 2.74
        _DampStrength("Damp and Grime Strength", Range(0.0, 1.0)) = 0.32
        _DampTint("Damp and Grime Tint", Color) = (0.34, 0.36, 0.30, 1)
        _MicroVarStrength("Spatial Grime Variation", Range(0.0, 0.5)) = 0.14
        _VertexAOStrength("Vertex Color AO Strength", Range(0.0, 1.0)) = 0.85
        _PenumbraSteps("Penumbra Quantization Steps", Range(4.0, 32.0)) = 12.0
        _PenumbraQuantBlend("Penumbra Quantization Blend", Range(0.0, 1.0)) = 0.16
        _DitherStrength("Screen Bayer Dither Strength", Range(0.0, 0.05)) = 0.004

        [Header(Canal 420 Retro PS1 Surface Texture)]
        _PrintTint("Faded ink transmission (linear RGB)", Vector) = (1, 1, 1, 0)
        [NoScaleOffset] _SurfaceTex("Retro Diffuse Surface Texture", 2D) = "gray" {}
        _SurfaceTexScale("Surface World Scale", Range(0.1, 4.0)) = 0.65
        _SurfaceTexStrength("Surface Texture Strength", Range(0.0, 0.35)) = 0.0
        _SurfaceBumpStrength("Surface Normal Perturbation", Range(0.0, 0.8)) = 0.0
        _SurfaceRoughnessVar("Surface Roughness Variation", Range(0.0, 0.8)) = 0.0
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "RenderPipeline" = "UniversalPipeline"
            "UniversalMaterialType" = "Lit"
            "IgnoreProjector" = "True"
        }
        LOD 300

        HLSLINCLUDE
            #define DECLARE_DIRTY_LIT_CBUFFER \
            CBUFFER_START(UnityPerMaterial) \
                float _Cull, _ReceiveShadows, _EnvironmentReflections, _SpecularHighlights; \
                half4 _BaseColor; \
                half4 _SpecColor; \
                half4 _EmissionColor; \
                float4 _DiffuserCenter, _DiffuserScale; \
                half _DiffuserMode; \
                half4 _PrintTint; \
                half4 _DampTint; \
                half _Smoothness; \
                half _Metallic; \
                half _Cutoff; \
                half _DampFloorHeight; \
                half _DampCeilingStart; \
                half _DampCeilingEnd; \
                half _DampStrength; \
                half _MicroVarStrength; \
                half _VertexAOStrength; \
                half _PenumbraSteps; \
                half _PenumbraQuantBlend; \
                half _DitherStrength; \
                half _SurfaceTexScale; \
                half _SurfaceTexStrength; \
                half _SurfaceBumpStrength; \
                half _SurfaceRoughnessVar; \
            CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags
            {
                "LightMode" = "UniversalForward"
            }

            Blend One Zero
            ZWrite On
            Cull[_Cull]

            HLSLPROGRAM
            #pragma target 3.5

            #pragma vertex DirtyLitPassVertex
            #pragma fragment DirtyLitPassFragment

            #pragma shader_feature_local _RECEIVE_SHADOWS_OFF
            #pragma shader_feature_local_fragment _EMISSION
            #pragma shader_feature_local_fragment _SPECULARHIGHLIGHTS_OFF
            #pragma shader_feature_local_fragment _ENVIRONMENTREFLECTIONS_OFF

            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ EVALUATE_SH_MIXED EVALUATE_SH_VERTEX
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_ATLAS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _SCREEN_SPACE_IRRADIANCE
            #pragma multi_compile_fragment _ _LIGHT_COOKIES
            #pragma multi_compile _ _LIGHT_LAYERS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #include_with_pragmas "Packages/com.unity.render-pipelines.core/ShaderLibrary/FoveatedRenderingKeywords.hlsl"
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"

            #pragma multi_compile _ LIGHTMAP_SHADOW_MIXING
            #pragma multi_compile _ SHADOWS_SHADOWMASK
            #pragma multi_compile _ DIRLIGHTMAP_COMBINED
            #pragma multi_compile _ LIGHTMAP_ON
            #pragma multi_compile_fragment _ LIGHTMAP_BICUBIC_SAMPLING
            #pragma multi_compile_fragment _ REFLECTION_PROBE_ROTATION
            #pragma multi_compile _ DYNAMICLIGHTMAP_ON
            #pragma multi_compile _ USE_LEGACY_LIGHTMAPS
            #pragma multi_compile _ LOD_FADE_CROSSFADE
            #pragma multi_compile_fragment _ DEBUG_DISPLAY
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/ProbeVolumeVariants.hlsl"

            #pragma multi_compile_instancing
            #pragma instancing_options renderinglayer
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"

            #if defined(LOD_FADE_CROSSFADE)
                #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/LODCrossFade.hlsl"
            #endif

            DECLARE_DIRTY_LIT_CBUFFER

            TEXTURE2D(_SurfaceTex);
            SAMPLER(sampler_SurfaceTex);

            struct Attributes
            {
                float4 positionOS         : POSITION;
                float3 normalOS           : NORMAL;
                half4  color              : COLOR;
                float2 staticLightmapUV   : TEXCOORD1;
                float2 dynamicLightmapUV  : TEXCOORD2;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float3 positionWS               : TEXCOORD0;
                half3  normalWS                 : TEXCOORD1;
                half4  color                    : COLOR;
            #ifdef _ADDITIONAL_LIGHTS_VERTEX
                half4  fogFactorAndVertexLight  : TEXCOORD2;
            #else
                half   fogFactor                : TEXCOORD2;
            #endif
            #if defined(REQUIRES_VERTEX_SHADOW_COORD_INTERPOLATOR)
                float4 shadowCoord              : TEXCOORD3;
            #endif
                DECLARE_LIGHTMAP_OR_SH(staticLightmapUV, vertexSH, 4);
            #ifdef DYNAMICLIGHTMAP_ON
                float2 dynamicLightmapUV        : TEXCOORD5;
            #endif
            #ifdef USE_APV_PROBE_OCCLUSION
                float4 probeOcclusion           : TEXCOORD6;
            #endif
                float4 positionCS               : SV_POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            half Hash31(float3 p)
            {
                p = frac(p * 0.1031);
                p += dot(p, p.yzx + 33.33);
                return (half)frac((p.x + p.y) * p.z);
            }

            half ValueNoise3D(float3 p)
            {
                float3 i = floor(p);
                float3 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);

                half n000 = Hash31(i + float3(0.0, 0.0, 0.0));
                half n100 = Hash31(i + float3(1.0, 0.0, 0.0));
                half n010 = Hash31(i + float3(0.0, 1.0, 0.0));
                half n110 = Hash31(i + float3(1.0, 1.0, 0.0));
                half n001 = Hash31(i + float3(0.0, 0.0, 1.0));
                half n101 = Hash31(i + float3(1.0, 0.0, 1.0));
                half n011 = Hash31(i + float3(0.0, 1.0, 1.0));
                half n111 = Hash31(i + float3(1.0, 1.0, 1.0));

                half nx00 = lerp(n000, n100, (half)f.x);
                half nx10 = lerp(n010, n110, (half)f.x);
                half nx01 = lerp(n001, n101, (half)f.x);
                half nx11 = lerp(n011, n111, (half)f.x);
                half nxy0 = lerp(nx00, nx10, (half)f.y);
                half nxy1 = lerp(nx01, nx11, (half)f.y);
                return lerp(nxy0, nxy1, (half)f.z);
            }

            half Bayer4x4(float2 screenPixelPos)
            {
                float2 pos = abs(screenPixelPos);
                float2 p = floor(pos - 4.0 * floor(pos * 0.25));
                float x1 = floor(p.x * 0.5);
                float y1 = floor(p.y * 0.5);
                float x0 = p.x - 2.0 * x1;
                float y0 = p.y - 2.0 * y1;
                float idx = (abs(x0 - y0) * 2.0 + y0) * 4.0 + (abs(x1 - y1) * 2.0 + y1);
                return (half)(idx * (1.0 / 16.0));
            }

            #if defined(_LIGHT_LAYERS)
            // DayManager supplies XZ rectangles and the masks for the nine plafons.
            // Default (bit 0) stays clear on returns. Bits 1..3 select a room.
            // Bit 4 identifies returns, bit 5 a direct source, bit 6 tile.
            float4 _CanalRoomBounds[8];
            float4 _CanalPortalBounds[4];
            float4 _CanalPortalMeta[4];
            float _CanalPortalCount;

            float RoomSignedInside(float4 room, float2 xz)
            {
                float2 edge = min(xz - room.xy, room.zw - xz);
                return min(edge.x, edge.y);
            }

            float PortalSignedInside(float4 boxXZ, float maxY, float3 posWS)
            {
                float2 edgeXZ = min(posWS.xz - boxXZ.xy, boxXZ.zw - posWS.xz);
                return min(min(edgeXZ.x, edgeXZ.y), maxY - posWS.y);
            }

            half3 OpalReturn(Light light, float3 positionWS, half3 normalWS, half occlusion)
            {
                uint cell = (light.layerMask >> 1u) & 7u;
                float d = RoomSignedInside(_CanalRoomBounds[cell], positionWS.xz);

                // Corridor main leg (4) and north/east arm (5) form one open L-hallway at Z=2.02.
                if (cell == 4u)
                {
                    d = max(d, RoomSignedInside(_CanalRoomBounds[5], positionWS.xz));
                }
                else if (cell == 5u)
                {
                    d = max(d, RoomSignedInside(_CanalRoomBounds[4], positionWS.xz));
                }

                // Bridge the 16cm reveal of the doorless archways via uploaded portal rects without leaking through solid walls.
                uint portalCount = (uint)min(_CanalPortalCount, 4.0);
                [loop] for (uint pi = 0u; pi < portalCount; pi++)
                {
                    float4 meta = _CanalPortalMeta[pi];
                    if (cell == (uint)meta.x || cell == (uint)meta.y)
                    {
                        d = max(d, PortalSignedInside(_CanalPortalBounds[pi], meta.z, positionWS));
                    }
                }

                // Smooth fade across bevels (-0.5cm..-5.5cm); neighboring room faces sit 16cm away (zero leak).
                half roomMask = (half)smoothstep(-0.055, -0.005, d);
                if (roomMask <= 0.0h || light.distanceAttenuation <= 0.0) return 0;

                // Finite opal diffuser: broad wrap near the ceiling/upper walls, tight cosine & stronger
                // AO grounding near the floor, and shielded undersides below 2.10m (under beds/tables/cabinets).
                float a = light.distanceAttenuation;
                half upperT = saturate(((half)positionWS.y - 1.05h) * 0.90h);
                half wrap = lerp(0.02h, 0.13h, upperT);
                half cosine = saturate((1.0h - wrap) * dot(normalWS, light.direction) + wrap);
                half ceilingVis = (positionWS.y > 2.10) ? 1.0h : saturate(1.0h + normalWS.y * 1.15h);
                half occ = lerp(occlusion * occlusion, occlusion, upperT);
                return light.color * (half)(a * rcp(1.0 + 0.30 * a)) * cosine * ceilingVis * occ * roomMask;
            }
            #endif

            half3 ShadeDirtyLitLight(
                BRDFData brdfData,
                Light light,
                half3 normalWS,
                half3 viewDirectionWS,
                half bayer01,
                bool specularHighlightsOff)
            {
                half NdotL = saturate(dot(normalWS, light.direction));
                // Finite aperture approximation. Regularise the inverse square term only
                // near the filament, before applying visibility (no bright pinpricks on varnish).
                float rawAtten = light.distanceAttenuation * light.shadowAttenuation
                    * rcp(1.0 + 0.032 * light.distanceAttenuation);
                float rawTerm = rawAtten * (float)NdotL;

                // Skip both quantization and the specular BRDF for occluded or back-facing lights.
                half3 direct = half3(0, 0, 0);
                [branch] if (rawTerm > 1e-5 && any(light.color))
                {
                    float effectiveTerm = rawTerm;
                    if (_PenumbraQuantBlend > 0.0h && rawTerm <= 1.0)
                    {
                        float steps = max(2.0, (float)_PenumbraSteps);
                        float curved = sqrt(saturate(rawTerm));
                        float dithered = saturate(curved + ((float)bayer01 - 0.5) * (0.65 / steps));
                        float stepped = floor(dithered * steps + 0.5) / steps;
                        float quant01 = stepped * stepped;
                        float edgeFade = smoothstep(0.5 / steps, 1.5 / steps, curved);
                        effectiveTerm = lerp(rawTerm, quant01, (float)_PenumbraQuantBlend * edgeFade);
                    }

                    half3 radiance = light.color * (half)effectiveTerm;
                    half3 brdf = brdfData.diffuse;
                    #ifndef _SPECULARHIGHLIGHTS_OFF
                    [branch]
                    if (!specularHighlightsOff)
                    {
                        brdf += brdfData.specular * DirectBRDFSpecular(brdfData, normalWS, light.direction, viewDirectionWS);
                    }
                    #endif
                    direct = brdf * radiance;
                }
                return direct;
            }

            void InitializeDirtyInputData(Varyings input, out InputData inputData)
            {
                inputData = (InputData)0;
                inputData.positionWS = input.positionWS;
                #if defined(DEBUG_DISPLAY)
                inputData.positionCS = input.positionCS;
                #endif
                inputData.normalWS = NormalizeNormalPerPixel(input.normalWS);
                inputData.viewDirectionWS = GetWorldSpaceNormalizeViewDir(input.positionWS);

                #if defined(REQUIRES_VERTEX_SHADOW_COORD_INTERPOLATOR)
                    inputData.shadowCoord = input.shadowCoord;
                #elif defined(MAIN_LIGHT_CALCULATE_SHADOWS)
                    inputData.shadowCoord = TransformWorldToShadowCoord(inputData.positionWS);
                #else
                    inputData.shadowCoord = float4(0, 0, 0, 0);
                #endif

                #ifdef _ADDITIONAL_LIGHTS_VERTEX
                    inputData.fogCoord = InitializeInputDataFog(float4(input.positionWS, 1.0), input.fogFactorAndVertexLight.x);
                    inputData.vertexLighting = input.fogFactorAndVertexLight.yzw;
                #else
                    inputData.fogCoord = InitializeInputDataFog(float4(input.positionWS, 1.0), input.fogFactor);
                #endif

                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);

                #if defined(DEBUG_DISPLAY)
                    #if defined(DYNAMICLIGHTMAP_ON)
                    inputData.dynamicLightmapUV = input.dynamicLightmapUV;
                    #endif
                    #if defined(LIGHTMAP_ON)
                    inputData.staticLightmapUV = input.staticLightmapUV;
                    #else
                    inputData.vertexSH = input.vertexSH;
                    #endif
                    #if defined(USE_APV_PROBE_OCCLUSION)
                    inputData.probeOcclusion = input.probeOcclusion;
                    #endif
                #endif
            }

            void InitializeDirtyBakedGI(Varyings input, inout InputData inputData)
            {
                #if defined(_SCREEN_SPACE_IRRADIANCE)
                inputData.bakedGI = SAMPLE_GI(_ScreenSpaceIrradiance, input.positionCS.xy);
                #elif defined(DYNAMICLIGHTMAP_ON)
                inputData.bakedGI = SAMPLE_GI(input.staticLightmapUV, input.dynamicLightmapUV, input.vertexSH, inputData.normalWS);
                inputData.shadowMask = SAMPLE_SHADOWMASK(input.staticLightmapUV);
                #elif !defined(LIGHTMAP_ON) && (defined(PROBE_VOLUMES_L1) || defined(PROBE_VOLUMES_L2))
                inputData.bakedGI = SAMPLE_GI(input.vertexSH,
                    GetAbsolutePositionWS(inputData.positionWS),
                    inputData.normalWS,
                    inputData.viewDirectionWS,
                    input.positionCS.xy,
                    input.probeOcclusion,
                    inputData.shadowMask);
                #else
                inputData.bakedGI = SAMPLE_GI(input.staticLightmapUV, input.vertexSH, inputData.normalWS);
                inputData.shadowMask = SAMPLE_SHADOWMASK(input.staticLightmapUV);
                #endif
            }

            Varyings DirtyLitPassVertex(Attributes input)
            {
                Varyings output = (Varyings)0;

                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                VertexPositionInputs vertexInput = GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs normalInput = GetVertexNormalInputs(input.normalOS);

                half3 vertexLight = VertexLighting(vertexInput.positionWS, normalInput.normalWS);
                half fogFactor = 0;
                #if !defined(_FOG_FRAGMENT)
                    fogFactor = ComputeFogFactor(vertexInput.positionCS.z);
                #endif

                output.positionWS = vertexInput.positionWS;
                output.normalWS = normalInput.normalWS;
                output.color = input.color;

                OUTPUT_LIGHTMAP_UV(input.staticLightmapUV, unity_LightmapST, output.staticLightmapUV);
                #ifdef DYNAMICLIGHTMAP_ON
                    output.dynamicLightmapUV = input.dynamicLightmapUV.xy * unity_DynamicLightmapST.xy + unity_DynamicLightmapST.zw;
                #endif
                OUTPUT_SH4(vertexInput.positionWS, output.normalWS.xyz, GetWorldSpaceNormalizeViewDir(vertexInput.positionWS), output.vertexSH, output.probeOcclusion);

                #ifdef _ADDITIONAL_LIGHTS_VERTEX
                    output.fogFactorAndVertexLight = half4(fogFactor, vertexLight);
                #else
                    output.fogFactor = fogFactor;
                #endif

                #if defined(REQUIRES_VERTEX_SHADOW_COORD_INTERPOLATOR)
                    output.shadowCoord = GetShadowCoord(vertexInput);
                #endif

                output.positionCS = vertexInput.positionCS;
                return output;
            }

            #ifdef _EMISSION
            // Internal bulbs are inside the mesh. Evaluating them again as punctual
            // lights on the outside produces a clipped disc, especially on thin cloth.
            half3 DiffuserRadiance(float3 positionWS, half3 normalWS)
            {
                half3 p = (half3)((positionWS - _DiffuserCenter.xyz) * _DiffuserScale.xyz);
                half3 view = GetWorldSpaceNormalizeViewDir(positionWS);
                half facing = saturate(abs(dot(normalize(normalWS), view)));
                half3 source = _EmissionColor.rgb;
                if (_DiffuserMode > 2.5h)
                    return source * (0.66h + 0.34h * facing);
                if (_DiffuserMode > 1.5h)
                {
                    // Green cased glass over a white glass lip; scale specular bounce by actual source luminance
                    // so dimmed/brownout states never retain an artificial emerald glow.
                    half lip = 1.0h - smoothstep(-1.0h, -0.18h, p.y);
                    half srcLum = saturate(max(source.r, max(source.g, source.b)) * 1.65h);
                    return source * (0.19h + 0.54h * lip + 0.17h * facing)
                        + half3(0.026h, 0.052h, 0.036h) * facing * facing * srcLum;
                }
                if (_DiffuserScale.y < 1.95 * _DiffuserScale.x)
                {
                    // Fabric drum. Resolve the warp and weft only while visible at
                    // this distance, otherwise the close weave aliases in motion.
                    float2 thread = float2(positionWS.x + positionWS.z, positionWS.y) * 1120.0;
                    float2 detail = saturate(1.0 - fwidth(thread) * 0.38);
                    half weave = 1.0h + 0.048h * (half)dot(sin(thread), detail);
                    half border = 1.0h - smoothstep(0.86h, 0.995h, abs(p.y));
                    half band = saturate(1.0h - (p.y + 0.06h) * (p.y + 0.06h));
                    half3 honey = lerp(half3(0.74h,0.44h,0.26h), half3(1.0h,0.88h,0.70h), band);
                    return source * honey * weave * (0.16h + 0.64h * band)
                        * (0.42h + 0.58h * border) * (0.64h + 0.36h * facing);
                }
                // Circular opal bowl or elongated medicine-cabinet tube: keep outer rim softly below bloom
                // threshold while concentrating the luminous core cleanly over the filament.
                half edge2 = _DiffuserScale.z > 2.0 * _DiffuserScale.x
                    ? p.x * p.x + 0.65h * p.y * p.y : dot(p.xz, p.xz);
                half centre = saturate(1.0h - edge2);
                half radialCore = 0.15h + 0.36h * centre + 0.57h * centre * centre;
                return source * radialCore * (0.52h + 0.48h * facing);
            }
            #endif

            void DirtyLitPassFragment(
                Varyings input
                , out half4 outColor : SV_Target0
            #ifdef _WRITE_RENDERING_LAYERS
                , out uint outRenderingLayers : SV_Target1
            #endif
            )
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                #ifdef LOD_FADE_CROSSFADE
                    LODFadeCrossFade(input.positionCS);
                #endif

                #ifdef _EMISSION
                if (_DiffuserMode > 0.5h)
                {
                    half3 radiance = DiffuserRadiance(input.positionWS, input.normalWS.xyz);
                    #ifdef _ADDITIONAL_LIGHTS_VERTEX
                        half fogCoord = InitializeInputDataFog(float4(input.positionWS, 1.0), input.fogFactorAndVertexLight.x);
                    #else
                        half fogCoord = InitializeInputDataFog(float4(input.positionWS, 1.0), input.fogFactor);
                    #endif
                    radiance = MixFog(radiance, fogCoord);
                    outColor = half4(radiance, 1.0h);
                    #ifdef _WRITE_RENDERING_LAYERS
                        outRenderingLayers = EncodeMeshRenderingLayer();
                    #endif
                    return;
                }
                #endif

                InputData inputData;
                InitializeDirtyInputData(input, inputData);

                // World-space damp & ceiling grime with organic low-frequency variation
                half nLow = ValueNoise3D(inputData.positionWS * 1.15);
                half grimeNoise = nLow;

                half wallMask = 1.0h - saturate(abs(inputData.normalWS.y) * 1.35h);
                half effFloorH = max(0.05h, _DampFloorHeight) * (0.68h + 0.64h * grimeNoise);
                half floorGrad = saturate(1.0h - (half)max(inputData.positionWS.y, 0.0) / effFloorH);
                floorGrad *= floorGrad;

                half ceilRange = max(0.05h, _DampCeilingEnd - _DampCeilingStart);
                half effCeilStart = _DampCeilingStart - (grimeNoise - 0.5h) * 0.14h;
                half ceilGrad = saturate(((half)inputData.positionWS.y - effCeilStart) / ceilRange);
                ceilGrad *= ceilGrad;

                half heightGrime = max(floorGrad, ceilGrad) * lerp(0.24h, 1.0h, wallMask);
                half dampMask = saturate(heightGrime * _DampStrength * (0.70h + 0.60h * grimeNoise));

                // Vertex Color AO: guard unbound COLOR attribute (Metal/D3D11/Vulkan may supply (0,0,0,1))
                half maxVCol = max(input.color.r, max(input.color.g, input.color.b));
                half vertexAO = (maxVCol < 0.01h) ? 1.0h : saturate(lerp(1.0h, input.color.r, _VertexAOStrength));

                half3 albedo = _BaseColor.rgb * (1.0h + (grimeNoise - 0.5h) * _MicroVarStrength);
                half surfSmoothDelta = 0.0h;
                [branch]
                if (_SurfaceTexStrength > 0.001h || _SurfaceBumpStrength > 0.001h || _SurfaceRoughnessVar > 0.001h)
                {
                    half3 triW = abs(inputData.normalWS);
                    triW = triW * triW;
                    triW = triW * triW;
                    triW /= max(dot(triW, half3(1.0h, 1.0h, 1.0h)), 0.0001h);

                    float3 pScaled = inputData.positionWS * (float)_SurfaceTexScale;
                    float2 uvX = pScaled.zy;
                    float2 uvY = pScaled.xz;
                    float2 uvZ = pScaled.xy;

                    // Most of the house is planar. Compute derivatives uniformly and skip
                    // projections contributing less than 0.1% without discontinuous mip LOD.
                    float3 dx = ddx(pScaled), dy = ddy(pScaled);
                    const half zeroSlope = 128.0h / 255.0h;
                    half4 sx = half4(0.5h, zeroSlope, zeroSlope, 1.0h), sy = sx, sz = sx;
                    [branch] if (triW.x > 0.001h)
                        sx = SAMPLE_TEXTURE2D_GRAD(_SurfaceTex, sampler_SurfaceTex, uvX, dx.zy, dy.zy);
                    [branch] if (triW.y > 0.001h)
                        sy = SAMPLE_TEXTURE2D_GRAD(_SurfaceTex, sampler_SurfaceTex, uvY, dx.xz, dy.xz);
                    [branch] if (triW.z > 0.001h)
                        sz = SAMPLE_TEXTURE2D_GRAD(_SurfaceTex, sampler_SurfaceTex, uvZ, dx.xy, dy.xy);
                    half surfSample = dot(half3(sx.r, sy.r, sz.r), triW);
                    half coverage = saturate(1.0h - dot(half3(sx.a, sy.a, sz.a), triW));
                    albedo *= lerp(half3(1.0h, 1.0h, 1.0h), _PrintTint.rgb, coverage);

                    half surfDelta = (surfSample - 0.5h) * 2.0h;
                    albedo *= max(0.0h, 1.0h + surfDelta * _SurfaceTexStrength);
                    surfSmoothDelta = surfDelta;

                    [branch]
                    if (_SurfaceBumpStrength > 0.001h)
                    {
                        // R = height, GB = signed central differences, baked before mip generation.
                        half3 gradWS_X = half3(0.0h, sx.b - zeroSlope, sx.g - zeroSlope);
                        half3 gradWS_Y = half3(sy.g - zeroSlope, 0.0h, sy.b - zeroSlope);
                        half3 gradWS_Z = half3(sz.g - zeroSlope, sz.b - zeroSlope, 0.0h);

                        half3 rawGradWS = gradWS_X * triW.x + gradWS_Y * triW.y + gradWS_Z * triW.z;
                        half3 surfGradWS = rawGradWS - inputData.normalWS * dot(inputData.normalWS, rawGradWS);
                        inputData.normalWS = normalize(inputData.normalWS - surfGradWS * (_SurfaceBumpStrength * 4.0h));
                    }
                }
                albedo = lerp(albedo, albedo * _DampTint.rgb, dampMask);
                albedo *= lerp(1.0h, vertexAO, 0.40h);

                SurfaceData surfaceData = (SurfaceData)0;
                surfaceData.albedo = saturate(albedo);
                surfaceData.metallic = _Metallic;
                surfaceData.specular = _SpecColor.rgb;
                half modulatedSmooth = saturate(_Smoothness + surfSmoothDelta * _SurfaceRoughnessVar);
                surfaceData.smoothness = saturate(modulatedSmooth * (1.0h - dampMask * 0.45h));
                surfaceData.normalTS = half3(0.0h, 0.0h, 1.0h);
                #ifdef _EMISSION
                surfaceData.emission = _EmissionColor.rgb;
                #endif
                surfaceData.occlusion = vertexAO;
                surfaceData.alpha = _BaseColor.a;

                InitializeDirtyBakedGI(input, inputData);

                #if defined(_SPECULARHIGHLIGHTS_OFF)
                bool specularHighlightsOff = true;
                #else
                bool specularHighlightsOff = false;
                #endif

                BRDFData brdfData;
                InitializeBRDFData(surfaceData, brdfData);

                #if defined(DEBUG_DISPLAY)
                half4 debugColor;
                if (CanDebugOverrideOutputColor(inputData, surfaceData, brdfData, debugColor))
                {
                    outColor = debugColor;
                    #ifdef _WRITE_RENDERING_LAYERS
                    outRenderingLayers = EncodeMeshRenderingLayer();
                    #endif
                    return;
                }
                #endif

                BRDFData brdfDataClearCoat = CreateClearCoatBRDFData(surfaceData, brdfData);
                half4 shadowMask = CalculateShadowMask(inputData);
                AmbientOcclusionFactor aoFactor = CreateAmbientOcclusionFactor(inputData, surfaceData);
                uint meshRenderingLayers = GetMeshRenderingLayer();

                Light mainLight = GetMainLight(inputData, shadowMask, aoFactor);
                MixRealtimeAndBakedGI(mainLight, inputData.normalWS, inputData.bakedGI);

                LightingData lightingData = CreateLightingData(inputData, surfaceData);
                lightingData.giColor = GlobalIllumination(
                    brdfData, brdfDataClearCoat, 0.0h,
                    inputData.bakedGI, aoFactor.indirectAmbientOcclusion,
                    inputData.positionWS, inputData.normalWS,
                    inputData.viewDirectionWS, inputData.normalizedScreenSpaceUV);

                half bayer01 = Bayer4x4(input.positionCS.xy);

                #ifdef _LIGHT_LAYERS
                if (IsMatchingLightLayer(mainLight.layerMask, meshRenderingLayers))
                #endif
                {
                    lightingData.mainLightColor = ShadeDirtyLitLight(
                        brdfData, mainLight, inputData.normalWS, inputData.viewDirectionWS, bayer01, specularHighlightsOff);
                }

                #if defined(_ADDITIONAL_LIGHTS)
                uint pixelLightCount = GetAdditionalLightsCount();

                #if USE_CLUSTER_LIGHT_LOOP
                [loop] for (uint lightIndex = 0; lightIndex < min(URP_FP_DIRECTIONAL_LIGHTS_COUNT, MAX_VISIBLE_LIGHTS); lightIndex++)
                {
                    CLUSTER_LIGHT_LOOP_SUBTRACTIVE_LIGHT_CHECK
                    Light light = GetAdditionalLight(lightIndex, inputData, shadowMask, aoFactor);
                    #ifdef _LIGHT_LAYERS
                    if (IsMatchingLightLayer(light.layerMask, meshRenderingLayers))
                    #endif
                    {
                        lightingData.additionalLightsColor += ShadeDirtyLitLight(
                            brdfData, light, inputData.normalWS, inputData.viewDirectionWS, bayer01, specularHighlightsOff);
                    }
                }
                #endif

                LIGHT_LOOP_BEGIN(pixelLightCount)
                    #if defined(_LIGHT_LAYERS)
                    // Query the inexpensive light first. Diffuse proxies have no
                    // shadow map or cookie and never need the specular BRDF.
                    Light local = GetAdditionalLight(lightIndex, inputData.positionWS);
                    if ((local.layerMask & 17u) == 16u)
                    {
                        lightingData.additionalLightsColor += brdfData.diffuse *
                            OpalReturn(local, inputData.positionWS, inputData.normalWS, aoFactor.indirectAmbientOcclusion);
                    }
                    else if (local.distanceAttenuation > 0 && IsMatchingLightLayer(local.layerMask, meshRenderingLayers))
                    #endif
                    {
                        #if defined(_LIGHT_LAYERS)
                        // Reject the unlit side before sampling the shadow atlas and cookie.
                        bool floorReturn = (local.layerMask & 32u) != 0 && inputData.positionWS.y < 0.78;
                        bool directLit = dot(inputData.normalWS, local.direction) > 0;
                        if (!floorReturn && !directLit) continue;
                        [branch] if (directLit)
                        {
                            Light light = GetAdditionalLight(lightIndex, inputData, shadowMask, aoFactor);
                            lightingData.additionalLightsColor += ShadeDirtyLitLight(
                                brdfData, light, inputData.normalWS, inputData.viewDirectionWS, bayer01, specularHighlightsOff);
                        }
                        // Approximate the first floor bounce with a mirrored direction and floor-level
                        // shadow visibility (offset slightly outward along horizontal normal) so shaded
                        // undersides/skirts near lit floor receive authentic bounce without cross-wall leaks.
                        if (floorReturn)
                        {
                            half3 reflected = local.direction * half3(1,-1,1);
                            half facing = saturate(dot(inputData.normalWS, reflected));
                            [branch] if (facing > 0.001h)
                            {
                                float3 floorSampleWS = float3(
                                    inputData.positionWS.x + (float)inputData.normalWS.x * 0.14,
                                    0.05,
                                    inputData.positionWS.z + (float)inputData.normalWS.z * 0.14);
                                Light floorLight = GetAdditionalLight(lightIndex, floorSampleWS, shadowMask);
                                half fade = saturate(1.0h - (half)inputData.positionWS.y * (1.0h / 0.78h));
                                half energy = (half)floorLight.distanceAttenuation * floorLight.shadowAttenuation *
                                              aoFactor.indirectAmbientOcclusion * facing * fade * fade;
                                half3 reflectance = (local.layerMask & 64u) != 0
                                    ? half3(0.15h, 0.155h, 0.16h) : half3(0.17h, 0.125h, 0.086h);
                                lightingData.additionalLightsColor += brdfData.diffuse * floorLight.color * reflectance * energy;
                            }
                        }
                        #else
                        Light light = GetAdditionalLight(lightIndex, inputData, shadowMask, aoFactor);
                        lightingData.additionalLightsColor += ShadeDirtyLitLight(
                            brdfData, light, inputData.normalWS, inputData.viewDirectionWS, bayer01, specularHighlightsOff);
                        #endif
                    }
                LIGHT_LOOP_END
                #endif

                #if defined(_ADDITIONAL_LIGHTS_VERTEX)
                lightingData.vertexLightingColor += inputData.vertexLighting * brdfData.diffuse;
                #endif

                half4 color = CalculateFinalColor(lightingData, surfaceData.alpha);
                color.rgb = MixFog(color.rgb, inputData.fogCoord);

                // Luminance-aware screen-space 4x4 Bayer dither breaks up dark corridor banding without lifting pure blacks
                half lum = dot(color.rgb, half3(0.299h, 0.587h, 0.114h));
                half ditherAmp = _DitherStrength * saturate(lum * 10.0h) * (0.30h + 0.70h * sqrt(saturate(lum)));
                color.rgb = max(0.0h, color.rgb + (bayer01 - 0.5h) * ditherAmp);
                color.a = OutputAlpha(color.a, false);

                #if REAL_IS_HALF
                outColor = min(color, HALF_MAX);
                #else
                outColor = color;
                #endif

                #ifdef _WRITE_RENDERING_LAYERS
                    outRenderingLayers = EncodeMeshRenderingLayer();
                #endif
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags
            {
                "LightMode" = "ShadowCaster"
            }

            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull[_Cull]

            HLSLPROGRAM
            #pragma target 3.5

            #pragma vertex ShadowPassVertex
            #pragma fragment ShadowPassFragment

            #pragma multi_compile_instancing
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"
            #pragma multi_compile _ LOD_FADE_CROSSFADE
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            #if defined(LOD_FADE_CROSSFADE)
                #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/LODCrossFade.hlsl"
            #endif

            DECLARE_DIRTY_LIT_CBUFFER

            float3 _LightDirection;
            float3 _LightPosition;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings ShadowPassVertex(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);

                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);

                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                    float3 lightDirectionWS = normalize(_LightPosition - positionWS);
                #else
                    float3 lightDirectionWS = _LightDirection;
                #endif

                float4 positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, lightDirectionWS));
                output.positionCS = ApplyShadowClamping(positionCS);
                return output;
            }

            half4 ShadowPassFragment(Varyings input) : SV_TARGET
            {
                UNITY_SETUP_INSTANCE_ID(input);
                #if defined(LOD_FADE_CROSSFADE)
                    LODFadeCrossFade(input.positionCS);
                #endif
                return 0;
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
            Cull[_Cull]

            HLSLPROGRAM
            #pragma target 3.5

            #pragma vertex DepthOnlyVertex
            #pragma fragment DepthOnlyFragment

            #pragma multi_compile _ LOD_FADE_CROSSFADE
            #pragma multi_compile_instancing
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #if defined(LOD_FADE_CROSSFADE)
                #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/LODCrossFade.hlsl"
            #endif

            DECLARE_DIRTY_LIT_CBUFFER

            struct Attributes
            {
                float4 position : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings DepthOnlyVertex(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionCS = TransformObjectToHClip(input.position.xyz);
                return output;
            }

            half DepthOnlyFragment(Varyings input) : SV_TARGET
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                #if defined(LOD_FADE_CROSSFADE)
                    LODFadeCrossFade(input.positionCS);
                #endif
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
            Cull[_Cull]

            HLSLPROGRAM
            #pragma target 3.5

            #pragma vertex DepthNormalsVertex
            #pragma fragment DepthNormalsFragment

            #pragma multi_compile _ LOD_FADE_CROSSFADE
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"
            #pragma multi_compile_instancing
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #if defined(LOD_FADE_CROSSFADE)
                #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/LODCrossFade.hlsl"
            #endif

            DECLARE_DIRTY_LIT_CBUFFER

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

            Varyings DepthNormalsVertex(Attributes input)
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

            void DepthNormalsFragment(
                Varyings input
                , out half4 outNormalWS : SV_Target0
            #ifdef _WRITE_RENDERING_LAYERS
                , out uint outRenderingLayers : SV_Target1
            #endif
            )
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                #if defined(LOD_FADE_CROSSFADE)
                    LODFadeCrossFade(input.positionCS);
                #endif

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
