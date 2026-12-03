Shader "ProjectJelly/ProceduralSkyGradient"
{
    Properties
    {
        _TopColor ("Zenith Color", Color) = (0.16, 0.42, 0.92, 1.0)
        _HorizonColor ("Horizon Color", Color) = (0.62, 0.84, 1.0, 1.0)
        _BottomColor ("Ground Color", Color) = (0.36, 0.32, 0.72, 1.0)
        _SpaceMode ("Space Mode", Float) = 0
        _HorizonSharpness ("Horizon Blend", Range(0.2, 4.0)) = 1.25
    }

    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" }
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 viewDir : TEXCOORD0;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _TopColor;
                half4 _HorizonColor;
                half4 _BottomColor;
                half _HorizonSharpness;
                half _SpaceMode;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.viewDir = IN.positionOS.xyz;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float h = normalize(IN.viewDir).y;
                float upperT = pow(saturate(h), _HorizonSharpness);
                float lowerT = pow(saturate(-h), _HorizonSharpness * 1.4);

                half3 col = lerp(_HorizonColor.rgb, _TopColor.rgb, upperT);
                col = lerp(col, _BottomColor.rgb, lowerT);
                float3 d = normalize(IN.viewDir);
                float2 uv = float2(atan2(d.z,d.x) / 6.2831853 + 0.5, asin(clamp(d.y,-1.0,1.0)) / 3.1415926 + 0.5);
                float2 grid = uv * float2(480.0,240.0);
                float2 cell = floor(grid);
                float seed = frac(sin(dot(cell,float2(127.1,311.7))) * 43758.5453);
                float star = (1.0-smoothstep(0.04,0.22,length(frac(grid)-0.5))) * step(0.982,seed);
                float band = d.y + 0.22*sin(d.x*5.0);
                float folds = sin(d.x*19.0+d.z*11.0)*0.07 + sin(d.z*31.0-d.y*17.0)*0.035;
                float nebula = pow(saturate(1.0-abs(band+folds)*3.0),3.0);
                float cloud = pow(saturate(0.5 + 0.25*sin(d.x*13.0+d.z*9.0) + 0.25*sin(d.y*21.0-d.z*15.0)), 2.0);
                float dust = nebula * cloud;
                col += _SpaceMode * (star * half3(0.85,0.91,1.0) + nebula * half3(0.065,0.025,0.16) + dust * half3(0.12,0.09,0.25));
                return half4(col, 1.0);
            }
            ENDHLSL
        }
    }
}
