using UnityEngine;
using UnityEngine.InputSystem;

namespace Atelier
{
    public sealed class StudioPlayer
    {
        readonly StudioApp app;
        float yaw,pitch,held;int ignoreLook;string watering;
        bool latched;
        public Exhibit Target{get;private set;}
        public float WaterFraction=>held/1.5f;
        public StudioPlayer(StudioApp host){app=host;ReadView();}
        public void ReadView()
        {var angles=app.mainCamera.transform.eulerAngles;yaw=angles.y;pitch=Mathf.DeltaAngle(0,angles.x);}
        public void Restore()
        {
            var cam=app.mainCamera.transform;cam.localPosition=Vector3.up*1.65f;cam.rotation=Quaternion.Euler(pitch,yaw,0);
            var pos=app.walker.transform.position;
            if(Physics.CheckCapsule(pos+Vector3.up*.31f,pos+Vector3.up*1.40f,.24f,1<<DesignView.InstanceLayer,QueryTriggerInteraction.Ignore))
                app.walker.transform.position=StudioApp.Entry;
            app.walker.enabled=true;
        }
        public void Travel(Vector3 pos,Vector3 target)
        {
            app.walker.enabled=false;app.walker.transform.position=pos;app.walker.enabled=true;
            app.mainCamera.transform.localPosition=Vector3.up*1.65f;app.mainCamera.transform.LookAt(target);ReadView();
        }
        public void Interrupt(){ignoreLook=3;Target=null;held=0;watering=null;latched=false;}
        public void Tick()
        {
            var kb=Keyboard.current;var mouse=Mouse.current;if(kb==null || mouse==null)return;
            var cam=app.mainCamera.transform;
            var delta=mouse.delta.ReadValue();if(ignoreLook>0){ignoreLook--;delta=Vector2.zero;}else delta=Vector2.ClampMagnitude(delta,160);yaw+=delta.x*.105f;pitch=Mathf.Clamp(pitch-delta.y*.105f,-77,77);
            cam.rotation=Quaternion.Euler(pitch,yaw,0);
            var movement=new Vector3((kb.dKey.isPressed?1:0)-(kb.aKey.isPressed?1:0),0,(kb.wKey.isPressed?1:0)-(kb.sKey.isPressed?1:0));
            movement=Quaternion.Euler(0,yaw,0)*Vector3.ClampMagnitude(movement,1)*2.2f;
            if(app.walker.enabled)app.walker.Move((movement+Vector3.down*2.8f)*Mathf.Min(.06f,Time.deltaTime));
            Target=null;
            if(Physics.Raycast(cam.position,cam.forward,out var hit,3.45f,~(1<<8),QueryTriggerInteraction.Ignore))
                Target=hit.collider.GetComponentInParent<Exhibit>();
            if(Target && kb.eKey.wasPressedThisFrame){app.Inspect(Target.itemId);return;}
            var plant=Target?app.State.Plant(Target.instanceId):null;
            if(!kb.fKey.isPressed){held=0;latched=false;watering=null;return;}
            if(plant==null || plant.stage==GrowthStage.Mature || plant.wateredSinceLastGrowth){held=0;watering=null;return;}
            if(watering!=plant.instanceId){held=0;watering=plant.instanceId;}
            if(latched)return;held+=Time.deltaTime;
            if(held>=1.5f)
            {
                var at=Target.transform.position;latched=true;held=0;
                app.Edit(s=>s.Plant(plant.instanceId).wateredSinceLastGrowth=true);
                app.WaterEffect(at);app.Notice("浇水完成。按 N 打开环境面板，点「预览成长」。");
            }
        }
    }
}
