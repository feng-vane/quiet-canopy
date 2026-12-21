using System;
using System.Collections.Generic;
using System.Linq;
using Atelier.V2;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Atelier.Authoring
{
    public sealed class ResidenceLayoutEditor : EditorWindow
    {
        const string CourseScene="Assets/LivingAtelier/Scenes/LivingAtelier_V3.unity";
        const string SessionKey="LivingAtelier.ResidenceLayoutOpened";
        [SerializeField] int room=2;
        [SerializeField] string selected="family-reading";
        SpatialAtelier app;
        SpatialPlan plan;
        Dictionary<string,ItemDefinition> catalog;
        readonly Dictionary<string,GameObject> previews=new Dictionary<string,GameObject>();
        readonly List<GameObject> hiddenRoofs=new List<GameObject>();
        GameObject root;Vector2 scroll;string message;bool warning;

        [InitializeOnLoadMethod] static void OnEditorLaunch()
        {
            if(Application.isBatchMode||SessionState.GetBool(SessionKey,false)||!Environment.GetCommandLineArgs().Contains("-atelierLayout"))return;
            EditorApplication.delayCall+=ShowOnLaunch;
        }
        static void ShowOnLaunch()
        {
            if(EditorApplication.isCompiling||EditorApplication.isUpdating){EditorApplication.delayCall+=ShowOnLaunch;return;}
            SessionState.SetBool(SessionKey,true);Open();
        }
        [MenuItem("Atelier/样板房摆位")]
        public static void Open()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode){Debug.LogWarning("请先停止播放，再调整样板房摆位。");return;}
            if(SceneManager.GetActiveScene().path!=CourseScene)
            {
                if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
                EditorSceneManager.OpenScene(CourseScene);
            }
            var window=GetWindow<ResidenceLayoutEditor>(typeof(Editor).Assembly.GetType("UnityEditor.InspectorWindow"));
            window.titleContent=new GUIContent("样板房摆位");window.minSize=new Vector2(295,380);
            window.Show();window.Attach();window.FocusRoom();window.Focus();
        }
        void OnEnable()
        {
            titleContent=new GUIContent("样板房摆位");SceneView.duringSceneGui+=SceneTools;
            Undo.undoRedoPerformed+=RefreshPoses;EditorApplication.playModeStateChanged+=PlayChanged;
            EditorSceneManager.activeSceneChangedInEditMode+=SceneChanged;EditorApplication.delayCall+=Attach;
        }
        void OnDisable()
        {
            EditorApplication.delayCall-=Attach;SceneView.duringSceneGui-=SceneTools;Undo.undoRedoPerformed-=RefreshPoses;
            EditorApplication.playModeStateChanged-=PlayChanged;EditorSceneManager.activeSceneChangedInEditMode-=SceneChanged;ClearPreview();
        }
        void SceneChanged(Scene from,Scene to){ClearPreview();EditorApplication.delayCall+=Attach;}
        void PlayChanged(PlayModeStateChange change)
        {
            if(change==PlayModeStateChange.ExitingEditMode){if(plan)AssetDatabase.SaveAssetIfDirty(plan);ClearPreview();}
            if(change==PlayModeStateChange.EnteredEditMode)EditorApplication.delayCall+=Attach;
        }
        void ClearPreview()
        {
            if(root)DestroyImmediate(root);previews.Clear();
            foreach(var obj in hiddenRoofs)if(obj)SceneVisibilityManager.instance.Show(obj,false);
            hiddenRoofs.Clear();plan=null;app=null;
        }
        void Attach()
        {
            if(root||EditorApplication.isPlayingOrWillChangePlaymode||SceneManager.GetActiveScene().path!=CourseScene)return;
            app=FindObjectOfType<SpatialAtelier>();if(!app||!app.plan||!app.plan.Residence)return;
            plan=app.plan;catalog=app.catalogItems.ToDictionary(i=>i.id);
            root=new GameObject("样板房摆位 · 编辑器预览"){hideFlags=HideFlags.HideAndDontSave};
            foreach(var renderer in app.gameObject.scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<MeshRenderer>()))
            {
                var obj=renderer.gameObject;
                if(obj.layer!=8||renderer.bounds.center.y<2.7f||SceneVisibilityManager.instance.IsHidden(obj))continue;
                hiddenRoofs.Add(obj);SceneVisibilityManager.instance.Hide(obj,false);
            }
            foreach(var slot in plan.slots)
            {
                var item=catalog[slot.itemId];
                var obj=SpatialVisual.Copy(item,catalog["F06"],item.IsPlant,out _,2,1);
                obj.name=item.title;obj.transform.SetParent(root.transform,false);
                plan.surfaces.AddDetails(obj,slot.id,item.id);
                if(item.floorCover)obj.transform.localScale=SpatialVisual.CoverScale(item,plan.Size(item,slot.id));
                foreach(var c in obj.GetComponentsInChildren<Collider>(true))c.enabled=false;
                foreach(var t in obj.GetComponentsInChildren<Transform>(true))t.gameObject.hideFlags=HideFlags.HideAndDontSave;
                previews[slot.id]=obj;
            }
            RefreshPoses();
            Debug.Log("ATELIER_LAYOUT_READY 编辑模式已就绪 · "+plan.slots.Length+" 件陈设 · "+AssetDatabase.GetAssetPath(plan));
        }
        void RefreshPoses()
        {
            if(!plan)return;
            foreach(var slot in plan.slots)if(previews.TryGetValue(slot.id,out var obj)&&obj)
                obj.transform.SetPositionAndRotation(slot.position,Quaternion.Euler(0,slot.yaw,0));
            Repaint();SceneView.RepaintAll();
        }
        void FocusRoom()
        {
            if(!plan)return;var view=SceneView.lastActiveSceneView??GetWindow<SceneView>();
            var area=plan.rooms[room].floor;
            view.orthographic=true;
            view.LookAtDirect(new Vector3(area.center.x,.3f,area.center.y),Quaternion.Euler(90,0,0),Mathf.Max(area.height,area.width)*.57f);
            if(UnityEditor.Tools.current!=Tool.Rotate)UnityEditor.Tools.current=Tool.Move;
            view.Repaint();
        }
        void OnGUI()
        {
            if(!plan){EditorGUILayout.HelpBox("打开 LivingAtelier_V3 并停止播放后可以编辑。",MessageType.Info);if(GUILayout.Button("进入样板房摆位"))Open();return;}
            EditorGUILayout.LabelField("样板房家具摆位",EditorStyles.boldLabel);
            EditorGUI.BeginChangeCheck();room=GUILayout.Toolbar(room,new[]{"一 · 会客厅","二 · 书房","三 · 家庭区"});
            if(EditorGUI.EndChangeCheck()){selected=plan.slots.First(s=>s.room==room).id;scroll=Vector2.zero;FocusRoom();}
            EditorGUILayout.HelpBox("先选家具，再在左侧 Scene 里拖箭头移动。W 移动，E 旋转。第三间以实体预排，游戏开场显示虚影。",MessageType.Info);
            using(new EditorGUILayout.HorizontalScope())
            {
                if(GUILayout.Button("移动  W"))UnityEditor.Tools.current=Tool.Move;
                if(GUILayout.Button("旋转  E"))UnityEditor.Tools.current=Tool.Rotate;
                if(GUILayout.Button("俯视这间房"))FocusRoom();
            }
            var slot=plan.Slot(selected);
            if(slot==null||slot.room!=room){slot=plan.slots.First(s=>s.room==room);selected=slot.id;}
            scroll=EditorGUILayout.BeginScrollView(scroll,GUILayout.MaxHeight(320));
            foreach(var entry in plan.slots.Where(s=>s.room==room))
            {
                var label=catalog[entry.itemId].title+"    "+entry.id;
                if(GUILayout.Toggle(entry.id==selected,label,EditorStyles.miniButton)&&entry.id!=selected)
                {selected=entry.id;SceneView.RepaintAll();}
            }
            EditorGUILayout.EndScrollView();
            EditorGUILayout.LabelField(catalog[slot.itemId].title+"　·　"+slot.id,EditorStyles.boldLabel);
            EditorGUI.BeginChangeCheck();
            var pos=EditorGUILayout.DelayedFloatField("左右 X（米）",slot.position.x);
            var depth=EditorGUILayout.DelayedFloatField("前后 Z（米）",slot.position.z);
            float height=slot.position.y,angle=slot.yaw;
            if(!string.IsNullOrEmpty(slot.wallId))height=EditorGUILayout.DelayedFloatField("挂墙高度（米）",height);
            else angle=EditorGUILayout.DelayedFloatField("朝向 Y（度）",angle);
            if(EditorGUI.EndChangeCheck())Move(slot,new Vector3(pos,height,depth),angle);
            if(GUILayout.Button("保存摆位并检查",GUILayout.Height(32)))SaveLayout();
            if(!string.IsNullOrEmpty(message))EditorGUILayout.HelpBox(message,warning?MessageType.Warning:MessageType.Info);
        }
        void SceneTools(SceneView view)
        {
            if(!plan||!root||EditorApplication.isPlayingOrWillChangePlaymode)return;
            var slot=plan.Slot(selected);if(slot==null)return;
            foreach(var s in plan.slots.Where(s=>s.room==room&&s.id!=selected))
            {
                var point=s.position+Vector3.up*Mathf.Min(catalog[s.itemId].height+.05f,1.9f);
                float radius=HandleUtility.GetHandleSize(point)*.055f;Handles.color=new Color(.24f,.69f,.75f);
                if(Handles.Button(point,view.camera.transform.rotation,radius,radius,Handles.DotHandleCap)){selected=s.id;Repaint();}
            }
            Handles.color=Color.white;Handles.Label(slot.position+Vector3.up*.09f,catalog[slot.itemId].title);
            EditorGUI.BeginChangeCheck();var position=slot.position;float angle=slot.yaw;
            if(UnityEditor.Tools.current==Tool.Rotate&&string.IsNullOrEmpty(slot.wallId))
                angle=Handles.Disc(Quaternion.Euler(0,slot.yaw,0),position,Vector3.up,HandleUtility.GetHandleSize(position)*.78f,false,1f).eulerAngles.y;
            else position=Handles.PositionHandle(position,Quaternion.identity);
            if(EditorGUI.EndChangeCheck())Move(slot,position,angle);
        }
        void Move(TargetSlot slot,Vector3 position,float yaw)
        {
            var wall=plan.surfaces.Wall(slot.wallId);
            if(wall!=null){position=wall.At(wall.U(position),position.y);yaw=wall.Angle;}
            else if(slot.onSupport){var host=plan.Slot(slot.parentSlot);position.y=host.position.y+plan.surfaces.Top(host.itemId).patches[0].y;}
            else position.y=0;
            if((position-slot.position).sqrMagnitude<.00000001f&&Mathf.Abs(Mathf.DeltaAngle(slot.yaw,yaw))<.001f)return;
            Undo.RecordObject(plan,"调整"+catalog[slot.itemId].title);var turn=Quaternion.Euler(0,yaw-slot.yaw,0);
            foreach(var pot in plan.slots.Where(s=>s.onSupport&&s.parentSlot==slot.id))
            {pot.position=position+turn*(pot.position-slot.position);pot.yaw=Mathf.Repeat(pot.yaw+yaw-slot.yaw,360);}
            slot.position=position;slot.yaw=Mathf.Repeat(yaw,360);EditorUtility.SetDirty(plan);
            warning=false;message="已调整。完成后点击「保存摆位并检查」。";RefreshPoses();
        }
        void SaveLayout()
        {
            AssetDatabase.SaveAssetIfDirty(plan);warning=false;message="摆位已保存。播放和下次构建都会使用这份坐标。";
            try
            {
                foreach(var s in plan.slots.Where(s=>s.room==2&&!s.onSupport&&string.IsNullOrEmpty(s.wallId)))
                {
                    var d=catalog[s.itemId];string error=plan.PracticeFloorError(s.position,plan.Size(d,s.id),s.yaw,d.floorCover);
                    if(error!=null)throw new System.IO.InvalidDataException(d.title+" · "+error);
                }
                var doc=GardenStorage.Empty();plan.PrepareResidence(doc,catalog,includePractice:true);
                SpatialStorage.Parse(JsonUtility.ToJson(doc),plan,catalog);
            }
            catch(Exception e){warning=true;message="坐标已保存。要让玩家能安装，请调整下面的位置。\n"+e.Message;}
            Repaint();
        }
    }
}
