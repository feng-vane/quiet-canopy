Shader "Atelier/Projected model"
{
 Properties { _BaseColor("Projection",Color)=(.46,.76,.59,.30) }
 SubShader
 {
  Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
  Pass
  {
   Tags {"LightMode"="SRPDefaultUnlit"}
   Blend SrcAlpha OneMinusSrcAlpha
   Cull Back ZWrite Off
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   CBUFFER_START(UnityPerMaterial)
   half4 _BaseColor;
   CBUFFER_END
   struct input {float3 p:POSITION;float3 n:NORMAL;};
   struct varying {float4 p:SV_POSITION;float3 world:TEXCOORD0;float3 normal:TEXCOORD1;};
   varying vert(input i){varying o;o.world=TransformObjectToWorld(i.p);o.p=TransformWorldToHClip(o.world);o.normal=TransformObjectToWorldNormal(i.n);return o;}
   half4 frag(varying i):SV_Target
   {
    float3 n=normalize(i.normal),v=normalize(_WorldSpaceCameraPos-i.world);
    half rim=pow(1.0-saturate(dot(n,v)),2.1);
    half light=.59+.37*saturate(dot(n,normalize(float3(-.4,.8,-.35))));
    half contour=.03*smoothstep(.86,.99,cos(i.world.y*81.0));
    return half4(_BaseColor.rgb*(light+rim*.32)+rim*.06, saturate(_BaseColor.a*(.45+.75*rim)+contour));
   }
   ENDHLSL
  }
 }
}
