Shader "Atelier/Airborne Gold Dust"
{
    Properties { _Front ("Revealed metres", Float) = 100 _Tail ("Trailing metres", Float) = 0 _Moment ("Animation time", Float) = 0 _Flying ("In flight", Float) = 0 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+5" "RenderType"="Transparent" }
        Pass
        {
            Cull Off ZWrite Off ZTest LEqual
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float _Front, _Tail, _Moment, _Flying;
            CBUFFER_END
            struct Attributes
            {
                float3 positionOS : POSITION;
                float3 drift : NORMAL;
                float2 uv : TEXCOORD0;
                float4 grain : TEXCOORD1; // along the walk, phase, semi-width, grain family
                float4 color : COLOR;
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
                half4 shape : TEXCOORD1;
            };
            Varyings vert(Attributes v)
            {
                Varyings o;
                float s=v.grain.x, phase=v.grain.y, family=v.grain.w;
                float wave=_Moment*1.12+phase;
                float3 world=TransformObjectToWorld(v.positionOS);
                float slide=frac(_Moment*(.20+.12*family)+phase*.15915);
                float life=smoothstep(0,.15,slide)*(1-smoothstep(.81,1,slide));
                world+=v.drift*((slide-.5)*.40);
                world.x+=.021*sin(wave+s*.81);
                world.z+=.018*cos(wave*.77+s*.5);
                world.y+=.033*sin(wave*.88+s*.58);
                float delta=_Front-s;
                float sweep=saturate(1-abs(delta-.28)/1.38)*_Flying;
                // The wave of disturbed powder trails the wings. Older grains slowly drift apart.
                world.y+=sweep*.065*sin(phase+delta*3);
                float3 view=TransformWorldToView(world);
                float scale=max(v.grain.z,min(.053,-view.z*(family>.78?.0020:.00135)));
                float sparkle=.52+.48*sin(wave*1.6+sin(s*.9));
                float glint=pow(saturate(.5+.5*cos(_Moment*(3.8+family)+phase*1.73)),9);
                scale*=1+sweep*.40+(family>.78?.52*glint:0);
                scale=min(scale,-view.z*(family>.78?.014:.008));
                view.xy+=v.uv*scale;
                o.positionCS=mul(UNITY_MATRIX_P,float4(view,1));
                o.uv=v.uv;
                float reveal=smoothstep(-.11,.36,delta);
                float tail=smoothstep(-.42,.30,s-_Tail);
                o.color=half4(v.color.rgb,v.color.a*tail*reveal*life*(.76+.24*sparkle));
                o.shape=half4(family,sweep,glint,phase);
                return o;
            }
            half4 frag(Varyings i):SV_Target
            {
                float2 q=i.uv;
                float r=length(q);
                float angle=.21+.79*sin(i.shape.w);
                float2 facet=abs(float2(q.x*cos(angle)-q.y*sin(angle),q.x*sin(angle)+q.y*cos(angle)));
                half flake=length(facet*float2(1.14+.45*cos(i.shape.w),1.02));
                half body=exp2(-5.3*flake*flake)*saturate((1-flake)*5);
                half core=exp2(-17*flake*flake);
                half halo=exp2(-4.3*r*r)*saturate(1-r);
                half pulse=i.shape.z,star=0;
                if(i.shape.x>.78)
                {
                    // Each bright flake has a small body; the four longer rays are seen
                    // only when that particular facet catches the light.
                    body*=.73;
                    star=(exp2(-facet.x*25-facet.y*1.2)+exp2(-facet.y*29-facet.x*2.0))
                        *saturate(1-r)*pulse;
                }
                half3 gold=lerp(half3(.56,.105,.001),i.color.rgb,smoothstep(.12,.77,body));
                half3 light=lerp(gold,half3(1.55,.78,.045),core*.66);
                light+=half3(3.75,2.7,1.24)*star+half3(.61,.30,.02)*core*i.shape.y;
                half coverage=saturate(1.12*body+.31*halo+1.95*star);
                return half4(light,i.color.a*coverage);
            }
            ENDHLSL
        }
    }
}
