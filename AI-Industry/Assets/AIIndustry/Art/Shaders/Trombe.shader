// Trombe d'eau : du bruit enroulé autour d'un entonnoir, qui tourne et monte. Les bords se fondent dans le ciel.
Shader "AI Industry/Trombe"
{
    Properties
    {
        _Densite ("Densité", Float) = 1
        _Tour ("Vitesse", Float) = 1
        _Force ("Force", Range(0, 1)) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent-10" "IgnoreProjector" = "True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off Cull Off

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Densite, _Tour, _Force;
            CBUFFER_END

            struct Attributes { float4 position : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; };
            struct Varyings { float4 position : SV_POSITION; float2 uv : TEXCOORD0; float3 world : TEXCOORD1; half3 normal : TEXCOORD2; };

            Varyings Vertex(Attributes v)
            {
                Varyings o;
                float up = v.uv.y, t = _Time.y;
                float3 at = v.position.xyz;
                at.xz *= lerp(0.35, 1, _Force); // elle s'épaissit en se formant
                // La colonne ondule, de plus en plus vers le milieu ; le pied reste sur l'eau.
                float bend = up * (1.15 - up * 0.6);
                at.xz += float2(sin(up * 4.2 - t * 0.7) * 6 + sin(up * 9 + t * 1.1) * 1.6, cos(up * 3.6 - t * 0.55) * 5) * bend;
                o.world = TransformObjectToWorld(at);
                o.position = TransformWorldToHClip(o.world);
                o.normal = TransformObjectToWorldNormal(v.normal);
                o.uv = v.uv;
                return o;
            }

            float Hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            // Bruit qui se referme sur lui-même tous les « wrap » carreaux, en x
            float Noise(float2 p, float wrap)
            {
                float2 cell = floor(p), f = frac(p);
                f = f * f * (3 - 2 * f);
                float a = fmod(fmod(cell.x, wrap) + wrap, wrap), b = fmod(a + 1, wrap);
                return lerp(lerp(Hash(float2(a, cell.y)), Hash(float2(b, cell.y)), f.x), lerp(Hash(float2(a, cell.y + 1)), Hash(float2(b, cell.y + 1)), f.x), f.y);
            }

            half4 Fragment(Varyings i) : SV_Target
            {
                float up = i.uv.y, spin = i.uv.x + up * 2.4 - _Time.y * 0.55 * _Tour, rise = up * 14 - _Time.y * 1.3 * _Tour;
                float n = Noise(float2(spin * 8, rise), 8) * 0.5 + Noise(float2(spin * 16, rise * 2.3 + 7), 16) * 0.3 + Noise(float2(spin * 40, rise * 1.1 + 3), 40) * 0.2;
                half3 view = normalize(_WorldSpaceCameraPos - i.world);
                half face = abs(dot(normalize(i.normal), normalize(half3(view.x, 0, view.z) + 1e-4)));
                half soft = smoothstep(0, 0.75, face);
                // Elle descend du nuage, puis rejoint la mer.
                half grown = smoothstep(0, 0.18, up - (1 - _Force * 1.25));
                half alpha = saturate((0.32 + 1.25 * smoothstep(0.3, 0.78, n)) * soft * _Densite) * grown * smoothstep(1, 0.72, up);
                half3 day = SampleSH(half3(0, 1, 0)) + _MainLightColor.rgb * 0.45;
                half3 color = day * lerp(half3(0.3, 0.35, 0.4), half3(0.86, 0.9, 0.94), saturate(n * 1.25 - 0.12) * lerp(1, 0.55, up));
                // Moins voilée que le reste : elle doit se voir de l'île.
                half haze = 1 - ComputeFogIntensity(ComputeFogFactorZ0ToFar(max(-TransformWorldToView(i.world).z - _ProjectionParams.y, 0)));
                color = lerp(color, unity_FogColor.rgb, haze * 0.55);
                return half4(color, alpha * lerp(1, 0.75, haze));
            }
            ENDHLSL
        }
    }
}
