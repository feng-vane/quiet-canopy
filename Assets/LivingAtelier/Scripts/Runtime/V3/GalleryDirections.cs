using System;
using System.Collections.Generic;
using UnityEngine;

namespace Atelier.V2
{
    // Connect the current visitor to a reachable viewing position beside the requested exhibit.
    internal sealed class GalleryDirections
    {
        const float Spacing=.46f, Radius=.395f;
        const int Solid=1|(1<<8)|(1<<9);
        readonly SpatialAtelier app;
        readonly Collider[] hits=new Collider[20];
        readonly int[] parents;
        readonly Queue<int> queue=new Queue<int>();
        readonly int width,depth;
        readonly Vector2 origin;
        static readonly Vector2Int[] Neighbours={Vector2Int.right,Vector2Int.up,Vector2Int.left,Vector2Int.down};

        public GalleryDirections(SpatialAtelier app)
        {
            this.app=app;
            var plan=app.plan;
            float west=plan.gallery.xMin,east=plan.freeFloor.xMax,south=plan.gallery.yMin,north=plan.gallery.yMax;
            foreach(var r in plan.rooms){north=Mathf.Max(north,r.floor.yMax);west=Mathf.Min(west,r.floor.xMin);east=Mathf.Max(east,r.floor.xMax);}
            origin=new Vector2(west,south);
            width=Mathf.CeilToInt((east-west)/Spacing)+1;depth=Mathf.CeilToInt((north-south)/Spacing)+1;parents=new int[width*depth];
        }

        Vector3 Position(int k)=>new Vector3(origin.x+(k%width)*Spacing,.035f,origin.y+(k/width)*Spacing);
        bool Clear(Vector3 p)
        {
            if(!Physics.Raycast(p+Vector3.up*.22f,Vector3.down,.45f,1<<SpatialPlan.FloorLayer,QueryTriggerInteraction.Ignore))return false;
            int n=Physics.OverlapCapsuleNonAlloc(p+Vector3.up*(Radius+.12f),p+Vector3.up*1.45f,Radius,hits,Solid,QueryTriggerInteraction.Ignore);
            for(int i=0;i<n;i++)if(hits[i]!=app.visitor)return false;
            return n<hits.Length;
        }

        public Vector3[] Find(Vector3 destination,Vector3? startAt=null)
        {
            var start=startAt??app.visitor.transform.position;
            int sx=Mathf.Clamp(Mathf.RoundToInt((start.x-origin.x)/Spacing),0,width-1), sz=Mathf.Clamp(Mathf.RoundToInt((start.z-origin.y)/Spacing),0,depth-1);
            for(int i=0;i<parents.Length;i++)parents[i]=-2;
            queue.Clear();int first=-1;float nearest=float.PositiveInfinity;
            var startFloor=new Vector3(start.x,.035f,start.z);
            for(int z=Mathf.Max(0,sz-2);z<=Mathf.Min(depth-1,sz+2);z++)
            for(int x=Mathf.Max(0,sx-2);x<=Mathf.Min(width-1,sx+2);x++)
            {
                int cell=z*width+x;var p=Position(cell);float gap=(p-startFloor).sqrMagnitude;
                if(gap<nearest&&Clear(p)&&Visible(startFloor+Vector3.up,p+Vector3.up)){nearest=gap;first=cell;}
            }
            if(first<0)return Array.Empty<Vector3>();
            int best=first;parents[first]=-1;queue.Enqueue(first);
            var aim=destination;destination.y=.035f;float closest=float.PositiveInfinity;
            while(queue.Count>0)
            {
                int k=queue.Dequeue();var p=Position(k);float distance=(p-destination).sqrMagnitude;
                // A wall-mounted exhibit can be centimetres from someone in the opposite room.
                // Only accept a viewing position with a clear approach on the exhibit side.
                if(distance<closest&&distance<16f&&Visible(p+Vector3.up*1.08f,aim))
                {
                    closest=distance;best=k;
                    if(distance<1.15f*1.15f)break;
                }
                foreach(var offset in Neighbours)
                {
                    int x=k%width+offset.x,z=k/width+offset.y;
                    if(x<0||z<0||x>=width||z>=depth)continue;
                    int to=z*width+x;if(parents[to]!=-2)continue;
                    parents[to]=-3;
                    if(!Clear(Position(to)))continue;
                    parents[to]=k;queue.Enqueue(to);
                }
            }
            if(float.IsPositiveInfinity(closest))return Array.Empty<Vector3>();
            if(best==first)return new[]{new Vector3(start.x,.035f,start.z)};
            var points=new List<Vector3>();for(int k=best;k!=-1;k=parents[k])points.Add(Position(k));
            points.Reverse();if((points[0]-startFloor).sqrMagnitude>.0001f)points.Insert(0,startFloor);
            // Preserve verified clearance at turns while removing the grid's staircase on open floor.
            var path=new List<Vector3>{points[0]};
            for(int i=0;i+1<points.Count;)
            {
                int end=Mathf.Min(i+14,points.Count-1);
                while(end>i+1&&!SegmentClear(points[i],points[end]))end--;
                path.Add(points[end]);i=end;
            }
            if(path.Count<3)return path.ToArray();
            var rounded=new List<Vector3>{path[0]};
            for(int i=1;i<path.Count-1;i++)
            {
                var corner=path[i];var incoming=path[i-1]-corner;var outgoing=path[i+1]-corner;
                float cut=Mathf.Min(.52f,Mathf.Min(incoming.magnitude,outgoing.magnitude)*.23f);
                var a=corner+incoming.normalized*cut;var b=corner+outgoing.normalized*cut;
                if(!SegmentClear(a,b)){rounded.Add(corner);continue;}
                rounded.Add(a);
                for(int j=1;j<=4;j++)
                {
                    float t=j*.25f;
                    rounded.Add(Vector3.Lerp(Vector3.Lerp(a,corner,t),Vector3.Lerp(corner,b,t),t));
                }
            }
            rounded.Add(path[path.Count-1]);return rounded.ToArray();
        }

        internal bool Visible(Vector3 from,Vector3 to)
        {
            var difference=to-from;float length=difference.magnitude;
            if(length<.02f)return true;
            // A swept line also rejects a near miss at the side of a doorway.
            foreach(var hit in Physics.SphereCastAll(from,.13f,difference/length,length,Solid,QueryTriggerInteraction.Ignore))
            {
                var c=hit.collider;
                if(c==app.visitor||c.GetComponentInParent<Exhibit>())continue;
                return false;
            }
            return true;
        }

        internal bool SegmentClear(Vector3 a,Vector3 b)
        {
            int steps=Mathf.CeilToInt(Vector3.Distance(a,b)/.19f);
            for(int i=1;i<=steps;i++)if(!Clear(Vector3.Lerp(a,b,i/(float)steps)))return false;
            return true;
        }
    }
}
