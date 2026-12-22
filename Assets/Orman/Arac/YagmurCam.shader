// Ön cam yağmur kaplaması: su haritasına göre buğulu su tabakası + damlalar.
// Silecek temizlediği yerde harita sıfıra iner ve cam berraklaşır.
Shader "Orman/YagmurCam"
{
    Properties
    {
        _SuRenk ("Su rengi", Color) = (0.55, 0.6, 0.66, 1)
        _Opaklik ("Su tabakası opaklığı", Range(0,1)) = 0.72
        _DamlaOlcek ("Damla ölçeği", Float) = 70
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent+20" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "Yagmur"
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            Offset -1, -1

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_SuHarita); SAMPLER(sampler_SuHarita);
            CBUFFER_START(UnityPerMaterial)
                float4 _SuRenk; float _Opaklik; float _DamlaOlcek;
            CBUFFER_END
            float4x4 _AracW2L; float4 _CamAlt, _CamUst, _CamX; float _Yagmur;

            struct A { float4 pos : POSITION; float3 nrm : NORMAL; };
            struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; float3 nw : TEXCOORD1; };

            V vert(A i)
            {
                V o; float3 w = TransformObjectToWorld(i.pos.xyz);
                o.cs = TransformWorldToHClip(w); o.ws = w; o.nw = TransformObjectToWorldNormal(i.nrm); return o;
            }

            float2 H2(float2 p) { p = float2(dot(p, float2(127.1, 311.7)), dot(p, float2(269.5, 183.3))); return frac(sin(p) * 43758.5453); }

            // hücre başına bir damla; boyut ve konum rastgele
            float Damla(float2 uv, float sc, out float vurgu)
            {
                float2 g = uv * float2(sc, sc * 0.5); float2 c = floor(g), f = frac(g);
                float2 h = H2(c); float2 m = 0.25 + 0.5 * h; float r = lerp(0.12, 0.38, H2(c + 7.3).x);
                float2 d = (f - m) / float2(1, 0.85); float l = length(d);
                float k = smoothstep(r, r * 0.6, l);
                vurgu = smoothstep(r * 0.45, 0, length(d - float2(-0.3, 0.3) * r)) * k;
                return k * step(0.35, H2(c + 3.1).y);
            }

            half4 frag(V i) : SV_Target
            {
                float3 p = mul(_AracW2L, float4(i.ws, 1)).xyz;
                float u = saturate((p.x - _CamX.x) / (_CamX.y - _CamX.x));
                float3 ab = _CamUst.xyz - _CamAlt.xyz; float2 ab2 = ab.yz; float2 ap = p.yz - _CamAlt.yz;
                float v = saturate(dot(ap, ab2) / dot(ab2, ab2));
                float su = SAMPLE_TEXTURE2D(_SuHarita, sampler_SuHarita, float2(u, v)).r;

                float vg1, vg2;
                float d1 = Damla(float2(u, v), _DamlaOlcek, vg1);
                float d2 = Damla(float2(u, v) + 0.37, _DamlaOlcek * 1.9, vg2);
                float damla = saturate(d1 + d2 * 0.8) * smoothstep(0.05, 0.35, su);
                float vurgu = saturate(vg1 + vg2 * 0.8) * smoothstep(0.05, 0.35, su);

                // renk sahnenin sis rengine bağlı: akşam loş, gece koyu; parlak kar gibi durmasın
                float3 sis = unity_FogColor.rgb;
                float3 taban = sis * _SuRenk.rgb * 1.6;
                float tabaka = smoothstep(0.0, 1.0, su) * _Opaklik;
                float a = saturate(tabaka + damla * 0.18 * su);
                float3 col = taban * (1 - damla * 0.35) + vurgu * (sis * 2.5 + 0.03);
                return half4(col, a);
            }
            ENDHLSL
        }
    }
}
