using System.Collections;
using System.Collections.Generic;
using UnityEngine;
namespace FastFoodPrototype
{
    [DefaultExecutionOrder(100)]
    public sealed class PunkCarry:MonoBehaviour
    {
        PunkActor actor;Animator animator;AnimatorOverrideController pickupController;AnimationClip pickupClip;
        Transform held,originalParent;Vector3 originalScale;Rigidbody body;bool wasKinematic,usedGravity;
        Collider[] colliders;bool[] colliderStates;
        public bool AnimatingPickup {get;private set;}
        public Transform Held=>held;
        public void Initialize(PunkActor owner,Animator rig,RuntimeAnimatorController controller,AnimationClip clip)
        {
            actor=owner;animator=rig;pickupClip=clip;
            if(!controller||!clip)return;
            pickupController=new AnimatorOverrideController(controller);var clips=new List<KeyValuePair<AnimationClip,AnimationClip>>();pickupController.GetOverrides(clips);
            for(int i=0;i<clips.Count;i++)if(clips[i].Key.name.ToLowerInvariant().Contains("idle"))clips[i]=new KeyValuePair<AnimationClip,AnimationClip>(clips[i].Key,clip);
            pickupController.ApplyOverrides(clips);
        }
        public IEnumerator PickUp(Transform item)
        {
            if(!item||held||AnimatingPickup||!pickupController)yield break;
            actor.motor.Halt();var face=item.position-transform.position;face.y=0;if(face.sqrMagnitude>.001f)transform.rotation=Quaternion.LookRotation(face);
            AnimatingPickup=true;animator.runtimeAnimatorController=pickupController;animator.SetFloat("Speed",0);animator.Play("Idle Walk Run Blend",0,0);
            yield return new WaitForSeconds(pickupClip.length*.7f);
            if(item){held=item;originalParent=item.parent;originalScale=item.localScale;body=item.GetComponent<Rigidbody>();if(body){wasKinematic=body.isKinematic;usedGravity=body.useGravity;body.isKinematic=true;body.useGravity=false;}
                colliders=item.GetComponentsInChildren<Collider>();colliderStates=new bool[colliders.Length];for(int i=0;i<colliders.Length;i++){colliderStates[i]=colliders[i].enabled;colliders[i].enabled=false;}
                item.SetParent(transform,true);}
            yield return new WaitForSeconds(pickupClip.length*.3f);AnimatingPickup=false;
        }
        public void Drop(Vector3 position)
        {
            if(!held)return;held.SetParent(originalParent,true);held.position=position;held.localScale=originalScale;
            if(body){body.isKinematic=wasKinematic;body.useGravity=usedGravity;}
            if(colliders!=null)for(int i=0;i<colliders.Length;i++)if(colliders[i])colliders[i].enabled=colliderStates[i];
            held=null;body=null;colliders=null;colliderStates=null;
        }
        public IEnumerator Place(Vector3 position)
        {
            if(!held||AnimatingPickup||!pickupController)yield break;
            actor.motor.Halt();AnimatingPickup=true;animator.runtimeAnimatorController=pickupController;animator.SetFloat("Speed",0);animator.Play("Idle Walk Run Blend",0,0);
            yield return new WaitForSeconds(pickupClip.length*.7f);Drop(position);yield return new WaitForSeconds(pickupClip.length*.3f);
            animator.speed=1;AnimatingPickup=false;
        }
        void LateUpdate()
        {
            if(!held||!animator||!animator.isHuman)return;
            Arm(true,transform.TransformPoint(new Vector3(-.17f,1.07f,.43f)));Arm(false,transform.TransformPoint(new Vector3(.17f,1.07f,.43f)));
            held.position=transform.TransformPoint(new Vector3(0,1.05f,.43f));held.rotation=transform.rotation;
        }
        void Arm(bool left,Vector3 target)
        {
            var upper=animator.GetBoneTransform(left?HumanBodyBones.LeftUpperArm:HumanBodyBones.RightUpperArm);var lower=animator.GetBoneTransform(left?HumanBodyBones.LeftLowerArm:HumanBodyBones.RightLowerArm);var hand=animator.GetBoneTransform(left?HumanBodyBones.LeftHand:HumanBodyBones.RightHand);if(!upper||!lower||!hand)return;
            var shoulder=upper.position;float l1=Vector3.Distance(shoulder,lower.position),l2=Vector3.Distance(lower.position,hand.position);var delta=target-shoulder;
            float distance=Mathf.Clamp(delta.magnitude,Mathf.Abs(l1-l2)+.001f,l1+l2-.002f);var direction=delta.normalized;var bend=Vector3.ProjectOnPlane(transform.right*(left?-1:1)-transform.forward*.3f,direction).normalized;
            float along=(l1*l1-l2*l2+distance*distance)/(2*distance);var elbow=shoulder+direction*along+bend*Mathf.Sqrt(Mathf.Max(0,l1*l1-along*along));
            upper.rotation=Quaternion.FromToRotation(lower.position-shoulder,elbow-shoulder)*upper.rotation;lower.rotation=Quaternion.FromToRotation(hand.position-lower.position,target-lower.position)*lower.rotation;
        }
        void OnDisable(){StopAllCoroutines();AnimatingPickup=false;if(animator)animator.speed=1;if(held)Drop(held.position);}
        void OnDestroy(){if(pickupController)Destroy(pickupController);}
    }
}
