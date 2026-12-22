// Lamba parlama hâlesi: toplamalı (additive), aydınlatmasız, sise uyar
Shader "LFN/Hale"
{
    Properties { _BaseMap ("Doku", 2D) = "white" {} _BaseColor ("Renk", Color) = (1,1,1,1) }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent+20" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Blend One One ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex v
            #pragma fragment f
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial) float4 _BaseColor; float4 _BaseMap_ST; CBUFFER_END
            struct A { float4 p : POSITION; float2 uv : TEXCOORD0; };
            struct V { float4 p : SV_POSITION; float2 uv : TEXCOORD0; float fog : TEXCOORD1; };
            V v(A i) { V o; o.p = TransformObjectToHClip(i.p.xyz); o.uv = i.uv; o.fog = ComputeFogFactor(o.p.z); return o; }
            half4 f(V i) : SV_Target
            {
                half4 c = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv) * _BaseColor;
                c.rgb *= c.a; c.rgb = MixFogColor(c.rgb, half3(0,0,0), i.fog);
                return half4(c.rgb, 0);
            }
            ENDHLSL
        }
    }
}
