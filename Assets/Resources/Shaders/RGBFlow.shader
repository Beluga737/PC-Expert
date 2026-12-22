// Animated RGB LED shader for the PC parts. Brightness is driven by _Power from Palette.SetLedPower.
Shader "PCExpert/RGBFlow"
{
    Properties
    {
        _BaseColor("LED Color", Color) = (1, 1, 1, 1)
        _Power("Power", Float) = 0.08
        _FlowMix("Flow Mix", Range(0, 1)) = 0.72
        _Speed("Flow Speed", Float) = 0.07
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float _Power;
                float _FlowMix;
                float _Speed;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half fogFactor : TEXCOORD1;
            };

            float3 hsv2rgb(float3 c)
            {
                float4 K = float4(1.0, 2.0 / 3.0, 1.0 / 3.0, 3.0);
                float3 p = abs(frac(c.xxx + K.xyz) * 6.0 - K.www);
                return c.z * lerp(K.xxx, saturate(p - K.xxx), c.y);
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                VertexPositionInputs pos = GetVertexPositionInputs(IN.positionOS.xyz);
                OUT.positionCS = pos.positionCS;
                OUT.positionWS = pos.positionWS;
                OUT.fogFactor = ComputeFogFactor(pos.positionCS.z);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float phase = _Time.y * _Speed + dot(IN.positionWS, float3(0.9, 1.3, 1.1)) * 0.55;
                float3 flow = hsv2rgb(float3(frac(phase), 0.78, 1.0));
                float3 base = _BaseColor.rgb;
                float3 col = lerp(base * 1.15, flow, _FlowMix);
                float power = max(_Power, 0.0);
                col = col * power + base * power * 0.25;
                col = MixFog(col, IN.fogFactor);
                return half4(col, 1.0);
            }
            ENDHLSL
        }
    }
}
