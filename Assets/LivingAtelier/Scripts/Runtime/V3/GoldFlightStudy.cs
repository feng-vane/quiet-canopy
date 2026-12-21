using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Atelier.V2
{
    public sealed partial class SpatialVerification
    {
        IEnumerator GoldFlightStudy()
        {
            var root=a.transform.Find(SpatialCues.RootName);
            var dust=root.Find("空中金粉").GetComponent<MeshRenderer>();var fly=root.Find("引路金蝶");
            var wings=fly.Find("右翼").GetComponent<MeshRenderer>().sharedMaterial.shader;
            Check(wings.isSupported&&wings.name=="Atelier/Gold butterfly","双面金蝶翅膜材质在独立运行版受支持");
            var cam=a.eye;var start=cam.transform.position;
            yield return Aim(start+Vector3.forward*8+Vector3.down*.90f);
            var folder=Path.Combine(output,"金粉动效");Directory.CreateDirectory(folder);
            const int width=960,height=540;
            var previous=cam.targetTexture;var active=RenderTexture.active;
            var buffer=RenderTexture.GetTemporary(width,height,24,RenderTextureFormat.ARGB32);
            var frame=new Texture2D(width,height,TextureFormat.RGB24,false);
            var times=new List<string>();int airborne=0,settled=0;bool released=false;
            try
            {
                float begin=Time.unscaledTime,next=begin;
                while(Time.unscaledTime-begin<15.2f)
                {
                    float t=Time.unscaledTime-begin;
                    if(!released&&t>=.72f){yield return TapKey(Key.G);released=true;}
                    if(Time.unscaledTime<next){yield return null;continue;}
                    t=Time.unscaledTime-begin;next=Time.unscaledTime+.041f;
                    cam.targetTexture=buffer;cam.Render();RenderTexture.active=buffer;
                    frame.ReadPixels(new Rect(0,0,width,height),0,0,false);frame.Apply();
                    File.WriteAllBytes(Path.Combine(folder,times.Count.ToString("D4")+".jpg"),frame.EncodeToJPG(89));
                    times.Add(t.ToString("F5",CultureInfo.InvariantCulture));
                    if(fly.gameObject.activeInHierarchy&&dust.sharedMaterial.GetFloat("_Flying")>.5f)airborne++;
                    else if(released&&dust.enabled&&fly.gameObject.activeInHierarchy)settled++;
                    cam.targetTexture=previous;RenderTexture.active=active;yield return null;
                }
            }
            finally{cam.targetTexture=previous;RenderTexture.active=active;RenderTexture.ReleaseTemporary(buffer);Destroy(frame);}
            File.WriteAllLines(Path.Combine(folder,"times.txt"),times);
            Check(airborne>6&&settled>4,"实机录像覆盖放飞、沿途扬粉、到达盘旋及留线 / 飞行 "+airborne+" 帧，盘旋 "+settled+" 帧");
            yield return Shot("金粉_日光");
            // Both exposures use the same camera and shader time for daylight contrast comparison.
            var contrast=RenderTexture.GetTemporary(960,540,24,RenderTextureFormat.ARGB32);
            var exposure=new Texture2D(960,540,TextureFormat.RGB24,false);
            try
            {
                foreach(bool show in new[]{false,true})
                {
                    dust.enabled=show;cam.targetTexture=contrast;cam.Render();RenderTexture.active=contrast;
                    exposure.ReadPixels(new Rect(0,0,960,540),0,0);exposure.Apply();
                    File.WriteAllBytes(Path.Combine(folder,show?"daylight-dust.png":"daylight-base.png"),exposure.EncodeToPNG());
                }
            }
            finally{dust.enabled=true;cam.targetTexture=previous;RenderTexture.active=active;RenderTexture.ReleaseTemporary(contrast);Destroy(exposure);}

            a.Commit(d=>d.environmentPresetId="Dusk");yield return new WaitForSecondsRealtime(1.8f);
            yield return Shot("金粉_暮光");
            var old=dust.GetComponent<MeshFilter>().sharedMesh.vertices[0];
            Stage(a.plan.rooms[1].entry,a.plan.rooms[1].doorway+Vector3.up);
            yield return new WaitForSecondsRealtime(.8f);
            var changed=dust.GetComponent<MeshFilter>().sharedMesh;
            Check(changed.vertexCount>0&&Vector2.Distance(SpatialPlan.XZ(changed.vertices[0]),SpatialPlan.XZ(old))>5&&
                Vector2.Distance(SpatialPlan.XZ(changed.vertices[0]),SpatialPlan.XZ(a.visitor.transform.position))<1.3f,
                "偏离旧线后，金粉从当前可行走位置重新连接目标");
            Check(changed.vertices.Min(p=>p.y)>.38f,"改道后每一粒金粉仍悬在空中");
            a.Commit(d=>d.environmentPresetId="Morning");yield return new WaitForSecondsRealtime(2);
            yield return VerifyShelfRoute();
            yield return VerifyGuidePace(false);yield return VerifyGuidePace(true);

        }
        IEnumerator VerifyGuidePace(bool sprint)
        {
            var start=a.plan.arrival;var goal=start+Vector3.forward*13+Vector3.up;
            Stage(start,goal);yield return Frames(4);
            var marker=new GameObject("Flight pace check");
            var mat=new Material(Shader.Find("Sprites/Default"));
            var flight=new ButterflyFlight(a,marker.transform,mat);
            var fly=marker.transform.Find("引路金蝶");
            try
            {
                flight.Draw(goal,true);
                var initial=a.visitor.transform.position;
                InputSystem.QueueStateEvent(keyboard,sprint?new UnityEngine.InputSystem.LowLevel.KeyboardState(Key.W,Key.LeftShift):
                    new UnityEngine.InputSystem.LowLevel.KeyboardState(Key.W));
                float minLead=10,deadline=Time.unscaledTime+4;
                while(a.visitor.transform.position.z-initial.z<6 && Time.unscaledTime<deadline)
                {
                    flight.Draw(goal,false);
                    minLead=Mathf.Min(minLead,fly.position.z-a.visitor.transform.position.z);
                    yield return null;
                }
                Check(a.visitor.transform.position.z-initial.z>=6 && minLead>0,
                    $"Butterfly stays ahead from launch over 6 m / sprint={sprint} / minimum lead={minLead:F2} m");
            }
            finally
            {
                InputSystem.QueueStateEvent(keyboard,new UnityEngine.InputSystem.LowLevel.KeyboardState());
                flight.Dispose();Destroy(marker);Destroy(mat);
            }
            yield return Frames(3);
        }
        IEnumerator VerifyShelfRoute()
        {
            var shelf=Sample(SurfaceCollection.Shelf);var bounds=shelf.GetComponent<Collider>().bounds;
            Vector3 goal=new Vector3(bounds.center.x,bounds.max.y+.24f,bounds.center.z)+shelf.transform.forward*.22f;
            Stage(new Vector3(6.1f,0,-5.9f),new Vector3(2.57f,1.05f,-3.15f));
            yield return Frames(4);
            var directions=new GalleryDirections(a);var route=directions.Find(goal);
            bool roomDoor=false,galleryDoor=false;
            for(int i=1;i<route.Length;i++)
            {
                var p=route[i-1];var q=route[i];
                if((p.x-2.57f)*(q.x-2.57f)<=0 && !Mathf.Approximately(p.x,q.x)){
                    float z=Mathf.Lerp(p.z,q.z,(2.57f-p.x)/(q.x-p.x));
                    if(Mathf.Abs(z+3.15f)<1.2f)roomDoor=true;
                }
                if((p.z+7.08f)*(q.z+7.08f)<=0&&!Mathf.Approximately(p.z,q.z)){
                    float x=Mathf.Lerp(p.x,q.x,(-7.08f-p.z)/(q.z-p.z));
                    if(Mathf.Abs(x)<1.6f)galleryDoor=true;
                }
            }
            Check(route.Length>=3&&roomDoor&&galleryDoor,"从摆放房到植物架的路线依次通过房门和连廊门洞");
            var stage=new GameObject("验证墙架引路");var mat=new Material(Shader.Find("Sprites/Default"));
            var test=new ButterflyFlight(a,stage.transform,mat);a.ShowCaptureInterface(false);
            try
            {
                test.Draw(goal,true);
                var trail=stage.transform.Find("空中金粉").GetComponent<MeshFilter>().sharedMesh;
                var walls=FindObjectsOfType<BoxCollider>().Where(c=>c.name.StartsWith("休闲室侧墙")||c.name.StartsWith("展馆 / 北翼")||c.name.StartsWith("Entry wall")).ToArray();
                var points=trail.vertices;
                Check(points.Length>600&&walls.All(w=>!points.Where((p,i)=>i%4==0).Any(p=>w.bounds.Contains(p))),"金粉逐粒检查均在实墙外侧");
                var fly=stage.transform.Find("引路金蝶");var camera=a.eye;var cam=camera.transform;
                var oldPosition=cam.position;var oldRotation=cam.rotation;var oldTarget=camera.targetTexture;var active=RenderTexture.active;
                var buffer=RenderTexture.GetTemporary(960,540,24,RenderTextureFormat.ARGB32);
                var frame=new Texture2D(960,540,TextureFormat.RGB24,false);var times=new List<string>();
                var folder=Path.Combine(output,"墙架引路动效");Directory.CreateDirectory(folder);
                var wings=new[]{fly.Find("左翼"),fly.Find("右翼")};
                var outline=wings[0].GetComponent<MeshFilter>().sharedMesh.vertices.Distinct().ToArray();
                int observed=0,spread=0;
                Vector3 first=Vector3.zero;float begin=Time.unscaledTime,arrived=-1,next=0;
                try
                {
                    while(Time.unscaledTime-begin<21)
                    {
                        test.Draw(goal,false);var at=fly.position;
                        if(!test.Flying&&arrived<0){arrived=Time.unscaledTime;first=at;}
                        if(arrived>=0&&Time.unscaledTime-arrived>=2.6f)break;
                        // Three stationary viewpoints follow one uninterrupted flight. Moving the
                        // camera alone leaves the original route, collision query and visitor intact.
                        Vector3 stand=at.x>2.55f&&at.z> -6.9f?oldPosition:
                            at.z> -7.09f?new Vector3(-1.08f,1.61f,-2.01f):new Vector3(.16f,1.67f,-9.42f);
                        if((at-goal).sqrMagnitude<4.5f)stand=goal+new Vector3(-.84f,.49f,-2.18f);
                        cam.position=stand;cam.LookAt(at+(arrived>=0?Vector3.down*.16f:Vector3.zero));
                        if(Time.unscaledTime>=next){
                            if(arrived>=0&&Time.unscaledTime-arrived>.30f){
                                var projected=new Bounds(camera.WorldToViewportPoint(at),Vector3.zero);
                                foreach(var wing in wings)foreach(var point in outline)
                                    projected.Encapsulate(camera.WorldToViewportPoint(wing.TransformPoint(point)));
                                observed++;
                                if(projected.size.x>.022f&&projected.size.y>.016f)spread++;
                            }
                            next=Time.unscaledTime+.045f;camera.targetTexture=buffer;camera.Render();RenderTexture.active=buffer;
                            frame.ReadPixels(new Rect(0,0,960,540),0,0,false);frame.Apply();
                            File.WriteAllBytes(Path.Combine(folder,times.Count.ToString("D4")+".jpg"),frame.EncodeToJPG(90));
                            times.Add((Time.unscaledTime-begin).ToString("F5",CultureInfo.InvariantCulture));camera.targetTexture=oldTarget;RenderTexture.active=active;
                        }
                        yield return null;
                    }
                    File.WriteAllLines(Path.Combine(folder,"times.txt"),times);
                    Check(!test.Flying&&arrived>=0&&fly.gameObject.activeSelf&&Vector3.Distance(fly.position,first)>.07f&&Vector3.Distance(fly.position,goal)<.55f&&fly.position.z< -7.2f,"金蝶在可点击的墙架上方持续盘旋");
                    Check(observed>=4&&spread>=observed*.70f,"墙架盘旋时双翼可辨 / "+spread+" / "+observed+" 帧");
                    cam.position=goal+new Vector3(-.84f,.49f,-2.18f);cam.LookAt(goal-Vector3.up*.20f);
                    camera.targetTexture=buffer;camera.Render();RenderTexture.active=buffer;
                    frame.ReadPixels(new Rect(0,0,960,540),0,0,false);frame.Apply();
                    File.WriteAllBytes(Path.Combine(output,"植物架_盘旋.png"),frame.EncodeToPNG());
                    Check(camera.WorldToViewportPoint(fly.position).z>0,"植物架与悬停金蝶同机位实拍");
                }finally{
                    cam.SetPositionAndRotation(oldPosition,oldRotation);camera.targetTexture=oldTarget;RenderTexture.active=active;
                    RenderTexture.ReleaseTemporary(buffer);Destroy(frame);
                }
            }finally{test.Dispose();Destroy(mat);Destroy(stage);a.ShowCaptureInterface(true);}
        }
    }
}
