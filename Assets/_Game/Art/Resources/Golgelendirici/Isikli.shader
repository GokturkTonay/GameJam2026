// Üstten bakış çizimleri. Her çizim ışığı _IsikTex dokusundan alır (Level.LateUpdate doldurur).
// _Zemin 1 ise üstüne gölge gölü de düşer: _GolgeTex oyun kurallarındaki gölgeyle birebir aynıdır, burada yalnız köşeleri yumuşatılır.
Shader "Ustten/Isikli"
{
    Properties
    {
        _MainTex ("Çizim", 2D) = "white" {}
        _Color ("Renk", Color) = (1,1,1,1)
        _Zemin ("Yere serili (0/1)", Float) = 0
        _EnAz ("En az ışık", Float) = 0
        _EnCok ("En çok ışık", Float) = 9
        _Kabartma ("Kabartma gücü", Float) = 1
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Cull Off ZWrite Off
        Blend One OneMinusSrcAlpha
        Pass
        {
            // Kalıp: URP'nin Sprite-Unlit-Default gölgelendiricisi. Eski tarz (CGPROGRAM) yazılınca toplu çizim dokuları karıştırıyor.
            HLSLPROGRAM
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_instancing

            struct Attributes { COMMON_2D_INPUTS half4 color : COLOR; };
            struct Varyings { COMMON_2D_OUTPUTS_SHARED half4 color : COLOR; float2 yer : TEXCOORD1; };

            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            TEXTURE2D(_IsikTex); SAMPLER(sampler_IsikTex);
            TEXTURE2D(_GolgeTex); SAMPLER(sampler_GolgeTex);
            float4 _IsikBoy, _Joscelin; // _IsikBoy: harita eni, boyu, 1/eni, 1/boyu

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float _Zemin, _EnAz, _EnCok, _Kabartma;
            CBUFFER_END

            static const float3 Ates = float3(1.0, 0.80, 0.56);

            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                SetUpSpriteInstanceProperties();
                float3 p = UnityFlipSprite(v.positionOS, unity_SpriteProps.xy);
                o.yer = TransformObjectToWorld(p).xy;
                o.positionCS = TransformObjectToHClip(p);
                o.uv = v.uv;
                o.color = v.color * _Color * unity_SpriteColor;
                return o;
            }

            float Parlak(float3 c) { return dot(c, float3(0.3, 0.59, 0.11)); }
            float Boy(float2 uv) { float4 t = SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_MainTex, uv, 0); return sqrt(max(Parlak(t.rgb), 0)) * t.a; }
            float4 Isik(float2 p) { return SAMPLE_TEXTURE2D_LOD(_IsikTex, sampler_IsikTex, (p + 0.5) * _IsikBoy.zw, 0); }
            float2 Golge(float2 p) { return SAMPLE_TEXTURE2D_LOD(_GolgeTex, sampler_GolgeTex, (p + 0.5) * _IsikBoy.zw, 0).rg; }
            float Bayer(float2 p)
            {
                p = fmod(abs(p), 4.0);
                float2 a = floor(p * 0.5), b = fmod(p, 2.0);
                float x = fmod(b.x + b.y, 2.0) * 2.0 + b.y, y = fmod(a.x + a.y, 2.0) * 2.0 + a.y;
                return (x * 4.0 + y) / 16.0;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float4 t = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv);
                float alfa = t.a * i.color.a;
                clip(alfa - 0.003);
                float3 c = LinearToSRGB(max(t.rgb * i.color.rgb, 0.0));

                float2 kare = floor(i.yer * 16.0), p = (kare + 0.5) / 16.0; // ışık da piksel piksel düşer
                float4 g = Isik(p);
                float3 L = g.rgb * 2.4;
                float guc = Parlak(L), adim = floor(guc * 11.0 + 0.5 + (Bayer(kare) - 0.47) * 0.5) / 11.0;
                L *= max(adim, 0.05) / max(guc, 0.001);
                L *= max(1.0, _EnAz / max(Parlak(L), 0.001));
                L *= min(1.0, _EnCok / max(Parlak(L), 0.001));

                // Kabartma: pikselin ışığa bakan kenarı aydınlanır
                float en, boy;
                _MainTex.GetDimensions(en, boy);
                float2 d = 1.0 / float2(en, boy);
                float2 egim = float2(Boy(i.uv + float2(d.x, 0)) - Boy(i.uv - float2(d.x, 0)), Boy(i.uv + float2(0, d.y)) - Boy(i.uv - float2(0, d.y)));
                float2 yon = float2(Parlak(Isik(p + float2(0.5, 0)).rgb) - Parlak(Isik(p - float2(0.5, 0)).rgb), Parlak(Isik(p + float2(0, 0.5)).rgb) - Parlak(Isik(p - float2(0, 0.5)).rgb));
                yon /= length(yon) + 0.03;
                float kab = clamp(1.0 - dot(egim, yon) * _Kabartma, 0.62, 1.5);

                if (_Zemin > 0.5)
                {
                    float2 q = 1.2 * _IsikBoy.zw / 8.0 * _IsikBoy.xy; // gölge dokusunda 1,2 nokta, kare cinsinden
                    float2 m = Golge(p) * 4.0
                        + (Golge(p + float2(q.x, 0)) + Golge(p - float2(q.x, 0)) + Golge(p + float2(0, q.y)) + Golge(p - float2(0, q.y))) * 2.0
                        + Golge(p + q) + Golge(p - q) + Golge(p + float2(q.x, -q.y)) + Golge(p + float2(-q.x, q.y));
                    float k = m.x / max(m.y, 0.01);
                    float2 e = Golge(p + float2(0.6, 0)) + Golge(p - float2(0.6, 0)) + Golge(p + float2(0, 0.6)) + Golge(p - float2(0, 0.6));
                    float derin = smoothstep(0.4, 1.0, e.x / max(e.y, 0.01));

                    // Gölge ışıktan etkilenir: ateşe yakın yer sıcak ve açık, uzak yer soğuk ve koyu
                    float yakin = saturate(1.0 - distance(p, _Joscelin.xy) / 3.6);
                    float3 T = float3(0.335, 0.325, 0.45) * (1.0 - 0.3 * derin) + g.a * Ates * 0.46 * (1.0 - 0.25 * derin) + yakin * float3(0.08, 0.075, 0.10);
                    float duman = sin(kare.x * 0.13 + sin(kare.y * 0.21 + _Time.y * 0.9) * 1.6) + sin(kare.y * 0.42 - kare.x * 0.05 + _Time.y * 1.5);
                    T *= duman > 1.5 ? 0.84 : 1.0;
                    T *= k < 0.72 ? 0.55 : 1.0;                                   // sınırın gölge yanı koyu
                    L = k > 0.28 ? L * 1.2 + g.a * Ates * 0.12 + 0.06 : L;       // ışıklı yanı parlak
                    float s = smoothstep(0.46, 0.54, k);
                    L = lerp(L, T, s);
                    kab = lerp(kab, 1.0, s * 0.6);
                }
                c = SRGBToLinear(min(c * L * kab, 1.2));
                return half4(c * alfa, alfa);
            }
            ENDHLSL
        }
    }
}
