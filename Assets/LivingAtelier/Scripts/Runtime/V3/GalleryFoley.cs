using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Atelier.V2
{
    internal sealed class GalleryFoley
    {
        readonly Dictionary<string,AudioClip> clips;
        readonly AudioSource[] voices=new AudioSource[6];
        readonly AudioSource water;
        int next;
        public GalleryFoley(Transform root)
        {
            clips=Resources.LoadAll<AudioClip>("GalleryFoley").ToDictionary(c=>c.name);
            for(int i=0;i<voices.Length;i++)voices[i]=Source(root,"器物接触");
            water=Source(root,"水流落土");water.clip=clips["pour"];water.loop=true;water.volume=.29f;
        }

        static AudioSource Source(Transform root,string name)
        {
            var source=new GameObject(name).AddComponent<AudioSource>();source.transform.SetParent(root,false);
            source.playOnAwake=false;source.spatialBlend=.78f;source.dopplerLevel=0;source.minDistance=1.6f;source.maxDistance=15;
            return source;
        }

        internal static string Surface(ItemDefinition item,bool lifting)
        {
            if(item.IsPlant)return lifting?"leaf":"clay";
            if(item.floorCover)return "linen";
            switch(item.id)
            {
                case "F01":case "F07":case "F10":case "F13":return lifting?"linen":"wood";
                case "F06":return "clay";
                case "F02":case "F12":case "X03":case "X04":return "stone";
                case "F14":return lifting?"glass":"steel";
                case "F05":case "X02":return "steel";
                default:return "wood";
            }
        }
        public void Contact(ItemDefinition item,Vector3 at,bool lifting)
        {
            Play(Surface(item,lifting),at,lifting?.33f:.50f);
        }
        public void Play(string key,Vector3 at,float volume)
        {
            var source=voices[next];next=(next+1)%voices.Length;
            source.Stop();source.clip=clips[key];source.transform.position=at;
            source.pitch=UnityEngine.Random.Range(.94f,1.05f);source.volume=volume;source.Play();
        }
        public void Pour(Vector3 at)
        {
            water.transform.position=at;if(!water.isPlaying)water.Play();
        }
        public void StopWater(){if(water.isPlaying)water.Stop();}
    }
}
