using System;
using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;
namespace FastFoodPrototype
{
    public enum PunkVisitState {Absent,Arriving,Threatening,Leaving,Arresting,Arrested}
    [Serializable] public sealed class ProtectionCaseSave
    {
        public bool protection,refused,planned,arrested;
        public int lastPaidDay,lastAttemptDay,lastVisitDay,evidenceDay=-1,vandalismCount;
        public PunkVisitState visit;public int escalation,scaredCustomers,actionCursor;
        public float threatElapsed,damageElapsed;
        public int demand=200,acceptedFee=200,paidAmount,visits,previousProfit,previousCustomers,lastEconomyDay,greetedDay=-1;
        public string decision="",mood="calm",lastReply="";
        public bool policeReported;
        public StaffCloudAI.ChatTurn[] conversation;
    }
    [Serializable] public sealed class CityLifeSave {public ReputationSave reputation;public ProtectionCaseSave punk;public PunkBlockadeSave blockade;public PunkDamageSave[] damage;}
    public sealed class CityLifeController:MonoBehaviour
    {
        public static CityLifeController Current {get;private set;}
        public ShopDay day;public CustomerReputation reputation;
        public CityLifeConfig config;
        public ProtectionCaseSave data=new ProtectionCaseSave();
        public int protectionFee=200;
        public float visitHour=6,damageInterval=18,visitDuration=100;
        public int vandalismCost=25;
        public PunkActor punk;public PunkBlockade blockade;
        PunkBlockadeSave pendingBlockade;PunkDamageSave[] pendingDamage;
        public PunkActions actions;public PunkCrew crew;
        public bool Ready {get;private set;}
        public bool IsDisrupting=>data.visit==PunkVisitState.Threatening&&!data.arrested;
        public bool HoldOfficer=>arrestRoutine!=null||data.refused&&!data.arrested&&(!data.policeReported||IsDisrupting);
        public bool CanWitness=>data.refused&&IsDisrupting&&OfficerNear&&Vector3.Distance(day.burger.carry.transform.position,punk.transform.position)<3.5f;
        public bool OfficerNear
        {
            get
            {
                if(!day.police||!day.police.CanDiscussCase||!day.police.officer.activeInHierarchy||!punk||Vector3.Distance(day.police.officer.transform.position,punk.transform.position)>=12)return false;
                var from=day.police.officer.transform.position+Vector3.up*1.5f;var delta=punk.transform.position+Vector3.up*1.3f-from;
                foreach(var hit in Physics.RaycastAll(from,delta.normalized,delta.magnitude,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                    if(!hit.collider.GetComponentInParent<NpcMotor>()&&!hit.collider.GetComponentInParent<FPSController>()&&!(day.police.car&&hit.transform.IsChildOf(day.police.car.transform)))return false; // xe của chính cảnh sát không che tầm nhìn
                return true;
            }
        }
        public string Status=>data.arrested?"Punk đã bị bắt quả tang":data.refused?data.policeReported?"Đã trình báo vụ bảo kê":"Hãy gọi cảnh sát tới quán":data.protection?"Phí bảo kê: $"+data.acceptedFee+"/ngày":"Chưa có vụ đòi bảo kê";
        Coroutine visitRoutine,arrestRoutine;
        int processedDay=-1;
        void Awake()
        {
            Current=this;day=GetComponent<ShopDay>();
            reputation=GetComponent<CustomerReputation>();if(!reputation)reputation=gameObject.AddComponent<CustomerReputation>();reputation.day=day;
            if(!GetComponent<CityDialogueUI>())gameObject.AddComponent<CityDialogueUI>();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if(!GetComponent<PunkDayTwoPreview>())gameObject.AddComponent<PunkDayTwoPreview>();
#endif
            // Đơn giao tận nơi và bản đồ khu phố (phím M) chỉ có ở Quận 1.
            if(!GetComponent<HomeDelivery>())gameObject.AddComponent<HomeDelivery>();
            if(!GetComponent<CityMapUI>())gameObject.AddComponent<CityMapUI>();
            if (gameObject.scene.name == "Restaurant_District1")
            {
                if (!GetComponent<GameOutcome>()) gameObject.AddComponent<GameOutcome>();
                if (!GetComponent<GameMenuUI>()) gameObject.AddComponent<GameMenuUI>();
            }
        }
        void Start()
        {
            if(!config)config=Resources.Load<CityLifeConfig>("CityLifeConfig");
            var existing=FindObjectsByType<CitizenAmbientAnimation>(FindObjectsInactive.Include,FindObjectsSortMode.None).FirstOrDefault(c=>c.name.Contains("Cyberpunk")&&!c.GetComponentInParent<TownPedestrians>());
            GameObject actor=existing?existing.gameObject:config&&config.punkPrefab?Instantiate(config.punkPrefab):null;
            if(actor)
            {
                actor.SetActive(false);actor.name="Punk / Đòi bảo kê";actor.transform.SetParent(transform,true);punk=actor.GetComponent<PunkActor>();if(!punk)punk=actor.AddComponent<PunkActor>();punk.Initialize(this);
            }
            if(day.police)
            {
                day.police.officer.layer=0;
                var talk=day.police.officer.GetComponent<PoliceCaseInteraction>();if(!talk)talk=day.police.officer.AddComponent<PoliceCaseInteraction>();talk.city=this;
                if(!day.police.officer.GetComponent<CapsuleCollider>()){var c=day.police.officer.AddComponent<CapsuleCollider>();c.height=1.8f;c.radius=.25f;c.center=Vector3.up*.9f;}
            }
            blockade=GetComponent<PunkBlockade>();if(!blockade)blockade=gameObject.AddComponent<PunkBlockade>();blockade.Initialize(this);blockade.Restore(pendingBlockade);
            PunkDamage.Install();PunkDamage.RestoreAll(pendingDamage);actions=gameObject.AddComponent<PunkActions>();actions.city=this;crew=gameObject.AddComponent<PunkCrew>();crew.city=this;
            if(day.police){day.police.patrol=day.police.GetComponent<PolicePatrol>();if(!day.police.patrol)day.police.patrol=day.police.gameObject.AddComponent<PolicePatrol>();day.police.patrol.police=day.police;}
            if(!day.burger.carry.GetComponent<PunkDamageControls>())day.burger.carry.gameObject.AddComponent<PunkDamageControls>();
            Ready=true;RestoreActor();
        }
        public static bool IsVisitDay(int number){int index=(Mathf.Max(1,number)-1)%7+1;return index==2||index==4||index==6;}
        public int NextVisitDay(){for(int n=day.day;n<=day.day+7;n++)if(IsVisitDay(n)&&(n>day.day||data.lastVisitDay!=n))return n;return day.day+7;}
        void Update()
        {
            if(!Ready||!day.ready)return;
            if(processedDay!=day.day)BeginDay(day.day);
            if(data.arrested)return;
            if(IsDisrupting&&CanWitness&&(punk.Attacking||punk.Pushing)){WitnessThreat();return;}
            if(punk&&punk.talkable&&punk.talkable.InConversation||blockade&&blockade.Busy)return;
            if(IsDisrupting)
            {
                data.threatElapsed+=Time.deltaTime;data.damageElapsed+=Time.deltaTime;
                if(data.damageElapsed>=damageInterval){data.damageElapsed=0;Vandalize();}
                if(data.threatElapsed>=visitDuration&&data.refused)LeaveVisit();
            }
            else if(data.visit==PunkVisitState.Absent&&IsVisitDay(day.day)&&data.lastVisitDay!=day.day&&day.shop.IsOpen&&day.Hour>=visitHour&&day.Hour<22)StartVisit();
        }
        public void BeginDay(int number)
        {
            processedDay=number;
            if(data.protection&&!data.arrested&&data.lastPaidDay!=number&&data.lastAttemptDay!=number)
            {int fee=Mathf.Clamp(data.acceptedFee,200,10000);data.lastAttemptDay=number;if(day.shop.Spend(fee)){data.lastPaidDay=number;data.paidAmount=fee;day.fixedExpenses+=fee;Tell("Đã trả $"+fee+" phí bảo kê ngày "+number+".");}else {data.protection=false;Tell("Không đủ $"+fee+". Thỏa thuận bảo kê đã dừng; Punk sẽ đòi lại trong lượt tới.");}}
        }
        public void StartVisit()
        {
            if(!punk||data.arrested||data.visit!=PunkVisitState.Absent||data.lastVisitDay==day.day)return;
            data.visits++;data.demand=data.visits==1?200:DemandFor(data.previousProfit,data.previousCustomers);protectionFee=data.demand;
            data.lastVisitDay=day.day;data.threatElapsed=data.damageElapsed=0;visitRoutine=StartCoroutine(Arrive());
        }
        Vector3 Outside=>day.customers.entrance+Vector3.back*2;
        Vector3 ThreatPoint=>day.customers.entrance+Vector3.forward*6;
        IEnumerator Arrive()
        {
            data.visit=PunkVisitState.Arriving;punk.gameObject.SetActive(true);day.customers.EnsureNavigation();
            if(!punk.motor.Place(Outside)){data.visit=PunkVisitState.Absent;punk.gameObject.SetActive(false);Tell("Punk chưa tới được: lối trước quán đang bị chắn.");yield break;}
            yield return punk.motor.WalkTo(ThreatPoint);
            if(!punk.motor.Arrived){data.visit=PunkVisitState.Threatening;Tell("Punk đang đứng trước cửa quán. Tới gần và nhấn E nói chuyện.");}
            else{data.visit=PunkVisitState.Threatening;Tell("Punk tới đòi bảo kê. Tới gần và nhấn E để nói chuyện.");}
            punk.talkable.Say(PunkOpening,7);
            if(data.protection&&data.acceptedFee==data.demand&&data.lastPaidDay==day.day&&data.paidAmount>=data.demand){Tell("Punk: Đã nhận $"+data.demand+" hôm nay.");yield return new WaitForSeconds(3);yield return Depart();}
            visitRoutine=null;
        }
        public static int DemandFor(int profit,int customers)=>Mathf.Clamp(Mathf.RoundToInt(Mathf.Max(0,profit)*.2f+Mathf.Max(0,customers)*20),1000,10000);
        public string PunkOpening=>data.visits<=1?"Gọi chủ quán ra đây nói chuyện. Khu này là địa bàn của tôi. Muốn làm ăn yên ổn thì đưa $200 mỗi ngày.":"Tôi quay lại rồi. Từ hôm nay quán phải đưa $"+data.demand+" mỗi ngày. Cô tính sao?";
        public void RecordBusinessDay(int number,float profit,int customers){if(data.lastEconomyDay==number)return;data.lastEconomyDay=number;data.previousProfit=Mathf.FloorToInt(profit);data.previousCustomers=Mathf.Max(0,customers);}
        public bool AcceptProtection()
        {
            if(!IsDisrupting)return false;int paid=data.lastPaidDay==day.day?data.paidAmount:0;int due=Mathf.Max(0,data.demand-paid);
            if(due>0&&!day.shop.Spend(due)){Tell("Không đủ $"+due+". Chưa ký thỏa thuận và chưa trừ tiền.");return false;}
            day.fixedExpenses+=due;data.paidAmount=paid+due;data.lastPaidDay=day.day;data.lastAttemptDay=day.day;data.acceptedFee=data.demand;data.protection=true;data.refused=false;
            Tell("Đã đồng ý trả $"+data.demand+" mỗi ngày · thu thêm hôm nay $"+due+".");LeaveVisit();return true;
        }
        public void RefuseProtection(bool insult=false)
        {
            data.escalation=insult?2:Mathf.Min(2,data.escalation+1);data.refused=true;data.protection=false;data.threatElapsed=0;
            if(IsDisrupting&&blockade&&data.escalation==1&&!data.policeReported)blockade.OrderCrate();
            Tell(data.escalation==1?"Punk cảnh cáo và đem gạch chặn cổng. Hãy trình báo cảnh sát.":"Punk nổi giận, sẽ đuổi khách và phá đồ. Hãy gọi cảnh sát tới quán.");
        }
        public string ApplyPunkReply(string decision,string mood,string reply)
        {
            if(!IsDisrupting||!(decision=="accept"||decision=="negotiate"||decision=="refuse"||decision=="insult")||!(mood=="calm"||mood=="harsh"||mood=="threatening"))return "Chưa xác định rõ ý định; chưa thay đổi thỏa thuận.";
            data.decision=decision;data.mood=mood;data.lastReply=reply;
            if(decision=="accept")return AcceptProtection()?"Đã thanh toán phí bảo kê theo thỏa thuận.":"Chưa đủ tiền; thỏa thuận chưa có hiệu lực.";
            if(decision=="refuse"||decision=="insult")RefuseProtection(decision=="insult");
            if(data.refused&&CanWitness&&mood!="calm")WitnessThreat();
            return mood=="calm"?"Punk đang nói chuyện bình tĩnh.":mood=="harsh"?"Punk đang tỏ thái độ gay gắt.":"Punk đang công khai đe dọa.";
        }
        public void ReportExtortion(){data.policeReported=true;data.refused=true;data.protection=false;Tell("Đã trình báo vụ bảo kê. Có thể gọi cảnh sát tới quán.");}
        public bool ContactPolice()
        {
            if(data.arrested){Tell("Vụ việc đã được giải quyết.");return false;}
            if(!data.refused){Tell("Nói chuyện với Punk và chọn chống lại để trình báo vụ bảo kê.");return false;}
            bool called=day.police&&day.police.RequestHelp();if(called)data.policeReported=true;return called;
        }
        public bool WitnessThreat()
        {
            if(!CanWitness){Tell("Cần chờ cảnh sát tới gần để chứng kiến lời uy hiếp hoặc hành vi phá quán.");return false;}
            if(blockade)blockade.Cancel();if(actions)actions.Cancel();if(crew)crew.Clear();data.evidenceDay=day.day;data.arrested=true;data.protection=false;punk.Gesture();arrestRoutine=StartCoroutine(Arrest());return true;
        }
        IEnumerator Arrest()
        {
            data.visit=PunkVisitState.Arresting;if(day.police)day.police.PlayArrest(punk.transform,2.2f);Tell("Cảnh sát đã chứng kiến lời đòi tiền và uy hiếp. Đang khống chế Punk.");
            yield return new WaitForSeconds(1.8f);
            data.arrested=true;data.protection=false;
            if(day.police)day.police.SetCaseStatus("Cảnh sát Minh: Đã bắt quả tang hành vi uy hiếp, đưa đối tượng về xử lý.");
            punk.StopGesture();yield return punk.motor.WalkTo(day.police.parking+Vector3.left*1.3f);
            punk.motor.Halt();punk.gameObject.SetActive(false);data.visit=PunkVisitState.Arrested;arrestRoutine=null;Tell("Đã bắt Punk. Từ nay không còn trả phí bảo kê hoặc bị hắn gây rối.");
        }
        public void Vandalize()
        {
            if(!IsDisrupting||!data.refused||data.escalation<2||blockade&&blockade.Busy||!actions)return;
            if(!actions.Busy&&blockade&&blockade.OrderCrate())return;
            if(data.actionCursor++%2==0&&actions.Scare())return;actions.Smash();
        }
        public void LeaveVisit(){if(data.visit==PunkVisitState.Arresting||data.arrested)return;if(blockade)blockade.Cancel();if(actions)actions.Cancel();if(crew)crew.Clear();if(visitRoutine!=null)StopCoroutine(visitRoutine);visitRoutine=StartCoroutine(Depart());}
        IEnumerator Depart(){data.visit=PunkVisitState.Leaving;punk.StopGesture();yield return punk.motor.WalkTo(Outside);punk.motor.Halt();punk.gameObject.SetActive(false);data.visit=PunkVisitState.Absent;visitRoutine=null;}
        public void EndDay()
        {
            CityDialogueUI.Current?.Close();NpcChatUI.Current?.Close();if(blockade)blockade.Cancel();if(actions)actions.Cancel();if(crew)crew.Clear();if(visitRoutine!=null)StopCoroutine(visitRoutine);visitRoutine=null;
            if(arrestRoutine!=null)StopCoroutine(arrestRoutine);arrestRoutine=null;
            if(punk){punk.motor.Halt();punk.gameObject.SetActive(false);}data.visit=data.arrested?PunkVisitState.Arrested:PunkVisitState.Absent;
        }
        public CityLifeSave Capture(){if(punk&&punk.talkable)data.conversation=punk.talkable.history.ToArray();return new CityLifeSave{damage=PunkDamage.CaptureAll(),blockade=blockade?blockade.Capture():pendingBlockade,reputation=reputation.Capture(),punk=JsonUtility.FromJson<ProtectionCaseSave>(JsonUtility.ToJson(data))};}
        public void Restore(CityLifeSave save)
        {
            EndDay();pendingDamage=save?.damage;if(Ready)PunkDamage.RestoreAll(pendingDamage);pendingBlockade=save?.blockade;if(blockade)blockade.Restore(pendingBlockade);data=save?.punk??new ProtectionCaseSave();data.demand=Mathf.Clamp(data.demand,200,10000);data.acceptedFee=Mathf.Clamp(data.acceptedFee,200,10000);if(data.lastPaidDay>0&&data.paidAmount<=0)data.paidAmount=data.acceptedFee;if(data.visits==0&&data.lastVisitDay>0)data.visits=1;protectionFee=data.demand;reputation.Restore(save?.reputation);processedDay=-1;if(Ready)RestoreActor();
        }
        void RestoreActor()
        {
            if(!punk)return;
            punk.talkable.history.Clear();if(data.conversation!=null)punk.talkable.history.AddRange(data.conversation);
            if(data.arrested){data.visit=PunkVisitState.Arrested;return;}
            if(data.visit==PunkVisitState.Threatening||data.visit==PunkVisitState.Arriving)
            {punk.gameObject.SetActive(true);day.customers.EnsureNavigation();punk.motor.Place(ThreatPoint);data.visit=PunkVisitState.Threatening;}
            else data.visit=PunkVisitState.Absent;
        }
        public void Tell(string message){if(day.hud)day.hud.Notify(message);}
        void OnDestroy(){if(Current==this)Current=null;}
    }
}
