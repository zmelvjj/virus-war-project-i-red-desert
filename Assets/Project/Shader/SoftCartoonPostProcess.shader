Shader "Project/Soft Cartoon Post Process"
{
    Properties
    {
        [Range(0, 1)] _ToonIntensity ("Toon Intensity", Float) = 0.22
        [Range(0, 1)] _ColorSimplification ("Color Simplification", Float) = 0.2
        [Range(0, 1)] _ShadowSoftness ("Shadow Softness", Float) = 0.3
        [Range(0, 3)] _OutlineThickness ("Outline Thickness (Pixels)", Float) = 1.15
        [Range(0, 1)] _OutlineIntensity ("Outline Intensity", Float) = 0.72
        _OutlineColor ("Outline Color", Color) = (0.12, 0.08, 0.18, 1)
        [Range(0.1, 8)] _DepthEdgeSensitivity ("Depth Edge Sensitivity", Float) = 1.5
        [Range(0, 0.2)] _TransparentEdgeThreshold ("Transparent Edge Threshold", Float) = 0.025
        [Range(0.001, 0.1)] _TransparentEdgeSoftness ("Transparent Edge Softness", Float) = 0.02
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }

        Pass
        {
            Name "Soft Cartoon Full Screen Pass"
            ZWrite Off
            ZTest Always
            Cull Off

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _ToonIntensity;
                float _ColorSimplification;
                float _ShadowSoftness;
                float _OutlineThickness;
                float _OutlineIntensity;
                float4 _OutlineColor;
                float _DepthEdgeSensitivity;
                float _TransparentEdgeThreshold;
                float _TransparentEdgeSoftness;
            CBUFFER_END

            float3 SimplifyColor(float3 color)
            {
                if (_ColorSimplification <= 0.001)
                    return color;

                float levels = lerp(256.0, 32.0, saturate(_ColorSimplification));
                return floor(max(color, 0.0) * levels + 0.5) / levels;
            }

            float3 ApplySoftToon(float3 color)
            {
                float intensity = saturate(_ToonIntensity);
                if (intensity <= 0.001)
                    return color;

                float luminance = dot(color, float3(0.2126, 0.7152, 0.0722));
                float levels = lerp(12.0, 5.0, intensity);
                float scaledLuminance = max(luminance, 0.0) * levels;
                float band = floor(scaledLuminance);
                float phase = frac(scaledLuminance);
                float softness = max(saturate(_ShadowSoftness) * 0.5, 0.001);
                float softenedPhase = smoothstep(0.5 - softness, 0.5 + softness, phase);
                float toonLuminance = (band + softenedPhase) / levels;
                float3 toonColor = color * (toonLuminance / max(luminance, 0.0001));
                return lerp(color, toonColor, intensity);
            }

            float EyeDepthAt(float2 uv)
            {
                float rawDepth = SampleSceneDepth(uv);
                return LinearEyeDepth(rawDepth, _ZBufferParams);
            }

            float DepthEdge(float2 uv, float2 offset, float centerDepth)
            {
                float neighborDepth = EyeDepthAt(uv + offset);
                float relativeDifference = (neighborDepth - centerDepth) / max(min(neighborDepth, centerDepth), 0.01);
                float threshold = 0.04 / max(_DepthEdgeSensitivity, 0.1);
                return smoothstep(threshold, threshold * 2.0, relativeDifference);
            }

            float TransparentContribution(float2 uv, float3 compositedColor)
            {
                float3 opaqueColor = SampleSceneColor(uv);
                float3 difference = abs(compositedColor - opaqueColor);
                float contribution = max(difference.r, max(difference.g, difference.b));
                float threshold = max(_TransparentEdgeThreshold, 0.0);
                return smoothstep(threshold, threshold + max(_TransparentEdgeSoftness, 0.001), contribution);
            }

            float TransparentEdge(float2 uv, float2 offset, float centerContribution)
            {
                float3 neighborColor = SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, uv + offset, _BlitMipLevel).rgb;
                float neighborContribution = TransparentContribution(uv + offset, neighborColor);
                return centerContribution * abs(centerContribution - neighborContribution);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                float2 uv = input.texcoord;
                float4 source = SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, uv, _BlitMipLevel);
                float3 color = ApplySoftToon(source.rgb);
                color = lerp(color, SimplifyColor(color), saturate(_ColorSimplification));

                float outlineStrength = saturate(_OutlineIntensity);
                if (outlineStrength > 0.001 && _OutlineThickness > 0.001)
                {
                    float2 pixel = _BlitTexture_TexelSize.xy * _OutlineThickness;
                    float centerDepth = EyeDepthAt(uv);
                    float depthEdges = 0.0;
                    float transparentEdges = 0.0;
                    depthEdges = max(depthEdges, DepthEdge(uv, float2(pixel.x, 0), centerDepth));
                    depthEdges = max(depthEdges, DepthEdge(uv, float2(-pixel.x, 0), centerDepth));
                    depthEdges = max(depthEdges, DepthEdge(uv, float2(0, pixel.y), centerDepth));
                    depthEdges = max(depthEdges, DepthEdge(uv, float2(0, -pixel.y), centerDepth));

                    float centerContribution = TransparentContribution(uv, source.rgb);
                    transparentEdges = max(transparentEdges, TransparentEdge(uv, float2(pixel.x, 0), centerContribution));
                    transparentEdges = max(transparentEdges, TransparentEdge(uv, float2(-pixel.x, 0), centerContribution));
                    transparentEdges = max(transparentEdges, TransparentEdge(uv, float2(0, pixel.y), centerContribution));
                    transparentEdges = max(transparentEdges, TransparentEdge(uv, float2(0, -pixel.y), centerContribution));

                    float edge = saturate(max(depthEdges, transparentEdges) * outlineStrength);
                    color = lerp(color, color * _OutlineColor.rgb, edge);
                }

                return half4(color, source.a);
            }
            ENDHLSL
        }
    }
}
