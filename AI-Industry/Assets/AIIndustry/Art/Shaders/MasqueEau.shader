// Surface invisible posée dans la coque des bateaux : elle remplit la profondeur juste avant la mer, qui ne se dessine donc pas dedans.
Shader "AI Industry/Masque Eau"
{
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-61" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            ColorMask 0
            ZWrite On
            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float4 Vertex(float4 position : POSITION) : SV_POSITION { return TransformObjectToHClip(position.xyz); }
            half4 Fragment() : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
