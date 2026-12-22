// Subtle CRT scanlines, glass sheen and vignette overlay for the world-space monitor canvas.
// Scanline approach adapted from fmihalcioiu/unity-vhs-screen-effect (MIT License, see THIRD_PARTY.md).
Shader "PCExpert/MonitorOverlay"
{
    Properties
    {
        [PerRendererData] _MainTex("Sprite Texture", 2D) = "white" {}
        _Color("Tint", Color) = (1, 1, 1, 1)
        _ScanlineCount("Scanline Count", Float) = 168
        _ScanlineIntensity("Scanline Strength", Range(0, 1)) = 0.11
        _Sheen("Glass Sheen", Range(0, 1)) = 0.055
        _Vignette("Vignette Strength", Range(0, 1)) = 0.34
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "IgnoreProjector" = "True"
            "RenderType" = "Transparent"
            "PreviewType" = "Plane"
            "CanUseSpriteAtlas" = "True"
            "RenderPipeline" = "UniversalPipeline"
        }

        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            Name "MonitorOverlay"
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                float4 _Color;
                float _ScanlineCount;
                float _ScanlineIntensity;
                float _Sheen;
                float _Vignette;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv = TRANSFORM_TEX(IN.uv, _MainTex);
                OUT.color = IN.color * _Color;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float2 uv = IN.uv;
                float scan = 0.5 + 0.5 * sin(uv.y * _ScanlineCount * 6.2831853);
                float scanDark = (1.0 - scan) * _ScanlineIntensity;
                float vig = _Vignette * smoothstep(0.34, 0.80, length((uv - 0.5) * float2(1.08, 1.0)));
                float sheen = _Sheen * smoothstep(0.24, 0.0, abs((uv.x - 0.5) * 0.85 + (uv.y - 0.45) * 0.42 - 0.14));

                float darkA = saturate(scanDark + vig);
                float lightA = saturate(sheen);
                float alpha = saturate(darkA + lightA);
                float3 col = lerp(float3(0.0, 0.0, 0.0), float3(0.62, 0.80, 0.96), lightA / max(alpha, 1e-4));
                col *= IN.color.rgb;
                return half4(col, alpha * IN.color.a);
            }
            ENDHLSL
        }
    }
}
