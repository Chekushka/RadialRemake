// The black hole, drawn on a quad as wide as its reach: matter streams in from the edge of the reach, heats up,
// crosses a white-hot rim and sinks into a throat with real depth (it leans with perspective and movement).
// No textures. Values marked (from HoleView) are driven every frame; _RadialDecor = 0 hides everything that isn't
// the hole itself.
Shader "Radial/BlackHole"
{
    Properties
    {
        [Header(Throat)]
        _ArmColor ("Arms at the rim", Color) = (1, 1, 1, 1)
        _DeepColor ("Arms deep inside", Color) = (0.42, 0.16, 0.95, 1)
        _Arms ("Arm Count (integer)", Float) = 4
        _Twist ("Arm Twist", Float) = 0.9
        _Perspective ("Perspective Exaggeration", Range(0, 2)) = 1.4
        [Header(Rim)]
        [HDR] _RimColor ("Hot Rim", Color) = (1.6, 1.2, 0.75, 1)
        _RimWidth ("Rim Width", Range(0.01, 0.3)) = 0.09
        [Header(Streams)]
        _StreamColor ("At the edge of the reach", Color) = (1, 1, 1, 1)
        _Streams ("Stream Count (integer)", Float) = 34
        _StreamTwist ("Stream Twist", Float) = 0.22
        _StreamAlpha ("Stream Opacity", Range(0, 1)) = 0.7

        _DiscRadius ("Disc Radius, units (from HoleView)", Float) = 0.65
        _AccentColor ("Glow (from HoleView)", Color) = (1, 0.55, 0.25, 1)
        _Phase ("Phase (from HoleView)", Float) = 0
        _Heat ("Heat (from HoleView)", Range(0, 1)) = 0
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
                half4 _ArmColor;
                half4 _DeepColor;
                float _Arms;
                float _Twist;
                float _Perspective;
                half4 _RimColor;
                half _RimWidth;
                half4 _StreamColor;
                float _Streams;
                float _StreamTwist;
                half _StreamAlpha;
                float _DiscRadius;
                half4 _AccentColor;
                float4 _Lean;
                float _Phase;
                half _Heat;
            CBUFFER_END

            float _RadialDecor;

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;                   // 1 = edge of the disc
                nointerpolation float reach : TEXCOORD1; // in disc radii
                nointerpolation float2 shift : TEXCOORD2; // how far the bottom of the throat is off centre
            };

            Varyings vert(float3 positionOS : POSITION)
            {
                Varyings output;
                float3 center = TransformObjectToWorld(float3(0, 0, 0));
                float3 corner = TransformObjectToWorld(positionOS);
                output.positionCS = TransformWorldToHClip(corner);
                output.uv = (corner.xy - center.xy) / _DiscRadius;
                output.reach = abs(output.uv.x);

                float3 eye = _WorldSpaceCameraPos;
                float2 shift = (center.xy - eye.xy) / (center.z - eye.z) * _Perspective + _Lean.xy;
                output.shift = shift * min(1.0, 0.95 / max(length(shift), 1e-3)); // past 1 the tip would leave the disc
                return output;
            }

            float Hash(float n)
            {
                return frac(sin(n * 91.345) * 47453.5453);
            }

            // Comet-shaped streaks that spiral from the reach to the rim, faster the closer they get.
            half Streams(float2 uv, float r, float count, float seed)
            {
                float turns = atan2(uv.y, uv.x) / TWO_PI + _StreamTwist * log(r);
                float lane = floor(frac(turns) * count);
                float across = abs(frac(turns * count) - 0.5) * 2.0;
                float random = Hash(lane + seed);
                float along = frac(r * r * 0.11 + _Phase * (0.6 + 0.8 * random) + random * 7.0);
                half streak = smoothstep(0.0, 0.08, along) * smoothstep(0.8, 0.08, along);
                half width = lerp(0.08, 0.36, streak);
                return streak * smoothstep(width, width * 0.2, across);
            }

            // A cone behind the disc, intersected with the view ray. Deeper rings shift with perspective and lean.
            half3 Throat(float2 uv, float r, float2 shift)
            {
                float a = dot(shift, shift) - 1.0;
                float b = dot(uv, shift) + 1.0;
                float c = r * r - 1.0;
                float depth = saturate((b - sqrt(max(b * b - a * c, 0.0))) / -a);
                float2 onWall = uv + shift * depth;
                float radius = max(1.0 - depth, 0.02);
                float turns = atan2(onWall.y, onWall.x) / TWO_PI;
                float spiral = log(radius) * _Twist;

                float band = abs(frac(turns * _Arms + spiral + _Phase) - 0.5) * 2.0;
                half arm = smoothstep(0.5, 0.2, band);
                float thinBand = abs(frac(turns * (_Arms * 3.0) + spiral * 3.4 + _Phase * 1.7) - 0.5) * 2.0;
                half thin = smoothstep(0.6, 0.0, thinBand) * 0.35;

                half light = radius * radius;
                half3 tint = lerp(_DeepColor.rgb, _ArmColor.rgb, smoothstep(0.45, 0.95, radius));
                return light * (tint * saturate(arm + thin) + 0.18 * _DeepColor.rgb);
            }

            half4 frag(Varyings input) : SV_Target
            {
                float2 uv = input.uv;
                float r = max(length(uv), 1e-3);
                float edge = fwidth(r);
                float toRim = saturate((r - 1.0) / (input.reach - 1.0)); // 0 at the rim, 1 at the reach

                // Uneven glow right around the rim, turning with the streams.
                float swirl = atan2(uv.y, uv.x) / TWO_PI + _StreamTwist * 2.0 * log(r);
                half plasma = 0.6 + 0.25 * sin(TWO_PI * (swirl * 5.0 + _Phase * 0.9)) + 0.15 * sin(TWO_PI * (swirl * 11.0 + _Phase * 1.6 + r));
                half glow = pow(1.0 - toRim, 6.0) * lerp(plasma, 1.0, pow(1.0 - toRim, 14.0));
                half streams = saturate(Streams(uv, r, _Streams, 0.0) + Streams(uv, r, floor(_Streams * 0.6), 31.0));
                streams *= smoothstep(1.0, 0.45, toRim) * _StreamAlpha;
                half3 outside = lerp(_AccentColor.rgb, _StreamColor.rgb, toRim);
                half4 field = half4(outside, saturate(streams + glow * (0.75 + 0.25 * _Heat)) * _RadialDecor);

                half disc = 1.0 - smoothstep(1.0 - edge, 1.0 + edge, r);
                half4 color = lerp(field, half4(Throat(uv, min(r, 1.0), input.shift), 1), disc);

                half rimDistance = (r - 1.0) / _RimWidth;
                half rim = exp(-rimDistance * rimDistance * (r < 1.0 ? 1.0 : 0.5));
                color.rgb = lerp(color.rgb, _RimColor.rgb * (1.0 + _Heat), rim);
                color.a = max(color.a, rim);
                return color;
            }
            ENDHLSL
        }
    }
}
