// Nöbetçinin yere düşen görüş alanı. Şeklini Guard.cs ışın atarak kurar: duvar ve eşya arkasını keser.
// Gölgede solar, çünkü nöbetçi orada ancak çok yakını görür (darkViewDistance).
Shader "Ustten/Gorus"
{
    Properties
    {
        _Renk ("Renk", Color) = (1,0.86,0.55,0.4)
        _Dolgu ("Fark edince dolan renk", Color) = (1,0.22,0.12,0.6)
        _Merkez ("x, y, açı, yarım açı", Vector) = (0,0,0,0.6)
        _Menzil ("uzaklık, karanlıkta uzaklık, dolma, -", Vector) = (6,1.6,0,0)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Cull Off ZWrite Off
        Blend One OneMinusSrcAlpha
        Pass
        {
            HLSLPROGRAM
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0

            // uv: x ışın boyunca 0..1, y = x * ışının boyu, z = x * (ışın bir şeye çarptı mı)
            struct Attributes { float3 positionOS : POSITION; float4 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float4 uv : TEXCOORD0; float2 yer : TEXCOORD1; };
            TEXTURE2D(_GolgeTex); SAMPLER(sampler_GolgeTex);
            float4 _IsikBoy;
            CBUFFER_START(UnityPerMaterial)
                half4 _Renk, _Dolgu;
                float4 _Merkez, _Menzil;
            CBUFFER_END

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.yer = TransformObjectToWorld(v.positionOS).xy;
                o.positionCS = TransformObjectToHClip(v.positionOS);
                o.uv = v.uv;
                return o;
            }

            float Bayer(float2 p)
            {
                p = fmod(abs(p), 4.0);
                float2 a = floor(p * 0.5), b = fmod(p, 2.0);
                float x = fmod(b.x + b.y, 2.0) * 2.0 + b.y, y = fmod(a.x + a.y, 2.0) * 2.0 + a.y;
                return (x * 4.0 + y) / 16.0;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float2 kare = floor(i.yer * 16.0), p = (kare + 0.5) / 16.0, d = p - _Merkez.xy;
                float r = length(d), t = saturate(r / _Menzil.x);
                float a = atan2(d.y, d.x) - _Merkez.z;
                a -= 6.2831853 * floor((a + 3.14159265) / 6.2831853);
                float u = saturate(abs(a) / _Merkez.w);

                // İçi: ortası ve yakını dolgun, uca ve yanlara doğru söner
                float ic = lerp(1.0, 0.34, t) * lerp(1.0, 0.5, smoothstep(0.35, 1.0, u)) * smoothstep(0.2, 0.75, r);
                // Çizgiler: iki yan, uç ve ışının çarptığı eşyanın dibi (bir piksel)
                float s = max(i.uv.x, 0.001), boy = i.uv.y / s, carpti = i.uv.z / s;
                float yan = step((1.0 - u) * _Merkez.w * r * 16.0, 1.2) * lerp(0.95, 0.4, t) * smoothstep(0.4, 1.0, r);
                float uc = step((_Menzil.x - r) * 16.0, 1.6) * 0.55;
                float dip = step((1.0 - s) * boy * 16.0, 1.6) * step(0.5, carpti) * lerp(0.9, 0.5, t);
                float cizgi = max(max(yan, uc), dip);

                float2 g = SAMPLE_TEXTURE2D_LOD(_GolgeTex, sampler_GolgeTex, (p + 0.5) * _IsikBoy.zw, 0).rg;
                float golge = smoothstep(0.42, 0.58, g.x / max(g.y, 0.01)) * step(_Menzil.y, r);
                ic *= lerp(1.0, 0.16, golge);
                cizgi *= lerp(1.0, 0.3, golge);

                ic = floor(ic * 9.0 + Bayer(kare)) / 9.0; // piksel çizime uysun diye basamaklı söner
                half4 renk = lerp(_Renk, _Dolgu, step(r, _Menzil.z * _Menzil.x));
                float alfa = renk.a * saturate(ic * 0.62 + cizgi * 0.75);
                return half4(renk.rgb * alfa, alfa * 0.5); // yarı ışık yarı boya: yerdeki taşın dokusu görünür
            }
            ENDHLSL
        }
    }
}
