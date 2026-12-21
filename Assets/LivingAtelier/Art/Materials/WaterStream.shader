Shader "Atelier/Water filament"
{
 Properties{ _BaseColor("Water",Color)=(.45,.71,.76,.71) _JetPhase("Stream variation",Float)=0 }
 SubShader{ Tags{"RenderPipeline"="UniversalPipeline" "Queue"="Transparent+15" "RenderType"="Transparent"}
 Pass{ Tags{"LightMode"="SRPDefaultUnlit"} Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 CBUFFER_START(UnityPerMaterial)
 half4 _BaseColor;
 float _JetPhase;
 CBUFFER_END
 struct A{float3 p:POSITION;float2 uv:TEXCOORD0;};struct V{float4 p:SV_POSITION;float2 uv:TEXCOORD0;};
 V vert(A i){V o;o.p=TransformObjectToHClip(i.p);o.uv=i.uv;return o;}
 half4 frag(V i):SV_Target
 {
    half width=abs(i.uv.y*2-1);
    half pulse=.5+.5*cos((i.uv.x*7.5-_Time.y*(3.1+.17*_JetPhase)+_JetPhase)*6.28318);
    half distal=smoothstep(.45,1,i.uv.x);
    half glint=(.10+.23*pulse)*(1-width);
    half beads=lerp(.91+.09*pulse,.35+.65*smoothstep(.12,.80,pulse),distal);
    return half4(_BaseColor.rgb+glint,_BaseColor.a*(1-smoothstep(.35,1,width))*beads);
 }
 ENDHLSL } }
}
