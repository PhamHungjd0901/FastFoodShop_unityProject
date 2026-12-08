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
    [InitializeOnLoad] public static class KitchenDoorNavigationChecks
    {
        const string Pending="FastFood.KitchenDoorChecks";
        public static string Folder=>Path.Combine(Directory.GetParent(Application.dataPath).Parent.Parent.FullName,"output","KitchenDoorNavigation");
        static KitchenDoorNavigationChecks(){EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool(Pending,false)){SessionState.SetBool(Pending,false);new GameObject("Kitchen doorway validation").AddComponent<KitchenDoorCheckRunner>();}};}
        [MenuItem("Fast Food Prototype/Staff/Run Kitchen Door Navigation Checks")]
        public static void Run(){if(EditorApplication.isPlaying||SceneManager.GetActiveScene().name!="Restaurant_District1")throw new InvalidOperationException("Open District 1 outside Play");Directory.CreateDirectory(Folder);SessionState.SetBool(Pending,true);EditorApplication.isPlaying=true;}
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]static void Before(){if(SessionState.GetBool(Pending,false))SceneManager.sceneLoaded+=Prepare;}
        static void Prepare(Scene s,LoadSceneMode m){SceneManager.sceneLoaded-=Prepare;var day=Object.FindFirstObjectByType<ShopDay>();day.saves.loadOnStart=false;day.saves.pathOverride=Path.Combine(Folder,"Fixture.json");day.gameMinutesPerSecond=0;day.minutes=600;}
    }
    public sealed class KitchenDoorCheckRunner:MonoBehaviour
    {
        string Report=>Path.Combine(KitchenDoorNavigationChecks.Folder,"Checks.txt");
        Vector3 doorway;
        int failures;
        void Log(string value)=>File.AppendAllText(Report,value+"\n");
        void Check(bool ok,string value){Log((ok?"PASS ":"FAIL ")+value);if(!ok)failures++;}
        IEnumerator Start()
        {
            File.WriteAllText(Report,"Kitchen door route inspection\n");var day=ShopDay.Current;while(!day.ready)yield return null;
            day.customers.enabled=false;foreach(var s in day.tasks.staff){s.CancelWork();s.enabled=false;}
            Check(day.customers.EnsureNavigation(),"Restaurant entrance and all customer queues remain connected");
            var door=Object.FindObjectsByType<InteractiveDoor>(FindObjectsSortMode.None).OrderBy(d=>Vector3.Distance(d.transform.position,new Vector3(-7.5f,1.5f,16))).First();
            var center=door.GetComponent<BoxCollider>().bounds.center;center.y=.15f;
            doorway=center;
            Log("Doorway "+center);
            Log("Nearest walkable point "+(NavMesh.SamplePosition(center,out var hit,3,NavMesh.AllAreas)?hit.position.ToString():"NONE")+" distance="+Vector3.Distance(center,hit.position));
            Check(Vector3.Distance(center,hit.position)<.08f,"Kitchen doorway is part of the walkable floor");
            var drink=Object.FindObjectsByType<SideDishStation>(FindObjectsSortMode.None).First(s=>s.kind==MealKind.Drink);
            foreach(var lane in day.tasks.lanes)
            {
                var start=lane.Approach(BurgerAction.Workbench);
                Validate(start,drink.Approach,"Lane "+lane.index+" -> drink");
                Validate(drink.Approach,start,"Drink -> lane "+lane.index);
            }
            door.TryGetPassage(out var closedOpening);door.SnapOpen(true);door.TryGetPassage(out var openOpening);
            Check(Vector3.Distance(closedOpening.center,openOpening.center)<.001f&&Vector3.Distance(closedOpening.size,openOpening.size)<.001f,"Opening stays fixed while the leaf swings open");
            day.customers.InvalidateNavigation();Check(day.customers.EnsureNavigation(),"Navigation rebuild succeeds with the door already open");
            Validate(day.tasks.lanes[1].Approach(BurgerAction.Workbench),drink.Approach,"Route after opening and rebuilding");
            var blocker=GameObject.CreatePrimitive(PrimitiveType.Cube);blocker.name="Doorway check physical obstruction";blocker.transform.position=center+Vector3.up;blocker.transform.localScale=new Vector3(1.8f,2.2f,.65f);
            Physics.SyncTransforms();day.customers.InvalidateNavigation();day.customers.EnsureNavigation();
            var blocked=Route(center+Vector3.back*.9f,center+Vector3.forward*.9f);Check(blocked.status!=NavMeshPathStatus.PathComplete||Length(blocked)>15,"A real obstacle still blocks the doorway (no passage through solids)");
            blocker.SetActive(false);Destroy(blocker);Physics.SyncTransforms();day.customers.InvalidateNavigation();day.customers.EnsureNavigation();
            Validate(day.tasks.lanes[1].Approach(BurgerAction.Workbench),drink.Approach,"Route after clearing the doorway");
            var member=day.tasks.staff.First(s=>s.displayName=="Lan");
            Check(member.worker.motor.Place(day.tasks.lanes[1].Approach(BurgerAction.Workbench)),"Place employee at the real kitchen assembly station");
            var go=new GameObject("Doorway fixture drink customer");go.transform.SetParent(day.customers.transform);var customer=go.AddComponent<CustomerActor>();customer.enabled=false;customer.director=day.customers;customer.slot=0;customer.arrived=true;customer.order=new MenuOrder{drink=true};day.customers.actors[0]=customer;day.tasks.ReceiveOrder(customer);
            Check(customer.OrderAccepted&&customer.ticket,"Create a real accepted drink order");
            Check(MealService.Current.HasIngredients(MealKind.Drink),"Drink ingredients are present in the kitchen");
            door.SnapOpen(false);Time.timeScale=3;
            bool done=false,pouring=false,carrying=false,opened=false,fullyOpenOnCrossing=true;int crossings=0;float lastSide=member.transform.position.z-center.z;float began=Time.time;
            var routine=StartCoroutine(Prepare());
            IEnumerator Prepare(){yield return MealService.Current.Prepare(member,customer.ticket,MealKind.Drink);done=true;}
            while(!done&&Time.time-began<90)
            {
                var position=member.transform.position;float side=position.z-center.z;
                pouring|=member.worker.WorkAnimation==CookingTestAction.Pouring;carrying|=member.sideKind==MealKind.Drink;opened|=door.IsOpen;
                if(Mathf.Abs(side)>.15f&&Mathf.Sign(side)!=Mathf.Sign(lastSide)&&Mathf.Abs(position.x-center.x)<.9f)
                {crossings++;fullyOpenOnCrossing&=door.IsFullyOpen;lastSide=side;Capture(member.transform,door,crossings);}
                yield return null;
            }
            if(!done)StopCoroutine(routine);
            Check(done&&member.sideSucceeded&&MealService.Current.Has(0,MealKind.Drink),"Employee pours and delivers the drink onto the ordered tray");
            Check(pouring&&carrying,"Employee plays pouring and carries the prepared drink");
            Check(crossings>=2,"Employee uses kitchen door both going to drink machine and returning to deliver");
            Check(opened&&fullyOpenOnCrossing,"Employee opens a closed door and waits until it is fully open before crossing");
            Time.timeScale=1;Log("DONE: "+(failures==0?"PASS":failures+" FAILURES"));
        }
        NavMeshPath Route(Vector3 from,Vector3 to){var path=new NavMeshPath();NavMesh.SamplePosition(from,out var a,1,NavMesh.AllAreas);NavMesh.SamplePosition(to,out var b,1,NavMesh.AllAreas);NavMesh.CalculatePath(a.position,b.position,NavMesh.AllAreas,path);return path;}
        static float Length(NavMeshPath path){float length=0;for(int i=1;i<path.corners.Length;i++)length+=Vector3.Distance(path.corners[i-1],path.corners[i]);return length;}
        void Validate(Vector3 from,Vector3 to,string label)
        {
            Trace(from,to,label);var path=Route(from,to);
            Check(path.status==NavMeshPathStatus.PathComplete&&Length(path)<25,label+" uses a short complete indoor route");
            bool through=false;
            for(int i=1;i<path.corners.Length;i++)
            {
                var a=path.corners[i-1];var b=path.corners[i];if((a.z-doorway.z)*(b.z-doorway.z)>0||Mathf.Abs(b.z-a.z)<.001f)continue;
                float t=(doorway.z-a.z)/(b.z-a.z);float x=Mathf.Lerp(a.x,b.x,t);if(Mathf.Abs(x-doorway.x)<.72f)through=true;
            }
            Check(through,label+" crosses the actual kitchen doorway");
        }
        void Capture(Transform employee,InteractiveDoor door,int number)
        {
            var go=new GameObject("Kitchen door verification camera");var camera=go.AddComponent<Camera>();var rt=RenderTexture.GetTemporary(1000,750,24);var previous=RenderTexture.active;var image=new Texture2D(1000,750,TextureFormat.RGB24,false);
            try
            {
                camera.nearClipPlane=.05f;camera.fieldOfView=60;go.transform.position=doorway+new Vector3(1.45f,1.85f,-3.5f);go.transform.LookAt(doorway+Vector3.up*1.15f);camera.targetTexture=rt;camera.Render();RenderTexture.active=rt;image.ReadPixels(new Rect(0,0,1000,750),0,0);image.Apply();File.WriteAllBytes(Path.Combine(KitchenDoorNavigationChecks.Folder,"Crossing_"+number+".png"),image.EncodeToPNG());
            }
            finally{RenderTexture.active=previous;camera.targetTexture=null;RenderTexture.ReleaseTemporary(rt);Destroy(image);Destroy(go);}
        }
        void Trace(Vector3 from,Vector3 to,string label)
        {
            var path=new NavMeshPath();NavMesh.SamplePosition(from,out var a,1,NavMesh.AllAreas);NavMesh.SamplePosition(to,out var b,1,NavMesh.AllAreas);
            NavMesh.CalculatePath(a.position,b.position,NavMesh.AllAreas,path);float length=0;for(int i=1;i<path.corners.Length;i++)length+=Vector3.Distance(path.corners[i-1],path.corners[i]);
            Log(label+" "+path.status+" length="+length.ToString("F2")+" corners="+string.Join(";",path.corners.Select(p=>p.ToString())));
        }
    }
}
