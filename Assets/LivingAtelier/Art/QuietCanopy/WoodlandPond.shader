Shader "Atelier/Woodland pond"
{
 Properties { _Sky("Valley reflection",Cube)="black"{} _Vista("West shore",2D)="gray"{} _Bed("Lake bed",2D)="white"{} }
 SubShader {
 Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque"}
 Pass {
 HLSLPROGRAM
 #pragma vertex Vert
 #pragma fragment Frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
 #include "LakeVista.hlsl"
 TEXTURE2D(_Vista);SAMPLER(sampler_Vista); TEXTURE2D(_Bed);SAMPLER(sampler_Bed);
 TEXTURECUBE(_Sky); SAMPLER(sampler_Sky);
 struct V {float4 clip:SV_POSITION;float3 w:TEXCOORD0;};
 V Vert(float3 p:POSITION){V o;o.w=TransformObjectToWorld(p);o.clip=TransformWorldToHClip(o.w);return o;}
 half4 Frag(V i):SV_Target{
  float2 q=i.w.xz;float t=_Time.y;
  half3 n=normalize(float3(.010*sin(q.x*2.9+q.y*1.8+t)+.003*sin(q.y*12-t),1,.012*sin(q.y*3.8+q.x*.7-t*.7)));
  float3 v=GetWorldSpaceNormalizeViewDir(i.w);half3 r=reflect(-v,n);
  half3 reflected=SAMPLE_TEXTURECUBE_LOD(_Sky,sampler_Sky,r,5.0).rgb;
  float3 projected=LakeProjection(r);
  reflected=lerp(reflected,SAMPLE_TEXTURE2D_LOD(_Vista,sampler_Vista,projected.xy,2.1).rgb*1.4,projected.z);
  float2 ellipse=float2((q.x+26.6)/6.9,(q.y+16.6+.21*(q.x+26.6))/10.1);
  half shallow=smoothstep(.58,1.06,length(ellipse));
  half3 bed=SAMPLE_TEXTURE2D(_Bed,sampler_Bed,q*.52+n.xz*.11).rgb;
  half light=GetMainLight().color.g;half rim=pow(1-saturate(dot(n,v)),3);
  half3 pool=lerp(half3(.023,.20,.159),half3(.039,.28,.242),.5+.5*sin(q.x*.19+sin(q.y*.31)));
  half3 sink=lerp(pool,bed*half3(.55,.86,.61),shallow*.79);
  return half4(lerp(sink*(.32+.56*light),min(reflected,2)*(.40+.32*light),.41+.36*rim-shallow*.21),1);
 }
 ENDHLSL
 } }
}