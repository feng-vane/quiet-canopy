Shader "Atelier/Alpine ground"
{
 Properties { _Gravel("Gravel",2D)="white"{} _Meadow("Meadow",2D)="white"{} }
 SubShader {
  Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
  Pass {
   Tags { "LightMode"="UniversalForward" }
   HLSLPROGRAM
   #pragma vertex Vert
   #pragma fragment Frag
   #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
   #pragma multi_compile_fragment _ _SHADOWS_SOFT
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
   TEXTURE2D(_Gravel); SAMPLER(sampler_Gravel);
   TEXTURE2D(_Meadow); SAMPLER(sampler_Meadow);
   struct Vertex { float3 vertex:POSITION; float3 normal:NORMAL; half4 color:COLOR; };
   struct Vary { float4 pos:SV_POSITION;float3 world:TEXCOORD0;half3 normal:TEXCOORD1;half2 weights:TEXCOORD2; };
   Vary Vert(Vertex v){ Vary o; o.world=TransformObjectToWorld(v.vertex);o.pos=TransformWorldToHClip(o.world);o.normal=TransformObjectToWorldNormal(v.normal);o.weights=v.color.rg;return o; }
   half4 Frag(Vary i):SV_Target{
    float2 p=i.world.xz;half3 rock=SAMPLE_TEXTURE2D(_Gravel,sampler_Gravel,p*.47).rgb;
    half3 grass=SAMPLE_TEXTURE2D(_Meadow,sampler_Meadow,p*.138).rgb;
    half3 variation=SAMPLE_TEXTURE2D(_Meadow,sampler_Meadow,float2(p.y-p.x,p.x+p.y)*.032).rgb;
    half3 foliage=lerp(grass,variation,.27)*lerp(half3(.50,.96,.74),half3(.65,1.09,.91),i.weights.y);
    half3 albedo=lerp(rock,foliage,smoothstep(.09,.9,i.weights.x+(grass.g-.25)*.22));
    Light sun=GetMainLight(TransformWorldToShadowCoord(i.world));
    half3 lit=SampleSH(i.normal)+sun.color*saturate(dot(i.normal,sun.direction))*lerp(.24,1,sun.shadowAttenuation);
    return half4(albedo*lit,1);
   }
   ENDHLSL
  }
  UsePass "Universal Render Pipeline/Lit/DepthOnly"
 }
}