using System.Collections;
using UnityEngine;
namespace FastFoodPrototype
{
    public enum PoliceState { Idle, Driving, Approaching, Responding, Returning, Leaving, Cooldown }
    public sealed class PoliceResponse : MonoBehaviour
    {
        public ShopDay day; public GameObject car,driver,officer;public PolicePatrol patrol;
        public bool CanDiscussCase=>State==PoliceState.Responding||patrol&&patrol.IsAtStop; public NpcMotor motor;
        public GameObject carSourceAsset, officerSourceAsset;
        public Light redLight,blueLight; public AudioSource siren;
        public float driveSpeed=9,respondSeconds=10,cooldownSeconds=25;
        public Vector3 roadStart=new Vector3(-34,.12f,-8.75f),roadTurn=new Vector3(-3.75f,.12f,-8.75f),parking=new Vector3(-3.75f,.12f,-3.7f);
        public PoliceState State {get;private set;}
        public int AcceptedCalls {get;private set;}
        public string Status {get;private set;}="Cảnh sát: chưa có cuộc gọi";
        public bool IsResponding => State!=PoliceState.Idle&&State!=PoliceState.Cooldown;
        public void SetCaseStatus(string text){Status=text;}
        Coroutine routine;
        // Hoạt ảnh: model SWAT là Humanoid nhưng chưa có Animator. Gắn Animator dùng controller đi bộ của người đi đường
        // (StarterAssets: Idle / Walk theo Speed) + avatar SWAT; lúc bắt Punk thay clip Idle bằng clip khống chế (như PunkActor đổi clip đe doạ).
        Animator officerAnimator,driverAnimator;RuntimeAnimatorController walkController;AnimatorOverrideController arrestController;float arrestUntil;Transform arrestTarget;
        public bool IsArresting=>Time.time<arrestUntil;
        void Awake(){car.SetActive(false);officer.SetActive(false);CreateSiren();SetupAnimation();}
        void SetupAnimation()
        {
            var config=Resources.Load<CityLifeConfig>("CityLifeConfig");if(!config||!config.walkingController||!config.policeAvatar)return;
            walkController=config.walkingController;
            if(config.arrestClip)
            {
                arrestController=new AnimatorOverrideController(walkController);var clips=new System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<AnimationClip,AnimationClip>>();arrestController.GetOverrides(clips);
                for(int i=0;i<clips.Count;i++)if(clips[i].Key.name.ToLowerInvariant().Contains("idle"))clips[i]=new System.Collections.Generic.KeyValuePair<AnimationClip,AnimationClip>(clips[i].Key,config.arrestClip);
                arrestController.ApplyOverrides(clips);
            }
            Animator Rig(GameObject owner)
            {
                // Gốc model là transform có xương "Root" bên dưới (officer: model con; driver: chính nó)
                var root=owner.transform.Find("Root")?owner.transform:null;
                foreach(Transform child in owner.transform)if(!root&&child.Find("Root"))root=child;
                if(!root)return null;var a=root.GetComponent<Animator>();if(!a)a=root.gameObject.AddComponent<Animator>();
                a.avatar=config.policeAvatar;a.runtimeAnimatorController=walkController;a.applyRootMotion=false;a.cullingMode=AnimatorCullingMode.AlwaysAnimate;return a;
            }
            officerAnimator=Rig(officer);driverAnimator=Rig(driver);
        }
        // Cảnh sát khống chế đối tượng: quay mặt về phía người bị bắt và chạy clip khống chế trong vài giây
        public void PlayArrest(Transform target,float seconds){arrestTarget=target;arrestUntil=Time.time+seconds;}
        void Animate(Animator a,bool moving,float speed,bool arresting)
        {
            if(!a||!a.isActiveAndEnabled)return;
            var c=arresting&&arrestController?arrestController:walkController;if(a.runtimeAnimatorController!=c)a.runtimeAnimatorController=c;
            a.SetFloat("Speed",moving&&!arresting?speed:0);a.SetFloat("MotionSpeed",1);a.SetBool("Grounded",true);
        }
        void CreateSiren()
        {
            const int rate=22050;var audio=new float[rate*2];float phase=0;
            for(int i=0;i<audio.Length;i++){float freq=(i/(rate/2))%2==0?660:880;phase+=freq/rate;audio[i]=Mathf.Sin(phase*Mathf.PI*2)*.12f;}
            siren.clip=AudioClip.Create("Prototype police siren",audio.Length,1,rate,false);siren.clip.SetData(audio,0);siren.loop=true;siren.spatialBlend=1;siren.minDistance=8;siren.maxDistance=65;siren.volume=.5f;
        }
        void Update()
        {
            bool flash=car.activeSelf&&IsResponding;redLight.enabled=flash&&Mathf.Sin(Time.time*12)>0;blueLight.enabled=flash&&!redLight.enabled;
            if(officer.activeSelf)motor.label.text=Status;
            bool arresting=IsArresting&&officer.activeInHierarchy&&!motor.IsMoving; // đang đi thì luôn chạy clip đi bộ, không trượt
            if(arresting&&arrestTarget){var face=arrestTarget.position-officer.transform.position;face.y=0;if(face.sqrMagnitude>.01f)officer.transform.rotation=Quaternion.Slerp(officer.transform.rotation,Quaternion.LookRotation(face),Time.deltaTime*8);}
            Animate(officerAnimator,motor.IsMoving,motor.IsMoving?motor.agent.velocity.magnitude:0,arresting);Animate(driverAnimator,false,0,false);
        }
        public bool RequestHelp()
        {
            if(State!=PoliceState.Idle){day.hud.Notify(State==PoliceState.Cooldown?"Cảnh sát vừa rời quán; đợi một chút trước khi gọi lại.":"Cảnh sát đã nhận cuộc gọi và đang xử lý.");return false;}
            day.customers.EnsureNavigation();
            if(patrol)patrol.Suspend();AcceptedCalls++;routine=StartCoroutine(Respond());return true;
        }
        // Arrives from the south-west corner of the street grid, turns onto the shop's front road and pulls in.
        RoadPath ArrivalRoute()
        {
            float y=roadStart.y;
            return RoadPath.Build(new[]{new Vector3(TownGrid.RoadX[0],y,TownGrid.RoadZ[0]),new Vector3(TownGrid.RoadX[0],y,roadTurn.z),roadTurn,parking},0,5);
        }
        // Backs out onto the front road, then leaves by the east road to the south-east corner.
        RoadPath DepartureRoute()
        {
            float y=roadStart.y;
            return RoadPath.Build(new[]{parking,roadTurn,new Vector3(TownGrid.RoadX[3],y,roadTurn.z),new Vector3(TownGrid.RoadX[3],y,TownGrid.RoadZ[0])},0,5);
        }
        IEnumerator Respond()
        {
            State=PoliceState.Driving;Status="Cảnh sát: đã nhận cuộc gọi, xe đang tới quán";day.hud.Notify(Status);
            var arrival=ArrivalRoute();arrival.Sample(0,out var first,out var heading);
            car.transform.SetPositionAndRotation(first,Quaternion.LookRotation(heading));car.SetActive(true);driver.SetActive(true);siren.Play();
            yield return RoadPath.Drive(car.transform,arrival,driveSpeed);siren.Stop();driver.SetActive(false);
            State=PoliceState.Approaching;Status="Cảnh sát: đang vào kiểm tra quán";officer.SetActive(true);
            if(motor.Place(new Vector3(-5.1f,.1f,-2.4f)))
            {
                Vector3 goal=day.burger.carry.transform.position;
                if(goal.z>16||goal.z<1)goal=new Vector3(-2.5f,.1f,12);
                var city=CityLifeController.Current; // Punk đang gây rối: đi thẳng tới chỗ hắn để chứng kiến, kể cả ở ngoài vỉa hè
                if(city&&city.IsDisrupting)goal=city.punk.transform.position+(motor.transform.position-city.punk.transform.position).normalized*1.5f;
                yield return motor.WalkTo(goal);
                Status=motor.Arrived?"Cảnh sát Minh: Chúng tôi đã nhận cuộc gọi. Có chuyện gì?":"Cảnh sát Minh: Tôi đang ở cửa quán. Lối đi bên trong bị chặn.";
            }
            else Status="Cảnh sát Minh: Đã tới trước quán, kiểm tra lối vào.";
            State=PoliceState.Responding;day.hud.Notify(Status);float responseElapsed=0;
            while(responseElapsed<respondSeconds||CityLifeController.Current&&CityLifeController.Current.HoldOfficer&&responseElapsed<120){responseElapsed+=Time.deltaTime;yield return null;}
            State=PoliceState.Returning;Status="Cảnh sát: tiếp tục tuần tra, có việc hãy gọi lớn";
            if(motor.agent.enabled&&motor.agent.isOnNavMesh)yield return motor.WalkTo(new Vector3(-5.1f,.1f,-2.4f));
            motor.Halt();motor.agent.enabled=false;officer.SetActive(false);driver.SetActive(true);State=PoliceState.Leaving;
            yield return RoadPath.Drive(car.transform,DepartureRoute(),driveSpeed);
            car.SetActive(false);State=PoliceState.Cooldown;yield return new WaitForSeconds(cooldownSeconds);
            State=PoliceState.Idle;Status="Cảnh sát: đang tuần tra khu phố";routine=null;
        }
        public void ResetResponse()
        {
            if(patrol)patrol.Suspend();if(routine!=null)StopCoroutine(routine);routine=null;motor.Halt();motor.agent.enabled=false;officer.SetActive(false);car.SetActive(false);siren.Stop();arrestUntil=0;arrestTarget=null;State=PoliceState.Idle;Status="Cảnh sát: đang tuần tra khu phố";
        }
        void OnDestroy(){if(siren&&siren.clip)Destroy(siren.clip);}
    }
}
