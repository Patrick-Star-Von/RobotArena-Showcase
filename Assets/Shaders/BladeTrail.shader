Shader "RobotArena/BladeTrail"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent" }

        Pass
        {
            Name "BladeTrail"
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            Cull Off
            ZWrite Off
            ZTest LEqual

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                output.color = input.color;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                // UV.y 沿刀刃宽度，UV.x 表示拖尾的新旧程度。
                float edge = smoothstep(0.0, 0.14, input.uv.y)
                           * smoothstep(0.0, 0.14, 1.0 - input.uv.y);
                float core = smoothstep(0.0, 1.0, 1.0 - abs(input.uv.y * 2.0 - 1.0));
                float highlight = core * smoothstep(0.45, 1.0, input.uv.x);
                half3 rgb = lerp(input.color.rgb, half3(1.5, 1.5, 1.5), highlight * 0.35);
                return half4(rgb, input.color.a * edge);
            }
            ENDHLSL
        }
    }
}
