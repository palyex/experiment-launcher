// Ciel dynamique : dégradé, soleil, lune, étoiles, nuages et collines lointaines. SkyView lui donne ses couleurs.
Shader "AI Industry/Ciel"
{
    Properties
    {
        [NoScaleOffset] _Jour ("Photo : jour", 2D) = "black" {}
        [NoScaleOffset] _Couchant ("Photo : couchant", 2D) = "black" {}
        [NoScaleOffset] _Couvert ("Photo : couvert", 2D) = "black" {}
        _Photos ("Part de chaque photo, puis rotation", Vector) = (0, 0, 0, 0)
        _Zenith ("Zénith", Color) = (0.2, 0.4, 0.75, 1)
        _Horizon ("Horizon", Color) = (0.7, 0.8, 0.9, 1)
        _SunColor ("Soleil", Color) = (1, 0.9, 0.75, 1)
        _CloudLit ("Nuage éclairé", Color) = (1, 1, 1, 1)
        _CloudShade ("Nuage à l'ombre", Color) = (0.55, 0.6, 0.68, 1)
        _Hills ("Collines", Color) = (0.35, 0.45, 0.5, 1)
        _SunDirection ("Direction du soleil", Vector) = (0, 1, 0, 0)
        _MoonDirection ("Direction de la lune", Vector) = (0, -1, 0, 0)
        _Cover ("Couverture nuageuse", Range(0, 1)) = 0.2
        _Haze ("Brume", Range(0, 1)) = 0
        _Night ("Nuit", Range(0, 1)) = 0
        _Glow ("Lueur du soleil", Range(0, 1)) = 0.5
    }
    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" }
        Cull Off ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Zenith, _Horizon, _SunColor, _CloudLit, _CloudShade, _Hills;
                float4 _SunDirection, _MoonDirection, _Photos;
                float _Cover, _Haze, _Night, _Glow;
            CBUFFER_END

            TEXTURE2D(_Jour); TEXTURE2D(_Couchant); TEXTURE2D(_Couvert);
            SAMPLER(sampler_Jour);

            struct Varyings { float4 position : SV_POSITION; float3 direction : TEXCOORD0; };

            Varyings Vertex(float4 position : POSITION)
            {
                Varyings o;
                o.position = TransformObjectToHClip(position.xyz);
                o.direction = position.xyz;
                return o;
            }

            float Hash(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
            float Hash3(float3 p) { p = frac(p * float3(0.1031, 0.1030, 0.0973)); p += dot(p, p.yxz + 33.33); return frac((p.x + p.y) * p.z); }

            float Noise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3 - 2 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + 1), f.x), f.y);
            }

            float Fbm(float2 p, int octaves)
            {
                float sum = 0, weight = 0.5;
                for (int i = 0; i < octaves; i++)
                {
                    sum += Noise(p) * weight;
                    p = mul(float2x2(0.8, 0.6, -0.6, 0.8), p) * 2.03;
                    weight *= 0.5;
                }
                return sum;
            }

            float Clouds(float2 p, int octaves)
            {
                float shape = Fbm(p + Fbm(p * 1.7 + 4.1, 3) * 0.5, octaves);
                float edge = lerp(0.72, 0.2, _Cover);
                return smoothstep(edge, edge + lerp(0.26, 0.34, _Cover), shape);
            }

            /// Ciel photographié (HDRI). L'image ne contient que la moitié haute ; son soleil est au milieu.
            half3 Photo(float3 d, out float share)
            {
                float turn = atan2(d.x, d.z) / 6.2831853 - _Photos.w;
                float2 uv = float2(frac(turn + 0.5), saturate(asin(saturate(d.y)) / 1.5707963) * 0.996 + 0.002);
                half3 color = 0;
                share = _Photos.x + _Photos.y + _Photos.z;
                // Niveau de détail fixé : à la couture de l'image, le calcul automatique tracerait un trait.
                if (_Photos.x > 0.002) color += SAMPLE_TEXTURE2D_LOD(_Jour, sampler_Jour, uv, 0).rgb * _Photos.x;
                if (_Photos.y > 0.002) color += SAMPLE_TEXTURE2D_LOD(_Couchant, sampler_Jour, uv, 0).rgb * _Photos.y;
                if (_Photos.z > 0.002) color += SAMPLE_TEXTURE2D_LOD(_Couvert, sampler_Jour, uv, 0).rgb * _Photos.z;
                return color / max(share, 0.001);
            }

            half4 Fragment(Varyings i) : SV_Target
            {
                float3 d = normalize(i.direction);
                float up = max(d.y, 0);
                half3 sky = lerp(_Horizon.rgb, _Zenith.rgb, 1 - pow(1 - up, 3.2));
                float photo;
                half3 image = Photo(d, photo);
                // La photo prend la clarté de l'heure et du temps qu'il fait.
                image *= lerp(1, dot(_CloudLit.rgb, half3(0.3, 0.6, 0.1)), 0.85);

                // Lueur autour du soleil, plus large près de l'horizon
                float sun = saturate(dot(d, _SunDirection.xyz));
                float veil = 1 - _Cover * 0.92;
                sky += _SunColor.rgb * (pow(sun, 6) * 0.22 + pow(sun, 60) * 0.35) * _Glow * veil;
                sky += _SunColor.rgb * smoothstep(0.99985, 0.99993, sun) * 14 * veil * step(-0.02, _SunDirection.y);

                // Étoiles
                if (_Night > 0.01)
                {
                    float3 grid = d * 95, cell = floor(grid);
                    float seed = Hash3(cell + 17.0);
                    float3 center = cell + 0.5 + (float3(Hash3(cell + 3.1), Hash3(cell + 7.7), Hash3(cell + 11.3)) - 0.5) * 0.6;
                    float star = smoothstep(0.16, 0.0, length(grid - center)) * step(0.955, seed);
                    float twinkle = 0.7 + 0.3 * sin(_Time.y * (1.5 + seed * 3) + seed * 400);
                    sky += star * twinkle * (0.4 + 1.6 * frac(seed * 91.7)) * _Night * veil * saturate(up * 5) * half3(0.85, 0.92, 1);

                    float moon = dot(d, _MoonDirection.xyz);
                    float3 side = normalize(cross(float3(0, 1, 0), _MoonDirection.xyz)), top = cross(_MoonDirection.xyz, side);
                    float2 face = float2(dot(d, side), dot(d, top)) / 0.026;
                    float disc = smoothstep(1.0, 0.94, length(face)) * step(0, moon);
                    float relief = 0.72 + 0.4 * Fbm(face * 1.9 + 7, 4) - 0.25 * smoothstep(0.5, 0.62, Noise(face * 1.6 + 2));
                    sky = lerp(sky, half3(1.0, 0.97, 0.88) * relief * 1.35, disc * _Night * veil);
                    sky += half3(0.5, 0.6, 0.8) * (pow(saturate(moon), 900) * 0.35 + pow(saturate(moon), 40) * 0.05) * _Night * veil;
                }

                sky = lerp(sky, image + (sky - lerp(_Horizon.rgb, _Zenith.rgb, 1 - pow(1 - up, 3.2))) * 0.6, photo);

                // Nuages, projetés sur un plafond courbe. Une photo a déjà les siens.
                if (d.y > 0.005 && photo < 0.998)
                {
                    float2 p = d.xz / (d.y + 0.16) * 1.15 + _Time.y * float2(0.0065, 0.0028);
                    float density = Clouds(p, 5) * smoothstep(0.01, 0.16, d.y);
                    float lit = saturate(density - Clouds(p + _SunDirection.xz * 0.16, 3) * 0.75 + 0.45);
                    half3 cloud = lerp(_CloudShade.rgb, _CloudLit.rgb, lit) + _SunColor.rgb * pow(sun, 10) * 0.35 * _Glow * veil * (1 - density * 0.6);
                    sky = lerp(sky, cloud, density * 0.94 * (1 - photo));
                }

                // Collines au loin, puis la brume qui avale l'horizon
                float2 around = normalize(d.xz + 1e-5);
                float ridge = 0.2 * pow(Fbm(around * 3.4 + 3, 5), 2.2), far = 0.015 + 0.32 * pow(Fbm(around * 2.3 + 9, 5), 2.2);
                sky = lerp(sky, lerp(_Hills.rgb, _Horizon.rgb, 0.62), smoothstep(far + 0.002, far - 0.002, d.y));
                sky = lerp(sky, lerp(_Hills.rgb, _Horizon.rgb, 0.3), smoothstep(ridge + 0.002, ridge - 0.002, d.y));
                sky = lerp(sky, _Horizon.rgb, max(max(_Haze * exp(-up * lerp(9, 1.2, _Haze)), _Photos.z * 0.92 * exp(-up * up * 11)), smoothstep(0.012, -0.02, d.y))); // par temps couvert, le ciel se fond avec les montagnes dans la brume
                return half4(sky, 1);
            }
            ENDHLSL
        }
    }
}
