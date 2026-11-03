using System.Linq;
using UnityEngine;
using UnityEngine.AI;
using Unity.AI.Navigation;
namespace FastFoodPrototype
{
    public sealed class CustomerDirector : MonoBehaviour
    {
        public ShopDay day; public GameObject visualPrefab; public TMPro.TMP_FontAsset font;
        public TownPedestrians town; public NavMeshSurface surface; public Vector3 entrance = new Vector3(-2.7f,.1f,-.3f);
        public Vector3[] queues = { new Vector3(-5,.1f,15.6f), new Vector3(-2.5f,.1f,15.6f), new Vector3(0,.1f,15.6f) };
        public int burgerPrice = 42; public float spawnInterval = 24, patienceSeconds = 150;
        public CustomerActor[] actors = new CustomerActor[3];
        float spawnClock = 3; bool navigationReady;
        public int ActiveCount => actors.Count(a=>a);
        public string OrderSummary => string.Join("  |  ",actors.Select((a,i)=>a ? $"Mâm {i+1}: {(a.IsWaiting ? a.order.Summary+" · $"+a.order.Price : "khách đang tới/rời quán")}" : $"Mâm {i+1}: trống"));
        public int NavigationVersion { get; private set; }
        public void InvalidateNavigation() { navigationReady = false; }
        public bool EnsureNavigation()
        {
            if (navigationReady) return true;
            Physics.SyncTransforms();
            // Bounds proxies avoid requiring Read/Write on third-party FBX meshes at runtime.
            var region=new Bounds(new Vector3(-3.75f,1.4f,12),new Vector3(32,3.2f,44));
            var sources=new System.Collections.Generic.List<NavMeshBuildSource>{new NavMeshBuildSource{shape=NavMeshBuildSourceShape.Box,transform=Matrix4x4.TRS(new Vector3(-3.75f,0,12),Quaternion.identity,Vector3.one),size=new Vector3(32,.2f,44),area=0}};
            foreach(var c in FindObjectsByType<Collider>(FindObjectsSortMode.None))
            {
                var b=c.bounds;
                if(!c.enabled||c.isTrigger||c.gameObject.layer==2||!b.Intersects(region)||b.max.y<=.4f||b.min.y>2.6f||b.size.x<.1f||b.size.z<.1f||c.GetComponentInParent<StockSlot>()||c.GetComponentInParent<InteractiveDoor>()||c.name.Contains("Entrance")||c.name.Contains("DoorFrame")||c.name.Contains("Door Frame"))continue;
                sources.Add(new NavMeshBuildSource{shape=NavMeshBuildSourceShape.Box,transform=Matrix4x4.TRS(b.center,Quaternion.identity,Vector3.one),size=b.size,area=1});
            }
            // The kit entrance is a single mesh with holes; preserve its two staggered openings instead of boxing the holes shut.
            foreach(var wall in new[]{new Vector4(-3.575f,1.25f,.35f,.27f),new Vector4(-.375f,1.25f,3.25f,.27f),new Vector4(-2.125f,3.75f,3.25f,.42f),new Vector4(1.08f,3.75f,.34f,.42f)})
                sources.Add(new NavMeshBuildSource{shape=NavMeshBuildSourceShape.Box,transform=Matrix4x4.TRS(new Vector3(wall.x,1.5f,wall.y),Quaternion.identity,Vector3.one),size=new Vector3(wall.z,3,wall.w),area=1});
            var settings=NavMesh.GetSettingsByID(surface.agentTypeID);settings.agentRadius=.28f;settings.agentHeight=1.8f;settings.agentClimb=.25f;settings.overrideVoxelSize=true;settings.voxelSize=.1f;
            var data=NavMeshBuilder.BuildNavMeshData(settings,sources,region,Vector3.zero,Quaternion.identity);
            surface.RemoveData();if(surface.navMeshData)Destroy(surface.navMeshData);surface.navMeshData=data;surface.AddData();NavigationVersion++;
            if (!NavMesh.SamplePosition(entrance,out var start,2,NavMesh.AllAreas)) return false;
            for(int i=0;i<queues.Length;i++)
            {
                if(!NavMesh.SamplePosition(queues[i],out var end,1.8f,NavMesh.AllAreas))return false;
                var path=new NavMeshPath(); if(!NavMesh.CalculatePath(start.position,end.position,NavMesh.AllAreas,path)||path.status!=NavMeshPathStatus.PathComplete)return false;
                queues[i]=end.position;
            }
            entrance=start.position; navigationReady=true; return true;
        }
        void Update()
        {
            if(!day.ready || !day.shop.IsOpen || day.Hour>=22 || day.Hour<6)return;
            spawnClock-=Time.deltaTime;if(spawnClock>0)return;spawnClock=spawnInterval;if(town&&town.isActiveAndEnabled)town.SendCustomer();else Spawn();
        }
        public CustomerActor Spawn(int desired=-1)
        {
            if(!day.shop.IsOpen||!EnsureNavigation())return null;
            int slot=desired>=0?desired:System.Array.FindIndex(actors,a=>!a);
            if(slot<0||slot>=actors.Length||actors[slot])return null;
            var go=new GameObject("Khách / Burger / Mâm "+(slot+1));go.layer=2;go.transform.SetParent(transform);go.transform.position=entrance;
            var visual=Instantiate(visualPrefab,go.transform);visual.transform.localPosition=Vector3.zero;
            foreach(var c in visual.GetComponentsInChildren<Collider>())Destroy(c);
            var agent=go.AddComponent<NavMeshAgent>();agent.radius=.27f;agent.height=1.75f;agent.speed=1.8f;agent.acceleration=7;agent.stoppingDistance=.12f;agent.angularSpeed=360;agent.obstacleAvoidanceType=ObstacleAvoidanceType.HighQualityObstacleAvoidance;
            var actor=go.AddComponent<CustomerActor>();actor.director=this;actor.slot=slot;actor.agent=agent;actor.patience=patienceSeconds;
            if(MealService.Current)MealService.Current.AssignOrder(actor);
            foreach(var door in FindObjectsByType<InteractiveDoor>(FindObjectsSortMode.None).Where(d=>d.transform.position.z<10))door.SetOpen(true);
            var labelGo=new GameObject("Order speech");labelGo.transform.SetParent(go.transform,false);labelGo.transform.localPosition=new Vector3(0,2.12f,0);
            actor.label=labelGo.AddComponent<TMPro.TextMeshPro>();actor.label.font=font;actor.label.fontSize=14;actor.label.alignment=TMPro.TextAlignmentOptions.Center;actor.label.rectTransform.sizeDelta=new Vector2(24,7);actor.label.transform.localScale=Vector3.one*.12f;
            actor.label.text="Tới gọi món";actors[slot]=actor;agent.SetDestination(queues[slot]);return actor;
        }
        public void EndService()
        { if(town)town.Clear();foreach(var a in actors)if(a){if(!a.leaving)day.missed++;a.gameObject.SetActive(false);Destroy(a.gameObject);}actors=new CustomerActor[3]; }
        public void ClearForLoad() { if(town)town.Clear();foreach(var a in actors)if(a){a.gameObject.SetActive(false);Destroy(a.gameObject);}actors=new CustomerActor[3]; }
        public string GreetNearest()
        { var a=actors.FirstOrDefault(c=>c&&c.IsWaiting);return a ? "Khách: Cho tôi "+a.order.Summary+". Mâm "+(a.slot+1)+" · $"+a.order.Price : "Chưa có khách đang chờ gọi món."; }
    }
}
