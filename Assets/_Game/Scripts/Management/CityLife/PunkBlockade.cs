using System;
using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;
namespace FastFoodPrototype
{
    [Serializable] public sealed class PunkBlockadeSave {public int loads,crateDay;public bool ordered,cleared,crateMoved;public Vector3 cratePosition;}
    public sealed class PunkBlockade:MonoBehaviour
    {
        public CityLifeController city;public CleaningSpot spot;
        public PunkBlockadeSave data=new PunkBlockadeSave();
        public Vector3 Gate {get;private set;}
        public bool Busy {get;private set;}
        public bool BricksBlocking=>data.loads>0&&!data.cleared;
        public IUHPushable Crate {get;private set;}
        public bool CrateBlocking=>Crate&&Crate.GetComponent<BoxCollider>().bounds.Intersects(new Bounds(Gate+Vector3.up*.6f,new Vector3(.5f,1.2f,1.3f)));
        public bool IsBlocking=>BricksBlocking||CrateBlocking;
        GameObject pile,source,visual,bundle;BoxCollider barrier;NavMeshObstacle obstacle;Material material;Coroutine routine;
        Vector3 crateHome,lastCrate;float nextNavigation;bool wasCrateBlocking,pushingCrate;
        public void Initialize(CityLifeController owner)
        {
            city=owner;Gate=city.day.customers.entrance+Vector3.forward*1.05f;
            var door=FindObjectsByType<InteractiveDoor>(FindObjectsSortMode.None).OrderBy(d=>Vector3.Distance(d.transform.position,Gate)).FirstOrDefault();
            if(door&&door.TryGetPassage(out var opening))Gate=new Vector3(opening.center.x,city.day.customers.entrance.y,opening.center.z-.55f);
            Crate=FindObjectsByType<IUHPushable>(FindObjectsSortMode.None).OrderBy(c=>Vector3.Distance(c.transform.position,Gate)).FirstOrDefault();
            if(Crate){crateHome=lastCrate=Crate.transform.position;var nav=Crate.GetComponent<NavMeshObstacle>();if(!nav)nav=Crate.gameObject.AddComponent<NavMeshObstacle>();var box=Crate.GetComponent<BoxCollider>();nav.shape=NavMeshObstacleShape.Box;nav.center=box.center;nav.size=box.size;nav.carving=true;}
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
            data.ordered=true;data.cleared=false;data.loads=0;spot.dirt=0;routine=StartCoroutine(Build());return true;
        }
        public bool OrderCrate()
        {
            if(Busy||!Crate||Crate.reservedBy||data.crateDay==city.day.day||CrateBlocking||!city.punk||!city.punk.gameObject.activeInHierarchy||!city.IsDisrupting)return false;
            data.crateDay=city.day.day;routine=StartCoroutine(PushCrate());return true;
        }
        IEnumerator PushCrate()
        {
            Busy=true;pushingCrate=true;var punk=city.punk;Crate.reservedBy=punk.transform;
            try
            {
                // Đẩy ngang ở ngoài vỉa hè trước, rồi đẩy thẳng tới lối vào.
                var target=new Vector3(Gate.x,Crate.transform.position.y,Gate.z);
                foreach(var goal in new[]{new Vector3(target.x,target.y,Mathf.Min(Crate.transform.position.z,Gate.z-1.5f)),target})
                {
                    var direction=Vector3.ProjectOnPlane(goal-Crate.transform.position,Vector3.up);if(direction.magnitude<.05f)continue;direction.Normalize();
                    var bounds=Crate.GetComponent<BoxCollider>().bounds;float extent=Mathf.Abs(direction.x)*bounds.extents.x+Mathf.Abs(direction.z)*bounds.extents.z;
                    var stand=bounds.center-direction*(extent+.4f);stand.y=Gate.y;
                    yield return punk.motor.WalkTo(stand,true);if(!punk.motor.Arrived)yield break;
                    foreach(var door in FindObjectsByType<InteractiveDoor>(FindObjectsSortMode.None))if(Vector3.Distance(door.transform.position,Gate)<3)door.SetOpen(true);
                    yield return new WaitForSeconds(.7f);
                    punk.StartPush();punk.motor.agent.enabled=false;punk.transform.rotation=Quaternion.LookRotation(direction);float stuck=0,elapsed=0;
                    while(Vector3.ProjectOnPlane(goal-Crate.transform.position,Vector3.up).magnitude>.04f&&city.IsDisrupting&&elapsed<15)
                    {
                        float dt=Mathf.Min(Time.deltaTime,Vector3.Distance(goal,Crate.transform.position)/Mathf.Max(.1f,Crate.pushSpeed));elapsed+=Time.deltaTime;
                        bool blocked=Physics.CapsuleCastAll(punk.transform.position+Vector3.up*.35f,punk.transform.position+Vector3.up*1.55f,.23f,direction,Crate.pushSpeed*dt+.025f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)
                            .Any(h=>!h.transform.IsChildOf(punk.transform)&&!h.transform.IsChildOf(Crate.transform));
                        var before=Crate.transform.position;
                        if(!blocked&&Crate.TryPush(direction,dt,punk.transform)){punk.transform.position+=Crate.transform.position-before;data.crateMoved=true;stuck=0;}else stuck+=Time.deltaTime;
                        if(stuck>1)break;yield return null;
                    }
                    punk.StopPush();city.day.customers.InvalidateNavigation();city.day.customers.EnsureNavigation();punk.motor.Place(punk.transform.position);
                    if(Vector3.ProjectOnPlane(goal-Crate.transform.position,Vector3.up).magnitude>.15f)yield break;
                }
                if(CrateBlocking)yield return punk.motor.WalkTo(Gate+new Vector3(-1.8f,0,-2));
            }
            finally
            {
                punk.StopPush();punk.motor.Place(punk.transform.position);Crate.reservedBy=null;Busy=false;pushingCrate=false;routine=null;CrateChanged();
                if(CrateBlocking)city.Tell("Punk đẩy thùng chặn lối vào. Đến sát bên thùng, giữ Shift + W + chuột trái để đẩy ra.");
            }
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
            if(visual){visual.SetActive(false);Destroy(visual);}visual=BricksBlocking?MakeBricks(pile.transform,data.loads*4):null;
            barrier.enabled=BricksBlocking&&block;obstacle.enabled=barrier.enabled;Physics.SyncTransforms();if(city.day.customers)city.day.customers.InvalidateNavigation();
        }
        void Update()
        {
            if(!Busy&&BricksBlocking&&!spot.IsDirty){data.cleared=true;Refresh();city.Tell("Đã dọn gạch trước cổng.");}
            if(Crate&&(Crate.transform.position-lastCrate).sqrMagnitude>.0001f&&Time.time>=nextNavigation)CrateChanged();
        }
        void CrateChanged()
        {
            if(!Crate)return;Physics.SyncTransforms();data.crateMoved|=(Crate.transform.position-crateHome).sqrMagnitude>.0001f;data.cratePosition=lastCrate=Crate.transform.position;nextNavigation=Time.time+.3f;
            city.day.customers.InvalidateNavigation();bool blocking=CrateBlocking;
            if(wasCrateBlocking&&!blocking&&!Busy)city.Tell(BricksBlocking?"Thùng đã ra khỏi cửa. Cần dọn thêm gạch để thông cổng.":"Đã đẩy thùng ra, lối vào thông thoáng trở lại.");wasCrateBlocking=blocking;
        }
        void Cleanup(){if(source)source.SetActive(false);var carry=city&&city.punk?city.punk.GetComponent<PunkCarry>():null;if(carry&&carry.Held)carry.Drop(source?source.transform.position:Gate);if(bundle){bundle.SetActive(false);Destroy(bundle);bundle=null;}}
        public void Cancel()
        {
            if(routine!=null)StopCoroutine(routine);routine=null;Busy=false;Cleanup();
            if(pushingCrate){pushingCrate=false;city.punk.StopPush();city.punk.motor.Place(city.punk.transform.position);if(Crate)Crate.reservedBy=null;CrateChanged();}
            if(data.loads>0&&!data.cleared){spot.Mark();Refresh();}
        }
        public PunkBlockadeSave Capture(){if(Crate){data.crateMoved|=(Crate.transform.position-crateHome).sqrMagnitude>.0001f;data.cratePosition=Crate.transform.position;}return JsonUtility.FromJson<PunkBlockadeSave>(JsonUtility.ToJson(data));}
        public void Restore(PunkBlockadeSave saved)
        {
            Cancel();data=saved??new PunkBlockadeSave();data.loads=Mathf.Clamp(data.loads,0,3);spot.dirt=BricksBlocking?1:0;
            if(Crate){Crate.transform.position=data.crateMoved?data.cratePosition:crateHome;lastCrate=Crate.transform.position;wasCrateBlocking=CrateBlocking;}Refresh();
        }
        void OnDestroy(){if(routine!=null)StopCoroutine(routine);Cleanup();if(material)Destroy(material);}
    }
}
