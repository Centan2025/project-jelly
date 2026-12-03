Shader "ProjectJelly/StylizedWater"
{
    Properties
    {
        _ShallowColor ("Shallow Petrol Turquoise", Color) = (0.04, 0.48, 0.62, 1.0)
        _DeepColor ("Deep Ocean Teal", Color) = (0.01, 0.24, 0.38, 1.0)
        _FoamColor ("Sunlit Caustic Highlight", Color) = (0.38, 0.84, 0.94, 1.0)
        _HorizonColor ("Horizon Blend Color", Color) = (0.62, 0.88, 0.98, 1.0)
        _LavaMode ("Lava Mode", Float) = 0
        _WaveScale ("Wave Scale", Float) = 0.19
        _WaveSpeed ("Wave Speed", Float) = 0.72
        _CausticStrength ("Caustic Strength", Range(0.0, 1.0)) = 0.20
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "Queue" = "Geometry-10"
            "RenderPipeline" = "UniversalPipeline"
        }

        Pass
        {
            Name "StylizedWaterPass"
            Tags { "LightMode" = "UniversalForward" }

            ZWrite On
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes { float4 positionOS : POSITION; };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float fogFactor : TEXCOORD1;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _ShallowColor;
                half4 _DeepColor;
                half4 _FoamColor;
                half4 _HorizonColor;
                float _LavaMode;
                float _WaveScale;
                float _WaveSpeed;
                half _CausticStrength;
            CBUFFER_END

            float Hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float SmoothNoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float a = Hash21(i);
                float b = Hash21(i + float2(1.0, 0.0));
                float c = Hash21(i + float2(0.0, 1.0));
                float d = Hash21(i + float2(1.0, 1.0));
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                VertexPositionInputs posInputs = GetVertexPositionInputs(IN.positionOS.xyz);
                OUT.positionCS = posInputs.positionCS;
                OUT.positionWS = posInputs.positionWS;
                OUT.fogFactor = ComputeFogFactor(posInputs.positionCS.z);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float t = _Time.y * _WaveSpeed;
                float2 wp = IN.positionWS.xz * _WaveScale;

                // Dual organic wave layers creating sunlit turquoise pool ripples
                float n1 = SmoothNoise(wp + float2(t * 0.42, t * 0.26));
                float n2 = SmoothNoise(wp * 1.75 - float2(t * 0.30, t * 0.48) + n1 * 0.72);
                float waveBand = n1 * 0.52 + n2 * 0.48;

                // Soft organic bright ripple ridges (resembles stylized ocean/pool caustics)
                float ridge = 1.0 - abs(waveBand * 2.0 - 1.0);
                float caustic = pow(saturate(ridge), 4.2) * _CausticStrength;
                float softPatch = smoothstep(0.58, 0.85, waveBand) * 0.045;

                float dist = length(IN.positionWS - _WorldSpaceCameraPos);
                half3 waterBase = lerp(_DeepColor.rgb, _ShallowColor.rgb, saturate(waveBand * 0.75 + 0.15));
                half3 col = waterBase + _FoamColor.rgb * (caustic + softPatch);
                float crust = smoothstep(0.58, 0.72, waveBand);
                half3 lava = lerp(half3(1.0, 0.29, 0.035), half3(0.12, 0.035, 0.09), crust);
                lava += half3(0.36, 0.09, 0.01) * (1.0 - crust) * saturate(ridge);
                col = lerp(col, lava, saturate(_LavaMode));

                // Only blend to horizon far away (> 90m) so foreground/midground water stays rich deep turquoise!
                float farHorizon = smoothstep(90.0, 210.0, dist);
                col = lerp(col, _HorizonColor.rgb, farHorizon * 0.85);
                col = MixFog(col, IN.fogFactor);
                return half4(col, 1.0);
            }
            ENDHLSL
        }
    }
}
