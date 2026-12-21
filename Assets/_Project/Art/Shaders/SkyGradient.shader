// Vertical sky gradient with a soft sun glow, drawn on a far quad behind everything. No textures.
Shader "Radial/SkyGradient"
{
    Properties
    {
        _TopColor ("Top", Color) = (0.36, 0.62, 0.72, 1)
        _BottomColor ("Bottom", Color) = (0.62, 0.8, 0.55, 1)
        _GlowColor ("Sun Glow", Color) = (1, 0.95, 0.8, 1)
        _GlowCenter ("Sun Glow Center (UV)", Vector) = (0.78, 0.82, 0, 0)
        _GlowRadius ("Sun Glow Radius", Range(0.05, 1.5)) = 0.55
        _GlowStrength ("Sun Glow Strength", Range(0, 1)) = 0.35
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Background" "RenderPipeline" = "UniversalPipeline" }
        ZWrite Off
        Cull Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _TopColor;
                half4 _BottomColor;
                half4 _GlowColor;
                float4 _GlowCenter;
                half _GlowRadius;
                half _GlowStrength;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                half t = smoothstep(0.0, 1.0, input.uv.y);
                half3 color = lerp(_BottomColor.rgb, _TopColor.rgb, t);
                // Aspect-corrected distance so the glow stays round on a tall portrait quad.
                float2 d = (input.uv - _GlowCenter.xy) * float2(0.5, 1.0);
                half glow = saturate(1.0 - length(d) / _GlowRadius);
                color = lerp(color, _GlowColor.rgb, glow * glow * _GlowStrength);
                return half4(color, 1);
            }
            ENDHLSL
        }
    }
}
