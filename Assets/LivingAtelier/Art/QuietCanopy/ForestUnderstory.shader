Shader "Atelier/Forest understory"
{
 Properties{ _BaseMap("Scan colour",2D)="white"{} _Cutout("Leaf coverage",2D)="white"{} }
 SubShader{
  Tags { "RenderPipeline"="UniversalPipeline" "Queue"="AlphaTest" "RenderType"="TransparentCutout" }
  Cull Off
  HLSLINCLUDE
  #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
  TEXTURE2D(_BaseMap);SAMPLER(sampler_BaseMap);TEXTURE2D(_Cutout);SAMPLER(sampler_Cutout);
  struct In{float3 p:POSITION;float3 n:NORMAL;float2 uv:TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
  struct Out{float4 pos:SV_POSITION;float3 w:TEXCOORD0;half3 n:TEXCOORD1;float2 uv:TEXCOORD2;};
  Out Vert(In i){UNITY_SETUP_INSTANCE_ID(i);Out o;o.w=TransformObjectToWorld(i.p);o.pos=TransformWorldToHClip(o.w);o.n=TransformObjectToWorldNormal(i.n);o.uv=i.uv;return o;}
  void Mask(float2 uv){clip(SAMPLE_TEXTURE2D(_Cutout,sampler_Cutout,uv).r-.30);}
  ENDHLSL
  Pass {
   Tags {"LightMode"="UniversalForward"}
   HLSLPROGRAM
   #pragma multi_compile_instancing
   #pragma vertex Vert
   #pragma fragment Frag
   #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
   #pragma multi_compile_fragment _ _SHADOWS_SOFT
   half4 Frag(Out i, bool front:SV_IsFrontFace):SV_Target{
    Mask(i.uv);half3 n=normalize(front?i.n:-i.n);
    Light light=GetMainLight(TransformWorldToShadowCoord(i.w));
    half diffuse=saturate(dot(n,light.direction)*.76+.24);
    return half4(SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv).rgb*(SampleSH(n)+diffuse*light.color*lerp(.16,1,light.shadowAttenuation)),1);
   }
   ENDHLSL
  }
  Pass{ Tags {"LightMode"="DepthOnly"} ColorMask 0
   HLSLPROGRAM
   #pragma multi_compile_instancing
   #pragma vertex Vert
   #pragma fragment Depth
   half4 Depth(Out i):SV_Target{Mask(i.uv);return 0;}
   ENDHLSL
  }
  Pass{ Tags {"LightMode"="ShadowCaster"} ColorMask 0
   HLSLPROGRAM
   #pragma multi_compile_instancing
   #pragma vertex Vert
   #pragma fragment Shadow
   half4 Shadow(Out i):SV_Target{Mask(i.uv);return 0;}
   ENDHLSL
  }
 }
}