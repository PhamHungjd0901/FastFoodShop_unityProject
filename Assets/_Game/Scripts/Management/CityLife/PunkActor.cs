using UnityEngine;
using UnityEngine.AI;
using System.Collections.Generic;
namespace FastFoodPrototype
{
    public sealed class PunkActor:KitchenStation
    {
        public CityLifeController city;public NpcMotor motor;
        Animator animator;RuntimeAnimatorController normalController;AnimatorOverrideController threatController;float gestureUntil;
        public void Initialize(CityLifeController owner)
        {
            city=owner;stationName="Punk";animator=GetComponent<Animator>();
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
            animator.applyRootMotion=false;
            var carry=GetComponent<PunkCarry>();if(!carry)carry=gameObject.AddComponent<PunkCarry>();carry.Initialize(this,animator,normalController,city.config?city.config.pickupClip:null);
        }
        public override string Prompt=>city&&city.data.arrested?"Punk đang bị cảnh sát xử lý":city&&city.IsDisrupting?"[E] Nói chuyện với Punk":"Punk đang di chuyển";
        public override void Interact(){if(city&&city.IsDisrupting)CityDialogueUI.Current.Open(CityDialogueKind.Punk);else if(city)city.Tell("Chờ Punk dừng lại để nói chuyện.");}
        public void Gesture(){gestureUntil=Time.time+2.4f;}
        public void StopGesture(){gestureUntil=0;}
        void Update()
        {
            if(!animator||!motor)return;
            var carry=GetComponent<PunkCarry>();if(carry&&carry.AnimatingPickup)return;
            var controller=Time.time<gestureUntil&&threatController?threatController:normalController;
            if(animator.runtimeAnimatorController!=controller)animator.runtimeAnimatorController=controller;
            animator.SetFloat("Speed",motor.IsMoving?motor.agent.velocity.magnitude:0);animator.SetFloat("MotionSpeed",1);animator.SetBool("Grounded",true);
        }
        void OnDestroy(){if(threatController)Destroy(threatController);}
    }
    public sealed class PoliceCaseInteraction:KitchenStation
    {
        public CityLifeController city;
        public override string Prompt=>city&&city.day.police.State==PoliceState.Responding?"[E] Nói chuyện với cảnh sát về vụ bảo kê":"Cảnh sát đang di chuyển";
        public override void Interact(){if(city&&city.day.police.State==PoliceState.Responding)CityDialogueUI.Current.Open(CityDialogueKind.Police);else if(city)city.Tell("Chờ cảnh sát tới vị trí để nói chuyện.");}
    }
}
