// Pluie sans particules : un maillage de gouttes qui tombent en boucle autour de la caméra.
// Les gouttes qui seraient à l'intérieur d'un bâtiment (_PluieAbrisMin/_PluieAbrisMax) ne sont pas dessinées.
Shader "AI Industry/Pluie"
{
    Properties
    {
        _Color ("Couleur", Color) = (0.75, 0.82, 0.9, 0.3)
        [Toggle] _Splash ("Éclaboussures au sol", Float) = 0
        [Toggle] _Flake ("Flocons de neige", Float) = 0
        _Ground ("Hauteur du sol", Float) = -0.05
        _Road ("Route : z, z, hauteur", Vector) = (0, 0, 0, 0)
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent+10" "IgnoreProjector" = "True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off Cull Off

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float _Splash, _Flake, _Ground;
                float4 _Road;
            CBUFFER_END
            float _PluieForce, _QuartierVent;
            half4 _PluieLumiere;
            float4 _PluieAbrisMin[16], _PluieAbrisMax[16];

            struct Attributes { float3 seed : POSITION; float2 corner : TEXCOORD0; float2 extra : TEXCOORD1; };
            struct Varyings { float4 position : SV_POSITION; float2 uv : TEXCOORD0; half alpha : TEXCOORD1; };

            Varyings Vertex(Attributes v)
            {
                Varyings o;
                const float3 size = float3(20, 12, 20);
                float3 eye = _WorldSpaceCameraPos, world, corner;
                float kept = step(v.extra.x, _PluieForce), alpha;
                o.uv = v.corner;
                if (_Splash > 0.5)
                {
                    float cycle = _Time.y * 2.2 + v.extra.y * 7, turn = floor(cycle), age = frac(cycle);
                    float2 jump = frac(v.seed.xz + turn * float2(0.618, 0.414));
                    world = float3(eye.x + (frac(jump.x - eye.x / 14 + 0.5) - 0.5) * 14, _Ground, eye.z + (frac(jump.y - eye.z / 14 + 0.5) - 0.5) * 14);
                    if (world.z > _Road.x && world.z < _Road.y) world.y = _Road.z;
                    float radius = lerp(0.012, 0.075, age) * (0.6 + v.extra.y * 0.7);
                    corner = world + float3(v.corner.x - 0.5, 0, v.corner.y - 0.5) * radius * 2;
                    alpha = (1 - age) * 1.6;
                }
                else if (_Flake > 0.5)
                {
                    // Flocons : ils tombent lentement, dérivent avec le vent et se balancent.
                    float turn = _Time.y * (0.5 + v.extra.y) + v.extra.y * 40;
                    float3 p = v.seed * size + float3(0.25 + _QuartierVent * 3.2, -(0.9 + v.extra.y * 0.7 + _QuartierVent * 0.8), 0.1 + _QuartierVent * 1.1) * _Time.y;
                    p += float3(sin(turn), 0, cos(turn * 0.83)) * 0.22;
                    world = eye + (frac((p - eye) / size + 0.5) - 0.5) * size;
                    float distance = length(eye - world), radius = (0.006 + 0.009 * v.extra.y * v.extra.y) + 0.0007 * distance;
                    corner = world + (unity_CameraToWorld._m00_m10_m20 * (v.corner.x - 0.5) + unity_CameraToWorld._m01_m11_m21 * (v.corner.y - 0.5)) * radius * 2;
                    alpha = smoothstep(0.3, 1.2, distance) * smoothstep(10, 6.5, distance);
                }
                else
                {
                    float3 fall = normalize(float3(0.06 + _QuartierVent * 0.16, -1, 0.03 + _QuartierVent * 0.05));
                    float speed = 11 + v.extra.y * 4;
                    float3 p = v.seed * size + fall * speed * _Time.y;
                    world = eye + (frac((p - eye) / size + 0.5) - 0.5) * size;
                    float3 toEye = eye - world;
                    float distance = length(toEye);
                    float3 side = normalize(cross(fall, toEye));
                    corner = world + side * (v.corner.x - 0.5) * (0.004 + 0.0009 * distance) + fall * (v.corner.y - 0.5) * (0.28 + 0.2 * v.extra.y);
                    alpha = smoothstep(0.5, 1.6, distance) * smoothstep(10, 7, distance) * step(_Ground, world.y);
                }
                for (int i = 0; i < 16; i++)
                    if (all(world > _PluieAbrisMin[i].xyz) && all(world < _PluieAbrisMax[i].xyz)) kept = 0;
                o.alpha = alpha;
                o.position = kept > 0.5 ? TransformWorldToHClip(corner) : float4(0, 0, -10, 1);
                return o;
            }

            half4 Fragment(Varyings i) : SV_Target
            {
                half shape;
                if (_Splash > 0.5)
                {
                    float r = length(i.uv - 0.5) * 2;
                    shape = smoothstep(1, 0.86, r) * smoothstep(0.55, 0.86, r);
                }
                else if (_Flake > 0.5) shape = smoothstep(1, 0.25, length(i.uv - 0.5) * 2);
                else shape = sin(i.uv.x * PI) * smoothstep(0, 0.5, i.uv.y) * smoothstep(1, 0.8, i.uv.y);
                return half4(_Color.rgb * _PluieLumiere.rgb, _Color.a * shape * i.alpha);
            }
            ENDHLSL
        }
    }
}
