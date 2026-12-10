using System.Collections.Generic;
using UnityEngine;
namespace FastFoodPrototype
{
    public sealed class PunkCrew:MonoBehaviour
    {
        public CityLifeController city;public readonly List<PunkActor> actors=new List<PunkActor>();
        float nextSpawn,nextAction;
        void Update()
        {
            if(!city||!city.Ready)return;
            bool active=city.IsDisrupting&&city.data.escalation>=2;
            if(!active){if(actors.Count>0)Clear();return;}
            if(city.blockade&&city.blockade.Busy||city.punk.talkable.InConversation)return;
            if(actors.Count==0&&Time.time>=nextSpawn){nextSpawn=Time.time+5;Spawn();}
            if(Time.time<nextAction)return;nextAction=Time.time+city.damageInterval;
            foreach(var punk in actors)if(punk){var action=punk.GetComponent<PunkActions>();if(!action.Scare())action.Smash();}
        }
        public void Spawn()
        {
            if(actors.Count>0||!city.config||!city.config.punkPrefab)return;
            for(int i=0;i<2;i++)
            {
                var go=Instantiate(city.config.punkPrefab,transform);go.name="Đồng bọn Punk "+(i+1);
                var punk=go.GetComponent<PunkActor>();if(!punk)punk=go.AddComponent<PunkActor>();punk.Initialize(city);punk.IsCrew=true;punk.talkable.displayName=go.name;punk.talkable.canChat=false;
                go.SetActive(true);
                if(!punk.motor.Place(city.day.customers.entrance+Vector3.back*2+Vector3.right*(i==0?-1.2f:1.2f))){go.SetActive(false);Destroy(go);continue;}
                var action=go.AddComponent<PunkActions>();action.city=city;action.actor=punk;actors.Add(punk);
            }
        }
        public void Clear(){foreach(var punk in actors)if(punk){punk.GetComponent<PunkActions>().Cancel();punk.motor.Halt();punk.gameObject.SetActive(false);Destroy(punk.gameObject);}actors.Clear();}
        void OnDisable(){Clear();}
    }
}
