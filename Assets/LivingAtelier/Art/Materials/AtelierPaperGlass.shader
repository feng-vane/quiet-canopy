Shader "Atelier/Archive glass"
{
 Properties { _Tint("Frost",Color)=(.78,.81,.75,.89) _Reveal("Reveal",Range(0,1))=1 }
 SubShader {Tags {"RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent"}
 Pass {Tags {"LightMode"="SRPDefaultUnlit"} Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
 CBUFFER_START(UnityPerMaterial)
 half4 _Tint;float _Reveal;
 CBUFFER_END
 struct A{float3 p:POSITION;float2 uv:TEXCOORD0;};struct V{float4 p:SV_POSITION;float2 uv:TEXCOORD0;};
 V vert(A a){V o;o.p=TransformObjectToHClip(a.p);o.uv=a.uv;return o;}
 half4 frag(V i):SV_Target{
 float2 p=(i.uv-.5)*float2(1.556,1);float2 q=abs(p)-float2(.778-.023,.5-.023);
 float sdf=length(max(q,0))+min(max(q.x,q.y),0)-.023;clip(-sdf);
 float2 uv=GetNormalizedScreenSpaceUV(i.p);
 float2 d=lerp(4.0,15.0,smoothstep(0,.83,_Reveal))*(_ScreenParams.y/1080.0)/_ScreenParams.xy;
 half3 bg=SampleSceneColor(uv)*.16;
 bg+=(SampleSceneColor(uv+float2(d.x*.48,0))+SampleSceneColor(uv-float2(d.x*.48,0))
     +SampleSceneColor(uv+float2(0,d.y*.48))+SampleSceneColor(uv-float2(0,d.y*.48)))*.105;
 bg+=(SampleSceneColor(uv+d*.58)+SampleSceneColor(uv-d*.58)
     +SampleSceneColor(uv+float2(d.x,-d.y)*.58)+SampleSceneColor(uv-float2(d.x,-d.y)*.58))*.065;
 bg+=(SampleSceneColor(uv+float2(d.x,0))+SampleSceneColor(uv-float2(d.x,0))
     +SampleSceneColor(uv+float2(0,d.y))+SampleSceneColor(uv-float2(0,d.y)))*.04;
 half edge=smoothstep(-.003,-.0005,sdf);
 half3 field=lerp(bg,_Tint.rgb,_Tint.a);field+=edge*half3(.08,.09,.07);
 return half4(field,.97*_Reveal);
 }
 ENDHLSL } }
}
