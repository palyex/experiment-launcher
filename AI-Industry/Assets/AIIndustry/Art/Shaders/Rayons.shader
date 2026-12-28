// Lumière volumétrique : on avance le long du regard et on ajoute la lumière que l'air renvoie, sauf à l'ombre.
Shader "Hidden/AI Industry/Rayons"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        ZTest Always ZWrite Off Cull Off

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
        ENDHLSL

        Pass
        {
            Name "Rayons"

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Fragment
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            #define STEPS 24
            #define REACH 46.0

            float _AirDensite; // réglé par SkyView
            float _AirLampes;

            static const float Order[16] = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };

            // L'air renvoie surtout la lumière vers l'avant : les rayons brillent quand on regarde vers le soleil.
            float Phase(float towards)
            {
                const float g = 0.72;
                return 0.055 + 0.6 * (1 - g * g) / (12.566 * pow(abs(1 + g * g - 2 * g * towards), 1.5));
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                float2 uv = input.texcoord;
                float depth = SampleSceneDepth(uv);
                #if !UNITY_REVERSED_Z
                depth = lerp(UNITY_NEAR_CLIP_VALUE, 1, depth);
                #endif
                float3 end = ComputeWorldSpacePosition(uv, depth, UNITY_MATRIX_I_VP), start = _WorldSpaceCameraPos, ray = end - start;
                float reach = length(ray);
                ray /= max(reach, 1e-4);
                reach = min(reach, REACH);

                // Chaque pixel d'un carré de 4 × 4 part un peu plus loin ; le lissage réunit ensuite les seize.
                uint2 cell = uint2(input.positionCS.xy) & 3;
                float jitter = (Order[cell.y * 4 + cell.x] + 0.5) / 16;
                Light sun = GetMainLight();
                float3 sunLight = sun.color * Phase(dot(ray, sun.direction)), total = 0;
                InputData inputData = (InputData)0;
                inputData.normalizedScreenSpaceUV = uv;

                float before = 0;
                [loop] for (int i = 0; i < STEPS; i++)
                {
                    float at = reach * pow((i + jitter) / STEPS, 1.5), after = reach * pow((i + 1.0) / STEPS, 1.5), width = after - before;
                    before = after;
                    float3 p = start + ray * at;
                    float3 light = sunLight * MainLightRealtimeShadow(TransformWorldToShadowCoord(p));
                    #if defined(_ADDITIONAL_LIGHTS)
                    inputData.positionWS = p;
                    uint count = GetAdditionalLightsCount();
                    LIGHT_LOOP_BEGIN(count)
                        Light lamp = GetAdditionalPerObjectLight(lightIndex, p);
                        light += lamp.color * (min(lamp.distanceAttenuation, 0.35) * Phase(dot(ray, lamp.direction)) * _AirLampes);
                    LIGHT_LOOP_END
                    #endif
                    // L'air est plus épais près du sol.
                    total += light * (width * lerp(1, 0.35, saturate(p.y / 14)));
                }
                return half4(min(total * _AirDensite, 4), 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "Lissage"
            Blend One One

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Fragment

            half4 Fragment(Varyings input) : SV_Target
            {
                float2 uv = input.texcoord, texel = _BlitTexture_TexelSize.xy;
                float here = LinearEyeDepth(SampleSceneDepth(uv), _ZBufferParams), weights = 1e-4;
                float2 corner = (floor(uv * _BlitTexture_TexelSize.zw - 0.5) + 0.5) * texel;
                half3 total = 0;
                for (int y = -1; y <= 2; y++)
                    for (int x = -1; x <= 2; x++)
                    {
                        float2 at = corner + float2(x, y) * texel;
                        // Un pixel d'un autre objet ne compte pas : les contours restent nets.
                        float there = LinearEyeDepth(SampleSceneDepth(at), _ZBufferParams), weight = 1 / (0.04 + abs(there - here) / max(here, 0.5));
                        total += SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_PointClamp, at, 0).rgb * weight;
                        weights += weight;
                    }
                return half4(total / weights, 0);
            }
            ENDHLSL
        }
    }
}
