Shader "Hollow/Beam"
{
    Properties
    {
        _BaseMap ("Beam gradient", 2D) = "white" {}
        _BaseColor ("Colour", Color) = (1,0.9,0.7,0.3)
        _BodyInner ("Body blocking radius", Float) = 0.34
        _BodyOuter ("Body shadow edge", Float) = 0.62
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" }
        Pass
        {
            Name "ForwardUnlit"
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha One
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float _BodyInner;
                float _BodyOuter;
            CBUFFER_END

            struct A { float4 p : POSITION; float2 uv : TEXCOORD0; };
            struct V { float4 p : SV_POSITION; float2 uv : TEXCOORD0; float3 w : TEXCOORD1; float fog : TEXCOORD2; float2 source : TEXCOORD3; };

            V Vert(A i)
            {
                V o;
                o.w = TransformObjectToWorld(i.p.xyz);
                o.p = TransformWorldToHClip(o.w);
                o.uv = i.uv;
                o.source = TransformObjectToWorld(float3(0, 0, 0)).xz;
                o.fog = ComputeFogFactor(o.p.z);
                return o;
            }

            half4 Frag(V i) : SV_Target
            {
                half4 c = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv) * _BaseColor;
                float2 ray = i.w.xz - i.source;
                float2 body = _WorldSpaceCameraPos.xz - i.source;
                float along = saturate(dot(body, ray) / max(dot(ray, ray), 0.0001));
                c.a *= smoothstep(_BodyInner, _BodyOuter, length(body - ray * along));
                c.rgb = MixFog(c.rgb, i.fog);
                return c;
            }
            ENDHLSL
        }
    }
    Fallback Off
}
