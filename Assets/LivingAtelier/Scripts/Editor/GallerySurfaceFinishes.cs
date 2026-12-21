using UnityEditor;
using UnityEngine;

namespace Atelier.Authoring
{
    public static partial class ArchitectureRefinement
    {
        static Material SurfaceScan(string name,string scan,Color tint,float uvScale,float bump,float polish)
        {
            string folder=AssetRoot+"ArchitecturalFinishes/"+scan;
            Texture2D Map(string suffix,TextureImporterType type,bool srgb)
            {
                string file=folder+suffix;
                var importer=(TextureImporter)AssetImporter.GetAtPath(file);
                if(importer.textureType!=type || importer.sRGBTexture!=srgb || importer.anisoLevel!=8)
                {
                    importer.textureType=type;importer.sRGBTexture=srgb;importer.anisoLevel=8;
                    importer.SaveAndReimport();
                }
                return AssetDatabase.LoadAssetAtPath<Texture2D>(file);
            }
            var material=Finish(name,"Stone",tint,polish);
            material.SetTexture("_BaseMap",Map(" color.jpg",TextureImporterType.Default,true));
            material.SetTexture("_BumpMap",Map(" normal.jpg",TextureImporterType.NormalMap,false));
            material.SetTexture("_MetallicGlossMap",Map(" finish.png",TextureImporterType.Default,false));
            material.SetTextureScale("_BaseMap",Vector2.one*uvScale);
            material.SetTexture("_OcclusionMap",null);material.DisableKeyword("_OCCLUSIONMAP");
            material.SetFloat("_Metallic",0);material.SetFloat("_BumpScale",bump);
            material.SetFloat("_SmoothnessTextureChannel",0);
            material.EnableKeyword("_NORMALMAP");material.EnableKeyword("_METALLICSPECGLOSSMAP");
            EditorUtility.SetDirty(material);
            return material;
        }
    }
}
