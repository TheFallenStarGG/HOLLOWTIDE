Shader "Hollow/Water"
{
    Properties
    {
        _Deep ("Deep colour", Color) = (0.008,0.022,0.034,1)
        [HDR] _Sky ("Sky reflection", Color) = (0.09,0.14,0.23,1)
        _Swell ("Swell height", Range(0,0.1)) = 0.05
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            #define HFOG_STEPS 6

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
                half4 _Deep;
                half4 _Sky;
                float _Swell;
            CBUFFER_END

            struct Attr { float4 posOS : POSITION; };

            struct Vary
            {
                float4 posCS : SV_POSITION;
                float3 posWS : TEXCOORD0;
            };

            void Wave(float2 p, float2 dir, float len, float amp, float speed, inout float h, inout float2 g)
            {
                float k = 6.2831853 / len;
                float ph = dot(dir, p) * k + _Time.y * speed;
                float s = sin(ph);
                float e = exp(s - 1.0);
                h += amp * (e * 2.0 - 0.93);
                g += dir * (amp * 2.0 * e * cos(ph) * k);
            }

            void Swell(float2 p, float fade, out float h, out float2 g)
            {
                h = 0.0;
                g = float2(0.0, 0.0);
                Wave(p, float2(0.82, 0.57), 9.0, 0.55, 1.05, h, g);
                Wave(p, float2(-0.36, 0.93), 5.3, 0.28, 1.45, h, g);
                Wave(p, float2(0.97, -0.24), 3.1, 0.17, 1.9, h, g);
                h *= _Swell * fade;
                g *= _Swell * fade;
            }

            float Hash(float2 p)
            {
                p = frac(p * float2(0.1031, 0.1137));
                p += dot(p, p.yx + 19.19);
                return frac((p.x + p.y) * p.x);
            }

            float2 NoiseGrad(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                float2 u = f * f * (3.0 - 2.0 * f);
                float2 du = 6.0 * f * (1.0 - f);
                float a = Hash(i);
                float b = Hash(i + float2(1.0, 0.0));
                float c = Hash(i + float2(0.0, 1.0));
                float d = Hash(i + float2(1.0, 1.0));
                return du * float2(lerp(b - a, d - c, u.y), lerp(c - a, d - b, u.x));
            }

            Vary Vert(Attr a)
            {
                Vary o;
                float3 pw = TransformObjectToWorld(a.posOS.xyz);
                float fade = 1.0 - smoothstep(25.0, 70.0, distance(pw.xz, _WorldSpaceCameraPos.xz));
                float h;
                float2 g;
                Swell(pw.xz, fade, h, g);
                pw.y += h;
                o.posWS = pw;
                o.posCS = TransformWorldToHClip(pw);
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
                float dist = length(i.posWS - _WorldSpaceCameraPos);
                float3 V = GetWorldSpaceNormalizeViewDir(i.posWS);
                float2 p = i.posWS.xz;
                float t = _Time.y;

                float h;
                float2 g;
                Swell(p, 1.0 - smoothstep(25.0, 70.0, dist), h, g);

                float nearFade = 1.0 - smoothstep(6.0, 34.0, dist);
                float midFade = 1.0 - smoothstep(20.0, 110.0, dist);
                g += NoiseGrad(p * 0.85 + float2(0.23, 0.16) * t) * 0.07;
                g += NoiseGrad(p * 2.1 + float2(-0.31, 0.27) * t) * 0.05 * midFade;
                g += NoiseGrad(p * 5.7 + float2(0.52, -0.44) * t) * 0.03 * nearFade;
                float3 N = normalize(float3(-g.x, 1.0, -g.y));

                float nv = saturate(dot(N, V));
                float fres = 0.025 + 0.975 * pow(1.0 - nv, 5.0);
                float3 R = reflect(-V, N);
                half3 sky = lerp(_Sky.rgb, _Sky.rgb * 0.3, saturate(R.y * 1.6));
                half3 col = lerp(_Deep.rgb, sky, fres);

                float4 sCoord = TransformWorldToShadowCoord(i.posWS);
                Light ml = GetMainLight(sCoord);
                half3 mc = ml.color * (ml.distanceAttenuation * ml.shadowAttenuation);
                float nh = saturate(dot(N, normalize(ml.direction + V)));
                col += mc * (pow(nh, 420.0) * 5.0 + pow(nh, 60.0) * 0.25);
                col += _Deep.rgb * mc * saturate(h * 14.0 + 0.3);

            #if defined(_ADDITIONAL_LIGHTS)
                uint count = GetAdditionalLightsCount();
                for (uint li = 0u; li < count; ++li)
                {
                    Light l = GetAdditionalLight(li, i.posWS, half4(1,1,1,1));
                    half3 lc = l.color * (l.distanceAttenuation * l.shadowAttenuation);
                    float lh = saturate(dot(N, normalize(l.direction + V)));
                    col += lc * (pow(lh, 180.0) * 1.6 + saturate(dot(N, l.direction)) * 0.012);
                }
            #endif

                float ff = unity_FogParams.x * dist;
                float distT = saturate(exp2(-ff * ff));
                float groundT = exp(-HollowGroundTau(i.posWS));
                col = lerp(unity_FogColor.rgb, col, distT * groundT);
                return half4(col, 1);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
