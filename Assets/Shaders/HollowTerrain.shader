Shader "Hollow/Terrain"
{
    Properties
    {
        _AlbedoArr ("Albedo+Height", 2DArray) = "" {}
        _NormalArr ("Normal+Smooth+AO", 2DArray) = "" {}
        _Splat0 ("Splat0", 2D) = "red" {}
        _Splat1 ("Splat1", 2D) = "black" {}
        _DataTex ("Data", 2D) = "white" {}
        _Macro ("Macro", 2D) = "gray" {}
        _Detail ("Detail", 2D) = "gray" {}
        _Ext ("Extent", Vector) = (-168,-28,0.002976,0.003571)
        _TileA ("Tiles 0-3", Vector) = (0.25,0.22,0.3,0.3)
        _TileB ("Tiles 4-7", Vector) = (0.3,0.28,0.2,0.28)
        _Refl ("Fake sky reflection", Color) = (0.10,0.15,0.24,1)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            Cull Back

            HLSLPROGRAM
            #pragma target 3.5
            #pragma require 2darray
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            #define HFOG_STEPS 6

            TEXTURE2D_ARRAY(_AlbedoArr);
            SAMPLER(sampler_AlbedoArr);
            TEXTURE2D_ARRAY(_NormalArr);
            SAMPLER(sampler_NormalArr);
            TEXTURE2D(_Splat0);
            SAMPLER(sampler_Splat0);
            TEXTURE2D(_Splat1);
            SAMPLER(sampler_Splat1);
            TEXTURE2D(_DataTex);
            SAMPLER(sampler_DataTex);
            TEXTURE2D(_Macro);
            SAMPLER(sampler_Macro);
            TEXTURE2D(_Detail);
            SAMPLER(sampler_Detail);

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
                float4 _Ext;
                float4 _TileA;
                float4 _TileB;
                half4 _Refl;
            CBUFFER_END

            struct Attr
            {
                float4 posOS : POSITION;
                float3 nOS : NORMAL;
            };

            struct Vary
            {
                float4 posCS : SV_POSITION;
                float3 posWS : TEXCOORD0;
                half3 nWS : TEXCOORD1;
            };

            Vary Vert(Attr a)
            {
                Vary o;
                float3 pw = TransformObjectToWorld(a.posOS.xyz);
                o.posWS = pw;
                o.posCS = TransformWorldToHClip(pw);
                o.nWS = TransformObjectToWorldNormal(a.nOS);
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


            float LayerTile(int idx)
            {
                return idx < 4 ? _TileA[idx] : _TileB[idx - 4];
            }

            void SampleLayer(int idx, float3 pos, float3 N, bool nearOn, out float3 alb, out float hgt, out float smo, out float ao, out float3 pv)
            {
                float tile = LayerTile(idx);
                pv = float3(0, 0, 0);
                smo = 0.2;
                ao = 1.0;
                if (idx == 6)
                {
                    float3 bw = pow(abs(N), 4.0);
                    bw /= (bw.x + bw.y + bw.z + 0.0001);
                    float2 uY = pos.xz * tile;
                    float2 uX = pos.zy * tile;
                    float2 uZ = pos.xy * tile;
                    float4 aY = SAMPLE_TEXTURE2D_ARRAY(_AlbedoArr, sampler_AlbedoArr, uY, idx);
                    float4 aX = SAMPLE_TEXTURE2D_ARRAY(_AlbedoArr, sampler_AlbedoArr, uX, idx);
                    float4 aZ = SAMPLE_TEXTURE2D_ARRAY(_AlbedoArr, sampler_AlbedoArr, uZ, idx);
                    float4 a4 = aY * bw.y + aX * bw.x + aZ * bw.z;
                    alb = a4.rgb;
                    hgt = a4.a;
                    if (nearOn)
                    {
                        float4 nY = SAMPLE_TEXTURE2D_ARRAY(_NormalArr, sampler_NormalArr, uY, idx);
                        float4 nX = SAMPLE_TEXTURE2D_ARRAY(_NormalArr, sampler_NormalArr, uX, idx);
                        float4 nZ = SAMPLE_TEXTURE2D_ARRAY(_NormalArr, sampler_NormalArr, uZ, idx);
                        float2 tY = nY.xy * 2.0 - 1.0;
                        float2 tX = nX.xy * 2.0 - 1.0;
                        float2 tZ = nZ.xy * 2.0 - 1.0;
                        pv = bw.y * float3(tY.x, 0, tY.y) + bw.x * float3(0, tX.y, tX.x) + bw.z * float3(tZ.x, tZ.y, 0);
                        float4 nm = nY * bw.y + nX * bw.x + nZ * bw.z;
                        smo = nm.z;
                        ao = nm.w;
                    }
                }
                else
                {
                    float2 uv = pos.xz * tile;
                    float4 a4 = SAMPLE_TEXTURE2D_ARRAY(_AlbedoArr, sampler_AlbedoArr, uv, idx);
                    alb = a4.rgb;
                    hgt = a4.a;
                    if (nearOn)
                    {
                        float4 nm = SAMPLE_TEXTURE2D_ARRAY(_NormalArr, sampler_NormalArr, uv, idx);
                        float2 t = nm.xy * 2.0 - 1.0;
                        pv = float3(t.x, 0, t.y);
                        smo = nm.z;
                        ao = nm.w;
                    }
                }
            }

            half4 Frag(Vary i) : SV_Target
            {
                float3 N = normalize(i.nWS);
                float3 V = GetWorldSpaceNormalizeViewDir(i.posWS);
                float dCam = length(i.posWS - _WorldSpaceCameraPos);
                bool nearOn = dCam < 70.0;
                float2 xz = i.posWS.xz;
                float2 suv = (xz - _Ext.xy) * _Ext.zw;

                half4 s0 = SAMPLE_TEXTURE2D(_Splat0, sampler_Splat0, suv);
                half4 s1 = SAMPLE_TEXTURE2D(_Splat1, sampler_Splat1, suv);
                half4 dat = SAMPLE_TEXTURE2D(_DataTex, sampler_DataTex, suv);
                half4 mac = SAMPLE_TEXTURE2D(_Macro, sampler_Macro, xz * 0.03);

                float wa[8];
                wa[0] = s0.x; wa[1] = s0.y; wa[2] = s0.z; wa[3] = s0.w;
                wa[4] = s1.x; wa[5] = s1.y; wa[6] = s1.z; wa[7] = s1.w;
                float m1 = -1.0;
                float m2 = -1.0;
                int i1 = 0;
                int i2 = 0;
                [unroll]
                for (int k = 0; k < 8; k++)
                {
                    float v = wa[k];
                    if (v > m1) { m2 = m1; i2 = i1; m1 = v; i1 = k; }
                    else if (v > m2) { m2 = v; i2 = k; }
                }
                m2 = max(m2, 0.0);
                float tw = max(m1 + m2, 0.0001);
                float t1 = m1 / tw;
                float t2 = 1.0 - t1;

                float3 alb1, alb2, pv1, pv2;
                float h1, h2, sm1, sm2, ao1, ao2;
                SampleLayer(i1, i.posWS, N, nearOn, alb1, h1, sm1, ao1, pv1);
                SampleLayer(i2, i.posWS, N, nearOn, alb2, h2, sm2, ao2, pv2);

                float b1 = h1 * 0.5 + t1;
                float b2 = h2 * 0.5 + t2;
                float mx = max(b1, b2) - 0.3;
                float k1 = max(b1 - mx, 0.0);
                float k2 = max(b2 - mx, 0.0);
                float ks = max(k1 + k2, 0.0001);
                k1 /= ks;
                k2 /= ks;

                float3 albedo = alb1 * k1 + alb2 * k2;
                float hMix = h1 * k1 + h2 * k2;
                float smo = sm1 * k1 + sm2 * k2;
                float ao = ao1 * k1 + ao2 * k2;
                float3 pv = pv1 * k1 + pv2 * k2;

                float nearF = 1.0 - smoothstep(14.0, 45.0, dCam);
                float3 detA = float3(0, 0, 0);
                if (nearOn)
                {
                    half4 d1 = SAMPLE_TEXTURE2D(_Detail, sampler_Detail, xz * 2.7);
                    half4 d2 = SAMPLE_TEXTURE2D(_Detail, sampler_Detail, xz * 9.3 + 0.37);
                    albedo *= 0.78 + 0.44 * lerp(0.5, d1.b * d2.b * 2.0, nearF);
                    float2 dn = (d1.rg * 2.0 - 1.0) * 0.6 + (d2.rg * 2.0 - 1.0) * 0.4;
                    pv += float3(dn.x, 0, dn.y) * (0.45 * nearF);
                }

                albedo *= lerp(0.78, 1.22, mac.r) * float3(1.0 + (mac.g - 0.5) * 0.14, 1.0, 1.0 - (mac.g - 0.5) * 0.14);
                albedo *= lerp(0.9, 1.1, mac.b);

                float wet = saturate(dat.g + smoothstep(0.55, -0.25, i.posWS.y) * 0.85);
                float pLevel = saturate((wet - 0.5) * 1.7);
                float pud = saturate((pLevel * 0.85 - hMix) * 12.0) * step(0.001, pLevel);
                albedo = lerp(albedo * lerp(1.0, 0.55, wet), float3(0.025, 0.04, 0.045), pud);
                smo = lerp(smo, 0.97, pud);
                smo = lerp(smo, max(smo, 0.55), wet * 0.6);
                pv *= (1.0 - pud * 0.92);

                N = normalize(N + pv * 0.9);

                float aoT = lerp(1.0, saturate(ao * 1.15), 0.85) * dat.r;
                float3 albF = albedo;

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

                half3 amb = SampleSH(N);
                half3 col = albF * (amb * aoT + diff * lerp(1.0, aoT, 0.45)) + spec * aoT;

                float fres = pow(1.0 - saturate(dot(N, V)), 4.0);
                col += _Refl.rgb * (fres * smo * smo + 0.04 * _Refl.a * pud);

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
