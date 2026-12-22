// Flat-shaded obstacle surface: sun, ambient and the light of the hole, which heats up faces turned to it.
// _CHIPS: the mesh is FragmentRenderer's prism, shaped by per-instance corners. Intact shapes use their own mesh.
Shader "Radial/Obstacle"
{
    Properties
    {
        [MainColor] _BaseColor ("Color", Color) = (1, 1, 1, 1)
        [Toggle(_CHIPS)] _Chips ("Shape from instance corners", Float) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }

        HLSLINCLUDE
        #pragma target 3.0
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor;
        CBUFFER_END

        struct Attributes
        {
            float3 positionOS : POSITION; // _CHIPS: corner index, unused, depth
            float3 normalOS : NORMAL;     // _CHIPS: corner indices of the side's edge; 0, 0 = front cap
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };

    #if defined(_CHIPS)
        UNITY_INSTANCING_BUFFER_START(Chip)
            UNITY_DEFINE_INSTANCED_PROP(float4, _Corners01)
            UNITY_DEFINE_INSTANCED_PROP(float4, _Corners23)
            UNITY_DEFINE_INSTANCED_PROP(float4, _Corners45)
            UNITY_DEFINE_INSTANCED_PROP(float4, _Corners67)
            UNITY_DEFINE_INSTANCED_PROP(float4, _ChipColor)
        UNITY_INSTANCING_BUFFER_END(Chip)

        float2 Corner(float index)
        {
            float4 low = index < 1.5 ? UNITY_ACCESS_INSTANCED_PROP(Chip, _Corners01) : UNITY_ACCESS_INSTANCED_PROP(Chip, _Corners23);
            float4 high = index < 5.5 ? UNITY_ACCESS_INSTANCED_PROP(Chip, _Corners45) : UNITY_ACCESS_INSTANCED_PROP(Chip, _Corners67);
            float4 pair = index < 3.5 ? low : high;
            return frac(index * 0.5) < 0.25 ? pair.xy : pair.zw;
        }

        void ShapeChip(inout Attributes input)
        {
            input.positionOS.xy = Corner(input.positionOS.x);
            float2 edge = Corner(input.normalOS.y) - Corner(input.normalOS.x);
            bool cap = input.normalOS.x == input.normalOS.y;
            input.normalOS = cap ? float3(0, 0, -1) : float3(edge.y, -edge.x, 0);
        }
    #endif
        ENDHLSL

        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma shader_feature_local_vertex _CHIPS
            #pragma multi_compile_instancing

            float4 _RadialHole;  // xy = centre, z = reach
            half4 _RadialGlow;   // light colour, already scaled by its strength

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                nointerpolation half3 albedo : TEXCOORD2;
                nointerpolation half3 light : TEXCOORD3;
            };

            Varyings vert(Attributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                half3 albedo = _BaseColor.rgb;
            #if defined(_CHIPS)
                ShapeChip(input);
                albedo = UNITY_ACCESS_INSTANCED_PROP(Chip, _ChipColor).rgb;
            #endif

                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = SafeNormalize(TransformObjectToWorldDir(input.normalOS, false));
                output.albedo = albedo;
                // Faces are flat, so sun and ambient are the same all over a face.
                half up = output.normalWS.y;
                half3 ambient = lerp(unity_AmbientEquator.rgb, up > 0 ? unity_AmbientSky.rgb : unity_AmbientGround.rgb, abs(up));
                output.light = ambient + _MainLightColor.rgb * saturate(dot(output.normalWS, _MainLightPosition.xyz));
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                // The light floats a little in front of the hole so front faces catch it too.
                float3 toHole = float3(_RadialHole.xy, -1.2) - input.positionWS;
                float distanceSq = dot(toHole, toHole);
                float range = 1.7 * _RadialHole.z;
                half falloff = saturate(1.0 - distanceSq / (range * range));
                half facing = saturate(dot(input.normalWS, toHole * rsqrt(distanceSq)));
                half3 glow = _RadialGlow.rgb * (falloff * falloff * facing);
                return half4(input.albedo * input.light + glow * (0.35 + 0.65 * input.albedo), 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ColorMask 0

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma shader_feature_local_vertex _CHIPS
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            // No shadow bias: only the far back wall receives shadows, so nothing can shadow itself.
            float4 vert(Attributes input) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(input);
            #if defined(_CHIPS)
                ShapeChip(input);
            #endif
                return ApplyShadowClamping(TransformObjectToHClip(input.positionOS));
            }

            half4 frag() : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }
    }
}
