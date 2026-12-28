// Neige sur les routes : un tapis posé sur la chaussée, dont l'épaisseur vient de SnowyRoads.
// _NeigeCarte retient la neige tombée au moment du dernier passage ; épaisseur = _NeigeEtat.x - valeur retenue.
Shader "AI Industry/NeigeRoute"
{
    Properties
    {
        _Snow ("Neige", 2D) = "white" {}
        _Tint ("Teinte", Color) = (0.93, 0.95, 1, 1)
    }
    SubShader
    {
        Tags { "RenderType" = "TransparentCutout" "RenderPipeline" = "UniversalPipeline" "Queue" = "AlphaTest" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _Tint;
        CBUFFER_END
        TEXTURE2D(_Snow); SAMPLER(sampler_Snow);
        TEXTURE2D(_NeigeCarte);
        float4 _NeigeZone, _NeigeEtat;

        struct Attributes { float4 position : POSITION; float2 uv : TEXCOORD0; };
        struct Varyings { float4 position : SV_POSITION; float3 world : TEXCOORD0; half edge : TEXCOORD1; };

        float Hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
        float Noise(float2 p)
        {
            float2 i = floor(p), f = frac(p);
            f = f * f * (3 - 2 * f);
            return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + 1), f.x), f.y);
        }

        // Épaisseur, de 0 à 1. Les bords du dégagé sont irréguliers, comme après une vraie lame.
        float Depth(float2 at)
        {
            float2 jag = (float2(Noise(at * 2.3), Noise(at * 2.3 + 19.7)) - 0.5) * 0.24;
            float kept = SAMPLE_TEXTURE2D_LOD(_NeigeCarte, sampler_LinearClamp, (at + jag - _NeigeZone.xy) * _NeigeZone.zw, 0).r;
            return saturate(_NeigeEtat.x - kept) * _NeigeEtat.y;
        }

        // Congères molles poussées par le vent : l'épaisseur n'est jamais tout à fait la même.
        float Height(float2 at)
        {
            float depth = Depth(at);
            return depth * _NeigeEtat.z * (0.7 + 0.45 * Noise(at * 0.55) + 0.12 * Noise(at * 3.1));
        }

        Varyings Common(Attributes v)
        {
            Varyings o;
            o.world = TransformObjectToWorld(v.position.xyz);
            o.edge = saturate(v.uv.x);
            o.world.y += Height(o.world.xz) * o.edge - 0.012;
            o.position = TransformWorldToHClip(o.world);
            return o;
        }

        // Une neige fine laisse voir la chaussée par plaques.
        void Hole(float3 world)
        {
            clip(Depth(world.xz) - 0.015 - 0.16 * Noise(world.xz * 5.5) * Noise(world.xz * 1.3 + 7));
        }

        half3 SnowNormal(float2 at)
        {
            const float e = 0.12;
            float here = Height(at);
            return normalize(half3(here - Height(at + float2(e, 0)), e, here - Height(at + float2(0, e))));
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Common
            #pragma fragment Fragment
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"

            half4 Fragment(Varyings i) : SV_Target
            {
                Hole(i.world);
                float depth = Depth(i.world.xz);
                half3 normal = SnowNormal(i.world.xz), view = GetWorldSpaceNormalizeViewDir(i.world);
                half3 grain = SAMPLE_TEXTURE2D(_Snow, sampler_Snow, i.world.xz * 0.45).rgb, wide = SAMPLE_TEXTURE2D(_Snow, sampler_Snow, i.world.xz * 0.07).rgb;
                half3 albedo = lerp(grain, wide, 0.45) * _Tint.rgb;
                // Tassée ou fondue, elle se mêle au sel et au gris de la route.
                albedo *= lerp(half3(0.6, 0.64, 0.7), 1, smoothstep(0.05, 0.42, depth));

                InputData inputData = (InputData)0;
                inputData.positionWS = i.world;
                inputData.normalWS = normal;
                inputData.viewDirectionWS = view;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.position);
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.world));
                half facing = dot(normal, sun.direction);
                // La lumière traverse un peu la neige : les creux restent bleutés, jamais noirs.
                half3 lit = SampleSH(normal) + sun.color * sun.shadowAttenuation * lerp(saturate(facing), saturate(facing * 0.6 + 0.4) * half3(0.72, 0.84, 1), 0.3);
                half3 color = albedo * lit;
                float2 cell = floor(i.world.xz * 90);
                half spark = step(0.9965, Hash(cell + floor(dot(view, half3(23, 41, 17))))) * saturate(1 - distance(i.world, _WorldSpaceCameraPos) / 9);
                color += spark * sun.color * sun.shadowAttenuation * 0.5;
                #if defined(_ADDITIONAL_LIGHTS)
                uint pixelLightCount = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(pixelLightCount)
                    Light light = GetAdditionalLight(lightIndex, i.world);
                    color += albedo * light.color * (saturate(dot(normal, light.direction)) * light.distanceAttenuation * light.shadowAttenuation);
                LIGHT_LOOP_END
                #endif
                color = MixFog(color, ComputeFogFactorZ0ToFar(max(-TransformWorldToView(i.world).z - _ProjectionParams.y, 0)));
                return half4(color, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Common
            #pragma fragment Fragment
            half4 Fragment(Varyings i) : SV_Target { Hole(i.world); return i.position.z; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Common
            #pragma fragment Fragment
            half4 Fragment(Varyings i) : SV_Target { Hole(i.world); return half4(SnowNormal(i.world.xz), 0); }
            ENDHLSL
        }
    }
}
