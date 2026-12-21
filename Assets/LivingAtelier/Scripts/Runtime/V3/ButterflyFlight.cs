using System;
using UnityEngine;

namespace Atelier.V2
{
    internal sealed class ButterflyFlight
    {
        readonly SpatialAtelier app;
        readonly GalleryDirections directions;
        readonly GalleryButterfly butterfly;
        readonly AirborneGoldDust dust;
        Vector3[] path=Array.Empty<Vector3>();
        float[] marks=Array.Empty<float>();
        Vector3 destination,origin,launch,approach,across;
        float nextSearch,length,groundLength,front,elapsed,visitorProgress,orbitTime;
        bool ready,flying,firstPose,orbiting,summoned,preview;
        public bool HasPath=>ready&&length>.025f;
        public Vector3 NextTurn=>SampleFloor(Mathf.Min(length,visitorProgress+1.25f));
        public bool Flying=>flying;
        public bool Summoned=>summoned;
        float launchPause;

        public ButterflyFlight(SpatialAtelier owner,Transform parent,Material gold)
        {
            app=owner;directions=new GalleryDirections(owner);dust=new AirborneGoldDust(parent);
            butterfly=new GalleryButterfly(parent,gold);butterfly.Body.gameObject.SetActive(false);
        }
        public void Reset()
        {
            ready=flying=orbiting=summoned=preview=false;
            dust.Hide();butterfly.Body.gameObject.SetActive(false);
            path=Array.Empty<Vector3>();marks=Array.Empty<float>();front=length=0;
        }
        static Vector3 Floor(Vector3 p)=>new Vector3(p.x,.035f,p.z);
        Vector3 Shoulder()
        {
            var eye=app.eye.transform;
            var reach=eye.forward*1.03f+eye.right*.34f-eye.up*.19f;
            if(Physics.Raycast(eye.position,reach.normalized,out var hit,reach.magnitude,1|1<<8|1<<9,QueryTriggerInteraction.Ignore))
                reach=reach.normalized*Mathf.Max(.14f,hit.distance-.16f);
            return eye.position+reach;
        }
        void HoverBesidePlayer()
        {
            float t=Time.unscaledTime;
            var eye=app.eye.transform;var centre=Shoulder();
            var desired=centre+eye.right*(.035f*Mathf.Sin(1.7f*t))+eye.up*(.045f*Mathf.Sin(2.1f*t));
            bool place=!butterfly.Body.gameObject.activeSelf || (butterfly.Body.position-centre).sqrMagnitude>4f;
            var pos=place?desired:Vector3.Lerp(butterfly.Body.position,desired,1-Mathf.Exp(-5.4f*Time.unscaledDeltaTime));
            butterfly.Body.gameObject.SetActive(true);butterfly.Body.localScale=Vector3.one;
            butterfly.Pose(pos,eye.forward+eye.right*.50f,true,place);
        }
        float Project(Vector3 visitor,out float gap)
        {
            float best=float.PositiveInfinity,progress=0;
            for(int i=1;i<path.Length;i++)
            {
                var leg=path[i]-path[i-1];
                float u=Mathf.Clamp01(Vector3.Dot(visitor-path[i-1],leg)/Mathf.Max(.0001f,leg.sqrMagnitude));
                float error=(visitor-path[i-1]-u*leg).sqrMagnitude;
                if(error>=best)continue;
                best=error;progress=Mathf.Lerp(marks[i-1],marks[i],u);
            }
            gap=Mathf.Sqrt(best);return progress;
        }
        Vector3 SampleFloor(float s)
        {
            if(path.Length==0)return origin;
            int i=Array.BinarySearch(marks,s);
            if(i>=0)return path[i];
            i=~i;if(i==0)return path[0];if(i>=path.Length)return path[path.Length-1];
            return Vector3.Lerp(path[i-1],path[i],Mathf.InverseLerp(marks[i-1],marks[i],s));
        }
        Vector3 AirFloor(float s)
        {
            var p=SampleFloor(s);
            var tangent=SampleFloor(Mathf.Min(groundLength,s+.14f))-SampleFloor(Mathf.Max(0,s-.14f));
            var across=Vector3.Cross(Vector3.up,tangent).normalized;
            float ease=Mathf.SmoothStep(0,1,s/1.8f);
            float rise=.91f+.105f*Mathf.Sin(s*1.36f)+.09f*Mathf.Sin(s*.56f+.65f);
            return p+Vector3.up*Mathf.Lerp(1.17f,rise,ease)+across*(.09f*Mathf.Sin(s*.83f)+.045f*Mathf.Sin(s*1.71f));
        }
        Vector3 Air(float s)
        {
            if(s<=groundLength)return AirFloor(s);
            float u=Mathf.InverseLerp(groundLength,length,s);
            return Vector3.Lerp(AirFloor(groundLength),approach,u);
        }
        void Search(Vector3 visitor,Vector3 target,Vector3 startAt)
        {
            origin=visitor;destination=target;
            path=directions.Find(target,startAt);
            marks=new float[path.Length];
            for(int i=1;i<path.Length;i++)marks[i]=marks[i-1]+Vector3.Distance(path[i-1],path[i]);
            groundLength=marks.Length==0?0:marks[marks.Length-1];length=0;
            if(path.Length>0)
            {
                Vector3 last=AirFloor(groundLength);
                Vector3 inward=Vector3.ProjectOnPlane(last-target,Vector3.up).normalized;
                if(inward.sqrMagnitude<.1f)inward=Vector3.back;
                across=Vector3.Cross(Vector3.up,inward).normalized;
                approach=target+inward*.29f+Vector3.up*.13f;
                if(!directions.Visible(last,approach))approach=target;
                if(directions.Visible(last,approach))
                    length=groundLength+Mathf.Max(.05f,Vector3.Distance(last,approach));
            }
            dust.Seed(length,Air);ready=true;nextSearch=Time.unscaledTime+(length>0?.60f:1.35f);
        }
        void Cast(Vector3 launchPoint)
        {
            butterfly.Body.gameObject.SetActive(true);
            launch=launchPoint;
            elapsed=front=0;
            orbiting=preview=false;firstPose=flying=true;
        }
        public void Draw(Vector3? target,bool recall)
        {
            if(!summoned&&!recall){dust.Hide();return;}
            if(recall)summoned=true;
            if(!target.HasValue){
                ready=flying=orbiting=false;dust.Hide();HoverBesidePlayer();return;
            }
            var visitor=Floor(app.visitor.transform.position);
            visitorProgress=Project(visitor,out float gap);
            bool changed=!ready||(destination-target.Value).sqrMagnitude>.12f;
            bool strayed=gap>1.3f&&Vector3.Distance(visitor,origin)>1.2f||length<.01f;
            if(changed||recall||strayed&&Time.unscaledTime>=nextSearch)
            {
                bool keepOrbit=orbiting&&!changed&&!recall;
                bool continueFlight=changed&&!recall&&(flying||orbiting)&&butterfly.Body.gameObject.activeSelf;
                var launchPoint=continueFlight?butterfly.Body.position:Shoulder();
                if(recall&&!flying&&!orbiting&&butterfly.Body.gameObject.activeSelf &&
                    (butterfly.Body.position-launchPoint).sqrMagnitude<.36f)launchPoint=butterfly.Body.position;
                Search(visitor,target.Value,continueFlight?Floor(launchPoint):visitor);
                // The previous exhibit can sit directly on furniture. Fall back to the visitor's
                // reachable side if the old perch has no walkable departure cell.
                if(!HasPath&&continueFlight){Search(visitor,target.Value,visitor);launchPoint=Shoulder();}
                visitorProgress=0;front=0;preview=true;
                if(!keepOrbit){
                    flying=orbiting=false;
                    if(HasPath&&summoned){Cast(launchPoint);launchPause=recall?.46f:0;}
                }
            }
            if(!HasPath){
                dust.Hide();
                if(!orbiting){HoverBesidePlayer();return;}
            }
            if(!flying&&!orbiting)HoverBesidePlayer();
            if(flying&&launchPause>0){
                launchPause-=Time.unscaledDeltaTime;
                var eye=app.eye.transform;
                launch=Shoulder()+eye.up*(.025f*Mathf.Sin((.46f-launchPause)*6f));
                butterfly.Body.localScale=Vector3.one;butterfly.Pose(launch,eye.forward+eye.right*.45f,true,firstPose);
                firstPose=false;dust.Show(0,0,true);
                if(launchPause<=0 && Vector3.Distance(visitor,origin)>.18f)
                {
                    Search(visitor,target.Value,visitor);
                    if(!HasPath){flying=false;return;}
                    visitorProgress=0;
                }
                return;
            }
            if(flying)
            {
                elapsed+=Time.unscaledDeltaTime;
                // Progress is measured along the walkable route, including its bends.
                float lead=front-visitorProgress;
                float cruise=SpatialAtelier.SprintSpeed+0.55f;
                float speed=cruise+1.45f*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.2f,3.4f,lead)));
                front=Mathf.MoveTowards(front,length,speed*Time.unscaledDeltaTime);
                float u=length>.001f?front/length:1;
                var aim=Air(front);
                var direction=Air(Mathf.Min(length,front+.18f))-Air(Mathf.Max(0,front-.15f));
                if(direction.sqrMagnitude<.0001f)direction=Floor(target.Value)-visitor;
                var across=Vector3.Cross(Vector3.up,direction).normalized;
                float lift=Mathf.Sin(elapsed*5.15f);
                aim+=across*(.086f*lift)+Vector3.up*(.07f*Mathf.Sin(elapsed*4.15f+.7f));
                float release=Mathf.Clamp01(elapsed/.24f);
                var pos=Vector3.Lerp(launch,aim,Mathf.SmoothStep(0,1,release));
                pos.y+=.13f*Mathf.Sin(release*Mathf.PI);
                if(release<1&&!directions.Visible(launch,pos))pos=aim;
                butterfly.Body.localScale=Vector3.one*Mathf.Lerp(1f,1.32f,Mathf.InverseLerp(3f,10f,Vector3.Distance(app.eye.transform.position,pos)));
                butterfly.Pose(pos,direction,u>.92f,firstPose);firstPose=false;
                if(u>=1){flying=false;orbiting=true;orbitTime=0;}
            }
            if(orbiting)
            {
                // Mostly tangential to the exhibit face, including wall shelves. At phase zero
                // the wings meet the final dust grain without a positional jump.
                orbitTime+=Time.unscaledDeltaTime;
                float phase=orbitTime*2.05f;
                Vector3 inward=Vector3.Cross(across,Vector3.up);
                var offset=across*(.20f*Mathf.Sin(phase))+inward*(.04f*(1-Mathf.Cos(phase)))+
                    Vector3.up*(.07f*(1-Mathf.Cos(phase))+.029f*Mathf.Sin(phase*2));
                var pose=approach+offset;
                if(!directions.Visible(approach,pose))pose=approach+Vector3.up*.08f;
                var eyeOffset=pose-app.eye.transform.position;
                var bearing=Vector3.ProjectOnPlane(eyeOffset,Vector3.up);
                if(bearing.sqrMagnitude<.001f)bearing=inward;
                var heading=Quaternion.AngleAxis(15f+22f*Mathf.Sin(phase),Vector3.up)*bearing;
                butterfly.Body.localScale=Vector3.one*Mathf.Lerp(1.13f,1.40f,Mathf.InverseLerp(3f,10f,eyeOffset.magnitude));
                butterfly.Pose(pose,heading,true,false,true);
            }
            if(preview)front=Mathf.MoveTowards(front,length+.6f,Time.unscaledDeltaTime*3.15f);
            dust.Show(Mathf.Max(0,visitorProgress-.45f),preview?front:flying?front+.04f:length+.6f,flying);
        }
        public void Dispose(){butterfly.Dispose();dust.Dispose();}
    }
}
