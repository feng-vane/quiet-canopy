Shader "Atelier/Gold butterfly"
{
 SubShader{
  Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry+25"}
  Pass{
   Tags {"LightMode"="UniversalForward"}
   Cull Off ZWrite On ZTest LEqual
   HLSLPROGRAM
   #pragma vertex Vert
   #pragma fragment Frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
   struct Vary {float4 p:SV_POSITION;half3 pigment:COLOR;};
   Vary Vert(float3 p:POSITION,half4 tint:COLOR){
    Vary o;o.p=TransformObjectToHClip(p);o.pigment=SRGBToLinear(tint.rgb);return o;
   }
   half4 Frag(Vary i):SV_Target{return half4(i.pigment*1.12h,1);}
   ENDHLSL
  }
 }
}