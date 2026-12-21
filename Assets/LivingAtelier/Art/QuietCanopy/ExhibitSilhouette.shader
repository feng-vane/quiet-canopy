Shader "Atelier/Exhibit silhouette"
{
 Properties { _Color("Ink",Color)=(.88,.68,.34,1) }
 SubShader {
  Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+5" "RenderType"="Transparent" }
  Pass {
   Cull Back ZTest Equal ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
   HLSLPROGRAM
   #pragma vertex Vert
   #pragma fragment Frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   CBUFFER_START(UnityPerMaterial)
   half4 _Color;
   CBUFFER_END
   struct Vary { float4 position:SV_POSITION; float3 world:TEXCOORD0;half3 normal:TEXCOORD1; };
   Vary Vert(float3 pos:POSITION,float3 n:NORMAL){
    Vary o;o.world=TransformObjectToWorld(pos);o.position=TransformWorldToHClip(o.world);
    o.normal=TransformObjectToWorldNormal(n);return o;
   }
   half4 Frag(Vary i):SV_Target{
    half edge=1-abs(dot(normalize(i.normal),GetWorldSpaceNormalizeViewDir(i.world)));
    return half4(_Color.rgb,_Color.a*(.025+.57*smoothstep(.57,.96,edge)));
   }
   ENDHLSL
  }
 }
}