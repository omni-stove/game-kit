Shader "GameKit/FacePart"
{
    // 顔の上に重ねる目・鼻・口などの層。FacePartsRig が角度に合わせて UV をずらし、アトラスのコマを選ぶ。
    Properties
    {
        [MainTexture] _BaseMap ("Part Atlas", 2D) = "white" {}
        [MainColor] _BaseColor ("Color", Color) = (1, 1, 1, 1)
        _CellGrid ("Atlas Columns (x) Rows (y)", Vector) = (1, 1, 0, 0)
        _Cutoff ("Alpha Cutoff", Range(0, 1)) = 0.01
        _DepthOffset ("Depth Offset", Float) = -1
        [HideInInspector] _FacePartParams ("Face Part Params", Vector) = (0, 0, 0, 0)
    }

    SubShader
    {
        // 顔の肌を描いた後に重ねるので、不透明より後の順に置き、深度は書かない。
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent-10" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        Pass
        {
            Name "FacePart"
            Tags { "LightMode" = "UniversalForward" }

            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Cull Back
            // 顔と同じ面に貼った層が顔の肌と深度を争ってちらつかないよう、手前へ寄せる。
            Offset [_DepthOffset], [_DepthOffset]

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                float4 _CellGrid;
                half _Cutoff;
                float _DepthOffset;
                float4 _FacePartParams;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                half fogFactor : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                VertexPositionInputs position = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = position.positionCS;
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                output.fogFactor = ComputeFogFactor(position.positionCS.z);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                // 絵を +offset へ動かすので、引く UV は逆へずらす。コマの外へはみ出た所は隣のコマを拾わないよう描かない。
                float2 uv = input.uv - _FacePartParams.xy;
                clip(min(min(uv.x, uv.y), min(1.0 - uv.x, 1.0 - uv.y)));

                float2 grid = max(floor(_CellGrid.xy), 1.0);
                float count = grid.x * grid.y;
                float cell = clamp(floor(_FacePartParams.z + 0.5), 0.0, count - 1.0);
                float column = fmod(cell, grid.x);
                // コマは左上から右へ、上の行から下の行へ数える。テクスチャの V は下から上なので行を反す。
                float row = grid.y - 1.0 - floor(cell / grid.x);
                float2 atlasUv = (float2(column, row) + uv) / grid;

                half4 color = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, atlasUv) * _BaseColor;
                clip(color.a - _Cutoff);
                color.rgb = MixFog(color.rgb, input.fogFactor);
                return color;
            }
            ENDHLSL
        }
    }
}
