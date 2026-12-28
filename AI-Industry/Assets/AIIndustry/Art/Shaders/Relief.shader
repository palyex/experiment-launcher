// Collines et montagnes autour du quartier : herbe en bas, forêt, roche sur les pentes, neige en haut.
// La couleur des sommets vient de LandscapeBuilder : rouge = part de sous-bois, vert = ombre des creux.
Shader "AI Industry/Relief"
{
    Properties
    {
        _Grass ("Herbe", 2D) = "white" {}
        _Soil ("Sous-bois", 2D) = "white" {}
        _Rock ("Roche", 2D) = "gray" {}
        _GrassTint ("Teinte de l'herbe", Color) = (0.83, 0.89, 0.75, 1)
        _SoilTint ("Teinte du sous-bois", Color) = (0.55, 0.66, 0.42, 1)
        _RockTint ("Teinte de la roche", Color) = (0.86, 0.88, 0.92, 1)
        _SnowTint ("Teinte de la neige", Color) = (0.93, 0.95, 1, 1)
        _SnowLine ("Limite de la neige (m)", Float) = 92
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry+10" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _GrassTint, _SoilTint, _RockTint, _SnowTint;
            float _SnowLine;
        CBUFFER_END
        TEXTURE2D(_Grass); TEXTURE2D(_Soil); TEXTURE2D(_Rock); SAMPLER(sampler_Grass);

        struct Attributes { float4 position : POSITION; float3 normal : NORMAL; half4 color : COLOR; };
        struct Varyings { float4 position : SV_POSITION; float3 world : TEXCOORD0; half3 normal : TEXCOORD1; half2 ground : TEXCOORD2; };

        Varyings Common(Attributes v)
        {
            Varyings o;
            o.world = TransformObjectToWorld(v.position.xyz);
            o.normal = TransformObjectToWorldNormal(v.normal);
            o.position = TransformWorldToHClip(o.world);
            o.ground = v.color.rg;
            return o;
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

            // Deux échelles mêlées : de loin, la répétition de l'image ne se voit plus.
            half3 Flat(TEXTURE2D(map), float2 at, float near)
            {
                half3 detail = SAMPLE_TEXTURE2D(map, sampler_Grass, at).rgb, wide = SAMPLE_TEXTURE2D(map, sampler_Grass, at * 0.083 + 0.37).rgb;
                return lerp(wide, lerp(detail, wide, 0.4), near);
            }

            half4 Fragment(Varyings i) : SV_Target
            {
                half3 normal = normalize(i.normal), view = GetWorldSpaceNormalizeViewDir(i.world);
                float near = saturate(1 - distance(i.world, _WorldSpaceCameraPos) / 160);
                half3 grass = Flat(_Grass, i.world.xz * 0.25, near) * _GrassTint.rgb, soil = Flat(_Soil, i.world.xz * 0.2, near) * _SoilTint.rgb;

                // Roche : projetée selon les trois axes, puis à grande échelle pour dessiner des falaises.
                half3 side = pow(abs(normal), 4);
                side /= side.x + side.y + side.z;
                #define ROCK(k) (SAMPLE_TEXTURE2D(_Rock, sampler_Grass, i.world.zy * k).rgb * side.x + SAMPLE_TEXTURE2D(_Rock, sampler_Grass, i.world.xz * k).rgb * side.y + SAMPLE_TEXTURE2D(_Rock, sampler_Grass, i.world.xy * k).rgb * side.z)
                half3 broad = ROCK(0.021), rock = lerp(broad, ROCK(0.16), near * 0.6) * _RockTint.rgb;
                half rough = dot(broad, 0.333) * 2 - 1;

                half3 albedo = lerp(grass, soil, saturate(i.ground.x * 1.3 + rough * 0.4));
                half steep = smoothstep(0.8, 0.62, normal.y + rough * 0.12), high = smoothstep(_SnowLine * 0.55, _SnowLine * 0.95, i.world.y + rough * 26);
                albedo = lerp(albedo, rock, saturate(max(steep, high)));
                half snow = smoothstep(-6, 12, i.world.y - _SnowLine + rough * 34) * smoothstep(0.52, 0.74, normal.y + rough * 0.1);
                albedo = lerp(albedo, _SnowTint.rgb, snow) * lerp(0.62, 1, i.ground.y);

                InputData inputData = (InputData)0;
                inputData.positionWS = i.world;
                inputData.normalWS = normal;
                inputData.viewDirectionWS = view;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.position);
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.world));
                half3 color = albedo * (SampleSH(normal) + sun.color * (saturate(dot(normal, sun.direction)) * sun.shadowAttenuation));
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
            #pragma vertex Common
            #pragma fragment Fragment
            half4 Fragment(Varyings i) : SV_Target { return i.position.z; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }

            HLSLPROGRAM
            #pragma vertex Common
            #pragma fragment Fragment
            half4 Fragment(Varyings i) : SV_Target { return half4(NormalizeNormalPerPixel(i.normal), 0); }
            ENDHLSL
        }
    }
}
