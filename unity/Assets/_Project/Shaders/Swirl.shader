// The winning moment: thousands of grains burst out of the last bucket, hang in a spiral, then snap home row by row.
// All motion happens in the vertex shader. uv = place in the picture, uv2 = (layer, random a, random b).
Shader "SandTilt/Swirl"
{
    Properties { _Clock ("Seconds since the burst", Float) = 0 _From ("Burst point, in picture space", Vector) = (0,0,0,0) }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry+10" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Clock; float4 _From;
            CBUFFER_END
            struct Input { float4 corner : POSITION; float3 normal : NORMAL; half4 color : COLOR; float3 home : TEXCOORD0; float3 seed : TEXCOORD1; };
            struct Varying { float4 clip : SV_POSITION; half4 color : COLOR; };
            #define BEAT .227
            #define FLIGHT .34
            Varying Vert(Input i)
            {
                float a = i.seed.y, b = i.seed.z, u = saturate((_Clock - .52 - i.seed.x * BEAT - a * .05) / FLIGHT);
                float grow = 1 - exp(-_Clock * 8), radius = (.2 + 5.2 * b) * grow;
                float turn = (frac(a * 57) < .5 ? PI : 0) + i.seed.x * PI / 3 + a * (.84 + .6 * b) - radius * .42 + _Clock * 1.5;
                float3 cloud = _From.xyz + float3(cos(turn) * radius * .72, sin(turn) * radius - .7 * grow, -1.2 * grow * (.4 + b));
                float pull = u * u * (2.6 * u - 1.6);
                float3 at = lerp(cloud, i.home, pull);
                // Each grain tumbles while it flies and lies flat when it lands.
                float s, c; sincos((1 - u) * (_Clock * 6 + a * 40), s, c);
                float3 p = i.corner.xyz, n = i.normal; p = float3(p.x * c - p.y * s, p.x * s + p.y * c, p.z); n = float3(n.x * c - n.y * s, n.x * s + n.y * c, n.z);
                p = float3(p.x * c + p.z * s, p.y, p.z * c - p.x * s); n = float3(n.x * c + n.z * s, n.y, n.z * c - n.x * s);
                Varying o; o.clip = TransformObjectToHClip(at + p * step(u, .999) * saturate(_Clock * 20));
                half light = .62 + .38 * saturate(dot(n, normalize(float3(-.4, .7, -.6)))); o.color = half4(i.color.rgb * light, 1);
                return o;
            }
            half4 Frag(Varying i) : SV_Target { return i.color; }
            ENDHLSL
        }
    }
}
