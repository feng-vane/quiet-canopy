using System.IO;
using System.Linq;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Atelier.Authoring
{
    public static class V2Survey
    {
        // A cell counts only if a standing visitor capsule fits. Flood fill excludes isolated corners.
        public static float Walkable(Rect plan, Vector2 entry)
        {
            const float step=.1f;
            int nx=Mathf.FloorToInt(plan.width/step), nz=Mathf.FloorToInt(plan.height/step);
            var open=new bool[nx,nz];var queue=new System.Collections.Generic.Queue<Vector2Int>();
            for(int x=0;x<nx;x++)for(int z=0;z<nz;z++)
            {
                var p=new Vector3(plan.xMin+(x+.5f)*step,0,plan.yMin+(z+.5f)*step);
                open[x,z]=!Physics.CheckCapsule(p+Vector3.up*.27f,p+Vector3.up*1.47f,.245f,~0,QueryTriggerInteraction.Ignore);
            }
            int sx=Mathf.Clamp((int)((entry.x-plan.xMin)/step),0,nx-1),sz=Mathf.Clamp((int)((entry.y-plan.yMin)/step),0,nz-1);
            if(!open[sx,sz])throw new System.Exception("Area survey starts inside an obstacle");
            open[sx,sz]=false;queue.Enqueue(new Vector2Int(sx,sz));int count=0;
            var dirs=new[]{Vector2Int.up,Vector2Int.right,Vector2Int.down,Vector2Int.left};
            while(queue.Count>0){var p=queue.Dequeue();count++;foreach(var d in dirs){var n=p+d;if(n.x<0||n.y<0||n.x>=nx||n.y>=nz||!open[n.x,n.y])continue;open[n.x,n.y]=false;queue.Enqueue(n);}}
            return count*step*step;
        }
        public static void Original()
        {
            EditorSceneManager.OpenScene(AtelierAuthoring.Main);
            var floor=GameObject.Find("Continuous limestone slab").GetComponent<Collider>().bounds;
            var visitor=Object.FindObjectOfType<CharacterController>();if(visitor)visitor.enabled=false;
            Physics.SyncTransforms();
            var plan=new Rect(floor.min.x,floor.min.z,floor.size.x,floor.size.z);
            float net=Walkable(plan,new Vector2(0,-5.8f));
            Directory.CreateDirectory("docs/V2/evidence");
            var msg=$"原场景 {AtelierAuthoring.Main}\n连续地板碰撞体 {floor.size.x:F2} × {floor.size.z:F2} m，平面毛面积 {plan.width*plan.height:F2} m²。\n0.10 m 格网、0.245 m 半径站立胶囊，从入口四邻连通的实测可用面积 {net:F2} m²。";
            File.WriteAllText("docs/V2/evidence/原馆测量.txt",msg);Debug.Log(msg);
        }
    }
}
