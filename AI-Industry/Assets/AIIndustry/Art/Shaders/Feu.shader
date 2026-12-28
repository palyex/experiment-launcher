// Flammes de cheminée dessinées par le calcul : du bruit qui monte, rouge au bord et jaune au cœur.
Shader "AI Industry/Feu"
{
    Properties { _Strength ("Force", Float) = 2.6 }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent" "IgnoreProjector" = "True" }
        Blend One One
        ZWrite Off Cull Off

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Strength;
            CBUFFER_END

            struct Attributes { float4 position : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 position : SV_POSITION; float2 uv : TEXCOORD0; float seed : TEXCOORD1; };

            Varyings Vertex(Attributes v)
            {
                Varyings o;
                float3 world = TransformObjectToWorld(v.position.xyz);
                o.position = TransformWorldToHClip(world);
                o.uv = v.uv;
                o.seed = dot(TransformObjectToWorldNormal(float3(0, 0, 1)), float3(3.1, 0, 7.7));
                return o;
            }

            float Hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            float Noise(float2 p)
            {
                float2 cell = floor(p), f = frac(p);
                f = f * f * (3 - 2 * f);
                return lerp(lerp(Hash(cell), Hash(cell + float2(1, 0)), f.x), lerp(Hash(cell + float2(0, 1)), Hash(cell + 1), f.x), f.y);
            }

            half4 Fragment(Varyings i) : SV_Target
            {
                float2 p = float2(i.uv.x * 5 + i.seed, i.uv.y * 4 - _Time.y * 2.4);
                float flow = Noise(p) * 0.6 + Noise(p * 2.1 + 5) * 0.3 + Noise(p * 4.3) * 0.1;
                float side = abs(i.uv.x + (flow - 0.5) * 0.3 * i.uv.y - 0.5) * 2;
                float body = saturate(1 - side * (0.95 + i.uv.y * 0.9)) * saturate(1.15 - i.uv.y * (0.75 + flow * 1.05));
                float heat = smoothstep(0.08, 0.75, body * (0.6 + flow));
                half3 color = lerp(half3(0.75, 0.09, 0.01), half3(1, 0.66, 0.2), smoothstep(0.15, 0.85, heat)) * heat * smoothstep(0, 0.08, i.uv.y);
                return half4(color * _Strength, 1);
            }
            ENDHLSL
        }
    }
}
