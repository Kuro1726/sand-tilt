// Clear ice: milky at the edges, with two slanted streaks of light.
Shader "SandTilt/Ice"
{
    Properties { _Tint ("Tint", Color) = (.72,.9,1,1) }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha ZWrite Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
            CBUFFER_END
            struct Varying { float4 clip : SV_POSITION; half3 normal : TEXCOORD0; float3 world : TEXCOORD1; float3 local : TEXCOORD2; };
            Varying Vert(float4 pos : POSITION, float3 normal : NORMAL) { Varying o; o.local = pos.xyz; o.world = TransformObjectToWorld(pos.xyz); o.clip = TransformWorldToHClip(o.world); o.normal = TransformObjectToWorldNormal(normal); return o; }
            half4 Frag(Varying i) : SV_Target
            {
                half3 n = normalize(i.normal), v = GetWorldSpaceNormalizeViewDir(i.world);
                half rim = 1 - abs(n.y) * step(1.0, i.local.y); half edge = smoothstep(.02, .6, 1 - saturate(n.y)) * step(.9, i.local.y);
                float d = i.local.x + i.local.z * .35; half streak = (smoothstep(-.42, -.4, d) * smoothstep(-.2, -.22, d) + smoothstep(-.12, -.1, d) * smoothstep(-.04, -.06, d)) * saturate(n.y);
                half a = .13 + .12 * rim + .55 * edge + .24 * streak;
                return half4(lerp(_Tint.rgb, 1, saturate(edge + streak)), saturate(a));
            }
            ENDHLSL
        }
    }
}
