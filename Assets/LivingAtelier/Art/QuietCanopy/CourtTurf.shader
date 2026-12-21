Shader "Atelier/Clipped park turf"
{
 SubShader
 {
  Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
  Pass
  {
   Tags { "LightMode"="UniversalForward" }
   Cull Off
   HLSLPROGRAM
   #pragma vertex Vert
   #pragma fragment Frag
   #pragma multi_compile_instancing
   #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
   #pragma multi_compile_fragment _ _SHADOWS_SOFT
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
   struct V { float3 pos:POSITION; half4 variation:COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
   struct F { float4 clip:SV_POSITION; float3 world:TEXCOORD0; half3 tint:TEXCOORD1; };
   F Vert(V v)
   {
    UNITY_SETUP_INSTANCE_ID(v);
    F o; o.world=TransformObjectToWorld(v.pos);
    float patch=sin(o.world.x*1.24+cos(o.world.z*.85))*.5+.5;
    half3 root=half3(.065,.094,.031), tip=half3(.187,.255,.074);
    o.tint=lerp(root,tip,v.variation.r)*(.84+v.variation.g*.24+patch*.12);
    o.clip=TransformWorldToHClip(o.world);return o;
   }
   half4 Frag(F i):SV_Target
   {
    Light sun=GetMainLight(TransformWorldToShadowCoord(i.world));
    half3 light=SampleSH(half3(0,1,0))+sun.color*saturate(sun.direction.y)*sun.shadowAttenuation;
    return half4(i.tint*light,1);
   }
   ENDHLSL
  }
 }
}
