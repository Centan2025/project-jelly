Shader "ProjectJelly/GlassPickupOrb"
{
    Properties
    {
        _BaseColor ("Tint Color", Color) = (0.06, 0.80, 0.32, 0.92)
        _RimColor ("Fresnel Rim Color", Color) = (0.72, 1.0, 0.82, 1.0)
        _RimPower ("Rim Power", Range(1.0, 6.0)) = 2.6
        _SpecPower ("Specular Glossiness", Range(16.0, 256.0)) = 150.0
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
        }

        Pass
        {
            Name "GlassShell"
            Tags { "LightMode" = "UniversalForward" }

            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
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
                float fogFactor : TEXCOORD2;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _RimColor;
                half _RimPower;
                half _SpecPower;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                VertexPositionInputs posInputs = GetVertexPositionInputs(IN.positionOS.xyz);
                VertexNormalInputs normInputs = GetVertexNormalInputs(IN.normalOS);
                OUT.positionCS = posInputs.positionCS;
                OUT.positionWS = posInputs.positionWS;
                OUT.normalWS = normInputs.normalWS;
                OUT.fogFactor = ComputeFogFactor(posInputs.positionCS.z);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float3 N = normalize(IN.normalWS);
                float3 V = normalize(GetWorldSpaceViewDir(IN.positionWS));
                Light mainLight = GetMainLight();
                float3 L = normalize(mainLight.direction);
                float3 H = normalize(L + V);

                float NdotV = saturate(dot(N, V));
                float NdotL = saturate(dot(N, L) * 0.5 + 0.5);
                float fresnel = pow(1.0 - NdotV, _RimPower);

                // Jewel glass marble look: rich deep center, bright internal bottom caustic glow, dark edge ring + crisp window glint
                half3 deepCore = _BaseColor.rgb * lerp(0.38, 0.92, NdotL);
                float bottomCaustic = pow(saturate(-N.y * 0.75 + 0.35), 2.2) * 0.65;
                half3 innerGlow = lerp(_BaseColor.rgb, _RimColor.rgb, 0.55) * bottomCaustic;

                float specMain = pow(saturate(dot(N, H)), _SpecPower) * 2.1;
                float specWindow = smoothstep(0.92, 0.985, dot(N, normalize(float3(-0.35, 0.85, -0.35) + V))) * 0.85;

                half3 col = deepCore + innerGlow + _RimColor.rgb * (fresnel * 0.68) + (specMain + specWindow);
                col = MixFog(col, IN.fogFactor);
                half alpha = saturate(0.84 + fresnel * 0.16);
                return half4(col, alpha);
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
    }
}
