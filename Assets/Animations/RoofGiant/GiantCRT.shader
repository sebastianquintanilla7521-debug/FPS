Shader "Motel/Giant CRT"
{
    Properties
    {
        _BaseMap ("CRT artwork", 2D) = "white" {}
        [HDR] _BaseColor ("Phosphor", Color) = (3,0.08,0.04,1)
        _Contrast ("Contrast", Range(0.6,2)) = 1.18
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            float4 _BaseColor;
            float _Contrast;
            CBUFFER_END
            struct Input { float4 position : POSITION; float2 uv : TEXCOORD0; };
            struct Output { float4 position : SV_POSITION; float2 uv : TEXCOORD0; };
            Output Vert(Input v)
            {
                Output o;
                o.position = TransformObjectToHClip(v.position.xyz);
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                return o;
            }
            half4 Frag(Output i) : SV_Target
            {
                half3 artwork = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb;
                half signal = pow(saturate(max(artwork.r, max(artwork.g, artwork.b))), _Contrast);
                return half4(signal * _BaseColor.rgb, 1);
            }
            ENDHLSL
        }
    }
}
