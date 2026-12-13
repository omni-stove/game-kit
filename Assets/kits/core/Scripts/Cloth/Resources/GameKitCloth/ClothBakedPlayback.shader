Shader "GameKit/ClothBakedPlayback"
{
    // 焼いた布の位置テクスチャ（各フレームを縦に積んだ RGBAHalf）から頂点を動かして描く。前後フレームと割合は ClothBakedPlayer が MaterialPropertyBlock で渡す。
    Properties
    {
        [MainTexture] _BaseMap ("Base Map", 2D) = "white" {}
        [MainColor] _BaseColor ("Color", Color) = (1, 1, 1, 1)
    }

    HLSLINCLUDE
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

    TEXTURE2D(_BaseMap);
    SAMPLER(sampler_BaseMap);

    CBUFFER_START(UnityPerMaterial)
        float4 _BaseMap_ST;
        half4 _BaseColor;
    CBUFFER_END

    // 描く物ごとに変わる値は MaterialPropertyBlock で渡すので、マテリアルの CBUFFER に入れない。
    TEXTURE2D(_ClothPositions);
    float4 _ClothFrames;
    float4 _ClothLayout;
    float4 _ClothBoundsMin;
    float4 _ClothBoundsSize;

    // テクセル座標を入れる UV の番号は元メッシュが使っていない番号を実行時に選ぶので、頂点の入力の意味をキーワードで切り替える。
    #if defined(_CLOTH_TEXEL_UV7)
        #define CLOTH_TEXEL_SEMANTIC TEXCOORD7
    #elif defined(_CLOTH_TEXEL_UV6)
        #define CLOTH_TEXEL_SEMANTIC TEXCOORD6
    #elif defined(_CLOTH_TEXEL_UV5)
        #define CLOTH_TEXEL_SEMANTIC TEXCOORD5
    #elif defined(_CLOTH_TEXEL_UV4)
        #define CLOTH_TEXEL_SEMANTIC TEXCOORD4
    #elif defined(_CLOTH_TEXEL_UV3)
        #define CLOTH_TEXEL_SEMANTIC TEXCOORD3
    #elif defined(_CLOTH_TEXEL_UV2)
        #define CLOTH_TEXEL_SEMANTIC TEXCOORD2
    #else
        #define CLOTH_TEXEL_SEMANTIC TEXCOORD1
    #endif

    int2 ClothFrameSize()
    {
        return max(int2(_ClothLayout.xy), int2(1, 1));
    }

    float3 ClothFetch(int2 texel, float frame)
    {
        int2 size = ClothFrameSize();
        int row = (int)round(frame) * size.y + texel.y;
        float3 normalized = LOAD_TEXTURE2D_LOD(_ClothPositions, int2(texel.x, row), 0).xyz;
        return _ClothBoundsMin.xyz + normalized * _ClothBoundsSize.xyz;
    }

    float3 ClothPosition(int2 texel)
    {
        return lerp(ClothFetch(texel, _ClothFrames.x), ClothFetch(texel, _ClothFrames.y), _ClothFrames.z);
    }

    void ClothDeform(float2 texelUv, float3 restNormalOS, out float3 positionOS, out float3 normalOS)
    {
        int2 size = ClothFrameSize();
        int2 texel = clamp(int2(round(texelUv)), int2(0, 0), size - 1);
        positionOS = ClothPosition(texel);

        // 格子の端では外側のテクセルが無いので、隣を自分に置き換えて片側の差にする。
        float3 left = ClothPosition(int2(max(texel.x - 1, 0), texel.y));
        float3 right = ClothPosition(int2(min(texel.x + 1, size.x - 1), texel.y));
        float3 down = ClothPosition(int2(texel.x, max(texel.y - 1, 0)));
        float3 up = ClothPosition(int2(texel.x, min(texel.y + 1, size.y - 1)));
        float3 normal = cross(up - down, right - left);

        float restSquared = dot(restNormalOS, restNormalOS);
        float normalSquared = dot(normal, normal);
        if (normalSquared < 1e-12)
        {
            normal = restSquared > 0.0 ? restNormalOS : float3(0.0, 1.0, 0.0);
        }
        // テクセルの並びの向きだけでは表裏が決まらないので、元メッシュの法線がある時はそれと同じ側へ向ける。
        else if (restSquared > 0.0 && dot(normal, restNormalOS) < 0.0)
        {
            normal = -normal;
        }

        normalOS = normalize(normal);
    }
    ENDHLSL

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            // 布は裏も見えるので両面を描き、裏では法線を反す。
            Cull Off
            ZWrite On
            ZTest LEqual

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5
            #pragma multi_compile_local _CLOTH_TEXEL_UV1 _CLOTH_TEXEL_UV2 _CLOTH_TEXEL_UV3 _CLOTH_TEXEL_UV4 _CLOTH_TEXEL_UV5 _CLOTH_TEXEL_UV6 _CLOTH_TEXEL_UV7
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                float2 texel : CLOTH_TEXEL_SEMANTIC;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float3 normalWS : TEXCOORD2;
                half fogFactor : TEXCOORD3;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                float3 positionOS;
                float3 normalOS;
                ClothDeform(input.texel, input.normalOS, positionOS, normalOS);

                VertexPositionInputs position = GetVertexPositionInputs(positionOS);
                output.positionCS = position.positionCS;
                output.positionWS = position.positionWS;
                output.normalWS = TransformObjectToWorldNormal(normalOS);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                output.fogFactor = ComputeFogFactor(position.positionCS.z);
                return output;
            }

            half3 Diffuse(Light light, half3 normalWS)
            {
                return light.color * (light.distanceAttenuation * light.shadowAttenuation * saturate(dot(normalWS, light.direction)));
            }

            half4 Frag(Varyings input, FRONT_FACE_TYPE face : FRONT_FACE_SEMANTIC) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                half3 normalWS = normalize(input.normalWS) * IS_FRONT_VFACE(face, 1.0, -1.0);
                half4 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv) * _BaseColor;

                InputData inputData = (InputData)0;
                inputData.positionWS = input.positionWS;
                inputData.normalWS = normalWS;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);

                #if defined(_MAIN_LIGHT_SHADOWS_SCREEN)
                    float4 shadowCoord = float4(inputData.normalizedScreenSpaceUV, 0.0, 1.0);
                #else
                    float4 shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                #endif

                half3 lighting = SampleSH(normalWS) + Diffuse(GetMainLight(shadowCoord), normalWS);

                #if defined(_ADDITIONAL_LIGHTS) || defined(_CLUSTER_LIGHT_LOOP)
                    uint pixelLightCount = GetAdditionalLightsCount();
                    LIGHT_LOOP_BEGIN(pixelLightCount)
                        lighting += Diffuse(GetAdditionalLight(lightIndex, input.positionWS, half4(1.0, 1.0, 1.0, 1.0)), normalWS);
                    LIGHT_LOOP_END
                #endif

                half3 color = MixFog(albedo.rgb * lighting, input.fogFactor);
                return half4(color, 1.0);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }

            Cull Off
            ZWrite On
            ZTest LEqual
            ColorMask 0

            HLSLPROGRAM
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            #pragma target 3.5
            #pragma multi_compile_local _CLOTH_TEXEL_UV1 _CLOTH_TEXEL_UV2 _CLOTH_TEXEL_UV3 _CLOTH_TEXEL_UV4 _CLOTH_TEXEL_UV5 _CLOTH_TEXEL_UV6 _CLOTH_TEXEL_UV7
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            // URP は影を描く光の向きと位置をこの名前の値で渡す。
            float3 _LightDirection;
            float3 _LightPosition;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 texel : CLOTH_TEXEL_SEMANTIC;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
            };

            Varyings ShadowVert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);

                float3 positionOS;
                float3 normalOS;
                ClothDeform(input.texel, input.normalOS, positionOS, normalOS);

                float3 positionWS = TransformObjectToWorld(positionOS);
                float3 normalWS = TransformObjectToWorldNormal(normalOS);
                #if defined(_CASTING_PUNCTUAL_LIGHT_SHADOW)
                    float3 lightDirectionWS = normalize(_LightPosition - positionWS);
                #else
                    float3 lightDirectionWS = _LightDirection;
                #endif

                float4 positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, lightDirectionWS));
                #if UNITY_REVERSED_Z
                    positionCS.z = min(positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #else
                    positionCS.z = max(positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                output.positionCS = positionCS;
                return output;
            }

            half4 ShadowFrag(Varyings input) : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }

            Cull Off
            ZWrite On
            ColorMask R

            HLSLPROGRAM
            #pragma vertex DepthVert
            #pragma fragment DepthFrag
            #pragma target 3.5
            #pragma multi_compile_local _CLOTH_TEXEL_UV1 _CLOTH_TEXEL_UV2 _CLOTH_TEXEL_UV3 _CLOTH_TEXEL_UV4 _CLOTH_TEXEL_UV5 _CLOTH_TEXEL_UV6 _CLOTH_TEXEL_UV7
            #pragma multi_compile_instancing

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 texel : CLOTH_TEXEL_SEMANTIC;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings DepthVert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                float3 positionOS;
                float3 normalOS;
                ClothDeform(input.texel, input.normalOS, positionOS, normalOS);
                output.positionCS = TransformObjectToHClip(positionOS);
                return output;
            }

            half DepthFrag(Varyings input) : SV_Target
            {
                return input.positionCS.z;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }

            Cull Off
            ZWrite On

            HLSLPROGRAM
            #pragma vertex DepthNormalsVert
            #pragma fragment DepthNormalsFrag
            #pragma target 3.5
            #pragma multi_compile_local _CLOTH_TEXEL_UV1 _CLOTH_TEXEL_UV2 _CLOTH_TEXEL_UV3 _CLOTH_TEXEL_UV4 _CLOTH_TEXEL_UV5 _CLOTH_TEXEL_UV6 _CLOTH_TEXEL_UV7
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #pragma multi_compile_instancing

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 texel : CLOTH_TEXEL_SEMANTIC;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings DepthNormalsVert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                float3 positionOS;
                float3 normalOS;
                ClothDeform(input.texel, input.normalOS, positionOS, normalOS);
                output.positionCS = TransformObjectToHClip(positionOS);
                output.normalWS = TransformObjectToWorldNormal(normalOS);
                return output;
            }

            half4 DepthNormalsFrag(Varyings input, FRONT_FACE_TYPE face : FRONT_FACE_SEMANTIC) : SV_Target
            {
                float3 normalWS = normalize(input.normalWS) * IS_FRONT_VFACE(face, 1.0, -1.0);
                #if defined(_GBUFFER_NORMALS_OCT)
                    float2 octahedral = PackNormalOctQuadEncode(normalWS);
                    half3 packed = PackFloat2To888(saturate(octahedral * 0.5 + 0.5));
                    return half4(packed, 0.0);
                #else
                    return half4(normalWS, 0.0);
                #endif
            }
            ENDHLSL
        }
    }
}
