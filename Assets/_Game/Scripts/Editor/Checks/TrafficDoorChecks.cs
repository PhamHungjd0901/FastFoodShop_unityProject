#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;
namespace FastFoodPrototype.Editor
{
    [InitializeOnLoad] public static class TrafficDoorChecks
    {
        const string Pending="FastFood.TrafficDoorChecks";
        static TrafficDoorChecks(){EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool(Pending,false)){SessionState.SetBool(Pending,false);new GameObject("Kiểm tra xe và cửa").AddComponent<TrafficDoorRunner>();}};}
        [MenuItem("Fast Food Prototype/Checks/Traffic and Doors")]
        public static void Run(){if(EditorApplication.isPlaying)throw new InvalidOperationException("Dừng Play trước");SessionState.SetBool(Pending,true);SessionState.SetBool("FastFood.SkipMenuOnce",true);EditorApplication.isPlaying=true;}
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]static void Before(){if(SessionState.GetBool(Pending,false))SceneManager.sceneLoaded+=Prepare;}
        static void Prepare(Scene scene,LoadSceneMode mode){SceneManager.sceneLoaded-=Prepare;var day=Object.FindFirstObjectByType<ShopDay>();day.saves.loadOnStart=false;day.saves.pathOverride=Path.Combine(Application.temporaryCachePath,"FastFoodTrafficDoorFixture",Guid.NewGuid().ToString("N"),"slot1.json");day.gameMinutesPerSecond=0;}
    }
    public sealed class TrafficDoorRunner:MonoBehaviour
    {
        int failures,errors;string report;ShopDay day;FPSController player;
        void Check(bool okay,string text){File.AppendAllText(report,(okay?"ĐẠT ":"LỖI ")+text+"\n");if(!okay)failures++;}
        void Log(string text,string stack,LogType type){if(type==LogType.Error||type==LogType.Exception||type==LogType.Assert)errors++;}
        void MovePlayer(Vector3 point){var body=player.GetComponent<CharacterController>();body.enabled=false;player.transform.position=point;body.enabled=true;Physics.SyncTransforms();}
        IEnumerator Start()
        {
            report=Path.Combine(Application.dataPath,"../Temp/TrafficDoorChecks.txt");File.WriteAllText(report,"Kiểm tra xe nhường người chơi và NPC mở cửa\n");Application.logMessageReceived+=Log;
            float began=Time.realtimeSinceStartup;while((!ShopDay.Current||!ShopDay.Current.ready||!CityLifeController.Current||!CityLifeController.Current.Ready)&&Time.realtimeSinceStartup-began<40)yield return null;
            day=ShopDay.Current;if(!day||!day.saves.SavePath.Contains("FastFoodTrafficDoorFixture")){Check(false,"Save riêng đã sẵn sàng");Finish();yield break;}
            var city=CityLifeController.Current;city.EndDay();city.enabled=false;city.crew.enabled=false;day.police.patrol.enabled=false;day.customers.enabled=false;day.customers.ClearForLoad();day.customers.town.enabled=false;
            foreach(var member in day.tasks.staff){member.CancelWork();member.enabled=false;}
            player=day.burger.carry.GetComponent<FPSController>();player.enabled=false;if(player.thirdPerson)player.thirdPerson.enabled=false;Time.timeScale=1;
            var bikes=Object.FindFirstObjectByType<TownMotorbikes>();bikes.enabled=false;
            var traffic=Object.FindFirstObjectByType<TownTraffic>();var car=Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Where(t=>t.name.StartsWith("Xe lưu thông / ")).OrderBy(t=>Mathf.Abs(t.position.z-(TownGrid.RoadZ[0]-traffic.lane))).First();
            var collider=car.GetComponentInChildren<BoxCollider>();var carBody=car.GetComponent<TownVehicleBody>();Check(carBody&&collider&&!collider.isTrigger,"Xe ngoài đường có thân va chạm");
            MovePlayer(car.position+car.forward*12);var before=car.position;float stopStart=Time.time;Vector3 previous=car.position;float still=0;
            while(Time.time-stopStart<8&&still<.5f){yield return null;still=Vector3.Distance(previous,car.position)<.002f?still+Time.deltaTime:0;previous=car.position;}
            Check(still>=.5f&&Vector3.Distance(before,car.position)>1,"Xe tiến tới rồi phanh trước người chơi / từ="+before+" tới="+car.position+" người="+player.transform.position+" thân="+player.GetComponent<CharacterController>().bounds+" đứng="+still);
            var playerBody = player.GetComponent<CharacterController>();
            bool touchedPlayer = false;
            float waitUntil = Time.time + 8;
            while (Time.time < waitUntil)
            {
                touchedPlayer |= collider && collider.bounds.Intersects(playerBody.bounds);
                yield return null;
            }
            var heldPosition = car.position;
            yield return new WaitForSeconds(1);
            Check(collider&&!touchedPlayer&&Vector3.Distance(heldPosition,car.position)<.03f,
                "Xe dừng trước người chơi khi làn vẫn bị chặn sau tiếng còi");
            var audio = RestaurantAudio.Current;
            Check(audio&&audio.carHorn&&audio.GetComponentsInChildren<AudioSource>().Any(source =>
                source.name.StartsWith("SFX voice ") && Vector3.Distance(source.transform.position, car.position) < 1),
                "Có asset còi và xe đã phát âm thanh tại vị trí dừng");
            var pedestrian = new GameObject("Người đi bộ thử nhường đường");
            pedestrian.transform.SetParent(day.customers.town.transform, true);
            pedestrian.transform.position = player.transform.position + car.forward * 2;
            NpcTalkable.Attach(pedestrian, "người đi bộ", 2f, false);
            var pedestrianBody = pedestrian.GetComponentInChildren<CapsuleCollider>();
            MovePlayer(player.transform.position+car.right*5);
            var beforePedestrian = car.position;
            bool touchedPedestrian = false;
            waitUntil = Time.time + 7;
            while (Time.time < waitUntil)
            {
                touchedPedestrian |= collider && collider.bounds.Intersects(pedestrianBody.bounds);
                yield return null;
            }
            heldPosition = car.position;
            yield return new WaitForSeconds(1);
            Check(collider&&!touchedPedestrian&&Vector3.Distance(heldPosition,car.position)<.03f&&Vector3.Distance(beforePedestrian,car.position)>1,
                "Xe tiến tới và dừng trước NPC đi bộ khi người chơi đã tránh khỏi làn");
            var stopped = car.position;
            pedestrian.SetActive(false);
            Destroy(pedestrian);
            yield return new WaitForSeconds(4);
            Check(Vector3.Distance(stopped,car.position)>2,"Tránh sang bên: xe tự chạy tiếp");traffic.enabled=false;
            var bike=bikes.bikes.First(b=>b);MovePlayer(bike.position+bike.forward*7);bikes.enabled=true;yield return new WaitForSeconds(4);stopped=bike.position;yield return new WaitForSeconds(5);
            var bikeCollider = bike.GetComponentInChildren<BoxCollider>();
            Check(bikeCollider&&Vector3.Distance(stopped,bike.position)<.03f&&!bikeCollider.bounds.Intersects(player.GetComponent<CharacterController>().bounds),"Xe máy có người lái cũng giữ phanh khi bị chặn");
            MovePlayer(player.transform.position+bike.right*4);yield return new WaitForSeconds(3);Check(Vector3.Distance(stopped,bike.position)>1,"Người chơi tránh ra thì xe máy chạy tiếp");bikes.enabled=false;
            var fixture=new GameObject("Xe thử đường cong");var model=GameObject.CreatePrimitive(PrimitiveType.Cube);model.transform.SetParent(fixture.transform,false);model.transform.localPosition=Vector3.up*.8f;model.transform.localScale=new Vector3(2,1.6f,4);Destroy(model.GetComponent<Collider>());
            var route=RoadPath.Build(new[]{new Vector3(-10,.12f,-20),new Vector3(-10,.12f,-10),new Vector3(0,.12f,-10)},0,4);route.Sample(0,out var origin,out var facing);fixture.transform.SetPositionAndRotation(origin,Quaternion.LookRotation(facing));var safety=new VehicleSafety(fixture.transform);
            route.Sample(13,out var turn,out _);MovePlayer(turn);Check(!float.IsPositiveInfinity(safety.Clearance(route,0,16)),"Xe phát hiện người phía sau khúc cua theo tuyến đường");
            MovePlayer(origin-facing*6);Check(float.IsPositiveInfinity(safety.Clearance(route,0,16)),"Đứng sau đuôi xe không làm xe phanh nhầm");
            MovePlayer(turn+Vector3.up*8);Check(float.IsPositiveInfinity(safety.Clearance(route,0,16)),"Người ở tầng cao không chặn xe phía dưới");
            var straight=RoadPath.Build(new[]{new Vector3(-20,.12f,-20),new Vector3(12,.12f,-20)},0,0);straight.Sample(0,out origin,out facing);fixture.transform.SetPositionAndRotation(origin,Quaternion.LookRotation(facing));MovePlayer(new Vector3(-5,.12f,-20));bool done=false;
            IEnumerator Drive(){yield return RoadPath.Drive(fixture.transform,straight,9);done=true;}
            var driveRoutine=StartCoroutine(Drive());yield return new WaitForSeconds(5);stopped=fixture.transform.position;yield return new WaitForSeconds(5);
            Check(!done&&Vector3.Distance(stopped,fixture.transform.position)<.03f,"Xe dùng RoadPath.Drive (cảnh sát) cũng giữ phanh khi bị chặn / từ="+stopped+" tới="+fixture.transform.position+" người="+player.transform.position+" thân="+fixture.GetComponent<BoxCollider>().bounds);
            MovePlayer(new Vector3(-5,.12f,-15));began=Time.time;while(!done&&Time.time-began<10)yield return null;
            Check(done,"RoadPath.Drive đi hết đường sau khi người chơi tránh ra / xe="+fixture.transform.position+" người="+player.transform.position);if(!done)StopCoroutine(driveRoutine);Destroy(fixture);MovePlayer(new Vector3(18,.12f,-12));
            yield return TestCustomerDoors();yield return TestWorkerDoor();
            Check(errors==0,"Không có lỗi runtime");Finish();
        }
        IEnumerator TestCustomerDoors()
        {
            var doors=Object.FindObjectsByType<InteractiveDoor>(FindObjectsSortMode.None);foreach(var door in doors)door.SnapOpen(false);
            day.shop.SetOpen(true);day.customers.InvalidateNavigation();Check(day.customers.EnsureNavigation(),"Lối từ ngoài quán tới quầy hợp lệ khi cửa đóng");
            var customer=day.customers.Spawn();Check(customer,"Tạo khách thật ngoài cửa");if(!customer)yield break;customer.patience=600;
            Check(doors.All(d=>!d.IsOpen),"Khách chưa tới không mở hàng loạt cửa từ xa");
            bool waited=false,safe=true;float began=Time.time;
            while(customer&&!customer.IsWaiting&&Time.time-began<35)
            {Observe(customer.agent,doors,ref waited,ref safe);yield return null;}
            Check(customer&&customer.IsWaiting&&waited&&safe,"Khách mở và chờ từng cửa, vào tới quầy mà không xuyên cửa");
            if(customer)
            {
                foreach(var door in doors)door.SnapOpen(false);waited=false;safe=true;customer.Leave("Tôi về nhé!");began=Time.time;
                while(customer&&Time.time-began<35){Observe(customer.agent,doors,ref waited,ref safe);yield return null;}
                Check(!customer&&waited&&safe,"Khách ra khỏi quán cũng mở và chờ cửa");
            }
            var front=doors.OrderBy(d=>Vector3.Distance(d.transform.position,day.customers.entrance)).First();front.TryGetPassage(out var opening);front.SnapOpen(true);
            var person=new GameObject("Người thử đứng giữa cửa");person.transform.position=new Vector3(opening.center.x,.12f,opening.center.z);var body=person.AddComponent<CapsuleCollider>();body.height=1.8f;body.radius=.27f;body.center=Vector3.up*.9f;person.AddComponent<CustomerActor>().enabled=false;Physics.SyncTransforms();
            front.SetOpen(false);Check(front.IsOpen,"Cửa không đóng xuyên người đứng giữa lối");person.SetActive(false);Destroy(person);Physics.SyncTransforms();front.SetOpen(false);Check(!front.IsOpen,"Hết người chắn cửa thì đóng được");
        }
        IEnumerator TestWorkerDoor()
        {
            var door=Object.FindObjectsByType<InteractiveDoor>(FindObjectsSortMode.None).OrderBy(d=>Vector3.Distance(d.transform.position,new Vector3(-7.5f,1.5f,16))).First();door.TryGetPassage(out var opening);door.SnapOpen(false);
            var motor=day.tasks.staff[0].worker.motor;day.customers.EnsureNavigation();var center=new Vector3(opening.center.x,.12f,opening.center.z);Check(motor.Place(center+Vector3.back*1.3f),"Đặt nhân viên trước cửa bếp thật");bool done=false,waited=false,safe=true;
            IEnumerator Walk(){yield return motor.WalkTo(center+Vector3.forward*1.3f);done=true;}
            StartCoroutine(Walk());float began=Time.time;
            while(!done&&Time.time-began<30){Observe(motor.agent,new[]{door},ref waited,ref safe);yield return null;}
            Check(done&&motor.Arrived&&waited&&safe,"Nhân viên mở cửa bếp, chờ cánh cửa mở rồi đi qua");
        }
        static void Observe(NavMeshAgent agent,InteractiveDoor[] doors,ref bool waited,ref bool safe)
        {
            if(!agent||!agent.enabled||!agent.isOnNavMesh)return;
            foreach(var door in doors)
            {
                if(!door.TryGetPassage(out var bounds))continue;
                waited|=door.IsOpen&&!door.IsFullyOpen&&agent.isStopped;
                var leaf=door.leaf.GetComponent<BoxCollider>();
                foreach(var body in agent.GetComponents<Collider>())if(body.enabled&&leaf&&Physics.ComputePenetration(body,body.transform.position,body.transform.rotation,leaf,leaf.transform.position,leaf.transform.rotation,out _,out float penetration)&&penetration>.015f)safe=false;
                if(door.IsFullyOpen)continue;var point=agent.transform.position;point.y=bounds.center.y;
                bounds.Expand(new Vector3(agent.radius*1.6f,0,agent.radius*1.6f));if(bounds.Contains(point))safe=false;
            }
        }
        void Finish(){Application.logMessageReceived-=Log;Time.timeScale=1;File.AppendAllText(report,"Tổng lỗi: "+failures+"\n");EditorApplication.isPlaying=false;}
    }
}
#endif
