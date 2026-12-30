// Throwaway spike: positions and normals per vertex and frame are read from textures.
Shader "Spike/VertexAnimation"
{
    Properties
    {
        _BaseColor ("Colour", Color) = (0.2, 0.35, 0.8, 1)
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

        TEXTURE2D(_Positions);
        TEXTURE2D(_Normals);
        float4 _BaseColor;
        float _FrameCount;

        struct Attributes
        {
            uint vertex : SV_VertexID;
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };

        void Animate(uint vertex, out float3 positionWS, out float3 normalWS)
        {
            // Each instance starts at its own point of the cycle.
            float3 origin = TransformObjectToWorld(float3(0, 0, 0));
            float phase = frac(_Time.y * 1.5 + frac(sin(dot(origin.xz, float2(12.99, 78.23))) * 43758.5));
            float frame = phase * _FrameCount;
            int first = (int)frame % (int)_FrameCount;
            int second = (first + 1) % (int)_FrameCount;
            float blend = frac(frame);
            float3 position = lerp(LOAD_TEXTURE2D(_Positions, int2(vertex, first)).xyz,
                LOAD_TEXTURE2D(_Positions, int2(vertex, second)).xyz, blend);
            float3 normal = LOAD_TEXTURE2D(_Normals, int2(vertex, first)).xyz;
            positionWS = TransformObjectToWorld(position);
            normalWS = TransformObjectToWorldNormal(normal);
        }
        ENDHLSL

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile_instancing
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                Animate(input.vertex, output.positionWS, output.normalWS);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                Light light = GetMainLight(TransformWorldToShadowCoord(input.positionWS));
                half diffuse = saturate(dot(normalize(input.normalWS), light.direction)) * light.shadowAttenuation;
                return half4(_BaseColor.rgb * (0.35 + diffuse * light.color), 1);
            }
            ENDHLSL
        }

        Pass
        {
            Tags { "LightMode" = "ShadowCaster" }
            ColorMask 0

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;

            float4 Vertex(Attributes input) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(input);
                float3 positionWS, normalWS;
                Animate(input.vertex, positionWS, normalWS);
                return TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, _LightDirection));
            }

            half4 Fragment() : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
