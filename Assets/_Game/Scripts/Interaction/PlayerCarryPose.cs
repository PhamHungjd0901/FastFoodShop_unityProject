using UnityEngine;
using System.Collections.Generic;
namespace FastFoodPrototype
{
    [DefaultExecutionOrder(230)]
    public sealed class PlayerCarryPose : MonoBehaviour
    {
        readonly HashSet<Transform> fittedPlates = new HashSet<Transform>();
        [Min(.01f)] public float blendSeconds = .2f;
        public Vector3 stockOffset = new Vector3(0, .24f, .42f);
        [Tooltip("Tâm đĩa / khay so với hông (phải, lên, trước). Đủ gần để khuỷu tay cong, đủ xa để mép đĩa không chạm bụng.")]
        public Vector3 plateOffset = new Vector3(0, .24f, .34f);
        float stockWeight;
        bool platePoseActive;
        int carryLayer = -2;
        static readonly int Holding = Animator.StringToHash("TwoHandedHold");
        static readonly HumanBodyBones[] ArmBones = { HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand, HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand };
        void LateUpdate()
        {
            var third=GetComponent<IUHThirdPerson>();var carry=GetComponent<KitchenCarry>();var action=GetComponent<CookingPlayerAction>();
            if(!third||!third.animator||!carry)return;
            var animator=third.animator;
            if(carryLayer==-2)carryLayer=animator.GetLayerIndex("Two Handed Carry");
            var flow=carry.PlayerBurger;
            bool allowed=third.player.enabled && !(action&&action.IsWorking) && !third.IsClimbing && !third.IsInNarrowPassage && !third.IsPushing;
            bool holdingStock=allowed && carry.Held;
            bool holding=allowed && third.IsHolding;
            stockWeight=Mathf.MoveTowards(stockWeight,holding?1f:0f,Time.deltaTime/Mathf.Max(.01f,blendSeconds));
            if(carryLayer>=0)animator.SetLayerWeight(carryLayer,stockWeight);
            if(animator.runtimeAnimatorController && System.Array.Exists(animator.parameters,p=>p.nameHash==Holding))animator.SetBool(Holding,holding);
            if(!third.player.enabled||action&&action.IsWorking)return;
            var animation=GetComponent<CookingNpcAnimation>();var contact=animation?animation.props:null;if(!contact)return;
            if(platePoseActive && (!holding || holdingStock && !carry.Held.IsServingWare && !carry.Held.GetComponentInChildren<FoodPlate>())){contact.ReleaseServingPlate();platePoseActive=false;}
            var hips=animator.GetBoneTransform(HumanBodyBones.Hips);if(!hips)return;
            // The visible rig can yaw relative to the controller root while walking.
            // Build world-space IK targets from the rendered body's facing so carried
            // items and arms turn with the character rather than the camera/controller.
            var bodyForward=third.visual?third.visual.forward:animator.transform.forward;
            var forward=Vector3.ProjectOnPlane(bodyForward,Vector3.up);if(forward.sqrMagnitude<.001f)return;
            var rotation=Quaternion.LookRotation(forward,Vector3.up);
            if(holdingStock)
            {
                var item=carry.Held.transform;
                var bones=new Transform[ArmBones.Length];var before=new Quaternion[ArmBones.Length];
                for(int i=0;i<bones.Length;i++){bones[i]=animator.GetBoneTransform(ArmBones[i]);if(bones[i])before[i]=bones[i].localRotation;}
                item.rotation=rotation;
                if (carry.Held.IsServingWare)
                {
                    var dishCenter = hips.position + rotation * plateOffset;
                    contact.HoldServingPlate(item, dishCenter, rotation);
                    platePoseActive = true;
                    return;
                }
                var foodPlate=item.GetComponentInChildren<FoodPlate>();
                if(foodPlate)
                {
                    var plateCenter=hips.position+rotation*plateOffset;
                    foodPlate.Seat(item,rotation);
                    item.position+=plateCenter-foodPlate.transform.position;
                    var desiredPosition=item.position;var desiredRotation=item.rotation;var plateLocalPosition=foodPlate.transform.localPosition;var plateLocalRotation=foodPlate.transform.localRotation;
                    contact.HoldServingPlate(foodPlate.transform,plateCenter,rotation);platePoseActive=true;
                    for(int i=0;i<bones.Length;i++)if(bones[i])bones[i].localRotation=Quaternion.Slerp(before[i],bones[i].localRotation,stockWeight);
                    item.SetPositionAndRotation(desiredPosition,desiredRotation);
                    foodPlate.transform.localPosition=plateLocalPosition;foodPlate.transform.localRotation=plateLocalRotation;
                    return;
                }
                var renderers=item.GetComponentsInChildren<Renderer>();
                var bounds=renderers.Length>0?renderers[0].bounds:new Bounds(item.position,Vector3.one*.25f);
                foreach(var renderer in renderers)bounds.Encapsulate(renderer.bounds);
                float halfWidth=Mathf.Clamp(Mathf.Max(bounds.extents.x,bounds.extents.z),.09f,.24f);
                var center=hips.position+rotation*stockOffset;
                item.position+=center-bounds.center;
                var itemPosition=item.position;
                contact.HoldGripAtContact(true,center-rotation*Vector3.right*(halfWidth+.025f)-Vector3.up*(bounds.extents.y+.025f));
                contact.HoldGripAtContact(false,center+rotation*Vector3.right*(halfWidth+.025f)-Vector3.up*(bounds.extents.y+.025f));
                for(int i=0;i<bones.Length;i++)if(bones[i])bones[i].localRotation=Quaternion.Slerp(before[i],bones[i].localRotation,stockWeight);
                item.SetPositionAndRotation(itemPosition,rotation);
                return;
            }
            if(!allowed)return;
            if(third.equippedFlashlight){contact.HoldFlashlight(third.equippedFlashlight.transform,hips.position+rotation*new Vector3(.23f,.20f,.30f),rotation);third.equippedFlashlight.Aim(third.player.cameraTransform);return;}
            Transform plate=null;
            if(flow&&flow.Step!=BurgerStep.RawHeld)plate=(flow.Step==BurgerStep.CompleteHeld?flow.heldBurgerTray:flow.heldPattyTray).transform;
            else if(MealService.Current&&MealService.Current.Held==MealKind.Fries&&MealService.Current.HeldVisual)
            {
                var meal=MealService.Current.HeldVisual.transform;var attachment=meal.GetComponentInChildren<FoodPlate>();
                if(attachment)
                {
                    var center=hips.position+rotation*plateOffset;
                    attachment.Seat(meal,rotation);meal.position+=center-attachment.transform.position;
                    var position=meal.position;var mealRotation=meal.rotation;var localPosition=attachment.transform.localPosition;var localRotation=attachment.transform.localRotation;
                    var bones=new Transform[ArmBones.Length];var before=new Quaternion[ArmBones.Length];
                    for(int i=0;i<bones.Length;i++){bones[i]=animator.GetBoneTransform(ArmBones[i]);if(bones[i])before[i]=bones[i].localRotation;}
                    contact.HoldServingPlate(attachment.transform,center,rotation);platePoseActive=true;
                    for(int i=0;i<bones.Length;i++)if(bones[i])bones[i].localRotation=Quaternion.Slerp(before[i],bones[i].localRotation,stockWeight);
                    meal.SetPositionAndRotation(position,mealRotation);attachment.transform.localPosition=localPosition;attachment.transform.localRotation=localRotation;
                    return;
                }
                else plate=meal;
            }
            if(plate)
            {
                if(!plate.GetComponent<FoodPlate>()&&fittedPlates.Add(plate))
                {
                    var renderers=plate.GetComponentsInChildren<Renderer>();
                    if(renderers.Length>0){var bounds=renderers[0].bounds;foreach(var renderer in renderers)bounds.Encapsulate(renderer.bounds);float width=Mathf.Max(bounds.size.x,bounds.size.z);if(width>.001f)plate.localScale*=.42f/width;}
                }
                var center=hips.position+rotation*plateOffset;
                var bones=new Transform[ArmBones.Length];var before=new Quaternion[ArmBones.Length];
                for(int i=0;i<bones.Length;i++){bones[i]=animator.GetBoneTransform(ArmBones[i]);if(bones[i])before[i]=bones[i].localRotation;}
                contact.HoldServingPlate(plate,center,rotation);platePoseActive=true;
                for(int i=0;i<bones.Length;i++)if(bones[i])bones[i].localRotation=Quaternion.Slerp(before[i],bones[i].localRotation,stockWeight);
                plate.SetPositionAndRotation(center,rotation);
            }
        }
        void OnDisable(){var third=GetComponent<IUHThirdPerson>();if(third&&third.animator&&carryLayer>=0){third.animator.SetLayerWeight(carryLayer,0);third.animator.SetBool(Holding,false);}stockWeight=0;}
    }
}
