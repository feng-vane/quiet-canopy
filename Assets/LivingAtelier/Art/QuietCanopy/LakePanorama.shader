Shader "Atelier/Spring lake panorama"
{
 Properties { _Tint("Sky tint",Color)=(.5,.5,.5,1) _Exposure("Exposure",Float)=1 _Rotation("Forest orientation",Float)=0
  [NoScaleOffset] _Tex("Alpine photographic environment",Cube)="grey"{} [NoScaleOffset] _Vista("Western lake vista",2D)="gray"{} }
 SubShader{
  Tags {"Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox"}
  Cull Off ZWrite Off
  Pass{
   CGPROGRAM
   #pragma target 3.0
   #pragma vertex Vert
   #pragma fragment Frag
   #include "UnityCG.cginc"
   #include "LakeVista.hlsl"
   samplerCUBE _Tex; sampler2D _Vista; float4 _Tex_HDR;half4 _Tint;half _Exposure;float _Rotation;
   struct Vary{float4 pos:SV_POSITION;float3 dir:TEXCOORD0;};
   Vary Vert(float4 p:POSITION){Vary o;o.pos=UnityObjectToClipPos(p);o.dir=p.xyz;return o;}
   half4 Frag(Vary i):SV_Target{
    float3 d=normalize(i.dir);float angle=radians(-_Rotation);
    float2 r=mul(float2x2(cos(angle),-sin(angle),sin(angle),cos(angle)),d.xz);
    // One photographic sky for the whole enclosure. The older western plate contributes
    // just the mountain silhouette, behind the conifers of the surrounding panorama.
    half3 forest=DecodeHDR(texCUBE(_Tex,normalize(float3(r.x,d.y*2.35+.033,r.y))),_Tex_HDR);
    float3 uv=LakeProjection(d);
    static const float crest[41]={152,148,151,147,146,140,137,130,132,126,122,116,109,102,92,81,69,57,44,31,29,
        31,48,62,72,81,92,101,108,112,120,122,126,118,118,119,111,113,114,106,94};
    float sampleAt=saturate(uv.x)*40;
    int k=min((int)sampleAt,39);
    float rim=1-(lerp(crest[k],crest[k+1],sampleAt-k)+1.6)/372.0;
    float belowRidge=1-smoothstep(rim-.003,rim+.001,uv.y);
    half3 historic=tex2D(_Vista,uv.xy).rgb;
    half luma=dot(historic,half3(.2126,.7152,.0722));
    half3 mountain=lerp(luma.xxx,historic,.78)*half3(1.02,.99,.92)*1.15;
    // Blue sky is replaced; existing foliage, branches and rocky silhouettes stay in front.
    half blue=forest.b/max(.01h,max(forest.r,forest.g));
    float opening=smoothstep(1.025,1.23,blue);
    float shoulder=1-smoothstep(.30,.49,abs(uv.x-.5));
    float opacity=belowRidge*opening*uv.z*shoulder;
    half3 sky=lerp(forest,mountain,opacity)*_Tint.rgb*unity_ColorSpaceDouble.rgb*_Exposure;
    return half4(sky,1);
   }
   ENDCG
  }
 }
}