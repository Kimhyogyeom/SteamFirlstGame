// 테이프가 보여 주는 흔적: 윤곽이 빛나는 형체와 발자국. 벽 뒤에 있으면 희미하게 비친다.
Shader "RecordedRoom/EchoGlow"
{
    Properties
    {
        [HDR] _Color ("Color", Color) = (0.5, 0.8, 1, 1)
        _Rim ("Rim (0 = flat)", Range(0, 1)) = 1
        _Behind ("Seen through walls", Range(0, 1)) = 0.4
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent+10" }
        Blend SrcAlpha One
        ZWrite Off
        Cull Back

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
        half4 _Color;
        half _Rim;
        half _Behind;
        CBUFFER_END

        struct Attributes { float4 position : POSITION; float3 normal : NORMAL; };
        struct Varyings { float4 position : SV_POSITION; float3 normal : TEXCOORD0; float3 view : TEXCOORD1; };

        Varyings Vert(Attributes v)
        {
            Varyings o;
            float3 world = TransformObjectToWorld(v.position.xyz);
            o.position = TransformWorldToHClip(world);
            o.normal = TransformObjectToWorldNormal(v.normal);
            o.view = GetWorldSpaceViewDir(world);
            return o;
        }

        half4 Glow(Varyings i, half strength)
        {
            half edge = 1 - saturate(dot(normalize(i.normal), normalize(i.view)));
            half shape = lerp(1, 0.12 + 1.3 * edge * edge, _Rim);
            return half4(_Color.rgb, _Color.a * shape * strength);
        }
        ENDHLSL

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            ZTest LEqual
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            half4 Frag(Varyings i) : SV_Target { return Glow(i, 1); }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode" = "SRPDefaultUnlit" }
            ZTest Greater
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            half4 Frag(Varyings i) : SV_Target { return Glow(i, _Behind); }
            ENDHLSL
        }
    }
}
