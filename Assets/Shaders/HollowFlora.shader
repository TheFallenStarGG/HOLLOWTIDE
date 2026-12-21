Shader "Hollow/Flora"
{
    Properties
    {
        _MainTex ("Albedo (A alpha)", 2D) = "white" {}
        _BumpMap ("Normal (RG) Smooth (B) AO (A)", 2D) = "bump" {}
        _Tint ("Tint", Color) = (1,1,1,1)
        _Cutoff ("Alpha cutoff", Range(0,1)) = 0
        _Smooth ("Smoothness", Range(0,1)) = 0.1
        _NormalAmt ("Normal amount", Range(0,2)) = 0
        _Trans ("Translucency", Range(0,2)) = 0
        _Wind ("Wind", Float) = 0
        _FadeStart ("Fade start", Float) = 0
        _FadeEnd ("Fade end", Float) = 0
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
        [Enum(Off,0,On,1)] _AlphaToMask ("Alpha to mask", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            Cull [_Cull]
            AlphaToMask [_AlphaToMask]

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            #define HFOG_STEPS 6

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            TEXTURE2D(_BumpMap);
            SAMPLER(sampler_BumpMap);

            TEXTURE2D(_HollowFogNoise);
            SAMPLER(sampler_HollowFogNoise);
            TEXTURE2D(_HollowHeightTex);
            SAMPLER(sampler_HollowHeightTex);

            float4 _HFogA;
            float4 _HFogB;
            float4 _HFogC;
            float4 _HFogD;
            half4 _HFogColor;

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                half4 _Tint;
                half _Cutoff;
                half _Smooth;
                half _NormalAmt;
                half _Trans;
                float _Wind;
                float _FadeStart;
                float _FadeEnd;
                float _Cull;
                float _AlphaToMask;
            CBUFFER_END

            struct Attr
            {
                float4 posOS : POSITION;
                float3 nOS : NORMAL;
                float2 uv : TEXCOORD0;
                float2 uv2 : TEXCOORD1;
                half4 col : COLOR;
            };

            struct Vary
            {
                float4 posCS : SV_POSITION;
                float3 posWS : TEXCOORD0;
                half3 nWS : TEXCOORD1;
                half4 col : TEXCOORD2;
                float2 uv : TEXCOORD3;
            };

            Vary Vert(Attr a)
            {
                Vary o;
                float3 pw = TransformObjectToWorld(a.posOS.xyz);
                float flex = a.col.a;
                if (_Wind > 0.0001)
                {
                    float t = _Time.y;
                    float ph = pw.x * 0.35 + pw.z * 0.5;
                    float gust = sin(t * 0.6 + pw.x * 0.05 + pw.z * 0.07) * 0.5 + 0.5;
                    float f2 = flex * flex;
                    pw.x += (sin(t * 1.7 + ph) * 0.6 + gust * 0.8) * _Wind * f2;
                    pw.z += (cos(t * 1.2 + ph * 1.3) * 0.4 + gust * 0.3) * _Wind * f2;
                }
                if (_FadeEnd > 0.0)
                {
                    float dc = distance(pw, _WorldSpaceCameraPos);
                    float f = 1.0 - smoothstep(_FadeStart, _FadeEnd, dc);
                    pw.y = lerp(a.uv2.x, pw.y, f);
                }
                o.posWS = pw;
                o.posCS = TransformWorldToHClip(pw);
                o.nWS = TransformObjectToWorldNormal(a.nOS);
                o.col = a.col;
                o.uv = a.uv * _MainTex_ST.xy + _MainTex_ST.zw;
                return o;
            }

            float HollowGroundTau(float3 posWS)
            {
                if (_HFogA.x < 0.0001) return 0.0;

                float3 camPos = _WorldSpaceCameraPos;
                float3 ray = posWS - camPos;
                float dist = length(ray);
                float maxD = min(dist, _HFogD.x);
                float3 dir = ray / max(dist, 0.0001);
                float t = _Time.y;
                float tau = 0.0;

                [unroll]
                for (int s = 0; s < HFOG_STEPS; s++)
                {
                    float u = (s + 0.5) / HFOG_STEPS;
                    float d0 = maxD * pow(u, 1.4);
                    float w = maxD * 1.4 * pow(u, 0.4) / HFOG_STEPS;
                    float3 p = camPos + dir * d0;

                    float2 huv = (p.xz - _HFogB.xy) * _HFogB.zw;
                    float g = max(SAMPLE_TEXTURE2D_LOD(_HollowHeightTex, sampler_HollowHeightTex, huv, 0).r * 20.0 - 4.0, 0.0);
                    float above = max(p.y - g, 0.0);
                    float hug = exp(-above * _HFogA.y) * (0.35 + 0.65 * exp(-g * _HFogA.z));
                    float pool = _HFogA.w * exp(-max(p.y, 0.0) * _HFogA.z);

                    float2 q1 = (p.xz - _HFogC.xy * t) * _HFogD.y;
                    q1 += 0.12 * float2(sin(p.z * 0.09 + t * 0.21), cos(p.x * 0.11 - t * 0.17));
                    float2 q2 = (p.xz + float2(_HFogC.y, -_HFogC.x) * (t * 0.8)) * _HFogD.z + p.y * 0.07;
                    q2 += 0.18 * float2(cos(p.x * 0.23 + t * 0.31), sin(p.z * 0.19 - t * 0.27));

                    float n1 = SAMPLE_TEXTURE2D_LOD(_HollowFogNoise, sampler_HollowFogNoise, q1, 0).r;
                    float n2 = SAMPLE_TEXTURE2D_LOD(_HollowFogNoise, sampler_HollowFogNoise, q2, 0).g;
                    float detail = 1.0 - smoothstep(18.0, 50.0, d0);
                    float c = lerp(n1, n1 * 0.6 + n2 * 0.4, detail);
                    float m = lerp(_HFogC.z, _HFogC.w, smoothstep(0.33, 0.67, c));

                    tau += (hug + pool) * m * w;
                }

                float tail = max(dist - maxD, 0.0);
                tau *= 1.0 + tail / max(maxD, 1.0);
                return tau * _HFogA.x;
            }


            half4 Frag(Vary i) : SV_Target
            {
                float3 N = normalize(i.nWS);
                float3 V = GetWorldSpaceNormalizeViewDir(i.posWS);
                if (_Cull < 0.5 && dot(N, V) < 0) N = -N;

                half4 tex = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv);
                float outA = 1.0;
                if (_Cutoff > 0.0001)
                {
                    float aa = (tex.a - _Cutoff) / max(fwidth(tex.a), 0.0001) + 0.5;
                    clip(aa - 0.01);
                    outA = saturate(aa);
                }

                float smo = _Smooth;
                float ao = 1.0;
                if (_NormalAmt > 0.001)
                {
                    half4 nm = SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, i.uv);
                    float3 nt = float3((nm.xy * 2.0 - 1.0) * _NormalAmt, 1.0);
                    float3 dp1 = ddx(i.posWS);
                    float3 dp2 = ddy(i.posWS);
                    float2 du1 = ddx(i.uv);
                    float2 du2 = ddy(i.uv);
                    float3 p2 = cross(dp2, N);
                    float3 p1 = cross(N, dp1);
                    float3 T = p2 * du1.x + p1 * du2.x;
                    float3 B = p2 * du1.y + p1 * du2.y;
                    float inv = rsqrt(max(max(dot(T, T), dot(B, B)), 1e-10));
                    N = normalize(T * inv * nt.x + B * inv * nt.y + N * nt.z);
                    smo = nm.z * _Smooth * 2.0;
                    ao = nm.w;
                }

                half3 albedo = tex.rgb * _Tint.rgb * i.col.rgb;
                float specPow = exp2(10.0 * smo + 1.0);
                float specAmt = smo * smo * 2.0;

                float4 sCoord = TransformWorldToShadowCoord(i.posWS);
                Light ml = GetMainLight(sCoord);
                half3 mc = ml.color * (ml.distanceAttenuation * ml.shadowAttenuation);
                half3 diff = mc * saturate(dot(N, ml.direction));
                half3 spec = mc * pow(saturate(dot(N, normalize(ml.direction + V))), specPow) * specAmt;

            #if defined(_ADDITIONAL_LIGHTS)
                uint count = GetAdditionalLightsCount();
                for (uint li = 0u; li < count; ++li)
                {
                    Light l = GetAdditionalLight(li, i.posWS, half4(1,1,1,1));
                    half3 lc = l.color * (l.distanceAttenuation * l.shadowAttenuation);
                    diff += lc * saturate(dot(N, l.direction));
                    spec += lc * pow(saturate(dot(N, normalize(l.direction + V))), specPow) * specAmt;
                }
            #endif

                if (_Trans > 0.001)
                {
                    float tr = pow(saturate(dot(V, -ml.direction)), 3.0) * _Trans;
                    diff += mc * tr;
                }

                half3 amb = SampleSH(N);
                half3 col = albedo * (amb * ao + diff) + spec;

                float dist = length(i.posWS - _WorldSpaceCameraPos);
                float ff = unity_FogParams.x * dist;
                float distT = saturate(exp2(-ff * ff));
                float groundT = exp(-HollowGroundTau(i.posWS));
                col = lerp(unity_FogColor.rgb, col, distT * groundT);
                return half4(col, outA);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull Off

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                half4 _Tint;
                half _Cutoff;
                half _Smooth;
                half _NormalAmt;
                half _Trans;
                float _Wind;
                float _FadeStart;
                float _FadeEnd;
                float _Cull;
                float _AlphaToMask;
            CBUFFER_END

            float3 _LightDirection;
            float3 _LightPosition;

            struct SAttr { float4 posOS : POSITION; float3 nOS : NORMAL; float2 uv : TEXCOORD0; };
            struct SVary { float4 posCS : SV_POSITION; float2 uv : TEXCOORD0; };

            SVary ShadowVert(SAttr a)
            {
                SVary o;
                float3 pw = TransformObjectToWorld(a.posOS.xyz);
                float3 nw = TransformObjectToWorldNormal(a.nOS);
            #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 ld = normalize(_LightPosition - pw);
            #else
                float3 ld = _LightDirection;
            #endif
                float4 pc = TransformWorldToHClip(ApplyShadowBias(pw, nw, ld));
            #if UNITY_REVERSED_Z
                pc.z = min(pc.z, UNITY_NEAR_CLIP_VALUE * pc.w);
            #else
                pc.z = max(pc.z, UNITY_NEAR_CLIP_VALUE * pc.w);
            #endif
                o.posCS = pc;
                o.uv = a.uv * _MainTex_ST.xy + _MainTex_ST.zw;
                return o;
            }

            half4 ShadowFrag(SVary i) : SV_Target
            {
                if (_Cutoff > 0.0001)
                {
                    half a = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).a;
                    clip(a - _Cutoff);
                }
                return 0;
            }
            ENDHLSL
        }
    }
    FallBack Off
}
