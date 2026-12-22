Shader "Hollow/ViewModel"
{
    Properties
    {
        _BaseMap ("Detail (RGB multiplier, A height)", 2D) = "gray" {}
        _Tint ("Tint", Color) = (1,1,1,1)
        _Tiling ("Detail tiles per metre", Float) = 80
        _DetailAmt ("Detail strength", Range(0,2)) = 1
        _DetailGain ("Detail gain", Float) = 2
        _Bump ("Bump", Range(0,0.01)) = 0.0006
        _Smooth ("Smoothness", Range(0,1)) = 0.4
        _UvMode ("Vertex UV.y: 0 = scatter, 1 = metal", Float) = 0
        _SssCol ("Scatter colour", Color) = (0.8,0.22,0.1,1)
        _Refl ("Fake sky reflection", Color) = (0.05,0.08,0.13,1)
        _ExtLights ("Scene light scale", Range(0,1)) = 0.5
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            Cull [_Cull]

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            float4 _VMLightPos;
            float4 _VMLightCol;

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _Tint;
                half4 _SssCol;
                half4 _Refl;
                float _Tiling;
                half _DetailAmt;
                half _DetailGain;
                half _Bump;
                half _Smooth;
                half _UvMode;
                half _ExtLights;
                float _Cull;
            CBUFFER_END

            struct Attr
            {
                float4 posOS : POSITION;
                float3 nOS : NORMAL;
                half4 col : COLOR;
                float2 uv : TEXCOORD0;
                float3 rest : TEXCOORD1;
            };

            struct Vary
            {
                float4 posCS : SV_POSITION;
                float3 posWS : TEXCOORD0;
                half3 nWS : TEXCOORD1;
                half4 col : TEXCOORD2;
                half2 uv : TEXCOORD3;
                float3 rest : TEXCOORD4;
                half3 nOS : TEXCOORD5;
            };

            Vary Vert(Attr a)
            {
                Vary o;
                float3 pw = TransformObjectToWorld(a.posOS.xyz);
                o.posWS = pw;
                o.posCS = TransformWorldToHClip(pw);
                o.posCS.z = lerp(o.posCS.z, UNITY_NEAR_CLIP_VALUE * o.posCS.w, 0.9);
                o.nWS = TransformObjectToWorldNormal(a.nOS);
                o.col = a.col;
                o.uv = a.uv;
                o.rest = a.rest;
                o.nOS = a.nOS;
                return o;
            }

            half3 SoftClip(half3 c)
            {
                half3 over = max(c - 0.75, 0);
                return c - over * (over / (over + 1.0)) * 0.9 - over * 0.1;
            }

            half4 Frag(Vary i) : SV_Target
            {
                float3 N = normalize(i.nWS);
                float3 V = GetWorldSpaceNormalizeViewDir(i.posWS);
                if (_Cull < 0.5 && dot(N, V) < 0) N = -N;

                float3 w = pow(abs(normalize(i.nOS)), 4.0);
                w /= (w.x + w.y + w.z + 0.0001);
                float2 uvX = i.rest.zy * _Tiling;
                float2 uvY = i.rest.xz * _Tiling;
                float2 uvZ = i.rest.xy * _Tiling;
                half4 d = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uvX) * w.x
                        + SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uvY) * w.y
                        + SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uvZ) * w.z;

                half3 detailMul = max(half3(0,0,0), lerp(half3(1,1,1), d.rgb * _DetailGain, _DetailAmt));
                half3 baseCol = i.col.rgb * _Tint.rgb * detailMul;
                half ao = saturate(i.col.a);

                if (_Bump > 0.00001)
                {
                    float h = d.a * _Bump;
                    float3 sx = ddx(i.posWS);
                    float3 sy = ddy(i.posWS);
                    float3 r1 = cross(sy, N);
                    float3 r2 = cross(N, sx);
                    float det = dot(sx, r1);
                    float3 grad = sign(det) * (ddx(h) * r1 + ddy(h) * r2);
                    N = normalize(abs(det) * N - grad);
                }

                half metal = _UvMode > 0.5 ? saturate(i.uv.y) : 0.0;
                half sss = _UvMode > 0.5 ? 0.0 : saturate(i.uv.y);
                half sm = saturate(_Smooth * i.uv.x * (0.75 + 0.5 * d.a));
                half3 diffCol = baseCol * (1.0 - metal);
                half3 specCol = lerp(half3(0.04,0.04,0.04), baseCol, metal);
                half specPow = exp2(9.0 * sm + 1.5);
                half specAmt = sm * sm * 1.6 + 0.04;

                float4 sCoord = TransformWorldToShadowCoord(i.posWS);
                Light ml = GetMainLight(sCoord);
                half3 mc = ml.color * (ml.distanceAttenuation * ml.shadowAttenuation);
                half ndl = dot(N, ml.direction);
                half wrap = 0.45 * sss;
                half3 diff = mc * saturate((ndl + wrap) / (1.0 + wrap));
                half3 spec = mc * pow(saturate(dot(N, normalize(ml.direction + V))), specPow) * specAmt * saturate(ndl * 4.0);
                diff += sss * _SssCol.rgb * mc * saturate(0.45 - abs(ndl - 0.05)) * 0.7;

            #if defined(_ADDITIONAL_LIGHTS)
                uint count = GetAdditionalLightsCount();
                for (uint li = 0u; li < count; ++li)
                {
                    Light l = GetAdditionalLight(li, i.posWS, half4(1,1,1,1));
                    half3 lc = l.color * (l.distanceAttenuation * l.shadowAttenuation) * _ExtLights;
                    half lum = max(lc.r, max(lc.g, lc.b));
                    lc *= min(1.0, 1.1 / max(lum, 0.0001));
                    half nl = dot(N, l.direction);
                    diff += lc * saturate((nl + wrap) / (1.0 + wrap));
                    spec += lc * pow(saturate(dot(N, normalize(l.direction + V))), specPow) * specAmt * saturate(nl * 4.0);
                    diff += sss * _SssCol.rgb * lc * saturate(0.45 - abs(nl - 0.05)) * 0.7;
                }
            #endif

                if (_VMLightPos.w > 0.5)
                {
                    float3 Lv = _VMLightPos.xyz - i.posWS;
                    float d2 = dot(Lv, Lv);
                    float3 Ld = Lv * rsqrt(max(d2, 0.00001));
                    half att = min(1.0 / (d2 + 0.012), 24.0);
                    half nl = dot(N, Ld);
                    half3 lc = _VMLightCol.rgb * att;
                    diff += lc * saturate((nl + wrap + 0.15) / (1.15 + wrap));
                    spec += lc * pow(saturate(dot(N, normalize(Ld + V))), specPow) * specAmt * saturate(nl * 3.0 + 0.2);
                    diff += sss * _SssCol.rgb * lc * saturate(0.5 - abs(nl - 0.1)) * 0.8;
                    half spill = 1.0 / (d2 * 7.0 + 0.16);
                    diff += _VMLightCol.rgb * spill * 0.45 * (1.0 - 0.5 * N.y);
                }

                half3 amb = SampleSH(N);
                half3 col = diffCol * (amb * ao + diff * lerp(0.35, 1.0, ao)) + spec * specCol;

                half fres = pow(1.0 - saturate(dot(N, V)), 4.0);
                col += _Refl.rgb * fres * (sm * 0.8 + metal * 0.6) * ao;

                return half4(SoftClip(col), 1);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
