// Tiled wall behind the playfield, the only shadow receiver in the scene. It caves in around the hole, so the reach
// of the hole reads as the lip of a funnel: tiles bend towards the centre and the slope is shaded by the sun.
// No textures.
Shader "Radial/BackWall"
{
    Properties
    {
        _TopColor ("Top of the screen", Color) = (0.33, 0.62, 0.62, 1)
        _BottomColor ("Bottom of the screen", Color) = (0.7, 0.82, 0.55, 1)
        _ShadowColor ("Shadow Tint", Color) = (0.66, 0.74, 0.8, 1)
        _Relief ("Relief Strength", Range(0, 1)) = 0.75
        [Header(Tiles)]
        _TileSize ("Tile Size, units", Float) = 1.4
        _GrooveWidth ("Groove Width, units", Range(0.005, 0.1)) = 0.035
        _GrooveSlope ("Groove Slope", Range(0, 1)) = 0.35
        [Header(Funnel)]
        _FunnelLip ("Slope at the Lip", Range(0, 1)) = 0.4
        _FunnelRidge ("Raised Lip Width, units", Range(0.01, 0.3)) = 0.08
        _FunnelSlope ("Slope at the Centre", Range(0, 3)) = 1.3
        _FunnelDepth ("Depth, units", Range(0, 3)) = 1.4
        _FunnelPull ("Tile Pull", Range(0, 1)) = 0.75
        _FunnelShadow ("Darkening at the Lip and the Centre", Vector) = (0.14, 0.55, 0, 0)
        _FunnelGlow ("Light from the Hole", Range(0, 1)) = 0.12
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _TopColor;
                half4 _BottomColor;
                half4 _ShadowColor;
                half _Relief;
                float _TileSize;
                float _GrooveWidth;
                half _GrooveSlope;
                half _FunnelLip;
                float _FunnelRidge;
                half _FunnelSlope;
                float _FunnelDepth;
                float _FunnelPull;
                half4 _FunnelShadow;
                half _FunnelGlow;
            CBUFFER_END

            float4 _RadialHole;  // xy = centre, z = reach
            half4 _RadialGlow;   // light colour, already scaled by its strength

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
            };

            Varyings vert(float3 positionOS : POSITION)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(positionOS);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                return output;
            }

            // Four bilinear taps about a texel apart: nearly as smooth as URP's 9-tap filter for half the price,
            // and this is the one shader that samples shadows on every pixel of the screen.
            half SunVisibility(float3 positionWS)
            {
            #if defined(_MAIN_LIGHT_SHADOWS)
                float3 uv = TransformWorldToShadowCoord(positionWS).xyz;
                float2 texel = _MainLightShadowmapSize.xy;
                half4 taps;
                taps.x = SAMPLE_TEXTURE2D_SHADOW(_MainLightShadowmapTexture, sampler_LinearClampCompare, uv + float3(texel * float2(-0.4, -1.1), 0));
                taps.y = SAMPLE_TEXTURE2D_SHADOW(_MainLightShadowmapTexture, sampler_LinearClampCompare, uv + float3(texel * float2(1.1, -0.4), 0));
                taps.z = SAMPLE_TEXTURE2D_SHADOW(_MainLightShadowmapTexture, sampler_LinearClampCompare, uv + float3(texel * float2(0.4, 1.1), 0));
                taps.w = SAMPLE_TEXTURE2D_SHADOW(_MainLightShadowmapTexture, sampler_LinearClampCompare, uv + float3(texel * float2(-1.1, 0.4), 0));
                return dot(taps, 0.25);
            #else
                return 1;
            #endif
            }

            half4 frag(Varyings input) : SV_Target
            {
                float3 p = input.positionWS;
                float3 eye = _WorldSpaceCameraPos;

                // The wall is behind the hole: measure where the view ray crosses the hole's plane (z = 0), so the
                // funnel stays centred on the hole on screen and its lip is exactly the reach.
                float2 fromHole = eye.xy + (p.xy - eye.xy) * (eye.z / (eye.z - p.z)) - _RadialHole.xy;
                float r = max(length(fromHole), 1e-3);
                float2 outward = fromHole / r;
                float inside = saturate(1.0 - r / _RadialHole.z); // 0 at the lip, 1 at the centre

                // The lip is slightly raised: its outer flank faces the other way, so it stays visible all around.
                half funnel = saturate((_RadialHole.z - r) / fwidth(r));
                half ridge = saturate(1.0 - (r - _RadialHole.z) / _FunnelRidge) * (1.0 - funnel) * saturate(_RadialHole.z); // no hole outside Play Mode
                half2 slope = outward * (0.8 * _FunnelLip * ridge - funnel * lerp(_FunnelLip, _FunnelSlope, inside));
                p.xy += outward * (_FunnelPull * inside * inside * _RadialHole.z);
                p.z += _FunnelDepth * inside * inside; // shadows slide down the slope too

                // Tiles: edges are bevelled towards the groove.
                float2 tile = (frac(p.xy / _TileSize) - 0.5) * _TileSize;
                float2 toEdge = 0.5 * _TileSize - abs(tile);
                float2 width = _GrooveWidth + fwidth(p.xy);
                slope += _GrooveSlope * saturate(1.0 - toEdge / width) * sign(tile);

                half3 sun = _MainLightPosition.xyz;
                half slopeLight = dot(normalize(half3(slope, -1)), sun) / -sun.z; // 1 = flat wall
                half shade = lerp(1.0, slopeLight, _Relief) * (1.0 - funnel * lerp(_FunnelShadow.x, _FunnelShadow.y, inside * inside));

                half2 screen = GetNormalizedScreenSpaceUV(input.positionCS);
                half3 color = lerp(_BottomColor.rgb, _TopColor.rgb, smoothstep(0.0, 1.0, screen.y)) * shade;
                color *= lerp(_ShadowColor.rgb, 1.0, SunVisibility(p));

                half falloff = saturate(1.0 - r / (1.3 * _RadialHole.z));
                color += _RadialGlow.rgb * (falloff * falloff * _FunnelGlow);
                return half4(color, 1);
            }
            ENDHLSL
        }
    }
}
