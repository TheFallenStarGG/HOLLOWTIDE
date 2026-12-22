Shader "Hollow/Beast"
{
    Properties
    {
        _Mode ("0 void, 1 tooth, 2 gum, 3 eye", Float) = 0
        _Pupil ("Pupil width", Float) = 0.16
        _Glow ("Eye glow", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        Pass
        {
            Name "ForwardUnlit"
            Tags { "LightMode"="UniversalForward" }
            Cull Off

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Mode;
                float _Pupil;
                float _Glow;
            CBUFFER_END

            struct A { float4 p : POSITION; float3 n : NORMAL; float4 c : COLOR; };
            struct V { float4 p : SV_POSITION; float3 n : TEXCOORD0; float3 w : TEXCOORD1; float3 o : TEXCOORD2; float4 c : COLOR; };

            V Vert(A i)
            {
                V o;
                o.w = TransformObjectToWorld(i.p.xyz);
                o.p = TransformWorldToHClip(o.w);
                o.n = TransformObjectToWorldNormal(i.n);
                o.o = i.p.xyz;
                o.c = i.c;
                return o;
            }

            float Hash(float3 p) { return frac(sin(dot(p, float3(12.9898, 78.233, 37.719))) * 43758.5453); }

            half4 Frag(V i) : SV_Target
            {
                if (_Mode < 0.5) return half4(0, 0, 0, 1);

                float3 view = normalize(_WorldSpaceCameraPos - i.w);
                float3 n = normalize(i.n);
                if (dot(n, view) < 0) n = -n;
                float facing = saturate(dot(n, view));
                float3 key = normalize(view + float3(0.15, 0.7, 0.1));
                float diff = saturate(dot(n, key) * 0.6 + 0.4);
                float spec = pow(saturate(dot(n, normalize(key + view))), 48.0);

                if (_Mode < 1.5)
                {
                    float streak = 0.85 + 0.15 * sin(i.o.x * 260.0 + sin(i.o.y * 90.0) * 2.0);
                    float speck = 0.9 + 0.1 * Hash(floor(i.o * 160.0));
                    float3 col = i.c.rgb * diff * diff * streak * speck * (0.35 + 0.65 * facing) + spec * 0.35 * i.c.a;
                    return half4(col, 1);
                }

                if (_Mode < 2.5)
                {
                    float wet = pow(saturate(dot(n, normalize(key + view))), 90.0);
                    float vein = 0.75 + 0.25 * sin(i.o.x * 140.0 + sin(i.o.z * 110.0) * 3.0);
                    float3 col = i.c.rgb * diff * vein * (0.25 + 0.75 * facing) + wet * 0.45;
                    return half4(col, 1);
                }

                float3 p = normalize(i.o);
                if (p.z < 0) return half4(0, 0, 0, 1);
                float r = length(p.xy);
                float ang = atan2(p.y, p.x);
                float iris = smoothstep(0.98, 0.55, r);
                float fiber = 0.7 + 0.3 * sin(ang * 46.0 + sin(r * 31.0) * 2.5);
                float half_h = sqrt(saturate(1.0 - (p.y * p.y) / 0.55));
                float slit = smoothstep(_Pupil * half_h, _Pupil * half_h * 0.6, abs(p.x));
                float3 outer = float3(0.55, 0.12, 0.01);
                float3 inner = float3(1.6, 1.15, 0.28);
                float3 col = lerp(outer, inner, smoothstep(0.75, 0.12, r)) * fiber * iris;
                col *= 1.0 - slit;
                float veins = smoothstep(0.93, 1.0, sin(ang * 17.0 + sin(r * 19.0) * 3.0)) * smoothstep(0.55, 0.9, r);
                col += float3(0.35, 0.0, 0.0) * veins;
                float glint = smoothstep(0.075, 0.03, length(p.xy - float2(-0.24, 0.3)));
                col = col * _Glow + glint * 1.4;
                return half4(col, 1);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
