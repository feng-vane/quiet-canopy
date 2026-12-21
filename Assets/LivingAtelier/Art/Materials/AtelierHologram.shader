Shader "Atelier/Spatial glass"
{
    Properties { _Tint("Warm glass",Color)=(0.14,0.24,0.20,0.83) _Blur("Diffusion",Range(0,10))=4 _Reveal("Reveal",Range(0,1))=1 }
    SubShader
    {
        Tags {"RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent"}
        Pass
        {
            Tags {"LightMode"="SRPDefaultUnlit"}
            Blend SrcAlpha OneMinusSrcAlpha
            Cull Off ZWrite Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
            CBUFFER_START(UnityPerMaterial)
            half4 _Tint;
            float _Blur;
            float _Reveal;
            CBUFFER_END
            struct attr {float3 positionOS:POSITION;float2 uv:TEXCOORD0;};
            struct vary {float4 positionCS:SV_POSITION;float2 uv:TEXCOORD0;};
            vary vert(attr v){vary o;o.positionCS=TransformObjectToHClip(v.positionOS);o.uv=v.uv;return o;}
            half4 frag(vary i):SV_Target
            {
                float2 uv=GetNormalizedScreenSpaceUV(i.positionCS);
                float2 d=_Blur/_ScreenParams.xy;
                half3 bg=(SampleSceneColor(uv+d)+SampleSceneColor(uv-d)+SampleSceneColor(uv+float2(d.x,-d.y))+SampleSceneColor(uv+float2(-d.x,d.y)))*0.25;
                float2 edge=min(i.uv,1.0-i.uv);
                half rim=1.0-smoothstep(0.0008,0.004,min(edge.x,edge.y));
                half3 tint=lerp(bg,_Tint.rgb,_Tint.a);
                return half4(tint+rim*half3(.18,.19,.13),.96*_Reveal);
            }
            ENDHLSL
        }
    }
}
