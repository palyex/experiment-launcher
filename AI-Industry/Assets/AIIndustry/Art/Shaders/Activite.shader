// Lumières vivantes des serveurs. Dans les modèles, une unité de texture vaut 10 cm.
// Écran = 0 : petits voyants qui clignotent chacun à son rythme. Écran = 1 : graphique de charge qui bouge.
Shader "AI Industry/Activite"
{
    Properties
    {
        [HDR] _EmissionColor ("Couleur", Color) = (1, 1, 1, 1)
        [HDR] _Second ("Seconde couleur", Color) = (1, 1, 1, 1)
        [Toggle] _Screen ("Écran", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _EmissionColor;
            half4 _Second;
            float _Screen;
        CBUFFER_END

        struct Attributes { float4 position : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
        struct Varyings { float4 position : SV_POSITION; float2 uv : TEXCOORD0; half3 normal : TEXCOORD1; };

        Varyings Vertex(Attributes v)
        {
            UNITY_SETUP_INSTANCE_ID(v);
            Varyings o;
            o.position = TransformObjectToHClip(v.position.xyz);
            o.normal = TransformObjectToWorldNormal(v.normal);
            o.uv = v.uv;
            return o;
        }
        ENDHLSL

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile_instancing

            float Hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }

            half3 Lamp(float2 uv)
            {
                float2 cell = floor(uv * 9.0); // un voyant par centimètre environ
                float pace = lerp(1.5, 9.0, Hash(cell)), beat = Hash(cell + floor(_Time.y * pace + Hash(cell.yx) * 7.0) * 0.37);
                half3 color = Hash(cell + 5.3) > 0.72 ? _Second.rgb : _EmissionColor.rgb;
                return color * (beat > 0.34 ? 1.0 : 0.08) * step(0.0001, dot(_EmissionColor.rgb, 1));
            }

            half3 Graph(float2 uv)
            {
                float2 at = float2(uv.x * 5.0, frac(uv.y)); // des barres de 2 cm, sur 10 cm de haut
                float bar = floor(at.x), time = _Time.y * 1.4;
                float load = lerp(Hash(float2(bar, floor(time))), Hash(float2(bar, floor(time) + 1)), smoothstep(0, 1, frac(time)));
                load = 0.16 + 0.6 * load * (0.6 + 0.4 * sin(bar * 0.45 + _Time.y * 0.5));
                float inside = step(0.14, frac(at.x)) * step(frac(at.x), 0.86), steps = step(0.24, frac(at.y * 14.0));
                float lit = inside * steps * step(at.y - 0.1, load) * step(0.1, at.y) * step(at.y, 0.9);
                half3 ground = _EmissionColor.rgb * (0.035 + 0.05 * step(frac(at.y * 4.0), 0.03));
                return ground + lerp(_EmissionColor.rgb, _Second.rgb, smoothstep(0.35, 0.75, at.y)) * lit * step(0.0001, dot(_EmissionColor.rgb, 1));
            }

            half4 Fragment(Varyings i) : SV_Target { return half4(_Screen > 0.5 ? Graph(i.uv) : Lamp(i.uv), 1); }
            ENDHLSL
        }

        Pass
        {
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On ColorMask R

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            half4 Fragment(Varyings i) : SV_Target { return i.position.z; }
            ENDHLSL
        }

        Pass
        {
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            half4 Fragment(Varyings i) : SV_Target { return half4(NormalizeNormalPerPixel(i.normal), 0); }
            ENDHLSL
        }
    }
}
