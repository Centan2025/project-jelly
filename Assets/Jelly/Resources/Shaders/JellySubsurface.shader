Shader "ProjectJelly/JellySubsurface"
{
    Properties
    {
        _BaseColor ("Base Color", Color) = (1.0, 0.34, 0.24, 0.90)
        _CoreColor ("Inner Core Color", Color) = (1.0, 0.72, 0.44, 1.0)
        _RimColor ("Fresnel Rim Color", Color) = (1.0, 0.96, 0.90, 1.0)
        _RimPower ("Rim Power", Range(1.0, 8.0)) = 2.5
        _RimIntensity ("Rim Intensity", Range(0.0, 2.5)) = 1.05
        _Subsurface ("Subsurface Wrap", Range(0.0, 1.5)) = 0.86
        _SpecPower ("Specular Glossiness", Range(8.0, 256.0)) = 168.0
        _SpecIntensity ("Specular Intensity", Range(0.0, 3.0)) = 2.15
        _BubbleIntensity ("Interior Bubble Visibility", Range(0.0, 1.0)) = 0.52
        _RefractionStrength ("Screen Refraction Strength", Range(0.0, 0.18)) = 0.065
        _Translucency ("Refractive Translucency", Range(0.0, 1.0)) = 0.62
        _PowerGlow ("Giant Mass Power Aura", Range(0.0, 1.0)) = 0.0
        _PowerColor ("Power Aura Color", Color) = (1.0, 0.88, 0.32, 1.0)
        _DeformParams ("GPU Deform (X=SquashY, Y=ShearX, Z=TiltZ, W=RollPhase)", Vector) = (0, 0, 0, 0)
        _SqueezeParams ("GPU Squeeze (X=ScaleX, Y=ScaleZ, Z=RippleAmp, W=Fever01)", Vector) = (1, 1, 1, 0)
        _SkinStyle ("Jelly Kitchen Material Style (0..5)", Float) = 0.0
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "Queue" = "Transparent+20"
            "RenderPipeline" = "UniversalPipeline"
        }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite On
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float3 positionOS : TEXCOORD2;
                float fogFactor : TEXCOORD3;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _CoreColor;
                half4 _RimColor;
                half _RimPower;
                half _RimIntensity;
                half _Subsurface;
                half _SpecPower;
                half _SpecIntensity;
                half _BubbleIntensity;
                half _RefractionStrength;
                half _Translucency;
                half _PowerGlow;
                half4 _PowerColor;
                float4 _DeformParams;
                float4 _SqueezeParams;
                float _SkinStyle;
            CBUFFER_END

            void EvaluateGpuJellyDeform(float3 posOS, float3 normOS, out float3 deformedPos, out float3 deformedNorm)
            {
                const float baseBottomY = -0.43f;
                const float baseHeightY = 0.86f;
                float h01 = saturate((posOS.y - baseBottomY) / baseHeightY);
                float skirtFactor = (1.0 - h01) * (1.0 - h01);
                float crownFactor = h01 * h01;

                float squashY = _DeformParams.x;
                float shearX = _DeformParams.y;
                float tiltZ = _DeformParams.z;
                float rollPhase = _DeformParams.w;

                float scaleX = max(0.35, _SqueezeParams.x);
                float scaleZ = max(0.35, _SqueezeParams.y);
                float rippleAmp = _SqueezeParams.z;
                float t = _Time.y;

                float rollWave = sin(posOS.z * 6.8 - rollPhase * 2.4) * 0.036 * rippleAmp;
                float crossRipple = cos(posOS.x * 6.2 + t * 6.4) * sin(posOS.z * 6.2 - rollPhase * 2.0) * 0.022 * rippleAmp;
                float skirtRadial = sin(atan2(posOS.z, posOS.x + 1e-5) * 4.0 + rollPhase * 1.9) * 0.028 * skirtFactor * rippleAmp;

                float waveOffset = rollWave * (0.4 + 0.6 * h01) + skirtRadial;
                float vx = posOS.x * (scaleX + waveOffset);
                float vz = posOS.z * (scaleZ + waveOffset);
                float vy = (posOS.y - baseBottomY) * (1.0 + squashY) + baseBottomY;

                vx += (shearX + sin(t * 7.0 + h01 * 3.8) * 0.022 * rippleAmp) * crownFactor;
                vz += (tiltZ + cos(t * 5.6 + h01 * 3.4) * 0.018 * rippleAmp) * crownFactor;
                vy += crossRipple * (0.25 + 0.75 * h01);

                if (h01 < 0.12)
                {
                    vy = lerp(baseBottomY, vy, h01 / 0.12);
                }

                deformedPos = float3(vx, vy, vz);
                // Analytical normal adjustment for squash, shear & wave
                float3 n = normOS;
                n.x /= max(0.4, scaleX);
                n.z /= max(0.4, scaleZ);
                n.y /= max(0.4, 1.0 + squashY);
                n.x -= shearX * 0.55 * h01;
                n.z -= tiltZ * 0.55 * h01;
                deformedNorm = normalize(n);
            }

            float3 Hash33(float3 p)
            {
                p = frac(p * float3(0.1031, 0.1030, 0.0973));
                p += dot(p, p.yxz + 33.33);
                return frac((p.xxy + p.yxx) * p.zyx);
            }

            float GummyBubbles(float3 p)
            {
                float3 cell = floor(p);
                float3 local = frac(p);
                float3 rnd = Hash33(cell);
                float3 center = 0.24 + rnd * 0.52;
                float radius = 0.08 + rnd.z * 0.11;
                float d = length(local - center);
                return smoothstep(radius, radius * 0.30, d) * step(0.40, rnd.x);
            }

            half3 CosineRainbow(float phase)
            {
                return half3(
                    0.55 + 0.45 * cos(6.28318 * (phase + 0.00)),
                    0.55 + 0.45 * cos(6.28318 * (phase + 0.33)),
                    0.55 + 0.45 * cos(6.28318 * (phase + 0.67)));
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                float3 defPosOS;
                float3 defNormOS;
                EvaluateGpuJellyDeform(IN.positionOS.xyz, IN.normalOS, defPosOS, defNormOS);

                VertexPositionInputs posInputs = GetVertexPositionInputs(defPosOS);
                VertexNormalInputs normInputs = GetVertexNormalInputs(defNormOS);
                OUT.positionCS = posInputs.positionCS;
                OUT.positionWS = posInputs.positionWS;
                OUT.normalWS = normInputs.normalWS;
                OUT.positionOS = defPosOS;
                OUT.fogFactor = ComputeFogFactor(posInputs.positionCS.z);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float3 N = normalize(IN.normalWS);
                float3 V = normalize(GetWorldSpaceViewDir(IN.positionWS));

                float4 shadowCoord = TransformWorldToShadowCoord(IN.positionWS);
                Light mainLight = GetMainLight(shadowCoord);
                float3 L = normalize(mainLight.direction);
                float3 H = normalize(L + V);

                float NdotL = dot(N, L);
                float NdotV = saturate(dot(N, V));
                float wrapDiffuse = saturate((NdotL + _Subsurface) / (1.0 + _Subsurface));

                half fever01 = saturate(_SqueezeParams.w);
                half3 baseHue = _BaseColor.rgb;
                half3 coreHue = _CoreColor.rgb;

                // Rainbow Fever Mode iridescent shift
                if (fever01 > 0.01)
                {
                    half3 rainbow = CosineRainbow(IN.positionOS.y * 0.9 + IN.positionOS.x * 0.45 - _Time.y * 1.65);
                    baseHue = lerp(baseHue, rainbow, fever01 * 0.85);
                    coreHue = lerp(coreHue, half3(1.0, 0.95, 0.75), fever01 * 0.70);
                }

                // True Screen-Space Optical Refraction through _CameraOpaqueTexture
                float2 screenUV = GetNormalizedScreenSpaceUV(IN.positionCS);
                float3 viewNormal = TransformWorldToViewDir(N, true);
                float refractMask = saturate(0.35 + NdotV * 0.65);
                float2 refractOffset = viewNormal.xy * (_RefractionStrength * refractMask);
                // Slight chromatic dispersion during Fever Mode for extra jewel juice
                half3 sceneBehind;
                if (fever01 > 0.05)
                {
                    float2 disp = refractOffset * 0.28 * fever01;
                    sceneBehind.r = SampleSceneColor(saturate(screenUV + refractOffset + disp)).r;
                    sceneBehind.g = SampleSceneColor(saturate(screenUV + refractOffset)).g;
                    sceneBehind.b = SampleSceneColor(saturate(screenUV + refractOffset - disp)).b;
                }
                else
                {
                    sceneBehind = SampleSceneColor(saturate(screenUV + refractOffset));
                }

                // Beer-Lambert colored gelatin absorption (thicker center absorbs deeper, thin edges glow bright)
                float thickness = pow(NdotV, 0.75);
                half3 gummyFilter = lerp(half3(1.0, 1.0, 1.0), baseHue * 1.28, saturate(0.52 + thickness * 0.42));
                half3 refractedGummy = sceneBehind * gummyFilter;

                // Subsurface forward-scatter glow when backlit or side-lit by golden sun
                float backTransmit = pow(saturate(dot(V, -L) * 0.55 + 0.45), 2.2) * (1.0 - NdotV * 0.40);
                float centerDepth = pow(NdotV, 1.35);
                half3 jellyBody = lerp(baseHue * 0.92, coreHue * 1.18, saturate(centerDepth * 0.58 + backTransmit * 0.54));
                jellyBody *= lerp(0.76h, 1.14h, wrapDiffuse) * mainLight.color;

                // Blend optical refraction with rich subsurface gummy body
                half translucency = _Translucency;
                int styleIdx = (int)round(_SkinStyle);
                if (styleIdx == 5) translucency *= 0.42; // Strawberry Milk: creamier, yogurt-jelly translucency
                if (styleIdx == 4) translucency *= 1.12; // Golden Honey: extra clear amber syrup

                half3 combinedBody = lerp(jellyBody, refractedGummy * 0.78 + jellyBody * 0.46, saturate(translucency));

                //Jelly Kitchen Material Styles (0..5) procedural interior details
                float b1 = GummyBubbles(IN.positionOS * 8.5 + float3(0.0, _Time.y * 0.18, 0.0));
                float b2 = GummyBubbles(IN.positionOS * 15.0 + float3(3.7, -_Time.y * 0.12, 1.9));
                float bubbles = saturate(b1 * 0.72 + b2 * 0.48) * _BubbleIntensity * centerDepth;

                if (styleIdx == 2) // Zümrüt Karpuz (Watermelon Seeded Jelly): suspended dark seeds + ruby-pink inner heart!
                {
                    float seedField = GummyBubbles(IN.positionOS * 6.2 + float3(1.3, 0.4, 2.1));
                    half3 fruitHeart = half3(1.0, 0.28, 0.44) * saturate(centerDepth * 0.85);
                    combinedBody = lerp(combinedBody, combinedBody * 0.55 + fruitHeart * 0.75, centerDepth * 0.55);
                    combinedBody = lerp(combinedBody, half3(0.10, 0.06, 0.08), saturate(seedField * 1.35) * centerDepth);
                }
                else if (styleIdx == 3) // Mor Kristal (Mystic Faceted Crystal): internal prism glints
                {
                    float prism = pow(abs(sin(IN.positionOS.x * 14.0 + IN.positionOS.z * 11.0)), 8.0) * centerDepth;
                    combinedBody += half3(0.65, 0.85, 1.0) * prism * 0.42;
                }
                else if (styleIdx == 4) // Altın Bal (Golden Honey): warm amber ribbon swirls
                {
                    float swirl = sin(IN.positionOS.y * 12.0 + IN.positionOS.x * 6.0 + _Time.y * 1.4) * 0.5 + 0.5;
                    combinedBody += half3(1.0, 0.82, 0.24) * swirl * centerDepth * 0.24;
                }

                combinedBody += coreHue * bubbles * 0.68;

                // Dual-lobe wet gelatin specular + crisp cartoon window reflection
                float specTight = pow(saturate(dot(N, H)), _SpecPower) * _SpecIntensity;
                float specBroad = pow(saturate(dot(N, H)), 20.0) * 0.26;
                float3 studioDir = normalize(float3(-0.38, 0.84, -0.38) + V);
                float windowGlint = smoothstep(0.945, 0.985, dot(N, studioDir)) * 0.65;

                // Fresnel rim + Bottom bounce caustic from turquoise slide
                float fresnel = pow(1.0 - NdotV, _RimPower);
                half3 rimGlow = _RimColor.rgb * fresnel * _RimIntensity;
                float bottomBounce = saturate(-N.y * 0.65 + 0.25) * 0.28;
                combinedBody += half3(0.28, 0.92, 0.96) * bottomBounce;

                // Giant mass / Fever power aura
                half aura = max(_PowerGlow, fever01);
                half3 auraCol = fever01 > 0.05 ? CosineRainbow(_Time.y * 2.2) : _PowerColor.rgb;
                half3 powerAura = auraCol * (fresnel * 1.45 + 0.22) * aura;

                float shadowMask = lerp(0.68, 1.0, mainLight.shadowAttenuation);
                half3 finalRGB = combinedBody * shadowMask + rimGlow + (specTight + specBroad) * mainLight.color + windowGlint + powerAura;
                finalRGB = MixFog(finalRGB, IN.fogFactor);

                // Crisp rim opacity, jewel-clear center alpha
                half alpha = saturate(0.84 + fresnel * 0.16);
                return half4(finalRGB, alpha);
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
            #pragma vertex ShadowPassVertex
            #pragma fragment ShadowPassFragment

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _CoreColor;
                half4 _RimColor;
                half _RimPower;
                half _RimIntensity;
                half _Subsurface;
                half _SpecPower;
                half _SpecIntensity;
                half _BubbleIntensity;
                half _RefractionStrength;
                half _Translucency;
                half _PowerGlow;
                half4 _PowerColor;
                float4 _DeformParams;
                float4 _SqueezeParams;
                float _SkinStyle;
            CBUFFER_END

            float3 _LightDirection;

            Varyings ShadowPassVertex(Attributes IN)
            {
                Varyings OUT;
                const float baseBottomY = -0.43f;
                const float baseHeightY = 0.86f;
                float h01 = saturate((IN.positionOS.y - baseBottomY) / baseHeightY);
                float crownFactor = h01 * h01;
                float vx = IN.positionOS.x * max(0.35, _SqueezeParams.x) + _DeformParams.y * crownFactor;
                float vz = IN.positionOS.z * max(0.35, _SqueezeParams.y) + _DeformParams.z * crownFactor;
                float vy = (IN.positionOS.y - baseBottomY) * (1.0 + _DeformParams.x) + baseBottomY;

                float3 posWS = TransformObjectToWorld(float3(vx, vy, vz));
                float3 normWS = TransformObjectToWorldNormal(IN.normalOS);
                OUT.positionCS = TransformWorldToHClip(ApplyShadowBias(posWS, normWS, _LightDirection));
                return OUT;
            }

            half4 ShadowPassFragment(Varyings IN) : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }
    }
}
