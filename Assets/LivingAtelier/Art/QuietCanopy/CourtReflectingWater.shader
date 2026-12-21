Shader "Atelier/Court reflecting water"
{
    Properties { _CourtMirror("Reflected court",2D)="black"{} }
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
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_CourtMirror);SAMPLER(sampler_CourtMirror);
            float4x4 _MirrorVP;float _MirrorReady;
            struct In {float3 p:POSITION;};
            struct Out {float4 p:SV_POSITION;float3 world:TEXCOORD0;float4 mirror:TEXCOORD1;};
            Out Vert(In v){Out o;o.world=TransformObjectToWorld(v.p);o.p=TransformWorldToHClip(o.world);o.mirror=mul(_MirrorVP,float4(o.world,1));return o;}
            half4 Frag(Out i):SV_Target
            {
                float3 view=normalize(GetCameraPositionWS()-i.world);
                float2 p=i.world.xz;float t=_Time.y*.65;
                float2 wrinkle=float2(sin(2.9*p.y+.65*p.x+t)+.43*sin(5.1*p.x-.9*t),
                    sin(3.7*p.x-1.4*p.y+t)+.42*sin(4.8*p.y+t))*.00085;
                float2 uv=i.mirror.xy/max(abs(i.mirror.w),.0001)*.5+.5;
                #if UNITY_UV_STARTS_AT_TOP
                    uv.y=1-uv.y;
                #endif
                half3 reflected=SAMPLE_TEXTURE2D(_CourtMirror,sampler_CourtMirror,saturate(uv+wrinkle)).rgb;
                half fresnel=.24+.72*pow(1-saturate(view.y),3);
                half3 bottom=half3(.028,.062,.057)*(.48+.52*saturate(GetMainLight().color.g));
                half3 fallback=SampleSH(half3(0,1,0))*.72;
                return half4(lerp(bottom,lerp(fallback,reflected,_MirrorReady),fresnel),1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}
