Shader "Atelier/Spring woodland"
{
 Properties { _Atlas("Botanical plates",2D)="white"{} }
 SubShader {
  Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="TransparentCutout" "Queue"="AlphaTest" }
  Cull Off
  HLSLINCLUDE
  #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
  TEXTURE2D(_Atlas); SAMPLER(sampler_Atlas);
  struct Vertex { float3 p:POSITION;float2 uv:TEXCOORD0;half4 color:COLOR; };
  struct Vary { float4 pos:SV_POSITION;float2 uv:TEXCOORD0;float3 world:TEXCOORD1;half4 tone:COLOR; };
  Vary Vert(Vertex v){
   Vary o;float3 w=TransformObjectToWorld(v.p);
   w.x+=sin(w.z*.31+w.x*.37+_Time.y*1.15)*.026*v.color.a;
   o.pos=TransformWorldToHClip(w);o.world=w;o.uv=v.uv;o.tone=v.color;return o;
  }
  half3 Leaves(Vary i){
   half4 sample=SAMPLE_TEXTURE2D(_Atlas,sampler_Atlas,i.uv);
   clip(sample.a-.37);
   return sample.rgb/max(.03,sample.a);
  }
  ENDHLSL
  Pass {
   Tags {"LightMode"="UniversalForward"}
   HLSLPROGRAM
   #pragma vertex Vert
   #pragma fragment Frag
   #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
   half4 Frag(Vary i):SV_Target{
    half3 rgb=Leaves(i); Light l=GetMainLight(TransformWorldToShadowCoord(i.world));
    half3 lit=SampleSH(half3(0,1,0))*.76+l.color*(.44+.14*i.tone.a)*lerp(.63,1,l.shadowAttenuation);
    return half4(rgb*i.tone.rgb*lit,1);
   }
   ENDHLSL
  }
  Pass {
   Tags {"LightMode"="DepthOnly"} ColorMask 0
   HLSLPROGRAM
   #pragma vertex Vert
   #pragma fragment Depth
   half4 Depth(Vary i):SV_Target{Leaves(i);return 0;}
   ENDHLSL
  }
  Pass {
   Tags {"LightMode"="ShadowCaster"} ColorMask 0
   HLSLPROGRAM
   #pragma vertex Vert
   #pragma fragment Shadow
   half4 Shadow(Vary i):SV_Target{Leaves(i);return 0;}
   ENDHLSL
  }
 }
}