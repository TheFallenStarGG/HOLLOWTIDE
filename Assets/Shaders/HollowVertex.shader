Shader "Hollow/Vertex"
{
    Properties
    {
        _BaseMap ("Detail (RGB multiplier, A height)", 2D) = "gray" {}
        _Tint ("Tint", Color) = (1,1,1,1)
        _Tiling ("World tiling (1/m)", Float) = 0.5
        _DetailAmt ("Detail strength", Range(0,2)) = 1
        _DetailGain ("Detail gain", Float) = 2
        _Bump ("Bump", Range(0,0.3)) = 0.03
        _Smooth ("Smoothness", Range(0,1)) = 0.15
        [HDR] _Emission ("Emission", Color) = (0,0,0,0)
        _Refl ("Fake sky reflection", Color) = (0,0,0,0)
        _Sway ("Wind sway", Float) = 0
        _UseUV ("Use mesh UV", Float) = 0
        _Scroll ("UV scroll (xy) / (zw)", Vector) = (0,0,0,0)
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
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            #define HFOG_STEPS 6

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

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
                float4 _BaseMap_ST;
                half4 _Tint;
                half4 _Emission;
                half4 _Refl;
                float4 _Scroll;
                float _Tiling;
                half _DetailAmt;
                half _DetailGain;
                half _Bump;
                half _Smooth;
                float _Sway;
                float _Cull;
                float _UseUV;
            CBUFFER_END

            struct Attr
            {
                float4 posOS : POSITION;
                float3 nOS : NORMAL;
                half4 col : COLOR;
                float2 uv : TEXCOORD0;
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
                if (_Sway > 0.0001)
                {
                    float ph = pw.x * 0.55 + pw.z * 0.8;
                    pw.x += sin(_Time.y * 1.5 + ph) * _Sway * a.col.a;
                    pw.z += cos(_Time.y * 1.1 + ph * 1.3) * _Sway * 0.6 * a.col.a;
                }
                o.posWS = pw;
                o.posCS = TransformWorldToHClip(pw);
                o.nWS = TransformObjectToWorldNormal(a.nOS);
                o.col = a.col;
                o.uv = a.uv;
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

                float3 w = pow(abs(N), 4.0);
                w /= (w.x + w.y + w.z + 0.0001);
                float2 sc = _Scroll.xy * _Time.y;
                float2 uvX = i.posWS.zy * _Tiling + sc;
                float2 uvY = i.posWS.xz * _Tiling + sc;
                float2 uvZ = i.posWS.xy * _Tiling + sc;
                half4 d = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uvX) * w.x
                        + SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uvY) * w.y
                        + SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uvZ) * w.z;

                if (_UseUV > 0.5) d = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv * _Tiling);

                half3 detailMul = max(half3(0,0,0), lerp(half3(1,1,1), d.rgb * _DetailGain, _DetailAmt));
                half3 albedo = i.col.rgb * _Tint.rgb * detailMul;

                if (_Bump > 0.0001)
                {
                    float h = d.a * _Bump * saturate(1.0 - distance(i.posWS, _WorldSpaceCameraPos) / 12.0);
                    float3 sx = ddx(i.posWS);
                    float3 sy = ddy(i.posWS);
                    float3 r1 = cross(sy, N);
                    float3 r2 = cross(N, sx);
                    float det = dot(sx, r1);
                    float3 grad = sign(det) * (ddx(h) * r1 + ddy(h) * r2);
                    N = normalize(abs(det) * N - grad);
                }

                float specPow = exp2(10.0 * _Smooth + 1.0);
                float specAmt = _Smooth * _Smooth * 2.0;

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

                half3 amb = SampleSH(N);
                half3 col = albedo * (amb + diff) + spec;

                float fres = pow(1.0 - saturate(dot(N, V)), 4.0);
                col += _Refl.rgb * (fres * _Smooth + 0.04 * _Refl.a);
                col += _Emission.rgb;

                float dist = length(i.posWS - _WorldSpaceCameraPos);
                float ff = unity_FogParams.x * dist;
                float distT = saturate(exp2(-ff * ff));
                float groundT = exp(-HollowGroundTau(i.posWS));
                col = lerp(unity_FogColor.rgb, col, distT * groundT);
                return half4(col, 1);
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
            Cull Back

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;
            float3 _LightPosition;

            struct SAttr { float4 posOS : POSITION; float3 nOS : NORMAL; };
            struct SVary { float4 posCS : SV_POSITION; };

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
                return o;
            }

            half4 ShadowFrag(SVary i) : SV_Target { return 0; }
            ENDHLSL
        }
    }
    FallBack Off
}
