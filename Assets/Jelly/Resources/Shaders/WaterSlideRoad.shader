Shader "ProjectJelly/WaterSlideRoad"
{
    Properties
    {
        _BaseColor ("Slide Fiberglass Color", Color) = (0.18, 0.78, 0.88, 1.0)
        _BaseMap ("Base Map", 2D) = "white" {}
        _ShadowColor ("Cool Deep Aqua Shadow Tint", Color) = (0.08, 0.44, 0.58, 1.0)
        _Smoothness ("Wet Slide Sheen", Range(0.0, 1.0)) = 0.78
        _SpecIntensity ("Wet Specular Intensity", Range(0.0, 1.5)) = 0.58
        _RimColor ("Crisp White Fiberglass Lip", Color) = (0.96, 0.99, 1.0, 1.0)
        _FlowSpeed ("Water Streak Flow Speed", Range(0.0, 6.0)) = 2.4
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "Queue" = "Geometry"
            "RenderPipeline" = "UniversalPipeline"
        }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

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

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
                float fogFactor : TEXCOORD3;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                float4 _BaseMap_ST;
                half4 _ShadowColor;
                half _Smoothness;
                half _SpecIntensity;
                half4 _RimColor;
                half _FlowSpeed;
            CBUFFER_END

            float SlideNoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float a = frac(sin(dot(i, float2(127.1, 311.7))) * 43758.5453);
                float b = frac(sin(dot(i + float2(1.0, 0.0), float2(127.1, 311.7))) * 43758.5453);
                float c = frac(sin(dot(i + float2(0.0, 1.0), float2(127.1, 311.7))) * 43758.5453);
                float d = frac(sin(dot(i + float2(1.0, 1.0), float2(127.1, 311.7))) * 43758.5453);
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                VertexPositionInputs posInputs = GetVertexPositionInputs(IN.positionOS.xyz);
                VertexNormalInputs normInputs = GetVertexNormalInputs(IN.normalOS);
                OUT.positionCS = posInputs.positionCS;
                OUT.positionWS = posInputs.positionWS;
                OUT.normalWS = normInputs.normalWS;
                OUT.uv = TRANSFORM_TEX(IN.uv, _BaseMap);
                OUT.fogFactor = ComputeFogFactor(posInputs.positionCS.z);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                half3 texCol = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv).rgb;

                // Crisp white outer fiberglass slide lips (u < 0.24 or u > 0.76) for high figure-ground contrast
                float lipMask = smoothstep(0.28, 0.16, IN.uv.x) + smoothstep(0.72, 0.84, IN.uv.x);
                float centerBedMask = smoothstep(0.22, 0.36, IN.uv.x) * smoothstep(0.78, 0.64, IN.uv.x);

                // Animated flowing water sheet & subtle caustic shimmer in the slide bed
                float flowT = _Time.y * _FlowSpeed;
                float n1 = SlideNoise(float2(IN.uv.x * 16.0, IN.positionWS.z * 0.42 - flowT));
                float n2 = SlideNoise(float2(IN.uv.x * 28.0 + 1.7, IN.positionWS.z * 0.85 - flowT * 1.45));
                float waterStreak = pow(saturate(1.0 - abs((n1 * 0.6 + n2 * 0.4) * 2.0 - 1.0)), 4.0) * centerBedMask;

                // Subtle center lane guide + animated forward speed chevrons (>>>) for arcade rollercoaster speed feel!
                float centerGuide = exp(-pow((IN.uv.x - 0.5) * 28.0, 2.0)) * 0.12;
                float chevDist = abs(IN.uv.x - 0.5);
                float chevPhase = frac(IN.positionWS.z * 0.18 - flowT * 0.55 - chevDist * 2.2);
                float speedChevron = smoothstep(0.14, 0.04, abs(chevPhase - 0.5)) * smoothstep(0.26, 0.08, chevDist) * centerBedMask * 0.24;

                half3 bedColor = _BaseColor.rgb + half3(0.26, 0.34, 0.38) * (waterStreak * 0.36 + centerGuide) + half3(0.42, 0.55, 0.58) * speedChevron;
                half3 albedo = texCol * lerp(bedColor, _RimColor.rgb * 0.97, saturate(lipMask * 0.82));

                float3 N = normalize(IN.normalWS);
                float3 V = normalize(GetWorldSpaceViewDir(IN.positionWS));

                float4 shadowCoord = TransformWorldToShadowCoord(IN.positionWS);
                Light mainLight = GetMainLight(shadowCoord);
                float3 L = normalize(mainLight.direction);
                float3 H = normalize(L + V);

                float NdotL = saturate(dot(N, L) * 0.62 + 0.38);
                float shadowMask = mainLight.shadowAttenuation;
                half3 litCol = albedo * mainLight.color * lerp(0.88h, 1.08h, NdotL);
                half3 shdCol = albedo * _ShadowColor.rgb;
                half3 color = lerp(shdCol, litCol, lerp(0.24, 1.0, shadowMask));

                // Wet glossy water-slide specular sheen boosted along flowing streaks
                float specPow = lerp(28.0, 128.0, _Smoothness);
                float spec = pow(saturate(dot(N, H)), specPow) * (_SpecIntensity + waterStreak * 0.35) * shadowMask;

                float fresnel = pow(1.0 - saturate(dot(N, V)), 3.2);
                half3 rim = _RimColor.rgb * fresnel * 0.24 * saturate(N.y * 0.5 + 0.5);

                half3 finalRGB = color + spec + rim;
                finalRGB = MixFog(finalRGB, IN.fogFactor);
                return half4(finalRGB, 1.0);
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

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; };
            float3 _LightDirection;

            Varyings ShadowPassVertex(Attributes IN)
            {
                Varyings OUT;
                float3 posWS = TransformObjectToWorld(IN.positionOS.xyz);
                float3 normWS = TransformObjectToWorldNormal(IN.normalOS);
                OUT.positionCS = TransformWorldToHClip(ApplyShadowBias(posWS, normWS, _LightDirection));
                return OUT;
            }

            half4 ShadowPassFragment(Varyings IN) : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }

            ZWrite On
            ColorMask R
            Cull Back

            HLSLPROGRAM
            #pragma vertex DepthOnlyVertex
            #pragma fragment DepthOnlyFragment

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; };

            Varyings DepthOnlyVertex(Attributes IN)
            {
                Varyings OUT;
                OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
                return OUT;
            }

            half4 DepthOnlyFragment(Varyings IN) : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
