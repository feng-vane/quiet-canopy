Shader "Atelier/Botanical projection"
{
 Properties { _BaseColor("Body",Color)=(.45,.64,.61,.53) _ShapeAccent("Accent",Color)=(0,0,0,0) }
 SubShader { Tags {"RenderPipeline"="UniversalPipeline" "Queue"="Transparent+12" "RenderType"="Transparent"}
 Pass { Tags {"LightMode"="SRPDefaultUnlit"} Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 CBUFFER_START(UnityPerMaterial)
 half4 _BaseColor;half4 _ShapeAccent;
 CBUFFER_END
 struct A{float3 p:POSITION;float3 n:NORMAL;};
 struct V{float4 p:SV_POSITION;float3 w:TEXCOORD0;float3 n:TEXCOORD1;};
 V vert(A a){V o;o.w=TransformObjectToWorld(a.p);o.p=TransformWorldToHClip(o.w);o.n=TransformObjectToWorldNormal(a.n);return o;}
 half4 frag(V i):SV_Target{
 float3 n=normalize(i.n),view=normalize(_WorldSpaceCameraPos-i.w);
 half edge=pow(saturate(1-abs(dot(n,view))),1.75);
 half facing=.57+.39*abs(dot(n,normalize(float3(-.35,.83,.42))));
 half3 body=lerp(_BaseColor.rgb,_ShapeAccent.rgb,_ShapeAccent.a)*facing;
 half3 ink=lerp(body,half3(.86,.96,.90),edge*.81);
 return half4(ink,saturate(_BaseColor.a*(.75+.5*edge)+.09*_ShapeAccent.a));
 }
 ENDHLSL } }
}
