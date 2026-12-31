// Glossy toy plastic for mobile. The studio lights are computed in the shader, so no reflection probe is needed.
Shader "SandTilt/Toy"
{
    Properties
    {
        _BaseColor ("Colour", Color) = (1,1,1,1)
        _Gloss ("Gloss", Range(0,1)) = 1
        _Grain ("Sand grain", Range(0,1)) = 0
        _Glow ("Glow", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor;
            half _Gloss, _Grain, _Glow;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Input { float4 pos : POSITION; float3 normal : NORMAL; half4 color : COLOR; };
            struct Varying { float4 clip : SV_POSITION; float3 world : TEXCOORD0; half3 normal : TEXCOORD1; float3 local : TEXCOORD2; half4 color : COLOR; };

            Varying Vert(Input i)
            {
                Varying o;
                o.world = TransformObjectToWorld(i.pos.xyz);
                o.clip = TransformWorldToHClip(o.world);
                o.normal = TransformObjectToWorldNormal(i.normal);
                o.local = i.pos.xyz;
                o.color = i.color;
                return o;
            }

            half Hash(float2 p) { p = frac(p * float2(.1031, .1030) + 7.3); p += dot(p, p.yx + 33.33); return frac((p.x + p.y) * p.x); }

            // Bends bright light over softly, so a surface facing the light keeps its own colour instead of burning out.
            half3 Expose(half3 x) { return 1.17h * (1.0h - exp(-1.55h * x)); }

            half4 Frag(Varying i) : SV_Target
            {
                half3 n = normalize(i.normal), v = GetWorldSpaceNormalizeViewDir(i.world);
                half cell = Hash(floor(i.local.xz * 11.0) + 91.0);
                half3 albedo = _BaseColor.rgb * i.color.rgb * lerp(1.0h, .74h + .52h * cell, _Grain);
                Light light = GetMainLight(TransformWorldToShadowCoord(i.world));

                // Soft wrapped light: toys look moulded, not chalky. Shade keeps its colour instead of going grey.
                half facing = saturate((dot(n, light.direction) + .3h) / 1.3h) * lerp(.25h, 1.0h, light.shadowAttenuation);
                half3 ambient = lerp(half3(.34, .27, .46), half3(.62, .62, .74), n.y * .5h + .5h);
                half3 colour = lerp(albedo * albedo, albedo, .45h + .55h * facing) * Expose(ambient + light.color * facing);

                // Studio reflections: a big window overhead and a tall strip on the left.
                half3 r = reflect(-v, n);
                half2 window = r.xz / max(r.y, .05h) - half2(-.45, .1);
                half sky = smoothstep(.75h, .45h, abs(window.x)) * smoothstep(.6h, .3h, abs(window.y)) * smoothstep(.1h, .3h, r.y);
                half2 around = normalize(r.xz + .0001h);
                half strip = smoothstep(.9h, 1.0h, dot(around, normalize(half2(-.72, -.69)))) * smoothstep(-.8h, -.2h, r.y) * smoothstep(.85h, .1h, r.y);
                half fresnel = pow(1.0h - saturate(dot(n, v)), 4.0h);
                half3 h = normalize(light.direction + v);
                half dotShine = smoothstep(.55h, 1.0h, pow(saturate(dot((float3)n, (float3)h)), 220.0)) * light.shadowAttenuation;
                half open = i.color.a * i.color.r * i.color.r;
                colour += _Gloss * open * (sky * (.16h + .5h * fresnel) + strip * .26h + dotShine * .8h + fresnel * .16h * half3(.8, .75, 1));

                colour = lerp(colour, _BaseColor.rgb * 1.3h + .13h, _Glow * .6h);
                return half4(colour, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Tags { "LightMode"="ShadowCaster" }
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/CommonMaterial.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            float4 Vert(float4 pos : POSITION, float3 normal : NORMAL) : SV_POSITION
            {
                float4 clip = TransformWorldToHClip(ApplyShadowBias(TransformObjectToWorld(pos.xyz), TransformObjectToWorldNormal(normal), _LightDirection));
                #if UNITY_REVERSED_Z
                clip.z = min(clip.z, UNITY_NEAR_CLIP_VALUE);
                #else
                clip.z = max(clip.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                return clip;
            }
            half4 Frag() : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Tags { "LightMode"="DepthOnly" }
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            float4 Vert(float4 pos : POSITION) : SV_POSITION { return TransformObjectToHClip(pos.xyz); }
            half4 Frag() : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
