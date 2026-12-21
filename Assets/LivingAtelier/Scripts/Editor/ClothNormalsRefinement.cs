using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Atelier.Authoring
{
    /// <summary>Only the sofa's isolated upholstery meshes receive smooth shading; source geometry is immutable.</summary>
    public static class ClothNormalsRefinement
    {
        public const string ModelPath="Assets/LivingAtelier/Art/Models/F07.fbx";
        const string AuditPath="Verification/V3/ClothNormals/F07-audit.json";
        const float PositionStep=.000001f,MinDot=.5f;
        static readonly HashSet<string> Cloth=new HashSet<string>{"Linen","CottonRust","Felt"};

        [Serializable] public sealed class MeshAudit
        {
            public string name,material,beforeGeometry,afterGeometry,beforeShading,afterShading;
            public bool cloth,geometryPreserved,protectedShadingPreserved,normalsValid,tangentsValid;
            public int vertices,triangles,changedNormals,positionGroups;
            public float maxNormalAngle,maxTangentDot;
        }
        [Serializable] public sealed class AuditReport
        {
            public string version="sofa-cloth-normals-v1",source,sourceSha256,error;
            public float smoothingAngle=60,positionTolerance=PositionStep;
            public bool passed,sourceBytesPreserved,collidersPreserved,materialsPreserved,repeatGeometryEqual,repeatShadingEqual;
            public int refinedMeshes,protectedMeshes;
            public List<MeshAudit> meshes=new List<MeshAudit>();
        }
        sealed class Contribution {public Vector3 normal;public float angle;}
        struct PositionKey : IEquatable<PositionKey>
        {
            readonly long x,y,z;
            public PositionKey(Vector3 p){x=(long)Math.Round(p.x/PositionStep);y=(long)Math.Round(p.y/PositionStep);z=(long)Math.Round(p.z/PositionStep);}
            public bool Equals(PositionKey other)=>x==other.x&&y==other.y&&z==other.z;
            public override bool Equals(object obj)=>obj is PositionKey key&&Equals(key);
            public override int GetHashCode(){unchecked{return ((x.GetHashCode()*397)^y.GetHashCode())*397^z.GetHashCode();}}
        }

        [MenuItem("Atelier/V3/Refine sofa cloth normals")]
        public static void Apply()
        {
            string sourceHash=FileHash(ModelPath);
            AssetDatabase.ImportAsset(ModelPath,ImportAssetOptions.ForceUpdate|ImportAssetOptions.ForceSynchronousImport);
            var first=Read();if(!first.passed)throw new InvalidDataException("Cloth normal refinement failed: "+first.error);
            string geometry=ModelHash(false),shading=ModelHash(true);
            // Both passes start from the original FBX. Repeating Apply never averages an already-smoothed result.
            AssetDatabase.ImportAsset(ModelPath,ImportAssetOptions.ForceUpdate|ImportAssetOptions.ForceSynchronousImport);
            var report=Read();report.sourceBytesPreserved=sourceHash==FileHash(ModelPath);
            report.repeatGeometryEqual=geometry==ModelHash(false);report.repeatShadingEqual=shading==ModelHash(true);
            report.passed&=report.sourceBytesPreserved&&report.repeatGeometryEqual&&report.repeatShadingEqual;
            Write(report);
            if(!report.passed)throw new InvalidDataException("Cloth normal invariants failed; see "+AuditPath);
            Debug.Log("ATELIER_CLOTH_NORMALS: "+report.refinedMeshes+" isolated upholstery meshes; geometry and repeat-import hashes verified.");
        }
        static AuditReport Read()=>JsonUtility.FromJson<AuditReport>(File.ReadAllText(AuditPath));
        static void Write(AuditReport report){Directory.CreateDirectory(Path.GetDirectoryName(AuditPath));File.WriteAllText(AuditPath,JsonUtility.ToJson(report,true));}
        static bool IsCloth(MeshRenderer renderer,Mesh mesh)=>renderer&&mesh&&mesh.subMeshCount==1&&
            renderer.sharedMaterials.Length==1&&renderer.sharedMaterial&&Cloth.Contains(renderer.sharedMaterial.name);

        internal static void Process(GameObject root)
        {
            var report=new AuditReport{source=ModelPath,sourceSha256=FileHash(ModelPath)};
            var filters=root.GetComponentsInChildren<MeshFilter>(true).Where(f=>f.sharedMesh).ToArray();
            var saved=new Dictionary<Mesh,(Vector3[] normals,Vector4[] tangents)>();
            string collision=ColliderHash(root),materials=MaterialHash(root);
            try
            {
                foreach(var group in filters.GroupBy(f=>f.sharedMesh))
                {
                    var mesh=group.Key;var filter=group.First();var renderer=filter.GetComponent<MeshRenderer>();
                    bool eligible=group.All(f=>IsCloth(f.GetComponent<MeshRenderer>(),mesh));
                    var row=new MeshAudit{name=filter.name,material=renderer?string.Join(" / ",renderer.sharedMaterials.Select(m=>m?m.name:"null")):"none",
                        cloth=eligible,vertices=mesh.vertexCount,triangles=mesh.triangles.Length/3,beforeGeometry=GeometryHash(mesh),beforeShading=ShadingHash(mesh)};
                    report.meshes.Add(row);
                    if(eligible)
                    {
                        saved.Add(mesh,(mesh.normals,mesh.tangents));
                        Smooth(mesh,row);mesh.RecalculateTangents();Validate(mesh,row);
                        if(!row.normalsValid||!row.tangentsValid)throw new InvalidDataException("Invalid cloth tangent basis: "+row.name);
                        report.refinedMeshes++;
                    }
                    else report.protectedMeshes++;
                    row.afterGeometry=GeometryHash(mesh);row.afterShading=ShadingHash(mesh);
                    row.geometryPreserved=row.beforeGeometry==row.afterGeometry;
                    row.protectedShadingPreserved=eligible||row.beforeShading==row.afterShading;
                    if(!row.geometryPreserved||!row.protectedShadingPreserved)throw new InvalidDataException("Protected mesh data changed: "+row.name);
                }
                report.collidersPreserved=collision==ColliderHash(root);report.materialsPreserved=materials==MaterialHash(root);report.sourceBytesPreserved=report.sourceSha256==FileHash(ModelPath);
                report.passed=report.refinedMeshes==6&&report.meshes.Where(m=>m.cloth).All(m=>m.changedNormals>0)&&report.collidersPreserved&&report.materialsPreserved&&report.sourceBytesPreserved;
                if(!report.passed)throw new InvalidDataException("Expected exactly six isolated sofa cushions/arms and unchanged source/colliders.");
            }
            catch(Exception error)
            {
                foreach(var pair in saved){pair.Key.normals=pair.Value.normals;pair.Key.tangents=pair.Value.tangents;}
                report.passed=false;report.error=error.ToString();Debug.LogError("ATELIER_CLOTH_NORMALS: preserved original shading after audit failure: "+error.Message);
            }
            Write(report);
        }

        static void Smooth(Mesh mesh,MeshAudit audit)
        {
            var vertices=mesh.vertices;var original=mesh.normals;var uv=mesh.uv;var indices=mesh.GetTriangles(0);
            if(original.Length!=vertices.Length||uv.Length!=vertices.Length)throw new InvalidDataException("Cloth mesh lacks source normals or UV0.");
            var positions=new Dictionary<PositionKey,List<Contribution>>();
            for(int i=0;i<indices.Length;i+=3)
            {
                int a=indices[i],b=indices[i+1],c=indices[i+2];Vector3 cross=Vector3.Cross(vertices[b]-vertices[a],vertices[c]-vertices[a]);
                if(cross.sqrMagnitude<1e-20f)continue;Vector3 normal=cross.normalized;
                Add(a,b,c,normal);Add(b,c,a,normal);Add(c,a,b,normal);
            }
            void Add(int at,int next,int last,Vector3 normal)
            {
                var key=new PositionKey(vertices[at]);if(!positions.TryGetValue(key,out var list))positions.Add(key,list=new List<Contribution>());
                float angle=Vector3.Angle(vertices[next]-vertices[at],vertices[last]-vertices[at])*Mathf.Deg2Rad;
                list.Add(new Contribution{normal=normal,angle=angle});
            }
            var result=new Vector3[vertices.Length];audit.positionGroups=positions.Count;
            for(int i=0;i<result.Length;i++)
            {
                Vector3 anchor=original[i].normalized,sum=Vector3.zero;
                if(positions.TryGetValue(new PositionKey(vertices[i]),out var faces))
                    foreach(var face in faces)if(Vector3.Dot(anchor,face.normal)>=MinDot-1e-6f)sum+=face.normal*face.angle;
                result[i]=sum.sqrMagnitude>1e-14f?sum.normalized:anchor;
                float angle=Vector3.Angle(anchor,result[i]);audit.maxNormalAngle=Mathf.Max(audit.maxNormalAngle,angle);
                if(angle>.05f)audit.changedNormals++;
            }
            mesh.normals=result;
        }
        static bool Finite(float value)=>!float.IsNaN(value)&&!float.IsInfinity(value);
        static void Validate(Mesh mesh,MeshAudit audit)
        {
            var normals=mesh.normals;var tangents=mesh.tangents;
            audit.normalsValid=normals.Length==mesh.vertexCount;audit.tangentsValid=tangents.Length==mesh.vertexCount;
            for(int i=0;i<normals.Length;i++)
            {
                var n=normals[i];audit.normalsValid&=Finite(n.x)&&Finite(n.y)&&Finite(n.z)&&Mathf.Abs(n.magnitude-1)<.002f;
                if(i>=tangents.Length)continue;var t=tangents[i];var direction=new Vector3(t.x,t.y,t.z);
                float dot=Mathf.Abs(Vector3.Dot(n,direction));audit.maxTangentDot=Mathf.Max(audit.maxTangentDot,dot);
                audit.tangentsValid&=Finite(t.x)&&Finite(t.y)&&Finite(t.z)&&Finite(t.w)&&Mathf.Abs(direction.magnitude-1)<.002f&&Mathf.Abs(Mathf.Abs(t.w)-1)<.002f&&dot<.002f;
            }
        }
        static string Hash(Action<BinaryWriter> write)
        {
            using(var memory=new MemoryStream())using(var writer=new BinaryWriter(memory))using(var sha=SHA256.Create())
            {write(writer);writer.Flush();return BitConverter.ToString(sha.ComputeHash(memory.ToArray())).Replace("-","");}
        }
        static void V(BinaryWriter writer,Vector3 v){writer.Write(v.x);writer.Write(v.y);writer.Write(v.z);}
        static void V(BinaryWriter writer,Vector4 v){writer.Write(v.x);writer.Write(v.y);writer.Write(v.z);writer.Write(v.w);}
        static string GeometryHash(Mesh mesh)=>Hash(w=>{
            w.Write(mesh.vertexCount);foreach(var v in mesh.vertices)V(w,v);V(w,mesh.bounds.center);V(w,mesh.bounds.size);
            w.Write(mesh.subMeshCount);for(int s=0;s<mesh.subMeshCount;s++){w.Write((int)mesh.GetTopology(s));var indices=mesh.GetIndices(s);w.Write(indices.Length);foreach(int i in indices)w.Write(i);}
            for(int channel=0;channel<8;channel++){var values=new List<Vector4>();mesh.GetUVs(channel,values);w.Write(values.Count);
                var attribute=(UnityEngine.Rendering.VertexAttribute)((int)UnityEngine.Rendering.VertexAttribute.TexCoord0+channel);
                w.Write(mesh.HasVertexAttribute(attribute)?mesh.GetVertexAttributeDimension(attribute):0);foreach(var v in values)V(w,v);}
            foreach(var c in mesh.colors32){w.Write(c.r);w.Write(c.g);w.Write(c.b);w.Write(c.a);}
        });
        static string ShadingHash(Mesh mesh)=>Hash(w=>{foreach(var v in mesh.normals)V(w,v);foreach(var v in mesh.tangents)V(w,v);});
        static string ColliderHash(GameObject root)=>Hash(w=>{
            foreach(var c in root.GetComponentsInChildren<Collider>(true)){w.Write(c.GetInstanceID());w.Write(EditorJsonUtility.ToJson(c));}
        });
        static string MaterialHash(GameObject root)=>Hash(w=>{
            foreach(var r in root.GetComponentsInChildren<Renderer>(true)){w.Write(r.GetInstanceID());foreach(var material in r.sharedMaterials)w.Write(material?material.GetInstanceID():0);}
        });
        static string ModelHash(bool shading)
        {
            var root=AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
            return Hash(w=>{foreach(var f in root.GetComponentsInChildren<MeshFilter>(true).OrderBy(f=>f.name))
            {w.Write(f.name);w.Write(shading?ShadingHash(f.sharedMesh):GeometryHash(f.sharedMesh));}});
        }
        static string FileHash(string path){using(var sha=SHA256.Create())using(var stream=File.OpenRead(path))return BitConverter.ToString(sha.ComputeHash(stream)).Replace("-","");}
    }

    public sealed class SofaClothNormalImporter : AssetPostprocessor
    {
        public override uint GetVersion()=>1;
        public override int GetPostprocessOrder()=>1000;
        void OnPostprocessModel(GameObject root){if(assetPath==ClothNormalsRefinement.ModelPath)ClothNormalsRefinement.Process(root);}
    }
    public sealed class SofaClothNormalBuildStep : IPreprocessBuildWithReport
    {
        public int callbackOrder=>-95;
        public void OnPreprocessBuild(BuildReport report)
        {
            string path=report.summary.outputPath.Replace('\\','/');
            if(path.Contains("/Windows_Residence/")||path.Contains("/Windows_V3/"))ClothNormalsRefinement.Apply();
        }
    }
}
