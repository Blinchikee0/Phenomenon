// Контур для подсветки объектов при взаимодействии (inverted hull).
Shader "Phenomenon/Outline"
{
    Properties
    {
        _Color ("Color", Color) = (1, 0.82, 0.35, 1)
        _Width ("Width", Float) = 0.012
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry+50" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Name "Outline"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Cull Front
            ZWrite On
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
            half4 _Color;
            float _Width;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; };

            Varyings vert (Attributes v)
            {
                Varyings o;
                float3 ws = TransformObjectToWorld(v.positionOS.xyz);
                float3 c = TransformObjectToWorld(float3(0, 0, 0));
                float3 n = normalize(TransformObjectToWorldNormal(v.normalOS));
                float3 r = ws - c;
                r = length(r) > 1e-4 ? normalize(r) : n;
                float3 dir = normalize(n + r * 0.9);
                float dist = length(GetCameraPositionWS() - ws);
                ws += dir * _Width * clamp(dist * 0.3, 0.6, 6);
                o.positionCS = TransformWorldToHClip(ws);
                return o;
            }

            half4 frag (Varyings i) : SV_Target { return _Color; }
            ENDHLSL
        }
    }
}
