Shader "GameKit/RadialBlur"
{
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }
        ZWrite Off
        ZTest Always
        Cull Off
        Blend Off

        Pass
        {
            Name "RadialBlur"

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            // 描く度に MaterialPropertyBlock で渡す。カメラごとに Volume が違っても、共有の Material の値で上書きし合わないよう UnityPerMaterial に入れない。
            // xy: 中心 (画面の 0〜1)、z: 中心へ向かってぼかす長さ (画面の割合)、w: サンプル数。
            float4 _RadialBlurParams;

            #define RADIAL_BLUR_MAX_SAMPLES 64

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                float2 uv = input.texcoord;
                int count = clamp((int)_RadialBlurParams.w, 1, RADIAL_BLUR_MAX_SAMPLES);
                float2 step = (_RadialBlurParams.xy - uv) * _RadialBlurParams.z / count;

                half4 sum = 0;
                [loop]
                for (int i = 0; i < count; i++)
                {
                    sum += SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv + step * i);
                }

                return sum / count;
            }
            ENDHLSL
        }
    }
}
