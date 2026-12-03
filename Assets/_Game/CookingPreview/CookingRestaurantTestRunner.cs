#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace FastFoodPrototype
{
    [DefaultExecutionOrder(400)]
    public sealed class CookingRestaurantTestRunner : MonoBehaviour
    {
        public const string Report="D:/CongNgheMoi/output/CookingPreview/BusinessChecks.txt";
        readonly HashSet<CookingTestAction> seen=new HashSet<CookingTestAction>();
        bool eating,drinking,burgerEating,receiving;
        float maxKnife,maxFryerGrip,minEating=99,minDrinking=99;
        readonly HashSet<string> captured=new HashSet<string>();
        Camera auditCamera;
        bool running;
        IEnumerator Start()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Report));File.WriteAllText(Report,"START\n");
            var day=FindFirstObjectByType<ShopDay>();while(!day.ready)yield return null;
            Time.timeScale=4;
            running=true;
            bool open=day.shop.ToggleOpen();Log(open,"Shop opened through normal business control");
            Log(day.tasks.staff.Count(s=>s.GetComponent<CookingNpcAnimation>())>=3,"Nam, Lan, Phong have cooking animation drivers");
            float start=Time.time,next=0;int initialSales=day.sales;
            while(Time.time-start<360)
            {
                foreach(var animation in FindObjectsByType<CookingNpcAnimation>(FindObjectsSortMode.None))
                {
                    if(!animation.IsActive)continue;seen.Add(animation.ActiveAction);
                    if(animation.customer){eating|=animation.customer.Phase==CustomerPhase.Eating;drinking|=animation.customer.Phase==CustomerPhase.Drinking;}
                }
                float elapsed=Time.time-start;
                if(elapsed>=next)
                {
                    next=elapsed+15;
                    File.AppendAllText(Report,"T="+elapsed.ToString("F0")+" sales="+(day.sales-initialSales)+" tickets="+day.tasks.tickets.Count+"\n");
                    foreach(var s in day.tasks.staff)File.AppendAllText(Report,s.displayName+" "+s.role+" "+s.activity+" | "+s.worker.Status+" @ "+s.transform.position+"\n");
                    foreach(var c in day.customers.GetComponentsInChildren<CustomerActor>())File.AppendAllText(Report," Customer "+c.slot+" "+c.Phase+" patience="+c.patience.ToString("F0")+" accepted="+c.OrderAccepted+"\n");
                }
                receiving|=day.tasks.staff.Any(s=>s.role==StaffRole.Order&&s.activity.Contains("Đang nghe"));
                if(day.sales-initialSales>=3&&burgerEating&&eating&&drinking&&seen.Contains(CookingTestAction.CuttingLoop)&&seen.Contains(CookingTestAction.SelfServing))break;
                yield return null;
            }
            Log(day.sales>initialSales,"Staff completed at least one real customer order; sold="+(day.sales-initialSales));
            Log(seen.Contains(CookingTestAction.Grilling),"Real grilling clip used while cooking");
            Log(seen.Contains(CookingTestAction.CuttingLoop),"Real cutting clip used during ingredient preparation");
            Log(seen.Contains(CookingTestAction.Pan)&&seen.Contains(CookingTestAction.Pouring),"Fries and drink preparation use cooking clips");
            Log(eating,"Paying customer returned to dining and played eating animation");
            Log(drinking,"Customer played drinking animation");
            Log(receiving,"Order employee received customers before printing tickets");
            Log(burgerEating,"Burger customer returned to a seat and ate the burger");
            Log(maxKnife<.22f,"Knife remained near the chopping board while working; max="+maxKnife.ToString("F3"));
            Log(maxFryerGrip<.06f,"Hands followed the existing fryer basket handles; max="+maxFryerGrip.ToString("F3"));
            Log(minEating<.055f&&minDrinking<.055f,"Eating and drinking reached the mouth; eating="+minEating.ToString("F3")+" drinking="+minDrinking.ToString("F3"));
            File.AppendAllText(Report,"Actions="+string.Join(",",seen)+"\nDONE\n");Time.timeScale=1;running=false;
        }
        void LateUpdate()
        {
            if(!running)return;
            foreach(var actor in FindObjectsByType<CookingNpcAnimation>(FindObjectsSortMode.None))
            {
                if(!actor.IsActive||actor.MotionTime<.65f||!actor.props||!actor.props.gameObject.activeInHierarchy)continue;
                if(actor.ActiveAction==CookingTestAction.CuttingLoop)maxKnife=Mathf.Max(maxKnife,Vector3.Distance(actor.props.tools.knife.TransformPoint(new Vector3(0,-.025f,.07f)),actor.worker.WorkContact));
                if(actor.worker&&actor.ActiveAction==CookingTestAction.Pan)
                {var contact=actor.props;var handlePoint=actor.worker.WorkContact;maxFryerGrip=Mathf.Max(maxFryerGrip,Mathf.Max(Vector3.Distance(contact.GripPoint(true),handlePoint-actor.transform.right*.11f),Vector3.Distance(contact.GripPoint(false),handlePoint+actor.transform.right*.11f)));}
                if(actor.customer)
                {
                    if(actor.customer.Phase==CustomerPhase.Eating){minEating=Mathf.Min(minEating,Vector3.Distance(actor.props.EatingContact,actor.props.mouth.position));burgerEating|=actor.customer.order.burger;}
                    if(actor.customer.Phase==CustomerPhase.Drinking)minDrinking=Mathf.Min(minDrinking,Vector3.Distance(actor.props.CupLip(),actor.props.mouth.position));
                }
                string key=(actor.worker?actor.worker.displayName:actor.customer.order.burger?"CustomerBurger":actor.customer.order.fries?"CustomerFries":"CustomerDrink")+"_"+actor.ActiveAction;
                if(!captured.Add(key))continue;
                var p=actor.props;var tools=p.tools;
                string details="CONTACT "+key;
                if(actor.worker)
                {
                    details+=" root="+actor.transform.position+" work="+actor.worker.WorkContact;
                    if(tools.spatula.gameObject.activeInHierarchy)details+=" spatulaToFood="+Vector3.Distance(tools.spatula.TransformPoint(new Vector3(0,-.02f,.15f)),actor.worker.WorkContact).ToString("F3");
                    if(tools.knife.gameObject.activeInHierarchy)details+=" knifeToBoard="+Vector3.Distance(tools.knife.TransformPoint(new Vector3(0,-.025f,.07f)),actor.worker.WorkContact).ToString("F3");
                }
                else details+=" handToHead="+Vector3.Distance(p.Bone(HumanBodyBones.RightHand).position,p.Bone(HumanBodyBones.Head).position).ToString("F3");
                File.AppendAllText(Report,details+"\n");
                if(!auditCamera){auditCamera=new GameObject("Cooking audit camera").AddComponent<Camera>();auditCamera.enabled=false;auditCamera.fieldOfView=48;auditCamera.nearClipPlane=.04f;}
                var root=actor.transform;
                var focus=p.Bone(HumanBodyBones.Head).position-Vector3.up*.18f;
                bool drinkStation=actor.worker&&(actor.ActiveAction==CookingTestAction.Pouring||actor.ActiveAction==CookingTestAction.StirringLoop);
                float side=drinkStation?-1:1;
                var angles=new[]{new Vector2(1.5f,1.1f*side),new Vector2(1.5f,-1.1f*side),new Vector2(-1.1f,1.5f),new Vector2(-1.1f,-1.5f)};
                var cameraPoint=focus+Vector3.up*.6f-root.forward*1.5f;
                foreach(var angle in angles){var candidate=focus+Vector3.up*.35f+root.forward*angle.x+root.right*angle.y;if(!Physics.Linecast(focus,candidate,~(1<<2),QueryTriggerInteraction.Ignore)){cameraPoint=candidate;break;}}
                auditCamera.transform.position=cameraPoint;auditCamera.transform.LookAt(focus);
                var target=new RenderTexture(1000,800,24);var old=RenderTexture.active;
                auditCamera.targetTexture=target;auditCamera.Render();RenderTexture.active=target;
                var image=new Texture2D(1000,800,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,1000,800),0,0);image.Apply();
                File.WriteAllBytes(Path.GetDirectoryName(Report)+"/District_"+key+".png",image.EncodeToPNG());
                auditCamera.targetTexture=null;RenderTexture.active=old;Destroy(image);target.Release();Destroy(target);
            }
        }
        static void Log(bool ok,string text)=>File.AppendAllText(Report,(ok?"PASS ":"FAIL ")+text+"\n");
        void OnDisable(){Time.timeScale=1;}
    }
}
#endif
