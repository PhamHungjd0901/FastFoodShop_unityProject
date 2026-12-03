using UnityEngine;

namespace FastFoodPrototype
{
    [DefaultExecutionOrder(220)]
    public sealed class PlayerDrinkCarryPose : MonoBehaviour
    {
        IUHThirdPerson player;
        CookingPropContact contact;
        Transform hips,chest;
        public void Bind(IUHThirdPerson value)
        {
            player=value;
            var cooking=player.GetComponent<CookingPlayerAction>();if(cooking)cooking.InitializeAnimation();
            var driver=player.GetComponent<CookingNpcAnimation>();contact=driver?driver.props:null;
            hips=player.animator.GetBoneTransform(HumanBodyBones.Hips);
            chest=player.animator.GetBoneTransform(HumanBodyBones.Chest);
            // Fit the fountain cup to a single hand; leave serving and NPC prefabs unchanged.
            transform.rotation=Quaternion.LookRotation(Vector3.ProjectOnPlane(player.visual.forward,Vector3.up),Vector3.up);
            var body=transform.Find("FountainCup_01");var renderer=body?body.GetComponent<Renderer>():null;
            if(renderer)
            {
                var bounds=renderer.bounds;float width=Mathf.Max(bounds.size.x,bounds.size.z);
                if(width>.001f)body.localScale*=.114f/width;
            }
        }
        void LateUpdate()
        {
            if(!player||!contact||!hips)return;
            var forward=Vector3.ProjectOnPlane(player.visual.forward,Vector3.up).normalized;
            var upright=Quaternion.LookRotation(forward,Vector3.up);
            var grip=hips.position+upright*new Vector3(.23f,.22f,.30f);
            // Running leans the torso forward; keep the drink ahead of the chest as well as the hips.
            if(chest)grip+=forward*Mathf.Max(0,Vector3.Dot(chest.position-hips.position,forward)-.02f);
            contact.HoldCarriedCup(transform,grip,upright);
        }
        void OnDisable(){if(contact)contact.ReleaseCarriedCup();}
    }
}
