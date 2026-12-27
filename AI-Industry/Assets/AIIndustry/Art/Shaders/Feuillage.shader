// Feuillage découpé : vent, lumière douce et transparence des feuilles.
// La couleur des sommets vient de Blender (Outils/blender/exterieur.py) : rouge = ombre, vert = souplesse.
Shader "AI Industry/Feuillage"
{
    Properties
    {
        [MainTexture] _BaseMap ("Image", 2D) = "white" {}
        [MainColor] _BaseColor ("Teinte", Color) = (1, 1, 1, 1)
        _Cutoff ("Découpe", Range(0, 1)) = 0.4
        _Translucency ("Lumière à travers", Range(0, 1)) = 0.6
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "TransparentCutout" "Queue" = "AlphaTest" }
        Cull Off

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor;
            half _Cutoff, _Translucency;
        CBUFFER_END
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        float _QuartierVent; // réglé par SkyView

        struct Attributes { float4 position : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; half4 color : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
        struct Varyings { float4 position : SV_POSITION; float2 uv : TEXCOORD0; float3 world : TEXCOORD1; half3 normal : TEXCOORD2; half2 shade : TEXCOORD3; UNITY_VERTEX_INPUT_INSTANCE_ID };

        float3 Sway(float3 world, half flexibility)
        {
            float strength = 0.35 + _QuartierVent;
            float gust = sin(_Time.y * 0.9 + world.x * 0.18 + world.z * 0.11), flutter = sin(_Time.y * 5.3 + world.x * 2.7 + world.y * 3.1 + world.z * 2.2);
            return world + float3(gust * 0.06 + flutter * 0.018, flutter * 0.012, gust * 0.03 - flutter * 0.012) * flexibility * strength;
        }

        Varyings Common(Attributes v)
        {
            Varyings o = (Varyings)0;
            UNITY_SETUP_INSTANCE_ID(v);
            UNITY_TRANSFER_INSTANCE_ID(v, o);
            o.world = Sway(TransformObjectToWorld(v.position.xyz), v.color.g);
            o.normal = TransformObjectToWorldNormal(v.normal);
            o.position = TransformWorldToHClip(o.world);
            o.uv = v.uv;
            o.shade = v.color.rg;
            return o;
        }

        half4 Cut(float2 uv)
        {
            half4 color = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv) * _BaseColor;
            clip(color.a - _Cutoff);
            return color;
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
            #pragma multi_compile_instancing
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"

            half3 Lit(Light light, half3 normal, half3 view, half3 albedo, half shade)
            {
                half wrapped = saturate(dot(normal, light.direction) * 0.65 + 0.35);
                half through = pow(saturate(dot(-view, light.direction) * 0.6 + 0.4), 3) * _Translucency;
                half3 color = albedo * wrapped + albedo * half3(0.85, 0.95, 0.4) * through * 0.38;
                return color * light.color * (light.distanceAttenuation * light.shadowAttenuation * lerp(0.55, 1, shade));
            }

            half4 Fragment(Varyings i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                half3 albedo = Cut(i.uv).rgb * lerp(0.5, 1, i.shade.x);
                half3 normal = normalize(i.normal), view = GetWorldSpaceNormalizeViewDir(i.world);
                InputData inputData = (InputData)0;
                inputData.positionWS = i.world;
                inputData.normalWS = normal;
                inputData.viewDirectionWS = view;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.position);

                half3 color = albedo * SampleSH(normal) * i.shade.x;
                color += Lit(GetMainLight(TransformWorldToShadowCoord(i.world)), normal, view, albedo, i.shade.x);
                #if defined(_ADDITIONAL_LIGHTS)
                uint pixelLightCount = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(pixelLightCount)
                    color += Lit(GetAdditionalLight(lightIndex, i.world), normal, view, albedo, i.shade.x);
                LIGHT_LOOP_END
                #endif
                color = MixFog(color, ComputeFogFactorZ0ToFar(max(-TransformWorldToView(i.world).z - _ProjectionParams.y, 0)));
                return half4(color, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ColorMask 0

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection, _LightPosition;

            Varyings Vertex(Attributes v)
            {
                Varyings o = Common(v);
                #if defined(_CASTING_PUNCTUAL_LIGHT_SHADOW)
                float3 light = normalize(_LightPosition - o.world);
                #else
                float3 light = _LightDirection;
                #endif
                o.position = ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(o.world, o.normal, light)));
                return o;
            }

            half4 Fragment(Varyings i) : SV_Target { Cut(i.uv); return 0; }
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
            #pragma multi_compile_instancing
            half4 Fragment(Varyings i) : SV_Target { Cut(i.uv); return i.position.z; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }

            HLSLPROGRAM
            #pragma vertex Common
            #pragma fragment Fragment
            #pragma multi_compile_instancing
            half4 Fragment(Varyings i) : SV_Target { Cut(i.uv); return half4(NormalizeNormalPerPixel(i.normal), 0); }
            ENDHLSL
        }
    }
}
