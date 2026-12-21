using UnityEditor;
using UnityEngine;

namespace Atelier.Authoring
{
    // Remove the studio matte before mip generation. Premultiplication in linear light keeps
    // distant leaves and blossom edges from acquiring the white colour of the original plate.
    public sealed class WoodlandAtlasImport : AssetPostprocessor
    {
        bool Woodland=>assetPath=="Assets/LivingAtelier/Art/QuietCanopy/Spring woodland.png";
        public override uint GetVersion()=>2;
        void OnPreprocessTexture()
        {
            if(!Woodland)return;
            var t=(TextureImporter)assetImporter;t.alphaSource=TextureImporterAlphaSource.FromInput;
            t.alphaIsTransparency=false;t.sRGBTexture=true;t.mipmapEnabled=true;t.npotScale=TextureImporterNPOTScale.None;
            t.wrapMode=TextureWrapMode.Clamp;t.textureCompression=TextureImporterCompression.Uncompressed;
        }
        void OnPostprocessTexture(Texture2D texture)
        {
            if(!Woodland)return;
            var pixels=texture.GetPixels32();
            for(int i=0;i<pixels.Length;i++)
            {
                var c=pixels[i];
                float alpha=Mathf.Clamp01((248-Mathf.Min(c.r,Mathf.Min(c.g,c.b)))/69f);
                if(alpha<.002f){pixels[i]=new Color32(0,0,0,0);continue;}
                float Channel(byte s){
                    float linear=Mathf.GammaToLinearSpace(Mathf.Clamp01((s/255f-(1-alpha)*.977f)/alpha));
                    return Mathf.LinearToGammaSpace(linear*alpha);
                }
                pixels[i]=new Color(Channel(c.r),Channel(c.g),Channel(c.b),alpha);
            }
            texture.SetPixels32(pixels);texture.Apply(true,false);
        }
    }
}