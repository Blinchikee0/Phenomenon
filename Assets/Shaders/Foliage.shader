// Степная растительность: цвет из вершин, ветер с бегущими волнами (ковыль), просвечивание, тени, туман.
// Вершинный цвет: RGB — альбедо, A — гибкость (0 у корня, 1 у кончика).
Shader "Phenomenon/Foliage"
{
    Properties
    {
        _BaseColor ("Tint", Color) = (1, 1, 1, 1)
        _Wind ("Wind strength", Float) = 0.22
        _WindSpeed ("Wind speed", Float) = 1.3
        _WindDir ("Wind direction (xz)", Vector) = (1, 0, 0.35, 0)
        _Translucency ("Translucency", Float) = 0.45
        _Sheen ("Silver sheen in gusts", Float) = 0.35
        _UpBlend ("Normal to up blend", Range(0, 1)) = 0.45
        _RootAO ("Root darkening", Range(0, 1)) = 0.45
        _Wrap ("Wrap lighting", Range(0, 1)) = 0.45
        _DetailTex ("Detail (world XZ)", 2D) = "white" {}
        _DetailScale ("Detail scale", Float) = 0.35
        _DetailStrength ("Detail strength", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" }
        Cull Off

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
        half4 _BaseColor;
        float _Wind;
        float _WindSpeed;
        float4 _WindDir;
        half _Translucency;
        half _Sheen;
        half _UpBlend;
        half _RootAO;
        half _Wrap;
        float _DetailScale;
        half _DetailStrength;
        CBUFFER_END
        TEXTURE2D(_DetailTex); SAMPLER(sampler_DetailTex);
        float4 _PlayerPos; // xyz — позиция игрока, w — радиус, в котором трава расступается

        // Возвращает смещённую позицию; gust — сила порыва (0..1) для серебристого отлива.
        float3 Sway(float3 ws, float w, out float gust)
        {
            // трава расступается вокруг игрока
            float2 dp = ws.xz - _PlayerPos.xz;
            float pd = length(dp);
            float push = saturate(1.0 - pd / max(_PlayerPos.w, 0.01)) * w * step(abs(ws.y - _PlayerPos.y), 2.0);
            ws.xz += (dp / max(pd, 0.05)) * push * 0.45;
            ws.y -= push * 0.25;
            float t = _Time.y * _WindSpeed;
            float2 d = normalize(_WindDir.xz + 1e-4);
            float along = dot(ws.xz, d);
            // крупные бегущие волны по степи
            gust = saturate(sin(along * 0.11 - t * 0.9) * 0.5 + 0.5);
            gust = gust * gust;
            // мелкая дрожь стеблей
            float flutter = sin(t * 2.3 + ws.x * 1.7 + ws.z * 1.1) * 0.25 + sin(t * 3.7 + ws.z * 2.3) * 0.12;
            float amt = _Wind * w * w;
            float bend = amt * (0.35 + gust * 1.1 + flutter);
            float3 off = float3(d.x, 0, d.y) * bend;
            off.y = -abs(bend) * 0.35;
            return ws + off;
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fragment _ _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; half4 color : COLOR; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                half4 color : TEXCOORD2;
                float gust : TEXCOORD3;
                float fog : TEXCOORD4;
            };

            Varyings vert (Attributes v)
            {
                Varyings o;
                float3 ws = TransformObjectToWorld(v.positionOS.xyz);
                float g;
                ws = Sway(ws, v.color.a, g);
                o.positionWS = ws;
                o.positionCS = TransformWorldToHClip(ws);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.color = v.color;
                o.gust = g;
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half4 frag (Varyings i, bool front : SV_IsFrontFace) : SV_Target
            {
                float3 n = normalize(i.normalWS) * (front ? 1.0 : -1.0);
                // трава освещается почти как поверхность земли — без жёстких граней
                n = normalize(lerp(n, float3(0, 1, 0), _UpBlend));
                float4 sc = TransformWorldToShadowCoord(i.positionWS);
                Light L = GetMainLight(sc);
                half3 albedo = i.color.rgb * _BaseColor.rgb;
                if (_DetailStrength > 0)
                {
                    half3 d1 = SAMPLE_TEXTURE2D(_DetailTex, sampler_DetailTex, i.positionWS.xz * _DetailScale).rgb;
                    half3 d2 = SAMPLE_TEXTURE2D(_DetailTex, sampler_DetailTex, i.positionWS.xz * _DetailScale * 0.137 + 0.31).rgb;
                    half3 d = d1 * (d2 * 0.6 + 0.4) * 2.0;
                    albedo *= lerp(half3(1, 1, 1), d, _DetailStrength);
                }
                half tip = i.color.a;
                albedo += _Sheen * i.gust * tip * half3(0.55, 0.55, 0.5);

                half ndl = saturate(dot(n, L.direction) * (1.0 - _Wrap) + _Wrap);
                half sh = L.shadowAttenuation * L.distanceAttenuation;
                half3 V = SafeNormalize(GetWorldSpaceViewDir(i.positionWS));
                half back = pow(saturate(dot(V, -L.direction)), 4) * _Translucency * (0.3 + tip);
                half3 col = albedo * L.color * (ndl + back) * sh;

                half ao = lerp(_RootAO, 1.0, saturate(tip * 1.4));
                #if defined(_SCREEN_SPACE_OCCLUSION)
                    float2 suv = GetNormalizedScreenSpaceUV(i.positionCS);
                    AmbientOcclusionFactor aof = GetScreenSpaceAmbientOcclusion(suv);
                    ao *= aof.indirectAmbientOcclusion;
                #endif
                col += albedo * SampleSH(n) * ao;

                #if defined(_ADDITIONAL_LIGHTS)
                    InputData inputData = (InputData)0;
                    inputData.positionWS = i.positionWS;
                    inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                    uint count = GetAdditionalLightsCount();
                    LIGHT_LOOP_BEGIN(count)
                        Light al = GetAdditionalLight(lightIndex, i.positionWS, half4(1, 1, 1, 1));
                        half a = al.distanceAttenuation * al.shadowAttenuation;
                        col += albedo * al.color * a * (saturate(dot(n, al.direction)) * 0.6 + 0.4);
                    LIGHT_LOOP_END
                #endif

                col = MixFog(col, i.fog);
                return half4(col, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;
            float3 _LightPosition;

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; half4 color : COLOR; };
            struct Varyings { float4 positionCS : SV_POSITION; };

            Varyings vert (Attributes v)
            {
                Varyings o;
                float3 ws = TransformObjectToWorld(v.positionOS.xyz);
                float g;
                ws = Sway(ws, v.color.a, g);
                float3 nws = TransformObjectToWorldNormal(v.normalOS);
                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                    float3 ld = normalize(_LightPosition - ws);
                #else
                    float3 ld = _LightDirection;
                #endif
                float4 cs = TransformWorldToHClip(ApplyShadowBias(ws, nws, ld));
                #if UNITY_REVERSED_Z
                    cs.z = min(cs.z, UNITY_NEAR_CLIP_VALUE);
                #else
                    cs.z = max(cs.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                o.positionCS = cs;
                return o;
            }
            half4 frag (Varyings i) : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            struct Attributes { float4 positionOS : POSITION; half4 color : COLOR; };
            struct Varyings { float4 positionCS : SV_POSITION; };
            Varyings vert (Attributes v)
            {
                Varyings o;
                float g;
                o.positionCS = TransformWorldToHClip(Sway(TransformObjectToWorld(v.positionOS.xyz), v.color.a, g));
                return o;
            }
            half frag (Varyings i) : SV_Target { return i.positionCS.z; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; half4 color : COLOR; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; };
            Varyings vert (Attributes v)
            {
                Varyings o;
                float g;
                o.positionCS = TransformWorldToHClip(Sway(TransformObjectToWorld(v.positionOS.xyz), v.color.a, g));
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                return o;
            }
            half4 frag (Varyings i, bool front : SV_IsFrontFace) : SV_Target
            {
                float3 n = normalize(i.normalWS) * (front ? 1.0 : -1.0);
                n = normalize(lerp(n, float3(0, 1, 0), _UpBlend));
                return half4(n, 0);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
