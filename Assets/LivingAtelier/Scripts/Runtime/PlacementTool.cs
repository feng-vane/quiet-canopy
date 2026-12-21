using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace Atelier
{
    public sealed class PlacementTool
    {
        public struct Pocket {public string parent,id;public Vector3 point;public bool occupied;}
        readonly StudioApp app;
        public string Selected{get;private set;}
        public string Feedback{get;private set;}
        public string Pending=>def?def.id:null;
        public bool Valid{get;private set;}
        GameObject ghost,rings;ItemDefinition def;
        Piece piece;string moving;Pocket pocket;
        Vector2 down;bool armed,drag;
        Material good,bad;
        public PlacementTool(StudioApp host)
        {app=host;good=GhostMaterial(host.previewSurface,new Color(.27f,.67f,.48f,.55f));bad=GhostMaterial(host.previewSurface,new Color(.88f,.39f,.23f,.60f));}
        static Material GhostMaterial(Material template,Color c)
        {
            var mat=new Material(template);
            mat.SetColor("_BaseColor",c);mat.SetFloat("_Surface",1);mat.SetFloat("_SrcBlend",(float)BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend",(float)BlendMode.OneMinusSrcAlpha);mat.SetFloat("_ZWrite",0);mat.renderQueue=3000;
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");mat.SetOverrideTag("RenderType","Transparent");return mat;
        }
        public List<Pocket> Pockets()
        {
            var list=new List<Pocket>();
            foreach(var kv in StudioRules.Court)list.Add(new Pocket{id=kv.Key,point=kv.Value});
            foreach(var p in app.State.placedFurniture)
            {
                var d=app.Catalog[p.itemId];
                for(int i=0;i<d.sockets.Length;i++)list.Add(new Pocket{parent=p.instanceId,id="S"+i,point=StudioRules.Socket(p,d,i)});
            }
            for(int i=0;i<list.Count;i++)
            {
                var p=list[i];p.occupied=app.State.placedPlants.Exists(v=>v.instanceId!=moving && v.parentFurnitureInstanceId==p.parent && v.socketId==p.id);
                // JsonUtility can round-trip an empty parent as an empty string.
                if(string.IsNullOrEmpty(p.parent))p.occupied=app.State.placedPlants.Exists(v=>v.instanceId!=moving && string.IsNullOrEmpty(v.parentFurnitureInstanceId) && v.socketId==p.id);
                list[i]=p;
            }
            return list;
        }
        public void Select(string id){Selected=id;app.RefreshUI();}
        public void Begin(string item,string existing=null)
        {
            Cancel();def=app.Catalog[item];moving=existing;Selected=existing;
            if(!def.IsPlant)
            {
                var old=app.State.Piece(existing);
                piece=old!=null?JsonUtility.FromJson<Piece>(JsonUtility.ToJson(old)):new Piece{itemId=item,instanceId=Guid.NewGuid().ToString("N")};
            }
            var original=app.View.Get(existing);
            if(original){ghost=UnityEngine.Object.Instantiate(original);original.SetActive(false);}
            else ghost=DesignView.Spawn(def.IsPlant?def.stages[0]:def.prefab);
            ghost.name="Uncommitted preview";
            foreach(var col in ghost.GetComponentsInChildren<Collider>())col.enabled=false;
            foreach(var l in ghost.GetComponentsInChildren<Light>())l.enabled=false;
            if(def.IsPlant)MakeRings();
            Valid=false;Feedback="请将指针移到设计区地面。";app.RefreshUI();
        }
        void MakeRings()
        {
            rings=new GameObject("Planting guides");
            foreach(var socket in Pockets())
            {
                var o=new GameObject(socket.id);o.transform.SetParent(rings.transform);
                var line=o.AddComponent<LineRenderer>();line.sharedMaterial=socket.occupied?bad:good;line.widthMultiplier=.034f;
                line.loop=true;line.positionCount=40;line.shadowCastingMode=ShadowCastingMode.Off;
                for(int i=0;i<40;i++)
                {float a=2*Mathf.PI*i/40;line.SetPosition(i,socket.point+new Vector3(.35f*Mathf.Cos(a),.035f,.35f*Mathf.Sin(a)));}
            }
        }
        public void Cancel()
        {
            var original=app.View.Get(moving);if(original)original.SetActive(true);
            DesignView.Retire(ghost);DesignView.Retire(rings);ghost=null;rings=null;def=null;piece=null;moving=null;
            Feedback=null;armed=false;drag=false;Valid=false;
        }
        public void Dispose(){Cancel();UnityEngine.Object.Destroy(good);UnityEngine.Object.Destroy(bad);}
        void Style()
        {
            var mat=Valid?good:bad;
            foreach(var r in ghost.GetComponentsInChildren<Renderer>())
            {
                var ms=r.sharedMaterials;
                for(int i=0;i<ms.Length;i++){ms[i]=mat;r.SetPropertyBlock(null,i);}
                r.sharedMaterials=ms;r.shadowCastingMode=ShadowCastingMode.Off;
            }
        }
        void Preview(Vector2 mouse)
        {
            bool old=Valid;string last=Feedback;
            var ray=app.mainCamera.ScreenPointToRay(mouse);
            if(!new Plane(Vector3.up,Vector3.zero).Raycast(ray,out float distance)){Valid=false;Feedback="请指向地面。";Style();return;}
            Vector3 world=ray.GetPoint(distance);
            if(def.IsPlant)
            {
                var closest=float.MaxValue;pocket=default;
                foreach(var slot in Pockets())
                {var screen=app.mainCamera.WorldToScreenPoint(slot.point);float delta=Vector2.Distance(mouse,screen);if(delta<closest){closest=delta;pocket=slot;}}
                bool near=closest<Mathf.Max(34,Screen.height*.057f);
                ghost.transform.position=near?pocket.point:world;
                Feedback=!near?"请选择带圆环标记的种植位。":pocket.occupied?"这个种植位已有植物，请选择空位。":moving==null && app.State.placedPlants.Count>=StudioRules.MaxPlants?"最多可种 8 株植物，请先移除一株。":null;
                Valid=Feedback==null;
                if(Valid)
                {
                    var parent=app.State.Piece(pocket.parent);
                    float light=StudioRules.Effective(StudioRules.Zone(pocket.point),parent?.itemId=="F04",parent?.screenOpenness??1);
                    Feedback=$"{StudioLanguage.Socket(pocket.id)}　/　采光 {light:0.00}　/　{(StudioRules.Suitable(light,def.preferredLight)?"适合这种植物":"不适合这种植物")}";
                }
            }
            else
            {
                piece.position=new Vector3(Mathf.Round(world.x/StudioRules.Grid)*StudioRules.Grid,0,Mathf.Round(world.z/StudioRules.Grid)*StudioRules.Grid);
                ghost.transform.SetPositionAndRotation(piece.position,Quaternion.Euler(0,piece.rotationY,0));
                Feedback=StudioRules.Placement(piece,app.State,app.Catalog);Valid=Feedback==null;
                if(Valid)Feedback="单击确认　/　角度 "+piece.rotationY.ToString("0")+"°";
            }
            if(old!=Valid || last!=Feedback)Style();
        }
        void Confirm()
        {
            if(!Valid){app.Notice(Feedback);return;}
            string savedId;
            if(def.IsPlant)
            {
                savedId=moving??Guid.NewGuid().ToString("N");
                var old=app.State.Plant(savedId);
                var next=old!=null?JsonUtility.FromJson<Plant>(JsonUtility.ToJson(old)):new Plant{instanceId=savedId,plantId=def.id};
                next.parentFurnitureInstanceId=pocket.parent;next.socketId=pocket.id;
                Cancel();app.Edit(s=>{s.placedPlants.RemoveAll(p=>p.instanceId==savedId);s.placedPlants.Add(next);});
            }
            else
            {
                var next=piece;savedId=next.instanceId;Cancel();
                app.Edit(s=>{s.placedFurniture.RemoveAll(p=>p.instanceId==savedId);s.placedFurniture.Add(next);});
            }
            Selected=savedId;app.RefreshUI();app.Notice("已放置。按 Ctrl+Z 可撤销。");
        }
        public void Remove()
        {if(Selected==null)return;string id=Selected;Cancel();app.Edit(s=>s.Remove(id));Selected=null;app.RefreshUI();app.Notice("已删除所选物品及其附属植物。按 Ctrl+Z 可恢复。");}
        public void MoveSelected()
        {
            var p=app.State.Piece(Selected);var v=app.State.Plant(Selected);
            if(p!=null || v!=null)Begin(p?.itemId??v.plantId,Selected);
        }
        public void Tick()
        {
            var mouse=Mouse.current;var kb=Keyboard.current;if(mouse==null||kb==null)return;
            var pos=mouse.position.ReadValue();bool over=EventSystem.current && EventSystem.current.IsPointerOverGameObject();
            if(def)
            {
                if(!over)Preview(pos);
                if(!def.IsPlant && (kb.qKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame))
                {piece.rotationY=Mathf.Repeat(piece.rotationY+(kb.qKey.wasPressedThisFrame?-StudioRules.Turn:StudioRules.Turn),360);Preview(pos);}
                if(!over && (drag?mouse.leftButton.wasReleasedThisFrame:mouse.leftButton.wasPressedThisFrame))Confirm();
                return;
            }
            if(kb.deleteKey.wasPressedThisFrame){Remove();return;}
            if(!over && mouse.leftButton.wasPressedThisFrame)
            {
                var ray=app.mainCamera.ScreenPointToRay(pos);
                string hitId=null;
                if(Physics.Raycast(ray,out var hit,100,1<<DesignView.InstanceLayer))hitId=hit.collider.GetComponent<Exhibit>()?.instanceId;
                Select(hitId);armed=hitId!=null;down=pos;
            }
            if(armed && mouse.leftButton.isPressed && !over && Vector2.Distance(pos,down)>6)
            {MoveSelected();drag=true;Preview(pos);}
            if(mouse.leftButton.wasReleasedThisFrame)armed=false;
        }
    }
}
