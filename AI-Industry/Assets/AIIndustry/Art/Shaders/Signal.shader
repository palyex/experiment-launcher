// Faisceau de lumière qui signale un lieu : s'efface en hauteur et de face, avec une onde lente qui monte.
Shader "AI Industry/Signal"
{
    Properties
    {
        [HDR] _Color ("Couleur", Color) = (1, 0.6, 0.2, 0.5)
        _Height ("Hauteur (m)", Float) = 22
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent+5" "IgnoreProjector" = "True" }
        Blend SrcAlpha One
        ZWrite Off Cull Off

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float _Height;
            CBUFFER_END

            struct Attributes { float4 position : POSITION; float3 normal : NORMAL; };
            struct Varyings { float4 position : SV_POSITION; float3 world : TEXCOORD0; half3 normal : TEXCOORD1; float height : TEXCOORD2; };

            Varyings Vertex(Attributes v)
            {
                Varyings o;
                o.world = TransformObjectToWorld(v.position.xyz);
                o.position = TransformWorldToHClip(o.world);
                o.normal = TransformObjectToWorldNormal(v.normal);
                o.height = v.position.y / _Height;
                return o;
            }

            half4 Fragment(Varyings i) : SV_Target
            {
                half facing = abs(dot(normalize(i.normal.xz), normalize(GetWorldSpaceViewDir(i.world).xz)));
                half fade = pow(saturate(1 - i.height), 2.2), wave = 0.78 + 0.22 * sin((i.height * 9 - _Time.y * 0.9) * TWO_PI);
                // Tout près, il s'efface : on voit la porte et ce que l'on fait.
                half near = lerp(0.12, 1, smoothstep(3, 14, distance(i.world.xz, _WorldSpaceCameraPos.xz)));
                return half4(_Color.rgb, _Color.a * fade * wave * facing * facing * near);
            }
            ENDHLSL
        }
    }
}
