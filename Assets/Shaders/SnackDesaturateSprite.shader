Shader "Sprites/SnackDesaturate"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Desaturate ("Desaturation Amount", Range(0, 1)) = 0.0
        _Brightness ("Brightness", Range(0.2, 1.8)) = 1.0
        _OutlineColor ("Neon Outline Color", Color) = (0.0, 0.45, 1.0, 1.0)
        _OutlineWidth ("Outline Width (px)", Range(0.5, 8.0)) = 2.8
        _OutlineGlow ("Outline Glow Boost", Range(0.5, 3.5)) = 1.85
        _InnerAlpha ("Queued Hologram Inner Alpha", Range(0.0, 0.6)) = 0.14
        _FillProgress ("Pop-Out Fill Progress", Range(0.0, 1.0)) = 0.0
        [HideInInspector] _RendererColor ("RendererColor", Color) = (1,1,1,1)
        [HideInInspector] _Flip ("Flip", Vector) = (1,1,1,1)
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline"="UniversalPipeline"
            "Queue"="Transparent"
            "IgnoreProjector"="True"
            "RenderType"="Transparent"
            "PreviewType"="Plane"
            "CanUseSpriteAtlas"="True"
        }

        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            HLSLPROGRAM
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"

            #pragma vertex UnlitVertex
            #pragma fragment Frag

            struct Attributes
            {
                COMMON_2D_INPUTS
                half4 color : COLOR;
                UNITY_SKINNED_VERTEX_INPUTS
            };

            struct Varyings
            {
                COMMON_2D_OUTPUTS
                half4 color : COLOR;
            };

            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/2DCommon.hlsl"

            #pragma multi_compile_instancing
            #pragma multi_compile _ DEBUG_DISPLAY SKINNED_SPRITE

            float4 _MainTex_TexelSize;

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half _Desaturate;
                half _Brightness;
                half4 _OutlineColor;
                half _OutlineWidth;
                half _OutlineGlow;
                half _InnerAlpha;
                half _FillProgress;
            CBUFFER_END

            Varyings UnlitVertex(Attributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SKINNED_VERTEX_COMPUTE(input);
                input.positionOS = UnityFlipSprite(input.positionOS, unity_SpriteProps.xy);

                Varyings o = CommonUnlitVertex(input);
                o.color = input.color * _Color * unity_SpriteColor;
                return o;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 uv = input.uv;
                half4 tex = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv);
                half alphaC = tex.a;

                // 8-direction silhouette edge detection (crisp neon rim for queued hologram snacks)
                float2 stepUV = _MainTex_TexelSize.xy * _OutlineWidth;
                half aN  = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv + float2(0.0, stepUV.y)).a;
                half aS  = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv - float2(0.0, stepUV.y)).a;
                half aE  = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv + float2(stepUV.x, 0.0)).a;
                half aW  = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv - float2(stepUV.x, 0.0)).a;
                half aNE = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv + float2(stepUV.x, stepUV.y) * 0.72).a;
                half aNW = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv + float2(-stepUV.x, stepUV.y) * 0.72).a;
                half aSE = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv + float2(stepUV.x, -stepUV.y) * 0.72).a;
                half aSW = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv + float2(-stepUV.x, -stepUV.y) * 0.72).a;

                half maxNeighbor = max(max(max(aN, aS), max(aE, aW)), max(max(aNE, aNW), max(aSE, aSW)));
                half minNeighbor = min(min(min(aN, aS), min(aE, aW)), min(min(aNE, aNW), min(aSE, aSW)));

                half outerEdge = saturate((maxNeighbor - alphaC) * 1.35h);
                half innerEdge = saturate((alphaC - minNeighbor) * 1.15h) * step(0.15h, alphaC);
                half edgeMask = saturate(max(outerEdge, innerEdge));

                // Smooth rising pop-out texture fill (0 = transparent hologram outline, 1 = full snack texture)
                half fillEdge = _FillProgress * 1.18h - 0.09h;
                half fillMask = smoothstep(uv.y - 0.12h, uv.y + 0.02h, fillEdge);
                fillMask = saturate(fillMask + step(0.995h, _FillProgress));

                // Glowing scanline flash right along the rising fill frontier during Pop-Out
                half waveActive = step(0.01h, _FillProgress) * (1.0h - step(0.99h, _FillProgress));
                half scanBand = (1.0h - smoothstep(0.0h, 0.10h, abs(uv.y - fillEdge))) * waveActive * step(0.15h, alphaC);

                // Full vibrant texture color (with optional desaturate if set > 0)
                half3 fullRgb = tex.rgb * input.color.rgb;
                half lum = dot(fullRgb, half3(0.299h, 0.587h, 0.114h));
                fullRgb = lerp(fullRgb, lum.xxx, _Desaturate) * _Brightness;

                // Transparent glass hologram interior + glowing neon outline
                half3 holoRgb = lerp(_OutlineColor.rgb * 0.75h, fullRgb, 0.25h);
                half holoAlpha = alphaC * _InnerAlpha;
                half3 outlineRgb = _OutlineColor.rgb * _OutlineGlow;

                half3 queuedRgb = lerp(holoRgb, outlineRgb, edgeMask);
                half queuedAlpha = max(holoAlpha, edgeMask * _OutlineColor.a);

                half3 outRgb = lerp(queuedRgb, fullRgb, fillMask);
                half outAlpha = lerp(queuedAlpha, alphaC * input.color.a, fillMask);

                // Bright rim & scanline pop flash during fill sweep
                half rimFade = lerp(1.0h, 0.18h, fillMask * step(0.95h, _FillProgress));
                outRgb += outlineRgb * (edgeMask * rimFade * 0.45h + scanBand * 0.85h);
                outAlpha = saturate(max(outAlpha, scanBand * 0.90h));

                return half4(outRgb, outAlpha);
            }
            ENDHLSL
        }
    }
}
