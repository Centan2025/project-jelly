Shader "ProjectJelly/ToyPlastic"
{
    Properties
    {
        _BaseColor ("Base Color", Color) = (0.97, 0.43, 0.50, 1.0)
        _BaseMap ("Base Map", 2D) = "white" {}
        _Smoothness ("Smoothness", Range(0.0, 1.0)) = 0.48
        _RimColor ("Warm Rim Color", Color) = (1.0, 0.96, 0.88, 1.0)
        _RimIntensity ("Rim Intensity", Range(0.0, 1.5)) = 0.34
        _RimPower ("Rim Power", Range(1.0, 8.0)) = 3.2
        _ShadowTint ("Shadow Tint", Color) = (0.34, 0.36, 0.56, 1.0)
        _BottomAO ("Ground Contact AO Strength", Range(0.0, 1.0)) = 0.32
        _BottomAOHeight ("Ground Contact AO Height", Range(0.05, 2.0)) = 0.48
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
                half _Smoothness;
                half4 _RimColor;
                half _RimIntensity;
                half _RimPower;
                half4 _ShadowTint;
                half _BottomAO;
                half _BottomAOHeight;
            CBUFFER_END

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
                half3 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv).rgb * _BaseColor.rgb;
                float3 N = normalize(IN.normalWS);
                float3 V = normalize(GetWorldSpaceViewDir(IN.positionWS));

                float4 shadowCoord = TransformWorldToShadowCoord(IN.positionWS);
                Light mainLight = GetMainLight(shadowCoord);
                float3 L = normalize(mainLight.direction);
                float3 H = normalize(L + V);

                // Soft Fall Guys / Supercell stylized diffuse wrap with cool-tinted shadows (no muddy black!)
                float NdotL = dot(N, L);
                float diffuseTerm = smoothstep(-0.22, 0.72, NdotL) * mainLight.shadowAttenuation;

                // Subtle upward sky bounce & ground contact ambient occlusion near Y = 0
                float groundAO = lerp(1.0 - _BottomAO, 1.0, saturate(IN.positionWS.y / max(0.05, _BottomAOHeight)));
                float hemi = saturate(N.y * 0.5 + 0.5);
                half3 shadowColor = albedo * lerp(_ShadowTint.rgb, half3(0.76, 0.80, 0.90), hemi * 0.45);
                half3 litColor = albedo * mainLight.color * 1.05;
                half3 color = lerp(shadowColor, litColor, diffuseTerm);

                // Soft vinyl/toy-plastic specular sheen
                float specPower = lerp(16.0, 96.0, _Smoothness);
                float spec = pow(saturate(dot(N, H)), specPower) * (_Smoothness * 0.42) * mainLight.shadowAttenuation;

                // Warm sunlight rim highlight on edges for crisp 3D silhouette separation
                float fresnel = pow(1.0 - saturate(dot(N, V)), _RimPower);
                float topRimMask = saturate(N.y * 0.55 + 0.45);
                half3 rim = _RimColor.rgb * fresnel * _RimIntensity * topRimMask;

                half3 finalRGB = (color + rim + spec) * groundAO;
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
