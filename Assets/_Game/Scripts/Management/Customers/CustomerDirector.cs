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
        public Vector2 patienceRange = new Vector2(20, 50);
        public CustomerMotionSet customerMotions;
        public CustomerSeat[] seats = new CustomerSeat[0];
        public RuntimeAnimatorController walkingController;
        public CookingMotionLibrary cookingMotions;
        public float diningSeconds=11;
        public CustomerActor[] actors = new CustomerActor[3];
        float spawnClock = 3; bool navigationReady;
        // Khu chỉ dành cho nhân viên (bếp sau quầy, văn phòng, kho, sân sau, mọi cửa phụ): NavMesh đánh dấu area 3,
        // khách đi với areaMask bỏ area này -> chỉ ra vào bằng cổng chính, không đi xuyên bếp khi bỏ về.
        public const int StaffOnlyArea = 3;
        public static int CustomerAreaMask => NavMesh.AllAreas & ~(1 << StaffOnlyArea);
        public float staffOnlyFromZ = 16.25f;
        static bool IsEntranceDoor(InteractiveDoor door) { for (var t = door.transform; t; t = t.parent) if (t.name.Contains("Entrance")) return true; return false; }
        void AddStaffOnlyZones(System.Collections.Generic.List<NavMeshBuildSource> sources, Bounds region, InteractiveDoor[] doors)
        {
            NavMeshBuildSource Zone(Vector3 center, Vector3 size) => new NavMeshBuildSource { shape = NavMeshBuildSourceShape.ModifierBox, transform = Matrix4x4.TRS(center, Quaternion.identity, Vector3.one), size = size, area = StaffOnlyArea };
            float depth = region.max.z - staffOnlyFromZ;
            if (depth > 0) sources.Add(Zone(new Vector3(region.center.x, 1.4f, staffOnlyFromZ + depth / 2), new Vector3(region.size.x + 2, 4, depth)));
            foreach (var door in doors)
            {
                if (!door || !door.isActiveAndEnabled || IsEntranceDoor(door) || !door.TryGetPassage(out var gap)) continue;
                bool alongX = gap.size.x >= gap.size.z;
                var size = alongX ? new Vector3(gap.size.x + .4f, 4, 1.6f) : new Vector3(1.6f, 4, gap.size.z + .4f);
                sources.Add(Zone(new Vector3(gap.center.x, 1.4f, gap.center.z), size));
            }
        }
        void Awake()
        {
            if(!customerMotions)customerMotions=Resources.Load<CustomerMotionSet>("CustomerMotions");
            if(!walkingController&&customerMotions)walkingController=customerMotions.walkingController;
            if(seats==null||seats.Length==0)seats=FindObjectsByType<CustomerSeat>(FindObjectsSortMode.None);
        }
        public int ActiveCount => GetComponentsInChildren<CustomerActor>().Length;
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
            var doors=FindObjectsByType<InteractiveDoor>(FindObjectsSortMode.None);
            foreach(var c in FindObjectsByType<Collider>(FindObjectsSortMode.None))
            {
                if(c.GetComponentInParent<FPSController>()||c.GetComponentInParent<NpcMotor>())continue;
                var b=c.bounds;
                if(!c.enabled||c.isTrigger||c.gameObject.layer==2||!b.Intersects(region)||b.max.y<=.4f||b.min.y>2.6f||b.size.x<.1f||b.size.z<.1f||c.GetComponentInParent<StockSlot>()||c.GetComponentInParent<InteractiveDoor>()||c.name.Contains("Entrance")||c.name.Contains("DoorFrame")||c.name.Contains("Door Frame"))continue;
                if(DoorwayNavigation.AddWallWithOpenings(c,doors,sources))continue;
                sources.Add(new NavMeshBuildSource{shape=NavMeshBuildSourceShape.Box,transform=Matrix4x4.TRS(b.center,Quaternion.identity,Vector3.one),size=b.size,area=1});
            }
            // The kit entrance is a single mesh with holes; preserve its two staggered openings instead of boxing the holes shut.
            foreach(var wall in new[]{new Vector4(-3.575f,1.25f,.35f,.27f),new Vector4(-.375f,1.25f,3.25f,.27f),new Vector4(-2.125f,3.75f,3.25f,.42f),new Vector4(1.08f,3.75f,.34f,.42f)})
                sources.Add(new NavMeshBuildSource{shape=NavMeshBuildSourceShape.Box,transform=Matrix4x4.TRS(new Vector3(wall.x,1.5f,wall.y),Quaternion.identity,Vector3.one),size=new Vector3(wall.z,3,wall.w),area=1});
            AddStaffOnlyZones(sources,region,doors);
            var settings=NavMesh.GetSettingsByID(surface.agentTypeID);settings.agentRadius=.28f;settings.agentHeight=1.8f;settings.agentClimb=.25f;settings.overrideVoxelSize=true;settings.voxelSize=.1f;
            var data=NavMeshBuilder.BuildNavMeshData(settings,sources,region,Vector3.zero,Quaternion.identity);
            surface.RemoveData();if(surface.navMeshData)Destroy(surface.navMeshData);surface.navMeshData=data;surface.AddData();NavigationVersion++;
            if (!NavMesh.SamplePosition(entrance,out var start,2,CustomerAreaMask)) return false;
            for(int i=0;i<queues.Length;i++)
            {
                if(!NavMesh.SamplePosition(queues[i],out var end,1.8f,CustomerAreaMask))return false;
                var path=new NavMeshPath(); if(!NavMesh.CalculatePath(start.position,end.position,CustomerAreaMask,path)||path.status!=NavMeshPathStatus.PathComplete)return false;
                queues[i]=end.position;
            }
            entrance=start.position; navigationReady=true; return true;
        }
        void Update()
        {
            if(!day.ready || !day.shop.IsOpen || day.Hour>=22 || day.Hour<6)return;
            if(CityLifeController.Current&&CityLifeController.Current.IsDisrupting)return;
            spawnClock-=Time.deltaTime;if(spawnClock>0)return;
            var reputation=day.GetComponent<CustomerReputation>();spawnClock=(reputation?reputation.NextArrivalSeconds(spawnInterval):spawnInterval*Random.Range(.8f,1.2f))/MenuPrices.DemandFactor();
            if(town&&town.isActiveAndEnabled)town.SendCustomer();else Spawn();
        }
        public CustomerActor Spawn(int desired=-1, GameObject arrivingVisual=null)
        {
            if(!day.shop.IsOpen||!customerMotions||!EnsureNavigation())return null;
            bool spawnedAtEntrance = !arrivingVisual;
            int slot=desired>=0?desired:System.Array.FindIndex(actors,a=>!a);
            if(slot<0||slot>=actors.Length||actors[slot])return null;
            var go=new GameObject("Khách / Burger / Mâm "+(slot+1));go.layer=2;go.transform.SetParent(transform);go.transform.position=entrance;
            if(!arrivingVisual&&town){var candidate=town.RandomCustomerPrefab();if(candidate)arrivingVisual=Instantiate(candidate,go.transform);}
            var visual=arrivingVisual?arrivingVisual:Instantiate(visualPrefab,go.transform);
            visual.transform.SetParent(go.transform,false);visual.transform.localPosition=visualPrefab.transform.localPosition;
            foreach(var c in visual.GetComponentsInChildren<Collider>())Destroy(c);
            var agent=go.AddComponent<NavMeshAgent>();agent.radius=.27f;agent.height=1.75f;agent.speed=1.8f;agent.acceleration=7;agent.stoppingDistance=.12f;agent.angularSpeed=360;agent.obstacleAvoidanceType=ObstacleAvoidanceType.HighQualityObstacleAvoidance;agent.areaMask=CustomerAreaMask;
            var actor=go.AddComponent<CustomerActor>();actor.director=this;actor.slot=slot;actor.agent=agent;
            float minimum=Mathf.Clamp(patienceRange.x,15,600);actor.patience=Random.Range(minimum,Mathf.Clamp(patienceRange.y,minimum,600));
            actor.animationDriver=go.AddComponent<CustomerAnimationDriver>();
            actor.animationDriver.Configure(actor,visual,customerMotions,walkingController?walkingController:town?town.controller:null);
            if(cookingMotions)
            {
                var cooking=go.AddComponent<CookingNpcAnimation>();cooking.customer=actor;cooking.animator=actor.animationDriver.animator;cooking.library=cookingMotions;cooking.Initialize();
            }
            if(MealService.Current)MealService.Current.AssignOrder(actor);
            foreach(var door in FindObjectsByType<InteractiveDoor>(FindObjectsSortMode.None).Where(d=>d.transform.position.z<10))door.SetOpen(true);
            var labelGo=new GameObject("Customer speech and patience",typeof(RectTransform));labelGo.transform.SetParent(go.transform,false);
            actor.bubble=labelGo.AddComponent<CustomerSpeechBubble>();actor.bubble.Initialize(actor,font);
            // Khách cũng có thân va chạm và nói chuyện được. Không tự xoay vì NavMeshAgent đang điều khiển.
            var talk=NpcTalkable.Attach(go,"Khách trong quán",2.85f,false);
            talk.situation=()=>"đang ở quán burger, đã gọi "+actor.order.Summary
                +(actor.OrderAccepted?", đã được nhận order":", chưa ai nhận order")
                +(actor.IsSeated?", đang ngồi ở bàn":"")
                +", còn kiên nhẫn khoảng "+Mathf.CeilToInt(actor.patience)+" giây";
            actors[slot]=actor;actor.Begin();
            if (spawnedAtEntrance && RestaurantAudio.Current) RestaurantAudio.Current.PlayDoorbell(entrance);
            return actor;
        }
        public bool TryReserveSeat(CustomerActor actor,out CustomerSeat seat,out Vector3 approach, bool needsSpaceForTray = false)
        {
            foreach(var candidate in seats.Where(s=>s&&s.table).OrderBy(s=>Vector3.Distance(s.transform.position,actor.transform.position)))
            {
                if (needsSpaceForTray && !ServingSurface.TryDiningPlace(candidate, out _, out _)) continue;
                if(candidate.TryReserve(actor,out approach)){seat=candidate;return true;}
            }
            seat=null;approach=default;return false;
        }
        public void EndService()
        { if(town)town.Clear();foreach(var a in GetComponentsInChildren<CustomerActor>())if(a){if(!a.leaving){day.missed++;a.RecordUnservedReview();}a.gameObject.SetActive(false);Destroy(a.gameObject);}actors=new CustomerActor[3]; }
        public void ClearForLoad() { if(town)town.Clear();foreach(var a in GetComponentsInChildren<CustomerActor>())if(a){a.gameObject.SetActive(false);Destroy(a.gameObject);}actors=new CustomerActor[3]; }
        public void ReleaseCounter(CustomerActor actor){if(actor.slot>=0&&actor.slot<actors.Length&&actors[actor.slot]==actor)actors[actor.slot]=null;}
        public string GreetNearest()
        { var a=actors.FirstOrDefault(c=>c&&c.IsWaiting);return a ? "Khách: Cho tôi "+a.order.Summary+". Mâm "+(a.slot+1)+" · $"+a.order.Price : "Chưa có khách đang chờ gọi món."; }
    }
}
