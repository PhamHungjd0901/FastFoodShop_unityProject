using UnityEngine;

namespace FastFoodPrototype
{
    public sealed class CookingActionTools : MonoBehaviour
    {
        public CookingPropContact contact;
        public Transform pan,wok,knife,board,vegetables,meat,fries,spatula,shaker,bottle,mixingCup,blender,washTub;
        public Transform[] all;
        public LineRenderer liquid;
        // Optional cinematic contact; normal gameplay keeps using its existing station.
        public Transform workPointOverride;
        CookingTestAction action;
        Vector3 firstRight;
        bool measured;
        SideDishStation fryer;
        Vector3[] basketRest;
        public Vector3 ToolTipGoal {get;private set;}
        public Vector3 LeftGripGoal {get;private set;}
        Transform Root=>contact.npc?contact.npc.transform:contact.actor.transform;
        public Vector3 WorkPoint=>workPointOverride?workPointOverride.position:contact.npc&&contact.npc.HasWorkContact?contact.npc.WorkContact:
            Root.TransformPoint(action==CookingTestAction.Grilling||action==CookingTestAction.Pan||action==CookingTestAction.Wok?new Vector3(0,1.20f,.56f):new Vector3(0,1,.45f));
        public void Prepare(CookingTestAction value)
        {
            RestoreBaskets();
            action=value;measured=false;if(all!=null)foreach(var t in all)if(t)t.gameObject.SetActive(false);
            if(contact.spoon&&(int)value>=5)contact.spoon.gameObject.SetActive(false);
            if(liquid)liquid.enabled=false;
        }
        void Show(Transform t){if(t)t.gameObject.SetActive(true);}
        void Hold(Transform tool,bool left,Quaternion rotation,Vector3 gripOffset)
        {
            tool.rotation=rotation;
            tool.position=contact.GripPoint(left)-tool.TransformVector(gripOffset);
        }
        void TipReach(Transform tool,Vector3 localTip,Vector3 target)
        {
            var delta=Vector3.ClampMagnitude(target-tool.TransformPoint(localTip),.8f);
            contact.Reach(false,contact.Bone(HumanBodyBones.RightHand).position+delta);
        }
        public void StepServing()
        {
            Show(spatula);contact.HoldToolAtContact(spatula,Root.rotation,new Vector3(0,-.02f,.15f),WorkPoint+Root.up*.025f);
        }
        public void Step()
        {
            if(!contact||!Root)return;
            var point=WorkPoint;var frame=Root.rotation;
            var right=contact.Bone(HumanBodyBones.RightHand);var left=contact.Bone(HumanBodyBones.LeftHand);
            var rawRight=Root.InverseTransformPoint(right.position);if(!measured){firstRight=rawRight;measured=true;}
            var motion=Vector3.ClampMagnitude(rawRight-firstRight,.1f);
            float handLift=Mathf.Clamp(.035f+motion.y,.01f,.12f);
            bool cutting=action==CookingTestAction.Cutting||action==CookingTestAction.CuttingLoop;
            bool washing=action==CookingTestAction.Washing||action==CookingTestAction.WashingLoop;
            bool stir=action==CookingTestAction.Stirring||action==CookingTestAction.StirringLoop;
            if(cutting)
            {
                bool playerCutting=contact.npc&&contact.npc.player&&contact.npc.player.IsWorking;
                if(!playerCutting){Show(board);Show(vegetables);board.SetPositionAndRotation(point,frame);vegetables.SetPositionAndRotation(point+Root.up*.025f,frame);}
                Show(knife);
                if(playerCutting)
                {
                    contact.HoldGripAtContact(true,point-Root.right*.065f+Root.up*.045f);
                    float lift=.025f+(1-Mathf.Cos(contact.ActionTime*Mathf.PI*3))*.025f;
                    contact.HoldToolAtContact(knife,frame,new Vector3(0,-.025f,.07f),point+Root.right*.02f+Root.up*lift);
                    return;
                }
                contact.ReachGrip(true,point-Root.right*.085f+Root.up*.04f);
                Hold(knife,false,frame,Vector3.zero);
                float chopLift=Mathf.Clamp(.035f+motion.y*1.6f,.005f,.12f);
                TipReach(knife,new Vector3(0,-.025f,.07f),point+Root.right*.02f+Root.up*(.02f+chopLift));
                Hold(knife,false,frame,Vector3.zero);
            }
            else if(washing)
            {
                if(!contact.npc||!contact.npc.HasWorkContact)Show(washTub);Show(vegetables);washTub.SetPositionAndRotation(point,frame);
                float offset=Mathf.Clamp(right.position.y-left.position.y,-.035f,.035f);
                contact.ReachGrip(true,point-Root.right*.055f+Root.up*.09f);
                contact.ReachGrip(false,point+Root.right*.055f+Root.up*(.09f+offset));
                vegetables.position=(contact.GripPoint(true)+contact.GripPoint(false))*.5f;
            }
            else if(action==CookingTestAction.Pan||action==CookingTestAction.Wok||action==CookingTestAction.Grilling)
            {
                if(contact.npc&&contact.npc.HasWorkContact)
                {
                    if(action==CookingTestAction.Grilling){StepGrill(point,frame);return;}
                    var staff=contact.npc.worker?contact.npc.worker.GetComponent<StaffMember>():null;
                    var station=staff?staff.sideStation:contact.npc.player?contact.npc.player.SideStation:null;
                    if(station&&station.kind==MealKind.Fries)
                    {
                        fryer=station;
                        if(basketRest==null&&fryer.cookingBaskets!=null){basketRest=new Vector3[fryer.cookingBaskets.Length];for(int i=0;i<basketRest.Length;i++)basketRest[i]=fryer.cookingBaskets[i].localPosition;}
                        float lift=Mathf.Clamp(motion.y*.4f,-.015f,.045f);
                        if(fries){Show(fries);fries.SetPositionAndRotation(point+Root.forward*.24f+Root.up*(-.13f+lift),frame);}
                        if(basketRest!=null)for(int i=0;i<basketRest.Length;i++)fryer.cookingBaskets[i].localPosition=basketRest[i]+Vector3.up*lift;
                        contact.ReachGrip(true,point-Root.right*.11f+Root.up*lift);
                        contact.ReachGrip(false,point+Root.right*.11f+Root.up*lift);return;
                    }
                }
                if(action==CookingTestAction.Grilling)StepGrill(point,frame);
                else StepSkillet(point,frame);
            }
            else if(action==CookingTestAction.Blending)
            {
                Show(blender);blender.SetPositionAndRotation(point,frame);
                contact.ReachGrip(true,point-Root.right*.07f+Root.up*.2f);
                contact.ReachGrip(false,point+Root.up*.09f-Root.forward*.085f);
            }
            else if(action==CookingTestAction.Pouring||stir)
            {
                Show(mixingCup);Hold(mixingCup,true,frame,new Vector3(0,.07f,0));
                if(contact.npc)
                {contact.ReachGrip(true,point+Root.up*.07f);Hold(mixingCup,true,frame,new Vector3(0,.07f,0));}
                if(stir)
                {
                    var spoon=contact.spoon;Show(spoon);var rotation=Quaternion.LookRotation(-Root.up,Root.forward);
                    Hold(spoon,false,rotation,Vector3.zero);
                    TipReach(spoon,new Vector3(0,0,.12f),mixingCup.position+Root.up*.08f+Root.TransformVector(new Vector3(motion.x*.15f,0,motion.z*.15f)));
                    Hold(spoon,false,rotation,Vector3.zero);
                }
                else
                {
                    Show(bottle);
                    float phase=contact.ActionTime%contact.ActionDuration/contact.ActionDuration;
                    float tilt=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.12f,.35f,phase))*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.75f,.95f,phase)));
                    var rotation=frame*Quaternion.AngleAxis(tilt*80,Vector3.forward);
                    var top=mixingCup.position+Root.up*.24f+Root.right*.035f;
                    contact.ReachGrip(false,top-rotation*Vector3.up*.115f);
                    Hold(bottle,false,rotation,new Vector3(0,.075f,0));
                    if(liquid){liquid.enabled=Vector3.Dot(bottle.up,Root.up)<.7f;liquid.SetPosition(0,bottle.TransformPoint(new Vector3(0,.19f,0)));liquid.SetPosition(1,mixingCup.position+Root.up*.105f);}
                }
            }
            else if(action==CookingTestAction.Seasoning||action==CookingTestAction.Pepper)
            {
                Show(shaker);
                if(!contact.npc){Show(pan);pan.SetPositionAndRotation(point,frame);}
                var rotation=frame*Quaternion.Euler(155,0,0);
                contact.ReachGrip(false,point+Root.up*(.20f+handLift));
                Hold(shaker,false,rotation,new Vector3(0,.045f,0));
                contact.ReachGrip(true,point-Root.right*.19f+Root.up*.06f);
            }
        }
        void StepGrill(Vector3 point,Quaternion frame)
        {
            float duration=Mathf.Max(.1f,contact.ActionDuration);
            int cycles=Mathf.Max(1,Mathf.RoundToInt(duration/1.8f));
            float cycle=contact.ActionTime/duration*cycles;
            float phase=Mathf.Repeat(cycle,1);
            float slide=SmoothPhase(phase,.08f,.40f)*(1-SmoothPhase(phase,.84f,1));
            float lift=SmoothPhase(phase,.42f,.62f)*(1-SmoothPhase(phase,.70f,.84f));
            bool atStation=contact.npc&&contact.npc.HasWorkContact;
            float baseHeight=atStation?-.01f:.034f;
            ToolTipGoal=point+Root.up*(baseHeight+.08f*lift)-Root.forward*(.11f*(1-slide));
            Show(spatula);
            if(!atStation)
            {
                Show(pan);Show(meat);pan.SetPositionAndRotation(point,frame);
                meat.position=point+Root.up*(.058f+.08f*lift);
                float turn=Mathf.Floor(cycle)+SmoothPhase(phase,.55f,.76f);
                meat.rotation=frame*Quaternion.Euler(0,0,180*turn);
            }
            contact.HoldToolAtContact(spatula,frame*Quaternion.Euler(-6*lift,0,0),
                new Vector3(0,-.02f,.15f),ToolTipGoal,true);
        }
        void StepSkillet(Vector3 point,Quaternion frame)
        {
            bool isWok=action==CookingTestAction.Wok;
            var pot=isWok?wok:pan;
            float duration=Mathf.Max(.1f,contact.ActionDuration);
            int cycles=Mathf.Max(1,Mathf.RoundToInt(duration/1.8f));
            float phase=contact.ActionTime/duration*cycles*Mathf.PI*2;
            float bob=(1-Mathf.Cos(phase))*.012f;
            var centre=point-Root.right*.03f+Root.up*bob+Root.forward*(Mathf.Sin(phase)*.012f);
            Show(pot);Show(vegetables);Show(spatula);
            pot.SetPositionAndRotation(centre,frame*Quaternion.Euler(Mathf.Sin(phase)*5,-70,0));
            vegetables.SetPositionAndRotation(pot.TransformPoint(new Vector3(0,isWok?.085f:.045f,0)),pot.rotation);
            LeftGripGoal=pot.TransformPoint(isWok?new Vector3(-.23f,.035f,0):new Vector3(-.22f,.025f,0));
            contact.HoldGripAtContact(true,LeftGripGoal);
            ToolTipGoal=pot.TransformPoint(new Vector3(Mathf.Cos(phase)*.045f,isWok?.09f:.05f,Mathf.Sin(phase)*.045f));
            contact.HoldToolAtContact(spatula,frame*Quaternion.Euler(0,Mathf.Sin(phase)*8,0),
                new Vector3(0,-.02f,.15f),ToolTipGoal);
        }
        static float SmoothPhase(float phase,float start,float end)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(start,end,phase));
        void RestoreBaskets(){if(fryer&&basketRest!=null)for(int i=0;i<basketRest.Length;i++)if(fryer.cookingBaskets[i])fryer.cookingBaskets[i].localPosition=basketRest[i];basketRest=null;fryer=null;}
        void OnDisable(){RestoreBaskets();}
    }
}
