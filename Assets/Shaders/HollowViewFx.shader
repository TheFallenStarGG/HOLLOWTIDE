Shader "Hollow/ViewFx"
{
    Properties
    {
        _Mode ("0 glass, 1 flame", Float) = 0
        _Glow ("Glow", Float) = 1
        _GlowCol ("Glow colour", Color) = (1.0,0.55,0.2,1)
        _Refl ("Reflection colour", Color) = (0.06,0.09,0.15,1)
        _GlowY ("Glow centre height", Float) = 0.105
        _GlowH ("Glow height spread", Float) = 0.05
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" }

        Pass
        {
            Name "ForwardUnlit"
            Tags { "LightMode"="UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _GlowCol;
                half4 _Refl;
                half _Mode;
                half _Glow;
                float _GlowY;
                float _GlowH;
            CBUFFER_END

            struct Attr
            {
                float4 posOS : POSITION;
                float3 nOS : NORMAL;
                half4 col : COLOR;
            };

            struct Vary
            {
                float4 posCS : SV_POSITION;
                float3 posWS : TEXCOORD0;
                half3 nWS : TEXCOORD1;
                half4 col : TEXCOORD2;
                float3 posOS : TEXCOORD3;
            };

            Vary Vert(Attr a)
            {
                Vary o;
                float3 pw = TransformObjectToWorld(a.posOS.xyz);
                o.posWS = pw;
                o.posCS = TransformWorldToHClip(pw);
                o.nWS = TransformObjectToWorldNormal(a.nOS);
                o.col = a.col;
                o.posOS = a.posOS.xyz;
                return o;
            }

            half4 Frag(Vary i) : SV_Target
            {
                float3 N = normalize(i.nWS);
                float3 V = GetWorldSpaceNormalizeViewDir(i.posWS);
                half facing = abs(dot(N, V));
                half fres = pow(1.0 - saturate(facing), 3.0);

                if (_Mode > 0.5)
                {
                    half core = lerp(0.25, 1.0, pow(facing, 1.4));
                    half3 c = i.col.rgb * _Glow * core;
                    half a = i.col.a;
                    return half4(c * a, 0.0);
                }

                float gy = (i.posOS.y - _GlowY) / _GlowH;
                half band = exp(-gy * gy);
                half rim = lerp(0.35, 1.0, fres);
                half3 glow = _GlowCol.rgb * _Glow * (0.18 + 0.82 * band) * (0.45 + 0.55 * (1.0 - facing)) * rim;
                half3 refl = _Refl.rgb * fres * 1.6 + SampleSH(N) * 0.12 * (0.3 + fres);
                half smudge = 1.0 - saturate(i.col.a);
                half alpha = saturate(0.035 + smudge * 0.10 + fres * 0.42);
                return half4(glow * (0.6 + 0.4 * smudge) + refl, alpha);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
