// Soft alpha-blended glow for quads, particles and trails: vertex colour x tint x falloff. No textures.
// _Radial = 1: round blob from the UV centre (aura, wind streaks). 0: fades across the width only (trails).
Shader "Radial/Glow"
{
    Properties
    {
        _Color ("Tint", Color) = (1, 1, 1, 1)
        _Power ("Falloff Power", Range(0.5, 6)) = 2
        _Radial ("Radial (1) / Across Width (0)", Float) = 1
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half _Power;
                half _Radial;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                output.color = input.color;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float2 c = input.uv * 2.0 - 1.0;
                half d = _Radial > 0.5 ? length(c) : abs(c.y);
                half falloff = pow(saturate(1.0 - d), _Power);
                half4 color = input.color * _Color;
                return half4(color.rgb, color.a * falloff);
            }
            ENDHLSL
        }
    }
}
