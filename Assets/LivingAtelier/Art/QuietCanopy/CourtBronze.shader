Shader "Atelier/Cast garden bronze"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            struct In{float3 p:POSITION;float3 n:NORMAL;};
            struct Out{float4 clip:SV_POSITION;float3 world:TEXCOORD0;half3 normal:TEXCOORD1;float3 local:TEXCOORD2;};
            Out Vert(In i){Out o;o.local=i.p;o.world=TransformObjectToWorld(i.p);o.clip=TransformWorldToHClip(o.world);o.normal=TransformObjectToWorldNormal(i.n);return o;}
            float Hash(float3 p){p=frac(p*.1031);p+=dot(p,p.yzx+33.33);return frac((p.x+p.y)*p.z);}
            float Grain(float3 p){
                float3 i=floor(p),f=frac(p);f=f*f*(3-2*f);
                return lerp(lerp(lerp(Hash(i),Hash(i+float3(1,0,0)),f.x),lerp(Hash(i+float3(0,1,0)),Hash(i+float3(1,1,0)),f.x),f.y),
                    lerp(lerp(Hash(i+float3(0,0,1)),Hash(i+float3(1,0,1)),f.x),lerp(Hash(i+float3(0,1,1)),Hash(i+1),f.x),f.y),f.z);
            }
            half4 Frag(Out i):SV_Target{
                float3 p=i.local;
                half patina=smoothstep(.32,.76,.60*Grain(p*2.8)+.28*Grain(p*11.7)+.12*Grain(p*36));
                half grain=Grain(p*94);
                SurfaceData material=(SurfaceData)0;
                material.albedo=lerp(half3(.185,.105,.046),half3(.063,.080,.056),patina)*(.94+.12*grain);
                material.smoothness=lerp(.59,.37,patina)+.04*(grain-.5);
                material.metallic=lerp(.84,.59,patina);material.occlusion=1;material.alpha=1;material.normalTS=half3(0,0,1);
                InputData light=(InputData)0;light.positionWS=i.world;light.normalWS=normalize(i.normal);
                light.viewDirectionWS=GetWorldSpaceNormalizeViewDir(i.world);light.shadowCoord=TransformWorldToShadowCoord(i.world);
                light.bakedGI=SampleSH(light.normalWS);light.normalizedScreenSpaceUV=GetNormalizedScreenSpaceUV(i.clip);
                light.vertexLighting=VertexLighting(i.world,light.normalWS);light.shadowMask=half4(1,1,1,1);
                return UniversalFragmentPBR(light,material);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}
