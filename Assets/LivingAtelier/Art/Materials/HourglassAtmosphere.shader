Shader "Atelier/Hourglass atmosphere"
{
    Properties
    {
        _BaseColor ("琥珀色", Color) = (1,.78,.43,.46)
        _Strength ("亮度", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent-10" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Off ZWrite Off Blend SrcAlpha One
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Input { float4 positionOS:POSITION; float2 uv:TEXCOORD0; };
            struct Output { float4 positionCS:SV_POSITION; float2 uv:TEXCOORD0; };
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float _Strength;
            CBUFFER_END
            Output vert(Input v) { Output o; o.positionCS=TransformObjectToHClip(v.positionOS.xyz); o.uv=v.uv; return o; }
            half4 frag(Output i):SV_Target
            {
                float r=length((i.uv-.5)*2);
                float light=exp(-3.4*r*r)*(1-smoothstep(.55,1,r));
                return half4(_BaseColor.rgb,_BaseColor.a*_Strength*light);
            }
            ENDHLSL
        }
    }
}
