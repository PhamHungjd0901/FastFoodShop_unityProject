using UnityEngine;
using UnityEngine.AI;
using System.Collections.Generic;
namespace FastFoodPrototype
{
    public sealed class PunkActor:KitchenStation
    {
        public CityLifeController city;public NpcMotor motor;public NpcTalkable talkable;public bool IsCrew;
        Animator animator;RuntimeAnimatorController normalController;AnimatorOverrideController threatController,pushController;float gestureUntil,attackUntil;Transform attackTarget;bool kicking;
        public bool Pushing {get;private set;}
        public bool Attacking=>attackTarget&&Time.time<attackUntil;
        public void Initialize(CityLifeController owner)
        {
            city=owner;stationName="Punk";animator=GetComponent<Animator>();
            talkable=GetComponent<NpcTalkable>();if(!talkable)talkable=gameObject.AddComponent<NpcTalkable>();talkable.displayName="Punk";talkable.kind="Punk";talkable.canChat=true;talkable.turnToPlayer=false;NpcTalkable.AddBody(gameObject,.25f);
            var agent=GetComponent<NavMeshAgent>();if(!agent)agent=gameObject.AddComponent<NavMeshAgent>();agent.radius=.25f;agent.height=1.8f;agent.speed=1.6f;agent.stoppingDistance=.15f;agent.angularSpeed=360;
            motor=GetComponent<NpcMotor>();if(!motor)motor=gameObject.AddComponent<NpcMotor>();motor.agent=agent;
            agent.enabled=false;
            normalController=city.config&&city.config.walkingController?city.config.walkingController:animator.runtimeAnimatorController;
            if(city.config&&city.config.threatClip)
            {
                threatController=new AnimatorOverrideController(normalController);var clips=new List<KeyValuePair<AnimationClip,AnimationClip>>();threatController.GetOverrides(clips);
                for(int i=0;i<clips.Count;i++)if(clips[i].Key.name.ToLowerInvariant().Contains("idle"))clips[i]=new KeyValuePair<AnimationClip,AnimationClip>(clips[i].Key,city.config.threatClip);
                threatController.ApplyOverrides(clips);
            }
            animator.applyRootMotion=false;animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;
            var player=city.day.burger.carry.GetComponent<IUHThirdPerson>();
            var pushClip=player&&player.animator?System.Array.Find(player.animator.runtimeAnimatorController.animationClips,c=>c.name=="Push_Heavy_01_Loop"):null;
            if(pushClip&&normalController)
            {
                pushController=new AnimatorOverrideController(normalController);var clips=new List<KeyValuePair<AnimationClip,AnimationClip>>();pushController.GetOverrides(clips);
                for(int i=0;i<clips.Count;i++)clips[i]=new KeyValuePair<AnimationClip,AnimationClip>(clips[i].Key,pushClip);pushController.ApplyOverrides(clips);
            }
            var carry=GetComponent<PunkCarry>();if(!carry)carry=gameObject.AddComponent<PunkCarry>();carry.Initialize(this,animator,normalController,city.config?city.config.pickupClip:null);
        }
        public override string Prompt=>IsCrew?"Đồng bọn Punk đang gây rối":city&&city.data.arrested?"Punk đang bị cảnh sát xử lý":city&&city.IsDisrupting?"[E] Nói chuyện với Punk":"Punk đang di chuyển";
        public override void Interact(){if(IsCrew){city.Tell("Đồng bọn của Punk đang gây rối. Hãy gọi cảnh sát.");return;}if(city&&city.IsDisrupting&&!(city.blockade&&city.blockade.Busy)&&!(city.actions&&city.actions.Busy)&&NpcChatUI.Current)NpcChatUI.Current.Open(talkable);else if(city)city.Tell("Chờ Punk dừng lại để nói chuyện.");}
        public void Gesture(){gestureUntil=Time.time+2.4f;}
        public void StopGesture(){gestureUntil=0;}
        public void Attack(Transform target,bool kick,float duration)
        {
            attackTarget=target;kicking=kick;attackUntil=Time.time+duration;motor.Halt();
            animator.runtimeAnimatorController=kick?normalController:threatController?threatController:normalController;animator.Play("Idle Walk Run Blend",0,0);
        }
        public void StopAttack(){attackUntil=0;attackTarget=null;}
        public void StartPush(){StopAttack();motor.Halt();Pushing=true;}
        public void StopPush(){Pushing=false;if(animator)animator.speed=1;}
        void LateUpdate()
        {
            if(!Attacking||!kicking||!animator.isHuman)return;
            var upper=animator.GetBoneTransform(HumanBodyBones.RightUpperLeg);var lower=animator.GetBoneTransform(HumanBodyBones.RightLowerLeg);var foot=animator.GetBoneTransform(HumanBodyBones.RightFoot);if(!upper||!lower||!foot)return;
            float wave=Mathf.Sin(Mathf.Clamp01(1-(attackUntil-Time.time)/1.1f)*Mathf.PI);
            var target=Vector3.Lerp(foot.position,transform.position+transform.forward*.85f+Vector3.up*.65f,wave);
            upper.rotation=Quaternion.FromToRotation(foot.position-upper.position,target-upper.position)*upper.rotation;
            lower.rotation=Quaternion.Slerp(lower.rotation,upper.rotation,Mathf.Clamp01(wave)*.65f);
        }
        void Update()
        {
            talkable.canChat=!IsCrew&&city&&city.IsDisrupting&&!(city.blockade&&city.blockade.Busy)&&!(city.actions&&city.actions.Busy);
            if(!animator||!motor)return;
            var carry=GetComponent<PunkCarry>();if(carry&&carry.AnimatingPickup)return;
            if(Pushing&&pushController){animator.runtimeAnimatorController=pushController;animator.SetFloat("Speed",0);animator.SetFloat("MotionSpeed",1);animator.SetBool("Grounded",true);return;}
            if(Attacking){var face=attackTarget.position-transform.position;face.y=0;if(face.sqrMagnitude>.01f)transform.rotation=Quaternion.LookRotation(face);}
            var controller=Attacking?(kicking?normalController:threatController?threatController:normalController):Time.time<gestureUntil&&threatController?threatController:normalController;
            if(animator.runtimeAnimatorController!=controller)animator.runtimeAnimatorController=controller;
            animator.SetFloat("Speed",motor.IsMoving?motor.agent.velocity.magnitude:0);animator.SetFloat("MotionSpeed",1);animator.SetBool("Grounded",true);
        }
        void OnDestroy(){if(threatController)Destroy(threatController);if(pushController)Destroy(pushController);}
    }
    public sealed class PoliceCaseInteraction:KitchenStation
    {
        public CityLifeController city;
        public override string Prompt=>city&&city.day.police.CanDiscussCase?"[E] Nói chuyện với cảnh sát về vụ bảo kê":"Cảnh sát đang di chuyển";
        public override void Interact(){if(city&&city.day.police.CanDiscussCase)CityDialogueUI.Current.Open(CityDialogueKind.Police);else if(city)city.Tell("Chờ cảnh sát tới vị trí để nói chuyện.");}
    }
}
