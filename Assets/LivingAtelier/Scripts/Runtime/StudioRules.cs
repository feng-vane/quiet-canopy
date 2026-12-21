using System;
using System.Collections.Generic;
using UnityEngine;

namespace Atelier
{
    public static class StudioRules
    {
        public const int MaxPieces=14, MaxPlants=8;
        public const float Grid=.1f, Turn=15f;
        // Positions describe the soil surface in metres. Court slots never move.
        public static readonly Dictionary<string,Vector3> Court = new Dictionary<string,Vector3>
        {
            {"Court-West",new Vector3(-1.74f,.43f,1.28f)},
            {"Court-South",new Vector3(-.95f,.43f,-.10f)},
            {"Court-East",new Vector3(1.25f,.43f,1.56f)}
        };
        public static Vector3 Socket(Piece p, ItemDefinition def, int index)
        {
            return p.position + Quaternion.Euler(0,p.rotationY,0)*def.sockets[index];
        }
        public static bool SocketIndex(string slot,out int index)
        {
            index=-1;
            return slot!=null && slot.StartsWith("S") && int.TryParse(slot.Substring(1),out index) && index>=0 && slot=="S"+index;
        }
        // The court/high strip wins first, then intermediate clerestory, then shade.
        public static float Zone(Vector3 p) => p.x<=4.65f ? .85f : p.x<=6.45f ? .55f : .25f;
        public static float Effective(float zone, bool inScreen, float openness) =>
            Mathf.Clamp01(zone-(inScreen?.25f*(1-Mathf.Clamp01(openness)):0));
        public static bool Suitable(float light,Vector2 range) => light>=range.x-.00001f && light<=range.y+.00001f;
        public static float PlantLight(Plant plant,DesignDocument state,Dictionary<string,ItemDefinition> catalog)
        {
            if(string.IsNullOrEmpty(plant.parentFurnitureInstanceId))return Zone(Court[plant.socketId]);
            var p=state.Piece(plant.parentFurnitureInstanceId);
            SocketIndex(plant.socketId,out int i);
            return Effective(Zone(Socket(p,catalog[p.itemId],i)),p.itemId=="F04",p.screenOpenness);
        }
        public static int Grow(DesignDocument state,Dictionary<string,ItemDefinition> catalog,out int dry,out int shade)
        {
            return GrowWithLight(state,catalog,p=>PlantLight(p,state,catalog),out dry,out shade);
        }
        public static int GrowWithLight(DesignDocument state,Dictionary<string,ItemDefinition> catalog,Func<Plant,float> light,out int dry,out int shade)
        {
            int grown=0;dry=0;shade=0;
            foreach(var p in state.placedPlants)
            {
                if(p.stage==GrowthStage.Mature)continue;
                if(!Suitable(light(p),catalog[p.plantId].preferredLight)){shade++;continue;}
                if(!p.wateredSinceLastGrowth){dry++;continue;}
                p.stage++;p.wateredSinceLastGrowth=false;grown++;
            }
            return grown;
        }
        static Vector2[] Axes(float yaw)
        {
            float a=yaw*Mathf.Deg2Rad;
            return new[]{new Vector2(Mathf.Cos(a),-Mathf.Sin(a)),new Vector2(Mathf.Sin(a),Mathf.Cos(a))};
        }
        // Separating-axis test on oriented floor footprints. Collision includes material
        // thickness and a small clearance. Ground, ghost and the original move are excluded.
        static float Radius(Vector2 axis,Vector2[] dirs,Vector2 size) =>
            .5f*(Mathf.Abs(Vector2.Dot(axis,dirs[0]))*size.x+Mathf.Abs(Vector2.Dot(axis,dirs[1]))*size.y);
        public static bool Overlap(Vector2 delta,Vector2 a,float angleA,Vector2 b,float angleB)
        {
            var u=Axes(angleA);var v=Axes(angleB);
            foreach(var axis in new[]{u[0],u[1],v[0],v[1]})
                if(Mathf.Abs(Vector2.Dot(delta,axis))>=Radius(axis,u,a)+Radius(axis,v,b)+.025f)return false;
            return true;
        }
        public static string Placement(Piece p,DesignDocument state,Dictionary<string,ItemDefinition> catalog)
        {
            var size=catalog[p.itemId].footprint;var dirs=Axes(p.rotationY);
            float ex=Radius(Vector2.right,dirs,size),ez=Radius(Vector2.up,dirs,size);
            if(p.position.y!=0 || p.position.x-ex<2.80f || p.position.x+ex>8.42f || p.position.z-ez< -4.60f || p.position.z+ez>4.90f)
                return "超出设计区，请把物品移到设计区地面并留出通道。";
            if(p.position.z-ez<-.02f && p.position.z+ez>-.92f && p.position.x-ex<4.07f)
                return "这里是入口通道，请换一个位置。";
            if(state.Piece(p.instanceId)==null && state.placedFurniture.Count>=MaxPieces)return "最多可摆放 14 件家具，请先移除一件。";
            foreach(var other in state.placedFurniture)
            {
                if(other.instanceId==p.instanceId)continue;
                var d=p.position-other.position;
                if(Overlap(new Vector2(d.x,d.z),size,p.rotationY,catalog[other.itemId].footprint,other.rotationY))
                    return "这个位置已有家具，请移到空处。";
            }
            return null;
        }
    }
}
