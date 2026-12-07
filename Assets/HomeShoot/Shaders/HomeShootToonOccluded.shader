// HomeShoot — variante de HomeShoot/Toon masquée par les objets réels grâce à l'API de profondeur (Depth API)
// du Meta XR Core SDK (« Implementing occlusion in custom shaders »). À VÉRIFIER SUR CASQUE.
// Si ce shader ne compile pas (version du SDK différente), HomeShoot > 3. Créer les ressources bascule
// automatiquement sur HomeShoot/Toon (sans occultation dynamique).
Shader "HomeShoot/ToonOccluded"
{
    Properties
    {
        _Color ("Couleur", Color) = (1,1,1,1)
        _EmissionColor ("Émission", Color) = (0,0,0,1)
        _EnvironmentDepthBias ("Biais de profondeur", Float) = 0.06
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Geometry+10" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "Forward"
            Tags { "LightMode"="UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite On
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile _ HARD_OCCLUSION SOFT_OCCLUSION
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.meta.xr.sdk.core/Shaders/EnvironmentDepth/URP/EnvironmentOcclusionURP.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half4 _EmissionColor;
                float _EnvironmentDepthBias;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS : TEXCOORD0;
                META_DEPTH_VERTEX_OUTPUT(1)
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert (Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                META_DEPTH_INITIALIZE_VERTEX_OUTPUT(o, v.positionOS);
                return o;
            }

            half4 frag (Varyings i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                Light l = GetMainLight();
                half ndl = saturate(dot(normalize(i.normalWS), l.direction) * 0.5h + 0.5h);
                half4 col = half4(_Color.rgb * (0.4h + 0.6h * ndl * l.color) + _EmissionColor.rgb, 1);
                META_DEPTH_OCCLUDE_OUTPUT_PREMULTIPLY(i, col, _EnvironmentDepthBias);
                return col;
            }
            ENDHLSL
        }
    }
    Fallback "HomeShoot/Toon"
}
