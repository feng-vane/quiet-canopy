Shader "Atelier/Park lawn"
{
    Properties
    {
        _CutTurf ("Mown grass, 1.4 metres",2D)="gray"{}
        _Gravel ("Local gravel",2D)="gray"{}
        _Meadow ("Lawn detail",2D)="gray"{}
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_Gravel); SAMPLER(sampler_Gravel);
            TEXTURE2D(_CutTurf); SAMPLER(sampler_CutTurf);
            TEXTURE2D(_Meadow); SAMPLER(sampler_Meadow);
            struct Vertex { float3 p:POSITION; half4 color:COLOR; };
            struct Varyings { float4 p:SV_POSITION; float3 world:TEXCOORD0; half2 cover:TEXCOORD1; };
            Varyings Vert(Vertex v)
            {
                Varyings o; o.world=TransformObjectToWorld(v.p);o.p=TransformWorldToHClip(o.world);
                o.cover=v.color.rb;return o;
            }
            half4 Frag(Varyings i):SV_Target
            {
                half detail=Luminance(SAMPLE_TEXTURE2D(_Meadow,sampler_Meadow,i.world.xz*.29).rgb);
                Light sun=GetMainLight(TransformWorldToShadowCoord(i.world));
                half3 gravel=SAMPLE_TEXTURE2D(_Gravel,sampler_Gravel,i.world.xz*.51).rgb;
                gravel*=SampleSH(half3(0,1,0))+sun.color*saturate(sun.direction.y)*sun.shadowAttenuation;
                float2 p=i.world.xz;
                half broad=Luminance(SAMPLE_TEXTURE2D(_Meadow,sampler_Meadow,p*.073+float2(.41,.28)).rgb);
                half3 blades=lerp(half3(.080,.123,.036),half3(.207,.264,.077),saturate((detail*.68+broad*.32)*4.4));
                half3 light=SampleSH(half3(0,1,0))+sun.color*saturate(sun.direction.y)*sun.shadowAttenuation;
                half3 cut=SAMPLE_TEXTURE2D(_CutTurf,sampler_CutTurf,p/1.4).rgb;
                half lum=Luminance(cut);
                half3 grass=lerp(cut*half3(.95,1.04,.84),blades,.24)*light*(.94+.16*saturate(lum*4));
                half loam=saturate(i.cover.y*(.67+broad));
                half3 bed=lerp(grass,gravel*half3(.41,.40,.32),loam);
                return half4(lerp(gravel,bed,i.cover.x),1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}
