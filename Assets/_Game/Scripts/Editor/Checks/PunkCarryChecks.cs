#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
namespace FastFoodPrototype.Editor
{
    [InitializeOnLoad] public static class PunkCarryChecks
    {
        const string Pending="FastFood.PunkCarryChecks";
        static PunkCarryChecks(){EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool(Pending,false)){SessionState.SetBool(Pending,false);new GameObject("Kiểm tra Punk mang đồ").AddComponent<PunkCarryRunner>();}};}
        [MenuItem("Fast Food Prototype/Checks/Punk Carry")]
        public static void Run(){SessionState.SetBool(Pending,true);SessionState.SetBool("FastFood.SkipMenuOnce",true);EditorApplication.isPlaying=true;}
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Before(){if(SessionState.GetBool(Pending,false))SceneManager.sceneLoaded+=Prepare;}
        static void Prepare(Scene scene,LoadSceneMode mode){SceneManager.sceneLoaded-=Prepare;var day=Object.FindFirstObjectByType<ShopDay>();day.saves.loadOnStart=false;day.saves.pathOverride=Path.Combine(Path.GetTempPath(),"FastFoodPunkCarryFixture.json");day.gameMinutesPerSecond=0;}
    }
    public sealed class PunkCarryRunner:MonoBehaviour
    {
        static void TakePicture(Vector3 target,string name)
        {
            var go=new GameObject("Máy ảnh kiểm tra");var cam=go.AddComponent<Camera>();cam.transform.position=target+new Vector3(-3,2.3f,-4);cam.transform.LookAt(target+Vector3.up*.6f);cam.fieldOfView=55;
            var rt=new RenderTexture(960,640,24);cam.targetTexture=rt;cam.Render();var previous=RenderTexture.active;RenderTexture.active=rt;
            var texture=new Texture2D(960,640,TextureFormat.RGB24,false);texture.ReadPixels(new Rect(0,0,960,640),0,0);texture.Apply();File.WriteAllBytes(Path.Combine(Application.dataPath,"../Temp/"+name+".png"),texture.EncodeToPNG());
            RenderTexture.active=previous;cam.targetTexture=null;Destroy(texture);Destroy(rt);Destroy(go);
        }
        IEnumerator Start()
        {
            float began=Time.realtimeSinceStartup;while((!ShopDay.Current||!ShopDay.Current.ready||!CityLifeController.Current||!CityLifeController.Current.Ready)&&Time.realtimeSinceStartup-began<45)yield return null;
            var day=ShopDay.Current;var city=CityLifeController.Current;
            if(!day||!city||!city.Ready||!city.punk){Debug.LogError("Kiểm tra Punk: không tìm thấy nhân vật.");EditorApplication.isPlaying=false;yield break;}
            day.customers.enabled=false;foreach(var staff in day.tasks.staff){staff.CancelWork();staff.enabled=false;}
            var punk=city.punk;punk.gameObject.SetActive(true);day.customers.EnsureNavigation();
            if(!punk.motor.Place(day.customers.entrance+Vector3.forward*3)){Debug.LogError("Kiểm tra Punk: không đặt được nhân vật.");EditorApplication.isPlaying=false;yield break;}
            var carry=punk.GetComponent<PunkCarry>();var item=GameObject.CreatePrimitive(PrimitiveType.Cube);item.transform.position=punk.transform.position+punk.transform.forward*.7f;
            var body=item.AddComponent<Rigidbody>();body.isKinematic=true;var col=item.GetComponent<Collider>();
            yield return carry.PickUp(item.transform);
            bool picked=carry.Held==item.transform&&!col.enabled;TakePicture(punk.transform.position,"PunkCarry");
            var origin=punk.transform.position;var target=origin+punk.transform.forward*1.5f;
            yield return punk.motor.WalkTo(target);
            bool walked=punk.motor.Arrived&&Vector3.Distance(origin,punk.transform.position)>.4f&&carry.Held==item.transform&&!col.enabled;
            var destination=punk.transform.position+punk.transform.right;
            yield return carry.Place(destination);
            bool placed=!carry.Held&&col.enabled&&Vector3.Distance(item.transform.position,destination)<.05f;
            if(picked&&walked&&placed&&day.saves.SavePath==Path.Combine(Path.GetTempPath(),"FastFoodPunkCarryFixture.json"))Debug.Log("KIỂM TRA PUNK: ĐẠT");
            else Debug.LogError("Kiểm tra Punk thất bại: nhặt="+picked+", đi="+walked+", đặt="+placed);
            Destroy(item);
            city.enabled=false;city.crew.enabled=false;day.police.patrol.enabled=false;city.data.visit=PunkVisitState.Threatening;Time.timeScale=3;
            city.RefuseProtection();float start=Time.realtimeSinceStartup;
            while(city.blockade.Busy&&Time.realtimeSinceStartup-start<90)yield return null;
            TakePicture(city.blockade.Gate,"PunkBlockade");
            bool blocked=city.blockade.IsBlocking&&city.blockade.data.loads==3&&city.day.tasks.cleaning.Contains(city.blockade.spot)&&!day.customers.EnsureNavigation();
            string route="chuyến="+city.blockade.data.loads+" lý do="+punk.motor.BlockedReason+" vị trí="+punk.transform.position;
            bool called=city.ContactPolice();day.police.ResetResponse();
            var local=city.blockade.spot.approach;bool moved=punk.motor.Place(local);
            if(moved){yield return punk.motor.WalkTo(local+Vector3.forward*.65f);moved=punk.motor.Arrived;}
            bool saved=day.saves.Save("Kiểm tra gạch chặn cổng");city.blockade.spot.Clean();yield return null;
            bool cleared=!city.blockade.IsBlocking;bool loaded=day.saves.Load();
            bool restored=city.blockade.IsBlocking&&city.blockade.spot.IsDirty;
            foreach(var clean in day.tasks.cleaning)if(clean!=city.blockade.spot)clean.Clean();
            var cleaner=day.tasks.staff[0];cleaner.worker.motor.Place(city.blockade.spot.approach+Vector3.forward*1.5f);cleaner.enabled=true;cleaner.SetRole(StaffRole.Cleaning);
            float cleaningStart=Time.realtimeSinceStartup;while(city.blockade.IsBlocking&&Time.realtimeSinceStartup-cleaningStart<30)yield return null;
            bool staffCleared=!city.blockade.IsBlocking;cleaner.CancelWork();cleaner.enabled=false;
            bool passed=called&&moved&&staffCleared&&picked&&walked&&placed&&blocked&&saved&&cleared&&loaded&&restored;
            System.IO.File.WriteAllText(System.IO.Path.Combine(Application.dataPath,"../Temp/PunkCarryChecks.txt"),
                route+"; Nhặt="+picked+"; đi="+walked+"; đặt="+placed+"; chặn="+blocked+"; gọi cảnh sát="+called+"; Punk đi cục bộ="+moved+"; lưu="+saved+"; dọn="+cleared+"; tải="+loaded+"; phục hồi="+restored+"; nhân viên dọn="+staffCleared);
            if(passed)Debug.Log("KIỂM TRA GẠCH CHẶN CỔNG: ĐẠT");else Debug.LogError("KIỂM TRA GẠCH CHẶN CỔNG: KHÔNG ĐẠT");
            Time.timeScale=1;EditorApplication.isPlaying=false;
        }
    }
}
#endif
