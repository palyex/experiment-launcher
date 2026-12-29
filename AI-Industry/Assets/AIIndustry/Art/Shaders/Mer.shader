// La mer des îles : eau claire sur le sable, turquoise puis bleue au large, écume au bord et sur les crêtes.
// Les trois grandes vagues sont celles de SeaView.cs : les bateaux montent sur ce que l'on voit.
Shader "AI Industry/Mer"
{
    Properties
    {
        _Shallow ("Eau peu profonde", Color) = (0.2, 0.72, 0.7, 1)
        _Middle ("Eau moyenne", Color) = (0.03, 0.42, 0.52, 1)
        _Deep ("Large", Color) = (0.008, 0.19, 0.33, 1)
        _Ripples ("Rides", 2D) = "bump" {}
        _Foam ("Écume", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-60" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite On
            Cull Off

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Shallow, _Middle, _Deep;
            CBUFFER_END
            TEXTURE2D(_Ripples); SAMPLER(sampler_Ripples);
            TEXTURE2D(_Foam); SAMPLER(sampler_Foam);
            float _MerTemps, _QuartierVent;
            float4 _MerRaz; // raz-de-marée : sens (x, z), position de la crête, hauteur

            struct Attributes { float4 position : POSITION; };
            struct Varyings { float4 position : SV_POSITION; float3 world : TEXCOORD0; half3 slope : TEXCOORD1; }; // slope.z : écume de la crête

            // Hauteur, et pente en x et z
            float3 Wave(float2 at, float2 way, float size, float tall, float speed)
            {
                float k = 6.2831853 / size, phase = (dot(at, way) - speed * _MerTemps) * k;
                return float3(tall * sin(phase), way * (tall * k * cos(phase)));
            }

            // Mêmes nombres que SeaView.SurgeAt. Hauteur, puis distance devant la crête.
            float2 Surge(float2 at)
            {
                float2 from = at - float2(20, -13.4);
                float ahead = dot(from, _MerRaz.xy) - _MerRaz.z, wide = ahead > 0 ? 8 : 34;
                float shape = exp(-ahead * ahead / (wide * wide)) - 0.22 * exp(-(ahead - 30) * (ahead - 30) / 200);
                return float2(_MerRaz.w * shape * lerp(0.45, 1, smoothstep(0.95, 1.7, length(from / float2(100, 58)))), ahead);
            }

            Varyings Vertex(Attributes v)
            {
                Varyings o;
                o.world = TransformObjectToWorld(v.position.xyz);
                float3 w = Wave(o.world.xz, float2(0.86, 0.51), 31, 0.11, 3.4) + Wave(o.world.xz, float2(-0.42, 0.91), 17, 0.06, 2.6) + Wave(o.world.xz, float2(0.97, -0.24), 9.5, 0.035, 2);
                float calm = saturate(1 - distance(o.world.xz, _WorldSpaceCameraPos.xz) / 420); // au loin la grille est trop large pour elles
                o.world.y += w.x * calm;
                o.slope = half3(w.yz * calm, 0);
                if (_MerRaz.w > 0)
                {
                    float2 surge = Surge(o.world.xz);
                    o.slope.xy += (half2)(_MerRaz.xy * (Surge(o.world.xz + _MerRaz.xy).x - surge.x));
                    o.slope.z = saturate(_MerRaz.w) * (surge.y > 0 ? exp(-surge.y * surge.y / 16) : exp(-surge.y * surge.y / 160));
                    o.world.y += surge.x;
                }
                o.position = TransformWorldToHClip(o.world);
                return o;
            }

            half2 Ripple(float2 at) { return UnpackNormal(SAMPLE_TEXTURE2D(_Ripples, sampler_Ripples, at)).xy; }

            half4 Fragment(Varyings i, half face : VFACE) : SV_Target
            {
                float3 toEye = _WorldSpaceCameraPos - i.world;
                float away = length(toEye);
                half3 view = toEye / away;
                float t = _MerTemps;

                // Épaisseur d'eau derrière la surface, puis vraie profondeur sous ce point
                float2 screen = GetNormalizedScreenSpaceUV(i.position);
                float behind = LinearEyeDepth(SampleSceneDepth(screen), _ZBufferParams), here = LinearEyeDepth(i.position.z, _ZBufferParams);
                float thick = max(0, behind - here) * away / max(0.01, here), depth = thick * max(0.02, abs(view.y));

                // Rides : quatre couches qui glissent, plus fortes avec le vent. Au loin, les grandes prennent le relais.
                float2 p = i.world.xz;
                half wind = 0.55 + 0.45 * saturate(_QuartierVent), near = saturate(1 - away / 90);
                half2 small = Ripple(p * 0.31 + t * float2(0.045, 0.031)) + Ripple(p * 0.23 - t * float2(0.036, 0.05));
                half2 wide = Ripple(p * 0.047 + t * float2(0.012, 0.007)) + Ripple(p * 0.021 - t * float2(0.006, 0.01));
                half2 tilt = -i.slope.xy + (small * 0.5 * near + wide * 0.62) * wind * lerp(0.55, 0.24, saturate(away / 500));
                half3 normal = normalize(half3(tilt.x, 1, tilt.y));
                if (face < 0) normal = -normal;

                Light sun = GetMainLight(TransformWorldToShadowCoord(i.world));
                half shade = lerp(0.35, 1, sun.shadowAttenuation);
                half3 day = SampleSH(half3(0, 1, 0)) + sun.color * saturate(sun.direction.y * 1.2 + 0.05) * shade;

                // Couleur de l'eau : elle avale le rouge d'abord
                half3 body = lerp(_Shallow.rgb, _Middle.rgb, saturate(depth / 2.6));
                body = lerp(body, _Deep.rgb, smoothstep(1.2, 5.6, depth)); // au-delà, il n'y a plus de fond : la couleur doit être la même des deux côtés
                half3 water = body * day * 0.62;
                // Lumière qui traverse les crêtes à contre-jour
                water += _Shallow.rgb * sun.color * (pow(saturate(dot(-sun.direction, view) * 0.5 + 0.5), 6) * saturate(tilt.x * tilt.x + tilt.y * tilt.y + 0.1) * 0.3 * shade);

                half fresnel = 0.02 + 0.98 * pow(1 - saturate(dot(normal, view)), 5);
                half3 bounce = reflect(-view, normal);
                bounce.y = abs(bounce.y);
                half3 sky = GlossyEnvironmentReflection(bounce, 0.12 + 0.3 * saturate(away / 400), 1);
                half3 color = lerp(water, sky, fresnel * 0.92);

                // Soleil sur l'eau : des éclats près de soi, une traînée au loin
                half3 middle = normalize(sun.direction + view);
                color += sun.color * (pow(saturate(dot(normal, middle)), lerp(900, 240, saturate(away / 300))) * 3.2 * sun.shadowAttenuation);
                #if defined(_ADDITIONAL_LIGHTS)
                InputData inputData = (InputData)0;
                inputData.positionWS = i.world;
                inputData.normalizedScreenSpaceUV = screen;
                uint pixelLightCount = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(pixelLightCount)
                    Light lamp = GetAdditionalLight(lightIndex, i.world);
                    half3 half1 = normalize(lamp.direction + view);
                    color += lamp.color * lamp.distanceAttenuation * (body * saturate(lamp.direction.y) * 0.3 + pow(saturate(dot(normal, half1)), 120) * 0.6);
                LIGHT_LOOP_END
                #endif

                // Écume : une frange qui va et vient sur la plage, des traînées derrière, et des moutons quand il vente
                half grain = SAMPLE_TEXTURE2D(_Foam, sampler_Foam, p * 0.19 + small * 0.03 + t * 0.012).r, large = SAMPLE_TEXTURE2D(_Foam, sampler_Foam, p * 0.043 - t * 0.008).r;
                float swell = sin(t * 0.85 + large * 5 + p.x * 0.06) * 0.5 + 0.5, reach = 0.1 + 0.3 * swell;
                half edge = saturate(1 - depth / reach), lines = saturate(sin(depth * 9 - t * 1.5 + large * 6) * 1.6 - 0.9) * saturate(1 - depth / 1.1);
                half foam = smoothstep(0.35, 0.75, edge * 1.1 + grain * 0.75 - 0.25) + lines * smoothstep(0.42, 0.72, grain) * 0.75;
                foam += smoothstep(0.7, 0.88, grain * 0.6 + large * 0.55) * saturate(_QuartierVent - 0.42) * 1.5 * saturate(depth / 3);
                foam += i.slope.z * smoothstep(0.28, 0.62, grain * 0.7 + large * 0.4 + i.slope.z * 0.25) * 1.2;
                foam = saturate(foam) * saturate(1.15 - away / 420);
                color = lerp(color, (day * 0.62 + 0.03) * half3(0.96, 0.99, 1), foam * 0.92);

                half alpha = saturate(max(foam * smoothstep(0, 0.03, depth), saturate(1 - exp(-depth * 0.95) + fresnel * 0.7) * smoothstep(0, 0.07, depth)));
                color = MixFog(color, ComputeFogFactorZ0ToFar(max(-TransformWorldToView(i.world).z - _ProjectionParams.y, 0)));
                return half4(color, alpha);
            }
            ENDHLSL
        }
    }
}
