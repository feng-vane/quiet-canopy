using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Atelier
{
    [Serializable] public class Piece
    {
        public string instanceId, itemId, targetSlot;
        public string designSlot;
        public string VisualSlot=>string.IsNullOrEmpty(targetSlot)?designSlot:targetSlot;
        public Vector3 position;
        public float rotationY;
        public string materialVariantId = "Natural";
        public bool lampEnabled = true;
        public float screenOpenness = .85f;
        public Cultivation cultivation;
        public bool tapOn;
        public string wallId;
        public bool showroom;
    }
    public enum GrowthStage { Seedling, Developing, Mature }
    [Serializable] public class Plant
    {
        public string instanceId, plantId, parentFurnitureInstanceId, socketId, targetSlot;
        public bool onFloor;
        public bool onSurface;
        public Vector3 position;
        public float rotationY;
        public GrowthStage stage;
        public bool wateredSinceLastGrowth;
        public Cultivation cultivation;
    }
    [Serializable] public class DesignDocument
    {
        public int schemaVersion = 1, sceneContentVersion = 1;
        public List<string> selectedCatalogIds = new List<string>();
        public string environmentPresetId = "Morning", wallFinishId = "Warm Plaster";
        public List<Piece> placedFurniture = new List<Piece>();
        public List<Plant> placedPlants = new List<Plant>();
        public GardenJournal garden;
        public bool surfaceEdition,surfaceGuideSeen,surfaceLessonDone;
        public bool residencePrepared,practiceMoved,practicePlanted;
        public int roomLayout;
        public int previouslyOpened;
        public List<string> completedPortableTargets=new List<string>();
        public List<Piece> reservedRoomPieces=new List<Piece>();
        public List<Plant> reservedRoomPlants=new List<Plant>();
        public DesignDocument Copy() => JsonUtility.FromJson<DesignDocument>(JsonUtility.ToJson(this));
        public Piece Piece(string id) => placedFurniture.Find(p=>p.instanceId==id);
        public Plant Plant(string id) => placedPlants.Find(p=>p.instanceId==id);
        public void Remove(string id)
        {
            placedPlants.RemoveAll(p=>p.instanceId==id || p.parentFurnitureInstanceId==id);
            placedFurniture.RemoveAll(p=>p.instanceId==id);
        }
    }
    public sealed class DesignHistory
    {
        readonly List<DesignDocument> snapshots = new List<DesignDocument>();
        public int Count => snapshots.Count;
        public void Record(DesignDocument state)
        {
            if(snapshots.Count>=20) snapshots.RemoveAt(0);
            snapshots.Add(state.Copy());
        }
        public DesignDocument Pop()
        {
            if(Count==0) return null;
            var state=snapshots[Count-1];
            snapshots.RemoveAt(Count-1);
            return state;
        }
        public void Clear()=>snapshots.Clear();
    }
}
