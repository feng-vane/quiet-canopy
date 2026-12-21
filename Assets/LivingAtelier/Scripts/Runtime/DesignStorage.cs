using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace Atelier
{
    public static class DesignStorage
    {
        public static string SavePath => Path.Combine(Application.persistentDataPath,StudioVerification.Enabled?"Verification":"Designs","atelier.json");
        static void Require(bool condition,string message)
        {
            if(!condition)throw new InvalidDataException(message);
        }
        public static DesignDocument Parse(string json,Dictionary<string,ItemDefinition> catalog)
        {
            var token=JObject.Parse(json);
            Require((int?)token["schemaVersion"]==1 && (int?)token["sceneContentVersion"]==1,"存档版本与当前程序不兼容。");
            foreach(string key in new[]{"selectedCatalogIds","placedFurniture","placedPlants"})
                Require(token[key] is JArray,"存档数据不完整，缺少设计库、家具或植物清单。");
            var state=JsonUtility.FromJson<DesignDocument>(json);
            Require(state.environmentPresetId=="Morning" || state.environmentPresetId=="Dusk","存档中的观赏时间无法识别。");
            Require(state.wallFinishId=="Warm Plaster" || state.wallFinishId=="Soft Stone","存档中的墙面饰面无法识别。");
            var selections=new HashSet<string>();
            foreach(string id in state.selectedCatalogIds)Require(id!=null && catalog.ContainsKey(id) && selections.Add(id),"存档中的设计库条目无效。");
            Require(state.placedFurniture.Count<=StudioRules.MaxPieces && state.placedPlants.Count<=StudioRules.MaxPlants,"存档中的家具或植物数量超出上限。");
            var ids=new HashSet<string>();var occupied=new HashSet<string>();
            foreach(var p in state.placedFurniture)
            {
                Require(p!=null && !string.IsNullOrEmpty(p.instanceId) && ids.Add(p.instanceId),"存档中的家具编号为空或重复。");
                Require(p.itemId!=null && catalog.ContainsKey(p.itemId) && !catalog[p.itemId].IsPlant,"存档含有无法识别的家具。");
                Require(new[]{"Natural","Smoked","Chalk"}.Contains(p.materialVariantId),"存档中的材质无法识别。");
                Require(p.screenOpenness>=0 && p.screenOpenness<=1 && Finite(p.rotationY) && Finite(p.position.x) && Finite(p.position.z),"存档中有无效的位置或角度。");
                string invalid=StudioRules.Placement(p,state,catalog);
                Require(invalid==null,invalid);
            }
            foreach(var p in state.placedPlants)
            {
                Require(p!=null && !string.IsNullOrEmpty(p.instanceId) && ids.Add(p.instanceId),"存档中的植物编号为空或重复。");
                Require(p.plantId!=null && catalog.TryGetValue(p.plantId,out var def) && def.IsPlant,"存档含有无法识别的植物。");
                Require((int)p.stage>=0 && (int)p.stage<=2,"存档中的成长阶段无效。");
                bool court=string.IsNullOrEmpty(p.parentFurnitureInstanceId);
                if(court)Require(p.socketId!=null && StudioRules.Court.ContainsKey(p.socketId),"存档中的庭院种植位不存在。");
                else
                {
                    var parent=state.Piece(p.parentFurnitureInstanceId);
                    Require(parent!=null && StudioRules.SocketIndex(p.socketId,out int i) && i<catalog[parent.itemId].sockets.Length,"找不到植物所依附的家具或种植槽。");
                }
                Require(occupied.Add((p.parentFurnitureInstanceId??"")+"/"+p.socketId),"存档中有两株植物占用同一个种植位。");
            }
            return state;
        }
        static bool Finite(float x)=>!float.IsNaN(x)&&!float.IsInfinity(x);
        public static void Save(DesignDocument state,Dictionary<string,ItemDefinition> catalog,string path=null)
        {
            WriteVerified(JsonUtility.ToJson(state,true),path??SavePath,json=>Parse(json,catalog));
        }
        public static void WriteVerified(string json,string path,Action<string> validate)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));string tmp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
            try
            {
                File.WriteAllText(tmp,json);validate(File.ReadAllText(tmp));
                if(File.Exists(path))File.Replace(tmp,path,path+".bak");
                else try{File.Move(tmp,path);}catch(IOException) when(File.Exists(path)){File.Replace(tmp,path,path+".bak");}
            }
            finally{if(File.Exists(tmp))File.Delete(tmp);}
        }
        public static DesignDocument Load(Dictionary<string,ItemDefinition> catalog,string path=null) =>
            Parse(File.ReadAllText(path??SavePath),catalog);
    }
}
