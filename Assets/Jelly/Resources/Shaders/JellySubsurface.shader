Shader "ProjectJelly/JellySubsurface"
{
    Properties
    {
        _BaseColor ("Base Color", Color) = (1.0, 0.36, 0.21, 1.0)
        _CoreColor ("Inner Core Color", Color) = (1.0, 0.70, 0.42, 1.0)
        _RimColor ("Fresnel Rim Color", Color) = (1.0, 0.95, 0.88, 1.0)
        _RimPower ("Rim Power", Range(1.0, 8.0)) = 2.4
        _RimIntensity ("Rim Intensity", Range(0.0, 2.5)) = 0.95
        _Subsurface ("Subsurface Wrap", Range(0.0, 1.5)) = 0.78
        _SpecPower ("Specular Glossiness", Range(8.0, 256.0)) = 148.0
        _SpecIntensity ("Specular Intensity", Range(0.0, 3.0)) = 1.85
        _BubbleIntensity ("Interior Bubble Visibility", Range(0.0, 1.0)) = 0.42
        _PowerGlow ("Giant Mass Power Aura", Range(0.0, 1.0)) = 0.0
        _PowerColor ("Power Aura Color", Color) = (1.0, 0.88, 0.32, 1.0)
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
                half _PowerGlow;
                half4 _PowerColor;
            CBUFFER_END

            // Procedural 3D gummy air-bubble field for true gelatin depth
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
                float3 center = 0.25 + rnd * 0.50;
                float radius = 0.09 + rnd.z * 0.11;
                float d = length(local - center);
                return smoothstep(radius, radius * 0.35, d) * step(0.42, rnd.x);
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                VertexPositionInputs posInputs = GetVertexPositionInputs(IN.positionOS.xyz);
                VertexNormalInputs normInputs = GetVertexNormalInputs(IN.normalOS);

                OUT.positionCS = posInputs.positionCS;
                OUT.positionWS = posInputs.positionWS;
                OUT.normalWS = normInputs.normalWS;
                OUT.positionOS = IN.positionOS.xyz;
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

                half shadowAtten = lerp(0.62h, 1.0h, mainLight.shadowAttenuation);

                // Wrapped diffuse + warm gummy subsurface scattering
                float NdotL = dot(N, L);
                float wrapDiffuse = saturate((NdotL + _Subsurface) / (1.0 + _Subsurface));
                float backLight = pow(saturate(dot(V, -L) * 0.5 + 0.5), 2.2) * _Subsurface * 0.62;

                // Translucent core depth + parallax interior air bubbles
                float NdotV = saturate(dot(N, V));
                float coreMask = pow(NdotV, 1.25);
                float3 viewOS = normalize(TransformWorldToObjectDir(V));
                float3 parallaxPos = IN.positionOS - viewOS * 0.18;
                float bubbles = (GummyBubbles(parallaxPos * 5.2 + float3(0, _Time.y * 0.12, 0)) +
                                 GummyBubbles(parallaxPos * 8.4 - float3(0, _Time.y * 0.08, 0)) * 0.65) * coreMask;

                half3 jellyAlbedo = lerp(_BaseColor.rgb, _CoreColor.rgb, coreMask * 0.52);
                jellyAlbedo = lerp(jellyAlbedo, _RimColor.rgb, saturate(bubbles * _BubbleIntensity));

                // Ground bounce + scene spherical harmonics ambient
                half3 shAmbient = SampleSH(N) * jellyAlbedo * 0.68;
                half3 diffuse = jellyAlbedo * mainLight.color * wrapDiffuse * shadowAtten * 0.92;
                half3 sssGlow = _CoreColor.rgb * backLight * shadowAtten * 0.68;

                // Dual studio wet-candy specular highlights (crisp pinpoint glint + soft gloss coat)
                float NdotH = saturate(dot(N, H));
                float specPinpoint = pow(NdotH, _SpecPower * 1.65) * (_SpecIntensity * 0.85) * mainLight.shadowAttenuation;
                float specCoat = pow(NdotH, 24.0) * 0.16 * mainLight.shadowAttenuation;
                float specSecondary = pow(saturate(dot(N, normalize(float3(-0.45, 0.85, 0.25) + V))), _SpecPower * 0.70) * (_SpecIntensity * 0.26);

                // Crisp juicy Fresnel rim + Giant Mass golden power aura
                float fresnel = pow(1.0 - NdotV, _RimPower);
                half3 rim = _RimColor.rgb * fresnel * (_RimIntensity * 0.68);
                float powerFresnel = pow(1.0 - NdotV, 1.75);
                half3 powerAura = _PowerColor.rgb * powerFresnel * (_PowerGlow * 1.45);

                half3 finalRGB = shAmbient + diffuse + sssGlow + rim + powerAura + (specPinpoint + specCoat + specSecondary);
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

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
            };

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
