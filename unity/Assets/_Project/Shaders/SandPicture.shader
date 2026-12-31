// The sand picture: one texel per grain, drawn as raised little squares lit from the top left.
Shader "SandTilt/SandPicture"
{
    Properties { _MainTex ("Grains", 2D) = "black" {} _Back ("Behind the sand", Color) = (.13,.09,.22,1) }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST, _MainTex_TexelSize; half4 _Back;
            CBUFFER_END
            struct Varying { float4 clip : SV_POSITION; float2 uv : TEXCOORD0; };
            Varying Vert(float4 pos : POSITION, float2 uv : TEXCOORD0) { Varying o; o.clip = TransformObjectToHClip(pos.xyz); o.uv = uv; return o; }
            half4 Grain(float2 uv) { return any(uv != saturate(uv)) ? half4(0,0,0,1) : SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_MainTex, uv, 0); }
            half4 Frag(Varying i) : SV_Target
            {
                float2 px = _MainTex_TexelSize.xy, cell = frac(i.uv * _MainTex_TexelSize.zw), centre = (floor(i.uv * _MainTex_TexelSize.zw) + .5) * px;
                half4 g = Grain(centre); half up = Grain(centre + float2(0, px.y)).a, down = Grain(centre - float2(0, px.y)).a, left = Grain(centre - float2(px.x, 0)).a;
                // Empty place: dark board, with a soft shadow under and beside the sand.
                half3 board = _Back.rgb * (1 - .45h * up * smoothstep(.2, 1, cell.y)) * (1 - .35h * left * smoothstep(.8, 0, cell.x));
                half edge = smoothstep(.72, .95, cell.y) * (.09h + .3h * (1 - up)) - smoothstep(.2, .03, cell.y) * (.12h + .2h * (1 - down)) - smoothstep(.84, .98, cell.x) * .07h;
                return half4(lerp(board, g.rgb * (1 + edge) + max(edge, 0) * .06h, g.a), 1);
            }
            ENDHLSL
        }
    }
}
