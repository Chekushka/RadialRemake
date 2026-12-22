// Procedural black hole: spiral arms that stream inward and sink into a dark throat, a hot rim, a wispy corona
// outside the disc. No textures. Draw on a unit quad _QuadScale times wider than the disc.
// _Phase and _Heat come from HoleView; the global _RadialDecor = 0 hides the corona (decorative effects off).
Shader "Radial/HoleSpiral"
{
    Properties
    {
        _CoreColor ("Core", Color) = (0.01, 0.008, 0.02, 1)
        _ArmColor ("Arms at the rim", Color) = (1, 1, 1, 1)
        _DeepColor ("Arms deep inside", Color) = (0.35, 0.18, 0.85, 1)
        _RimColor ("Hot Rim", Color) = (1, 0.8, 0.45, 1)
        _CoronaColor ("Corona", Color) = (0.48, 0.16, 1, 1)
        _Arms ("Arm Count (integer)", Float) = 4
        _Twist ("Twist (turns per e-fold of radius)", Float) = 1.1
        _ArmWidth ("Arm Width", Range(0.05, 0.9)) = 0.34
        _RimWidth ("Rim Width", Range(0.01, 0.2)) = 0.06
        _QuadScale ("Quad / Disc Size", Float) = 1.7
        _Phase ("Phase (turns)", Float) = 0
        _Heat ("Heat", Range(0, 1)) = 0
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
                half4 _DeepColor;
                half4 _RimColor;
                half4 _CoronaColor;
                float _Arms;
                float _Twist;
                half _ArmWidth;
                half _RimWidth;
                float _QuadScale;
                float _Phase;
                half _Heat;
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
                output.uv = (input.uv * 2.0 - 1.0) * _QuadScale; // 1 = disc edge
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float r = length(input.uv);
                float edge = fwidth(r);
                float turns = atan2(input.uv.y, input.uv.x) * (0.5 / PI);
                float depth = log(max(r, 0.05)); // log spiral: arms tighten toward the centre like a drain

                // Angular frequencies are integers, which keeps every pattern continuous across the atan2 seam.
                float band = abs(frac(turns * _Arms + depth * _Twist + _Phase) - 0.5) * 2.0;
                half arm = smoothstep(_ArmWidth + 0.12, _ArmWidth - 0.12, band);
                float deepBand = abs(frac(turns * (_Arms + 1.0) + depth * _Twist * 1.8 + _Phase * 0.6) - 0.5) * 2.0;
                half deepArm = smoothstep(0.7, 0.0, deepBand);

                half throat = smoothstep(0.15, 0.9, r);
                half3 color = _CoreColor.rgb + _DeepColor.rgb * (deepArm * throat * 0.25);
                color = lerp(color, lerp(_DeepColor.rgb, _ArmColor.rgb, smoothstep(0.35, 0.8, r)), arm * throat);
                color = lerp(color, _CoreColor.rgb, smoothstep(0.72, 0.9, r)); // dark gap that sets the hot rim apart

                // One side of the rim is brighter, as on a spinning accretion disc.
                half beam = 0.8 + 0.2 * sin(2.0 * PI * (turns + _Phase * 0.25));
                half rimDistance = (r - 1.0 + _RimWidth) / _RimWidth;
                half rim = exp(-rimDistance * rimDistance);
                color = lerp(color, lerp(_RimColor.rgb, half3(1, 1, 1), _Heat * 0.6), rim * beam);

                half wisps = 0.5 + 0.25 * sin(2.0 * PI * (turns * 5.0 + depth * 2.5 + _Phase * 1.3))
                                 + 0.25 * sin(2.0 * PI * (turns * 8.0 + depth * 4.0 + _Phase * 2.1));
                half fade = saturate((_QuadScale - r) / (_QuadScale - 1.0));
                half corona = fade * lerp(wisps, 1.0, fade * fade) * (0.7 + 0.3 * _Heat) * _RadialDecor;

                half disc = 1.0 - smoothstep(1.0 - edge, 1.0, r);
                half3 coronaColor = lerp(_CoronaColor.rgb, _RimColor.rgb, fade * fade * fade);
                return half4(lerp(coronaColor, color, disc), max(disc, corona));
            }
            ENDHLSL
        }
    }
}
