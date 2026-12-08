using UnityEngine;
using System.Collections.Generic;
namespace FastFoodPrototype
{
    [DefaultExecutionOrder(230)]
    public sealed class PlayerCarryPose:MonoBehaviour
    {
        readonly HashSet<Transform> fittedPlates=new HashSet<Transform>();
        void LateUpdate()
        {
            var third=GetComponent<IUHThirdPerson>();var carry=GetComponent<KitchenCarry>();var action=GetComponent<CookingPlayerAction>();
            if(!third||!third.player.enabled||action&&action.IsWorking)return;
            var animation=GetComponent<CookingNpcAnimation>();var contact=animation?animation.props:null;if(!contact)return;
            var hips=third.animator.GetBoneTransform(HumanBodyBones.Hips);if(!hips)return;
            var rotation=Quaternion.LookRotation(Vector3.ProjectOnPlane(third.visual.forward,Vector3.up));
            if(third.equippedFlashlight){contact.HoldFlashlight(third.equippedFlashlight.transform,hips.position+rotation*new Vector3(.23f,.20f,.30f),rotation);third.equippedFlashlight.Aim(third.player.cameraTransform);return;}
            Transform plate=null;
            var flow=carry.PlayerBurger;
            if(flow&&flow.Step!=BurgerStep.RawHeld)plate=(flow.Step==BurgerStep.CompleteHeld?flow.heldBurgerTray:flow.heldPattyTray).transform;
            else if(MealService.Current&&MealService.Current.Held==MealKind.Fries&&MealService.Current.HeldVisual)plate=MealService.Current.HeldVisual.transform;
            if(plate)
            {
                if(fittedPlates.Add(plate))
                {
                    var renderers=plate.GetComponentsInChildren<Renderer>();
                    if(renderers.Length>0){var bounds=renderers[0].bounds;foreach(var renderer in renderers)bounds.Encapsulate(renderer.bounds);float width=Mathf.Max(bounds.size.x,bounds.size.z);if(width>.001f)plate.localScale*=.42f/width;}
                }
                contact.HoldServingPlate(plate,hips.position+rotation*new Vector3(0,.20f,.38f),rotation);
            }
        }
    }
}
