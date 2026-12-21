// Procedural black hole: dark core, white spiral arms, dark red rim. No textures.
// Draw on a unit quad (UV 0..1). Spin is scaled by the global _RadialDecor (0 = decorative effects off).
Shader "Radial/HoleSpiral"
{
    Properties
    {
        _CoreColor ("Core", Color) = (0.03, 0.03, 0.04, 1)
        _ArmColor ("Arms", Color) = (1, 1, 1, 1)
        _RimColor ("Rim", Color) = (0.3, 0.04, 0.05, 1)
        _Arms ("Arm Count (integer)", Float) = 4
        _Twist ("Twist (turns per radius)", Float) = 1.2
        _ArmWidth ("Arm Width", Range(0.05, 0.9)) = 0.32
        _RimWidth ("Rim Width", Range(0, 0.3)) = 0.12
        _SpinSpeed ("Spin (turns per second)", Float) = -0.5
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _CoreColor;
                half4 _ArmColor;
                half4 _RimColor;
                float _Arms;
                float _Twist;
                half _ArmWidth;
                half _RimWidth;
                float _SpinSpeed;
            CBUFFER_END

            float _RadialDecor;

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
                output.uv = input.uv * 2.0 - 1.0;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float r = length(input.uv);
                float edge = fwidth(r);
                half alpha = 1.0 - smoothstep(1.0 - edge, 1.0, r);

                float turns = atan2(input.uv.y, input.uv.x) * (0.5 / PI) - _Time.y * _SpinSpeed * _RadialDecor;
                // Integer arm count keeps the pattern continuous across the atan2 seam.
                float band = abs(frac(turns * _Arms + r * _Twist) - 0.5) * 2.0;
                half arm = smoothstep(_ArmWidth + 0.08, _ArmWidth - 0.08, band) * smoothstep(0.12, 0.45, r);

                half3 color = lerp(_CoreColor.rgb, _ArmColor.rgb, arm);
                half rim = smoothstep(1.0 - _RimWidth - edge, 1.0 - _RimWidth, r);
                color = lerp(color, _RimColor.rgb, rim);
                return half4(color, alpha);
            }
            ENDHLSL
        }
    }
}
