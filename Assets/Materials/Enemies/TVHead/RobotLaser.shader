Shader "Last Vacancy/CRT Laser"
{
    Properties
    {
        [HDR] _EmissionColor ("Emission", Color) = (6, 0.45, 0.1, 1)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Blend One One
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _EmissionColor;
            CBUFFER_END

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings Vert(float3 positionOS : POSITION, float2 uv : TEXCOORD0)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(positionOS);
                output.uv = uv;
                return output;
            }

            float Noise(float x)
            {
                float cell = floor(x);
                float2 hashes = frac(sin(float2(cell, cell + 1.0) * 127.1) * 43758.5453);
                return lerp(hashes.x, hashes.y, smoothstep(0.0, 1.0, frac(x)));
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float x = input.uv.x;
                float y = input.uv.y * 2.0 - 1.0;
                float t = _Time.y;
                float grain = Noise(x * 5.0 - t * 4.0);
                float axis = y - .06 * (Noise(x * 2.0 + t * 2.0) - .5);
                float core = exp2(-100.0 * axis * axis);
                float halo = exp2(-6.5 * y * y) * (1.0 - smoothstep(.7, 1.0, abs(y)));
                float filament = abs(y) - (.28 + .12 * grain);
                float staticLine = exp2(-380.0 * filament * filament) * grain;
                half3 rgb = _EmissionColor.rgb * (halo * .42 + staticLine * .5 + core);
                rgb += half3(1, .7, .4) * (_EmissionColor.r * core * .5);
                return half4(rgb, 0);
            }
            ENDHLSL
        }
    }
}
