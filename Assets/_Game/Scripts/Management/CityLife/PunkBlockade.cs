using System;
using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;
namespace FastFoodPrototype
{
    [Serializable] public sealed class PunkBlockadeSave {public int loads;public bool ordered,cleared;}
    public sealed class PunkBlockade:MonoBehaviour
    {
        public CityLifeController city;public CleaningSpot spot;
        public PunkBlockadeSave data=new PunkBlockadeSave();
        public Vector3 Gate {get;private set;}
        public bool Busy {get;private set;}
        public bool IsBlocking=>data.loads>0&&!data.cleared;
        GameObject pile,source,visual,bundle;BoxCollider barrier;NavMeshObstacle obstacle;Material material;Coroutine routine;
        public void Initialize(CityLifeController owner)
        {
            city=owner;Gate=city.day.customers.entrance+Vector3.forward*1.05f;
            var door=FindObjectsByType<InteractiveDoor>(FindObjectsSortMode.None).OrderBy(d=>Vector3.Distance(d.transform.position,Gate)).FirstOrDefault();
            if(door&&door.TryGetPassage(out var opening))Gate=new Vector3(opening.center.x,city.day.customers.entrance.y,opening.center.z-.55f);
            var catalog=BuildSystem.Current?BuildSystem.Current.catalog:null;var brick=catalog?catalog.materials.FirstOrDefault(m=>m.id=="brick"):null;
            material=new Material(Shader.Find("Universal Render Pipeline/Lit"));material.color=brick!=null?brick.color:new Color(.67f,.29f,.21f);
            pile=new GameObject("Punk / Gạch chặn cổng");pile.transform.SetParent(transform);pile.transform.position=Gate;
            spot=pile.AddComponent<CleaningSpot>();spot.id="punk-blockade";spot.stationName="Gạch chặn cổng";spot.kind=CleaningKind.Sweep;spot.approach=Gate+Vector3.forward*1.15f;
            barrier=pile.AddComponent<BoxCollider>();barrier.center=Vector3.up*.35f;barrier.size=new Vector3(1.6f,.7f,.55f);barrier.enabled=false;
            obstacle=pile.AddComponent<NavMeshObstacle>();obstacle.shape=NavMeshObstacleShape.Box;obstacle.center=barrier.center;obstacle.size=barrier.size;obstacle.carving=true;obstacle.enabled=false;
            city.day.tasks.cleaning=city.day.tasks.cleaning.Concat(new[]{spot}).ToArray();
            source=new GameObject("Punk / Gạch ngoài đường");source.transform.SetParent(transform);source.transform.position=Gate+new Vector3(-3,0,-1.7f);
            MakeBricks(source.transform,12);source.SetActive(false);Refresh();
        }
        GameObject MakeBricks(Transform parent,int count)
        {
            var root=new GameObject("Chồng gạch đỏ");root.transform.SetParent(parent,false);
            for(int i=0;i<count;i++)
            {
                var go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.name="Viên gạch";go.layer=2;go.transform.SetParent(root.transform,false);
                go.transform.localScale=new Vector3(.38f,.16f,.24f);go.transform.localPosition=new Vector3((i%4-1.5f)*.39f,.08f+i/4*.17f,(i/4%2)*.08f);
                go.GetComponent<Renderer>().sharedMaterial=material;go.GetComponent<Collider>().enabled=false;Destroy(go.GetComponent<Collider>());
            }
            return root;
        }
        public bool Order()
        {
            if(data.ordered&&!data.cleared||Busy||!city.punk||!city.punk.gameObject.activeInHierarchy)return false;
            data=new PunkBlockadeSave{ordered=true};spot.dirt=0;routine=StartCoroutine(Build());return true;
        }
        IEnumerator Build()
        {
            Busy=true;source.SetActive(true);var punk=city.punk;var carry=punk.GetComponent<PunkCarry>();
            try
            {
                while(data.loads<3&&!data.cleared&&city.IsDisrupting)
                {
                    yield return punk.motor.WalkTo(source.transform.position+Vector3.back*.65f);
                    if(!punk.motor.Arrived)yield break;
                    bundle=new GameObject("Punk / Gạch đang mang");bundle.transform.position=source.transform.position;MakeBricks(bundle.transform,4).transform.localScale=Vector3.one*.5f;
                    yield return carry.PickUp(bundle.transform);
                    if(!carry.Held){Destroy(bundle);yield break;}
                    yield return punk.motor.WalkTo(Gate+Vector3.back*.85f);
                    if(!punk.motor.Arrived){carry.Drop(source.transform.position);Destroy(bundle);yield break;}
                    yield return carry.Place(Gate);Destroy(bundle);data.loads++;Refresh(false);
                }
                if(data.loads>0){spot.Mark();Refresh();city.Tell("Punk đã chặn cổng bằng gạch. Nhấn E để dọn hoặc giao nhân viên Dọn dẹp.");}
            }
            finally{Busy=false;routine=null;Cleanup();}
        }
        void Refresh(bool block=true)
        {
            if(visual){visual.SetActive(false);Destroy(visual);}visual=IsBlocking?MakeBricks(pile.transform,data.loads*4):null;
            barrier.enabled=IsBlocking&&block;obstacle.enabled=barrier.enabled;Physics.SyncTransforms();if(city.day.customers)city.day.customers.InvalidateNavigation();
        }
        void Update()
        {
            if(!Busy&&IsBlocking&&!spot.IsDirty){data.cleared=true;Refresh();city.Tell("Đã dọn gạch, cổng quán thông thoáng trở lại.");}
        }
        void Cleanup(){if(source)source.SetActive(false);var carry=city&&city.punk?city.punk.GetComponent<PunkCarry>():null;if(carry&&carry.Held)carry.Drop(source?source.transform.position:Gate);if(bundle){bundle.SetActive(false);Destroy(bundle);bundle=null;}}
        public void Cancel()
        {
            if(routine!=null)StopCoroutine(routine);routine=null;Busy=false;Cleanup();
            if(data.loads>0&&!data.cleared){spot.Mark();Refresh();}
        }
        public PunkBlockadeSave Capture()=>JsonUtility.FromJson<PunkBlockadeSave>(JsonUtility.ToJson(data));
        public void Restore(PunkBlockadeSave saved)
        {
            Cancel();data=saved??new PunkBlockadeSave();data.loads=Mathf.Clamp(data.loads,0,3);spot.dirt=IsBlocking?1:0;Refresh();
        }
        void OnDestroy(){if(routine!=null)StopCoroutine(routine);Cleanup();if(material)Destroy(material);}
    }
}
