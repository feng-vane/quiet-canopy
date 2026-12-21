using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Atelier.Authoring
{
    public static partial class ArchitectureRefinement
    {
        static Mesh TurnedTerracotta()
        {
            // Radius and height in the local (Z up) axes of the original Blender vessel.
            // The soil plane is at 0.52 m; the foot and widest rim retain the existing footprint.
            var section=new[]{
                new Vector2(.001f,.017f),new Vector2(.178f,.017f),new Vector2(.188f,.003f),new Vector2(.194f,0),
                new Vector2(.222f,0),new Vector2(.227f,.005f),new Vector2(.228f,.023f),new Vector2(.223f,.029f),
                new Vector2(.226f,.033f),new Vector2(.239f,.042f),new Vector2(.245f,.061f),new Vector2(.268f,.169f),
                new Vector2(.290f,.30f),new Vector2(.309f,.440f),new Vector2(.316f,.491f),
                new Vector2(.315f,.499f),new Vector2(.319f,.505f),new Vector2(.334f,.509f),
                new Vector2(.339f,.516f),new Vector2(.342f,.545f),new Vector2(.345f,.562f),new Vector2(.344f,.572f),
                new Vector2(.339f,.579f),new Vector2(.326f,.580f),new Vector2(.319f,.576f),
                new Vector2(.315f,.568f),new Vector2(.309f,.543f),new Vector2(.295f,.517f),new Vector2(.283f,.440f),
                new Vector2(.219f,.075f),new Vector2(.208f,.052f),new Vector2(.001f,.052f)};
            const int sides=96;
            var verts=new List<Vector3>();var norms=new List<Vector3>();var uv=new List<Vector2>();
            var triangles=new[]{new List<int>(),new List<int>()};
            for(int j=0;j<section.Length;j++){
                var d=(section[Mathf.Min(j+1,section.Length-1)]-section[Mathf.Max(j-1,0)]).normalized;
                for(int k=0;k<=sides;k++){
                    float a=k*2*Mathf.PI/sides,cs=Mathf.Cos(a),sn=Mathf.Sin(a);
                    float wobble=.0008f*(Mathf.Sin(a*3+section[j].y*3)+.37f*Mathf.Cos(a*7))*
                        Mathf.SmoothStep(0,1,section[j].y/.09f);
                    float radius=section[j].x+wobble;
                    verts.Add(new Vector3(radius*cs,radius*sn,section[j].y));
                    norms.Add(new Vector3(d.y*cs,d.y*sn,-d.x));
                    uv.Add(new Vector2(3f*k/sides,section[j].y*2.35f));
                    if(k==sides||j==section.Length-1)continue;
                    int a0=j*(sides+1)+k,b0=a0+sides+1;
                    var idx=triangles[j<8?1:0];idx.AddRange(new[]{a0,a0+1,b0+1,a0,b0+1,b0});
                }
            }
            var mesh=new Mesh{name="Wheel thrown terracotta"};mesh.SetVertices(verts);mesh.SetNormals(norms);
            mesh.SetUVs(0,uv);mesh.subMeshCount=2;
            for(int i=0;i<2;i++)mesh.SetTriangles(triangles[i],i);
            mesh.RecalculateTangents();mesh.RecalculateBounds();
            string path=AssetRoot+"Wheel thrown terracotta.asset";var saved=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if(!saved){AssetDatabase.CreateAsset(mesh,path);return mesh;}
            EditorUtility.CopySerialized(mesh,saved);Object.DestroyImmediate(mesh);return saved;
        }

        public static void RefinePlanters()
        {
            var vessel=TurnedTerracotta();
            Material Clay(string name)=>SurfaceScan(name,name,Color.white,1f,.85f,1f);
            var terracotta=Clay("Thrown sienna");var foot=Clay("Stoneware biscuit");var glazed=Clay("Ash celadon");
            bool Bind(MeshFilter f){
                if(f.name.Contains("_earth"))return false;
                var renderer=f.GetComponent<MeshRenderer>();if(!renderer)return false;
                if(f.name=="Wheel-thrown vessel"){
                    f.sharedMesh=vessel;renderer.sharedMaterials=new[]{terracotta,foot};return true;
                }
                if(f.name.StartsWith("End vessel")||f.name.StartsWith("Inset vessel")||
                    f.name.StartsWith("Suspended growing cup")||f.name.StartsWith("Integrated planter")){
                    renderer.sharedMaterial=glazed;return true;
                }
                return false;
            }
            foreach(string id in new[]{"F03","F04","F06","H01","H02"}){
                string path="Assets/LivingAtelier/Prefabs/"+id+".prefab";
                var prefab=PrefabUtility.LoadPrefabContents(path);
                try{
                    foreach(var f in prefab.GetComponentsInChildren<MeshFilter>(true))Bind(f);
                    PrefabUtility.SaveAsPrefabAsset(prefab,path);
                } finally {PrefabUtility.UnloadPrefabContents(prefab);}
            }
            var app=Object.FindObjectOfType<Atelier.V2.SpatialAtelier>();
            var greenware=new HashSet<string>{"P03","P07","P08","P11"};
            foreach(var d in app.catalogItems){
                if(d.botany==null||!d.IsPlant)continue;
                d.botany.planterGlaze=greenware.Contains(d.id)?glazed:null;EditorUtility.SetDirty(d);
            }
            foreach(var obj in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
                foreach(var f in obj.GetComponentsInChildren<MeshFilter>(true))if(Bind(f)){
                    var plot=f.GetComponentInParent<Atelier.V2.NurseryPlot>();
                    if(plot&&plot.definition&&f.name=="Wheel-thrown vessel")Atelier.BotanicalCycle.FinishPot(f.gameObject,plot.definition);
                    EditorUtility.SetDirty(f);EditorUtility.SetDirty(f.GetComponent<MeshRenderer>());
                }
        }
    }
}
