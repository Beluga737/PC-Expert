// Procedural woven kilim rug for URP.
// PBR forward pass, shadow and depth passes adapted from Cyanilux "URP Shader Code Templates" (CC0 1.0).
Shader "PCExpert/RugKilim"
{
    Properties
    {
        [MainTexture] _BaseMap("Base Map", 2D) = "white" {}
        [MainColor] _BaseColor("Base Color", Color) = (1, 1, 1, 1)
        _Cutoff("Alpha Cutoff", Float) = 0.5
        _FieldColor("Field", Color) = (0.075, 0.085, 0.09, 1)
        _BorderColor("Border", Color) = (0.47, 0.31, 0.14, 1)
        _AccentA("Accent Teal", Color) = (0.17, 0.36, 0.38, 1)
        _AccentB("Accent Brick", Color) = (0.50, 0.22, 0.15, 1)
        _Cream("Cream", Color) = (0.68, 0.61, 0.47, 1)
        _RugSize("Rug Size XZ", Vector) = (1.62, 1.12, 0, 0)
        _RugCenter("Rug Center XZ", Vector) = (0, -1.18, 0, 0)
        _Smoothness("Smoothness", Range(0, 1)) = 0.08
        _Metallic("Metallic", Range(0, 1)) = 0.0
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            float4 _BaseColor;
            float _Cutoff;
            float4 _FieldColor;
            float4 _BorderColor;
            float4 _AccentA;
            float4 _AccentB;
            float4 _Cream;
            float4 _RugSize;
            float4 _RugCenter;
            float _Smoothness;
            float _Metallic;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile _ LIGHTMAP_SHADOW_MIXING
            #pragma multi_compile _ SHADOWS_SHADOWMASK
            #pragma multi_compile _ LIGHTMAP_ON
            #pragma multi_compile _ DIRLIGHTMAP_COMBINED
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                float2 lightmapUV : TEXCOORD1;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                DECLARE_LIGHTMAP_OR_SH(lightmapUV, vertexSH, 1);
                float3 positionWS : TEXCOORD2;
                half3 normalWS : TEXCOORD3;
                half fogFactor : TEXCOORD4;
                #if defined(REQUIRES_VERTEX_SHADOW_COORD_INTERPOLATOR)
                    float4 shadowCoord : TEXCOORD5;
                #endif
            };

            float hash21(float2 p)
            {
                p = frac(p * float2(127.1, 311.7));
                p += dot(p, p + 34.5);
                return frac(p.x * p.y);
            }

            float noise2(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float a = hash21(i);
                float b = hash21(i + float2(1.0, 0.0));
                float c = hash21(i + float2(0.0, 1.0));
                float d = hash21(i + float2(1.0, 1.0));
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                VertexPositionInputs pos = GetVertexPositionInputs(IN.positionOS.xyz);
                VertexNormalInputs nrm = GetVertexNormalInputs(IN.normalOS);
                OUT.positionCS = pos.positionCS;
                OUT.positionWS = pos.positionWS;
                OUT.normalWS = NormalizeNormalPerVertex(nrm.normalWS);
                OUT.uv = TRANSFORM_TEX(IN.uv, _BaseMap);
                OUT.fogFactor = ComputeFogFactor(pos.positionCS.z);
                OUTPUT_LIGHTMAP_UV(IN.lightmapUV, unity_LightmapST, OUT.lightmapUV);
                OUTPUT_SH(OUT.normalWS, OUT.vertexSH);
                #if defined(REQUIRES_VERTEX_SHADOW_COORD_INTERPOLATOR)
                    OUT.shadowCoord = GetShadowCoord(pos);
                #endif
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float2 rel = IN.positionWS.xz - _RugCenter.xy;
                float2 uv = float2(rel.x / max(0.001, _RugSize.x) + 0.5, rel.y / max(0.001, _RugSize.y) + 0.5);
                float edge = min(min(uv.x, 1.0 - uv.x), min(uv.y, 1.0 - uv.y));

                float3 col = _FieldColor.rgb;

                // outer selvedge border
                float border = step(edge, 0.085);
                col = lerp(col, _BorderColor.rgb, border);
                float thinCream = step(0.058, edge) * step(edge, 0.068);
                float thinDark = step(0.012, edge) * step(edge, 0.020);
                col = lerp(col, _Cream.rgb, thinCream * border);
                col = lerp(col, _FieldColor.rgb * 0.7, thinDark * border);

                // inner guard stripe
                float innerStripe = step(0.092, edge) * step(edge, 0.104);
                col = lerp(col, _BorderColor.rgb * 0.85, innerStripe);

                // field: row of diamonds
                float fieldMask = step(0.108, edge);
                float2 g = float2((uv.x - 0.5) * 6.0, (uv.y - 0.5) * 4.0);
                float2 id = floor(g);
                float2 cell = frac(g) - 0.5;
                float d = abs(cell.x) + abs(cell.y) * 1.15;
                float cellRand = hash21(id + 7.3);
                float diamondOuter = step(d, 0.40);
                float diamondInner = step(d, 0.24);
                float diamondCore = step(d, 0.085);
                float3 diamondColor = lerp(_AccentA.rgb, _AccentB.rgb, step(0.5, cellRand));
                col = lerp(col, diamondColor, diamondOuter * fieldMask);
                col = lerp(col, _Cream.rgb, diamondInner * fieldMask);
                col = lerp(col, diamondColor * 0.65, diamondCore * fieldMask);

                // small connecting zig-zag between diamonds
                float zig = abs(frac(uv.x * 24.0) - 0.5) * 2.0;
                float zigBand = step(0.33, uv.y) * step(uv.y, 0.37) * step(zig, 0.35);
                float zigBand2 = step(0.63, uv.y) * step(uv.y, 0.67) * step(zig, 0.35);
                col = lerp(col, _BorderColor.rgb, saturate(zigBand + zigBand2) * fieldMask * 0.8);

                // woven ribs and yarn variation
                float rib = 0.5 + 0.5 * sin((uv.y * 240.0 + sin(uv.x * 48.0) * 0.6) * 6.28318);
                float yarn = noise2(float2(uv.x * 90.0, uv.y * 26.0));
                col *= 0.86 + 0.14 * rib + 0.08 * (yarn - 0.5);
                col *= _BaseColor.rgb;

                SurfaceData surfaceData = (SurfaceData)0;
                surfaceData.albedo = col;
                surfaceData.metallic = _Metallic;
                surfaceData.smoothness = _Smoothness;
                surfaceData.normalTS = half3(0.0, 0.0, 1.0);
                surfaceData.occlusion = 1.0;
                surfaceData.alpha = 1.0;
                surfaceData.specular = half3(0.0, 0.0, 0.0);
                surfaceData.emission = half3(0.0, 0.0, 0.0);

                InputData inputData = (InputData)0;
                inputData.positionWS = IN.positionWS;
                inputData.normalWS = NormalizeNormalPerPixel(IN.normalWS);
                inputData.viewDirectionWS = GetWorldSpaceNormalizeViewDir(IN.positionWS);
                #if defined(REQUIRES_VERTEX_SHADOW_COORD_INTERPOLATOR)
                    inputData.shadowCoord = IN.shadowCoord;
                #elif defined(MAIN_LIGHT_CALCULATE_SHADOWS)
                    inputData.shadowCoord = TransformWorldToShadowCoord(IN.positionWS);
                #else
                    inputData.shadowCoord = float4(0.0, 0.0, 0.0, 0.0);
                #endif
                inputData.fogCoord = IN.fogFactor;
                inputData.vertexLighting = half3(0.0, 0.0, 0.0);
                inputData.bakedGI = SAMPLE_GI(IN.lightmapUV, IN.vertexSH, inputData.normalWS);
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(IN.positionCS);
                inputData.shadowMask = SAMPLE_SHADOWMASK(IN.lightmapUV);

                half4 color = UniversalFragmentPBR(inputData, surfaceData);
                color.rgb = MixFog(color.rgb, inputData.fogCoord);
                color.a = 1.0;
                return color;
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ZTest LEqual
            HLSLPROGRAM
            #pragma vertex ShadowPassVertex
            #pragma fragment ShadowPassFragment
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/CommonMaterial.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/SurfaceInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/ShadowCasterPass.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ColorMask 0
            ZWrite On
            ZTest LEqual
            HLSLPROGRAM
            #pragma vertex DepthOnlyVertex
            #pragma fragment DepthOnlyFragment
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/CommonMaterial.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/SurfaceInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/DepthOnlyPass.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On
            ZTest LEqual
            HLSLPROGRAM
            #pragma vertex DepthNormalsVertex
            #pragma fragment DepthNormalsFragment
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/CommonMaterial.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/SurfaceInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/DepthNormalsPass.hlsl"
            ENDHLSL
        }
    }
}
