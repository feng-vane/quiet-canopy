using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering.Universal;
namespace Atelier.V2
{
    public sealed partial class SpatialVerification
    {
        IEnumerator FollowMovingOutlet(Exhibit specimen)
        {
            var go=a.nursery.HeldInstrument;var mouth=go.GetComponentsInChildren<MeshRenderer>().Single(r=>r.name.Contains("Outlet plane"));
            var line=a.nursery.WaterPath;var soil=specimen.GetComponent<NurseryPlot>().soil.position+Vector3.up*.008f;
            var origin=go.transform.rotation;float maximum=0;
            for(int i=0;i<18;i++)
            {
                yield return new WaitForEndOfFrame();
                if(!line.enabled)throw new Exception("有效持续浇水时水流意外中断");
                maximum=Mathf.Max(maximum,Vector3.Distance(line.GetPosition(0),mouth.bounds.center),Vector3.Distance(line.GetPosition(line.positionCount-1),soil));
            }
            float angle=Quaternion.Angle(origin,go.transform.rotation);
            Check(maximum<.001f&&angle>1,"壶身运动中的 18 个连续渲染帧保持壶口与土面连接");
            File.AppendAllText(Path.Combine(output,"水线端点.txt"),$"连续 18 帧  倾角变化 {angle:F3} 度  两端最大误差 {maximum:F7} 米\n");
        }
        IEnumerator ConfirmWaterPath(Exhibit plant,string label,bool photograph)
        {
            yield return new WaitForEndOfFrame();
            var device=a.nursery.HeldInstrument;var line=a.nursery.WaterPath;
            var nozzle=device.GetComponentsInChildren<MeshRenderer>().Single(r=>r.name.IndexOf("Outlet plane",StringComparison.OrdinalIgnoreCase)>=0);
            Vector3 start=line.GetPosition(0),expected=nozzle.bounds.center;
            Vector3 end=line.GetPosition(line.positionCount-1),soil=plant.GetComponent<NurseryPlot>().soil.position+Vector3.up*.008f;
            float outletError=Vector3.Distance(start,expected),soilError=Vector3.Distance(end,soil);
            Check(line.enabled && outletError<.001f && soilError<.001f,"水流逐帧从真实出水孔到本株土面 "+label+" / "+outletError.ToString("F6")+" m / "+soilError.ToString("F6")+" m");
            float directionError=Vector3.Angle(device.transform.TransformDirection(a.nursery.nozzleDirection),line.GetPosition(1)-start);
            float arc=line.GetPosition(line.positionCount/2).y-(start.y+end.y)*.5f;
            float sideways=0;bool descending=true;
            for(int i=1;i<line.positionCount;i++)
            {
                Vector3 p=line.GetPosition(i),axis=Vector3.Lerp(start,end,i/(float)(line.positionCount-1));
                sideways=Mathf.Max(sideways,Vector3.ProjectOnPlane(p-axis,Vector3.up).magnitude);
                descending&=p.y<=line.GetPosition(i-1).y+.00001f;
            }
            Check(line.positionCount>8&&arc>.002f&&sideways<.0002f&&descending,"水束在竖直平面内受重力下弯，全程下落且无横向绕弯 "+label);
            var lips=device.GetComponentsInChildren<MeshRenderer>().Where(r=>r.name=="Outlet plane"||r.name.StartsWith("Rain port ",StringComparison.Ordinal)).OrderBy(r=>r.name,StringComparer.Ordinal).ToArray();
            var jets=a.nursery.WaterJets;float portError=0,spread=0,minArc=float.MaxValue;int distinctLandings=0;
            Check(lips.Length==7&&jets.Length==7,"花洒模型具有七个独立实际孔口");
            for(int j=0;j<jets.Length;j++)
            {
                var branch=jets[j];Vector3 first=branch.GetPosition(0),last=branch.GetPosition(branch.positionCount-1);
                portError=Mathf.Max(portError,Vector3.Distance(first,lips[j].bounds.center));
                float radius=Vector3.Distance(last,soil);spread=Mathf.Max(spread,radius);
                minArc=Mathf.Min(minArc,branch.GetPosition(branch.positionCount/2).y-(first.y+last.y)*.5f);
                bool unique=true;
                for(int k=0;k<j;k++)if(Vector3.Distance(last,jets[k].GetPosition(jets[k].positionCount-1))<.008f)unique=false;
                if(unique)distinctLandings++;
                for(int k=1;k<branch.positionCount;k++)
                {
                    Vector3 point=branch.GetPosition(k),chord=Vector3.Lerp(first,last,k/(float)(branch.positionCount-1));
                    sideways=Mathf.Max(sideways,Vector3.ProjectOnPlane(point-chord,Vector3.up).magnitude);
                    descending&=branch.enabled&&point.y<=branch.GetPosition(k-1).y+.00001f;
                }
            }
            Check(portError<.001f&&distinctLandings==7&&spread>.025f&&spread<=BotanicalCycle.Pot(a.Catalog[plant.itemId])*.17f&&
                minArc>.002f&&sideways<.0002f&&descending,"七股水从各自孔口扇形散开，分别沿重力弧线落在本盆土面 "+label);
            File.AppendAllText(Path.Combine(output,"水线端点.txt"),$"{label}  七孔最大起点误差 {portError:F7} 米  七个不同落点半径 {spread:F4} 米  最小独立弧高 {minArc:F4} 米  最大侧偏 {sideways:F7} 米\n");
            if(photograph)Check(directionError<5,"持续出水时金属嘴与水束起始切线同向 "+directionError.ToString("F2")+" 度");
            File.AppendAllText(Path.Combine(output,"水线端点.txt"),$"{label}  相对直线的中点弧高 {arc:F4} 米  横向偏差 {sideways:F7} 米  落差 {start.y-end.y:F4} 米  壶嘴与水束起始切线夹角 {directionError:F3} 度\n");
            Check(device.GetComponentsInChildren<SkinnedMeshRenderer>().Length==0&&device.GetComponentsInChildren<Animator>().Length==0,"手持模型仅含硬表面器物，无角色或手臂");
            File.AppendAllText(Path.Combine(output,"水线端点.txt"),$"{label}  出水口 {expected:F5}  水线首点 {start:F5}  误差 {outletError:F7} 米  土面 {soil:F5}  水线末点 {end:F5}  误差 {soilError:F7} 米\n");
            if(!photograph)yield break;
            // Secondary evidence camera in this Player, used solely for the nozzle connection.
            var cam=new GameObject("水流侧面实测").AddComponent<Camera>();cam.enabled=false;
            cam.CopyFrom(a.eye);cam.enabled=false;cam.transform.SetParent(null);
            Vector3 mid=(device.transform.position+end)*.5f+Vector3.up*.04f;Vector3 side=Vector3.Cross(end-start,Vector3.up).normalized;
            cam.transform.position=mid+side*1.23f+Vector3.up*.23f;cam.transform.LookAt(mid);
            cam.orthographic=true;cam.orthographicSize=Mathf.Max(.46f,Vector3.Distance(device.transform.position,end)*.53f);
            const int width=1080,height=760;var rt=new RenderTexture(width,height,24);var old=RenderTexture.active;
            try
            {
                cam.GetUniversalAdditionalCameraData().renderPostProcessing=false;cam.targetTexture=rt;cam.aspect=(float)width/height;
                cam.Render();RenderTexture.active=rt;var tex=new Texture2D(width,height,TextureFormat.RGB24,false);
                tex.ReadPixels(new Rect(0,0,width,height),0,0);tex.Apply();File.WriteAllBytes(Path.Combine(output,"06b_真实壶口侧面.png"),tex.EncodeToPNG());Destroy(tex);
                var msg=$"来源：Windows Player 内侧面核对相机，无角色。\n位置 {cam.transform.position:F5}，朝向 {cam.transform.eulerAngles:F5}，正交半高 {cam.orthographicSize:F4} 米，{width} × {height}，UTC {DateTime.UtcNow:O}\n";
                File.WriteAllText(Path.Combine(output,"06b_真实壶口侧面.txt"),msg);
            }
            finally{cam.targetTexture=null;RenderTexture.active=old;rt.Release();Destroy(rt);Destroy(cam.gameObject);}
        }
        IEnumerator FrostStudy()
        {
            Stage(new Vector3(-3.05f,.035f,-25.6f),new Vector3(-9.2f,1.05f,-16.1f));yield return Frames(8);
            yield return Shot("00a_同机位无面板",false);
            Input(middle:true);yield return Frames(2);Input();yield return Frames(2);
            Check(a.Panel.IsOpen,"中键打开实景玻璃");
            float first=a.Panel.GlassOpacity,content=a.Panel.ContentOpacity;var anchor=a.Panel.Anchor.position;
            Check(first>0&&first<.85f&&content<first,"实景玻璃先渐入，文字稍后显现");
            yield return a.Capture(Path.Combine(output,"00c_玻璃浮现中.png"),true);
            while(a.Panel.GlassOpacity<.42f)yield return null;
            yield return a.Capture(Path.Combine(output,"00d_文字渐入.png"),true);
            yield return new WaitForSecondsRealtime(.40f);
            Check(a.Panel.GlassOpacity>.99f&&a.Panel.ContentOpacity>.99f&&Vector3.Distance(anchor,a.Panel.Anchor.position)<.001f,"虚化稳定后文字清晰，面板锚点未漂移");
            yield return Shot("00_设计库");File.WriteAllText(Path.Combine(output,"玻璃过渡.txt"),$"初段玻璃 {first:F4}，文字 {content:F4}。稳定后玻璃 {a.Panel.GlassOpacity:F4}，文字 {a.Panel.ContentOpacity:F4}。\n面板着色器 {a.panelGlass.shader.name}。");
            yield return Escape();yield return Click("guide");yield return new WaitForSecondsRealtime(.32f);yield return Shot("00b_培养指引");yield return ClosePages();
        }
    }
}
