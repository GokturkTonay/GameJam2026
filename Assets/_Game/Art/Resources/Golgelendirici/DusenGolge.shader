// Karakterin yere düşen gölgesi: çizimin silüeti koyu renge boyanır. Şeklini ve koyuluğunu CastShadow.cs kurar.
Shader "Ustten/DusenGolge"
{
    Properties
    {
        _MainTex ("Çizim", 2D) = "white" {}
        _Color ("Renk", Color) = (1,1,1,1)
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

            struct Attributes { float3 positionOS : POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; half alfa : TEXCOORD1; };
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
            CBUFFER_END

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS);
                o.uv = v.uv;
                o.alfa = v.color.a * _Color.a;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                half a = step(0.5, SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).a) * i.alfa;
                return half4(half3(0.012, 0.009, 0.02) * a, a);
            }
            ENDHLSL
        }
    }
}
