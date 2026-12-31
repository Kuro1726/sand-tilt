// A dark line around a toy: the same shape, a little fatter, seen from the inside.
Shader "SandTilt/Outline"
{
    Properties { _BaseColor ("Colour", Color) = (.1,.08,.19,1) _Width ("Width", Range(0,.1)) = .015 }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Cull Front
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                float _Width;
            CBUFFER_END
            struct Input { float4 pos : POSITION; float3 normal : NORMAL; };
            float4 Vert(Input i) : SV_POSITION { return TransformWorldToHClip(TransformObjectToWorld(i.pos.xyz) + TransformObjectToWorldNormal(i.normal) * _Width); }
            half4 Frag() : SV_Target { return _BaseColor; }
            ENDHLSL
        }
    }
}
