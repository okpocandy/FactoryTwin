Shader "FactoryTwin/GuardGlass"
{
    Properties
    {
        _Tint ("Glass tint and opacity", Color) = (.36, .55, .64, .14)
        _Hall ("High bay reflection", Cube) = "grey" {}
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Name "Observation glass"
            Tags { "LightMode"="UniversalForwardOnly" }
            Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.0
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
            CBUFFER_END
            TEXTURECUBE(_Hall);
            SAMPLER(sampler_Hall);

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
            };

            Varyings Vert(float3 positionOS : POSITION, float3 normalOS : NORMAL)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(positionOS);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(normalOS);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half3 n = normalize(input.normalWS);
                half3 view = GetWorldSpaceNormalizeViewDir(input.positionWS);
                half edge = 1.0h - saturate(dot(view, n));
                half fresnel = edge * edge * edge;
                half3 reflection = SAMPLE_TEXTURECUBE_LOD(_Hall, sampler_Hall, reflect(-view, n), 1.8).rgb;
                half3 colour = _Tint.rgb * .51h + reflection * (.17h + .31h * fresnel);
                return half4(colour, _Tint.a + .33h * fresnel);
            }
            ENDHLSL
        }
    }
}
