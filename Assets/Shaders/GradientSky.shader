// Стилизованное небо: градиент «зенит — горизонт — земля», солнце с ореолом, мягкие облака.
Shader "Phenomenon/GradientSky"
{
    Properties
    {
        _Top ("Zenith", Color) = (0.25, 0.45, 0.75, 1)
        _Horizon ("Horizon", Color) = (0.9, 0.75, 0.55, 1)
        _Bottom ("Ground", Color) = (0.35, 0.3, 0.25, 1)
        _HorizonWidth ("Horizon width", Range(0.02, 1)) = 0.35
        _SunDir ("Sun direction (to sun)", Vector) = (0, 0.3, 1, 0)
        _SunColor ("Sun color", Color) = (1, 0.9, 0.7, 1)
        _SunSize ("Sun size", Range(0.001, 0.2)) = 0.04
        _SunGlow ("Sun glow", Range(0, 4)) = 1
        _CloudColor ("Cloud color", Color) = (1, 0.95, 0.9, 1)
        _CloudShadow ("Cloud shadow", Color) = (0.6, 0.6, 0.7, 1)
        _CloudAmount ("Cloud amount", Range(0, 1)) = 0.45
        _CloudScale ("Cloud scale", Float) = 1.2
        _CloudSpeed ("Cloud speed", Float) = 0.01
        _Exposure ("Exposure", Range(0, 3)) = 1
        _Stars ("Stars", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" "RenderPipeline" = "UniversalPipeline" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
            half4 _Top, _Horizon, _Bottom, _SunColor, _CloudColor, _CloudShadow;
            float4 _SunDir;
            float _HorizonWidth, _SunSize, _SunGlow, _CloudAmount, _CloudScale, _CloudSpeed, _Exposure, _Stars;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 dir : TEXCOORD0; };

            Varyings vert (Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.dir = v.positionOS.xyz;
                return o;
            }

            float hash21(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
            float vnoise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                float2 u = f * f * (3 - 2 * f);
                return lerp(lerp(hash21(i), hash21(i + float2(1, 0)), u.x), lerp(hash21(i + float2(0, 1)), hash21(i + float2(1, 1)), u.x), u.y);
            }
            float fbm(float2 p)
            {
                float s = 0, a = 0.5;
                for (int k = 0; k < 5; k++) { s += a * vnoise(p); p = p * 2.03 + 17.1; a *= 0.5; }
                return s;
            }

            half4 frag (Varyings i) : SV_Target
            {
                float3 d = normalize(i.dir);
                float y = d.y;
                // Небо
                float up = saturate(y / max(_HorizonWidth, 0.02));
                half3 col = lerp(_Horizon.rgb, _Top.rgb, pow(up, 0.65));
                // Под горизонтом — «земля» с мягким переходом
                float down = saturate(-y * 6);
                col = lerp(col, _Bottom.rgb, down);
                // Солнце и ореол
                float3 sd = normalize(_SunDir.xyz);
                float cosA = dot(d, sd);
                float sun = smoothstep(1 - _SunSize * 0.02, 1 - _SunSize * 0.015, cosA);
                float glow = pow(saturate(cosA), 8) * 0.35 + pow(saturate(cosA), 64) * 0.6;
                col += _SunColor.rgb * glow * _SunGlow * (1 - down);
                // Облака: проекция на купол
                if (y > 0.01 && _CloudAmount > 0.001)
                {
                    float2 uv = d.xz / (y + 0.12) * _CloudScale;
                    uv += _Time.y * _CloudSpeed * float2(1, 0.3);
                    float n = fbm(uv);
                    float c = smoothstep(1 - _CloudAmount, 1 - _CloudAmount + 0.18, n);
                    float lit = saturate(fbm(uv + sd.xz * 0.15) - n + 0.6);
                    half3 cc = lerp(_CloudShadow.rgb, _CloudColor.rgb, lit);
                    cc += _SunColor.rgb * pow(saturate(cosA), 6) * 0.5;
                    float fade = saturate(y * 6);
                    col = lerp(col, cc, c * fade * 0.92);
                }
                // Звёзды
                if (_Stars > 0.001 && y > 0)
                {
                    float2 sp = d.xz / (y + 0.3) * 140;
                    float st = step(0.996, hash21(floor(sp))) * saturate(y * 3);
                    col += st * _Stars;
                }
                col += _SunColor.rgb * sun * 3 * (1 - down);
                return half4(col * _Exposure, 1);
            }
            ENDHLSL
        }
    }
}
