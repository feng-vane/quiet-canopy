Shader "Atelier/Laminated roof glass"
{
    Properties { _Tint("Interlayer tint",Color) = (.76,.87,.84,1) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent-10" }
        Pass
        {
            Name "Laminated glass"
            Tags { "LightMode"="UniversalForward" }
            Cull Back ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            struct Input { float4 vertex : POSITION; float3 normal : NORMAL; float2 pane : TEXCOORD0; };
            struct Varyings { float4 clip : SV_POSITION; float3 world : TEXCOORD0; half3 normal : TEXCOORD1; float2 pane : TEXCOORD2; };
            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
            CBUFFER_END
            Varyings Vert(Input i)
            {
                Varyings o; o.world=TransformObjectToWorld(i.vertex.xyz);
                o.clip=TransformWorldToHClip(o.world); o.normal=TransformObjectToWorldNormal(i.normal);
                o.pane=i.pane;return o;
            }
            half4 Frag(Varyings i):SV_Target
            {
                half3 v=GetWorldSpaceNormalizeViewDir(i.world);
                half3 n=normalize(i.normal);
                half grazing=pow(1-saturate(abs(dot(n,v))),4);
                half3 reflected=GlossyEnvironmentReflection(reflect(-v,n),i.world,.13h,1.0h);
                Light sun=GetMainLight();
                half sheen=pow(saturate(dot(reflect(-v,n),sun.direction)),120);
                half3 lit=_Tint.rgb*(.40h+saturate(SampleSH(half3(0,1,0)))*.70h);
                // Ceramic dot frit fades into the clear area of each insulated lite.
                float2 edge=abs(frac(i.pane)-.5);
                float band=smoothstep(.451,.488,max(edge.x,edge.y))*step(.7,abs(n.y));
                float2 cell=i.pane*280;
                float dotShape=1-smoothstep(.23,.42,length(frac(cell)-.5));
                float coverage=lerp(dotShape,.34,saturate(max(fwidth(cell.x),fwidth(cell.y))));
                half frost=band*coverage;
                half3 coat=lerp(lit,reflected,.44h+.48h*grazing)+sun.color*sheen*.42h;
                return half4(lerp(coat,lit*1.34h,frost),saturate(lerp(.037h,.24h,smoothstep(.3h,.72h,abs(n.y)))+.37h*grazing+frost*.55h));
            }
            ENDHLSL
        }
    }
}