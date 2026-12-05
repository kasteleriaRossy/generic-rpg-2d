Shader "RPG/URP2D/SpriteOutline"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _OutlineEnabled ("Outline Enabled", Float) = 0
        _OutlineColor ("Outline Color", Color) = (1,1,1,1)
        _OutlineThickness ("Outline Thickness (px)", Range(0, 6)) = 2
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "IgnoreProjector" = "True"
            "RenderType" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "CanUseSpriteAtlas" = "True"
        }

        Cull Off
        Lighting Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            Name "Universal2D"
            Tags { "LightMode" = "Universal2D" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float3 positionOS : POSITION;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            float4 _MainTex_TexelSize;

            half4 _Color;
            float _OutlineEnabled;
            half4 _OutlineColor;
            float _OutlineThickness;

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS);
                output.uv = input.uv;
                output.color = input.color * _Color;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                half4 texCol = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
                half4 finalCol = texCol * input.color;

                if (_OutlineEnabled > 0.5 && texCol.a < 0.15)
                {
                    float2 stepUv = _MainTex_TexelSize.xy * max(1.0, _OutlineThickness);
                    half maxNeighborAlpha = 0.0;

                    maxNeighborAlpha = max(maxNeighborAlpha, SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv + float2( stepUv.x, 0)).a);
                    maxNeighborAlpha = max(maxNeighborAlpha, SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv + float2(-stepUv.x, 0)).a);
                    maxNeighborAlpha = max(maxNeighborAlpha, SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv + float2(0,  stepUv.y)).a);
                    maxNeighborAlpha = max(maxNeighborAlpha, SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv + float2(0, -stepUv.y)).a);
                    maxNeighborAlpha = max(maxNeighborAlpha, SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv + float2( stepUv.x,  stepUv.y)).a);
                    maxNeighborAlpha = max(maxNeighborAlpha, SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv + float2(-stepUv.x,  stepUv.y)).a);
                    maxNeighborAlpha = max(maxNeighborAlpha, SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv + float2( stepUv.x, -stepUv.y)).a);
                    maxNeighborAlpha = max(maxNeighborAlpha, SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv + float2(-stepUv.x, -stepUv.y)).a);

                    if (maxNeighborAlpha > 0.15)
                    {
                        return _OutlineColor;
                    }
                }

                return finalCol;
            }
            ENDHLSL
        }
    }
}
