using System.Collections.Generic;
using UnityEngine;

namespace FastFoodPrototype
{
    [DefaultExecutionOrder(150)]
    public sealed class CookingPropContact : MonoBehaviour
    {
        public CookingActionPreview preview;
        public CookingNpcAnimation npc;
        public CookingActionTools tools;
        public Animator actor;
        public Transform bowl, spoon, cup, chair, counter, receivingPlate, servedFood, mouth;
        public Transform[] chairLegs;
        public Vector3 bowlGrip, spoonGrip;
        public Quaternion spoonRotation = Quaternion.identity;
        public Vector3 spoonEulerOffset;
        public Vector3 cupOffset;
        struct Finger { public Transform bone; public Quaternion rest; public Vector3 axis; public int joint,index; public bool left; }
        readonly List<Finger> fingers = new List<Finger>();
        readonly Dictionary<int,Transform> digits=new Dictionary<int,Transform>();
        Quaternion cupBase;
        Quaternion drinkCupRotation,naturalGripReference;
        Quaternion eatingSpoonSocket=Quaternion.identity;
        Vector3 thumbTipLocal;
        Vector3 rightThumbSide,leftThumbSide;
        bool counterHeightReady;
        Vector3 counterBasePosition;
        Transform[] counterHeightLegs;
        Vector3[] counterLegPositions,counterLegScales;
        Vector3 cupGripCorrection;
        bool cupGripFitted;
        readonly Dictionary<Transform,Vector3> fingerTips=new Dictionary<Transform,Vector3>();
        readonly float[] cupWrapSigns=new float[5];
        bool initialized;
        Transform heldMeal,bite;
        bool fingerFood;
        bool BowlEating=>(CurrentAction==CookingTestAction.Eating||CurrentAction==CookingTestAction.EatingLoop)&&!fingerFood;
        public CookingTestAction CurrentAction=>preview?preview.Action:npc.ActiveAction;
        public float ActionTime=>preview?preview.ClipTime:npc.MotionTime;
        public float ActionDuration=>preview?preview.Duration:npc.Duration;
        public Vector3 EatingContact=>fingerFood&&bite?bite.position:spoon.TransformPoint(new Vector3(0,0,.12f));
        public bool EatingScoopPhase {get;private set;}
        public bool EatingMouthPhase {get;private set;}
        public Vector3 CupGripCorrection=>cupGripCorrection;
        public Vector3 EatingGoal {get;private set;}
        public Vector3 EatingHandlePoint
        {
            get
            {
                var thumb=Digit(Hand(false),false,13);
                return thumb?(thumb.TransformPoint(thumbTipLocal)+EatingIndexContact+EatingGripNormal*.007f)*.5f:GripPoint(false);
            }
        }
        Vector3 EatingGripNormal=>PalmFrame(false)*eatingSpoonSocket*Vector3.up;
        Vector3 EatingIndexContact
        {
            get
            {
                var knuckle=Digit(Hand(false),false,22);var baseJoint=Digit(Hand(false),false,21);
                return knuckle?(baseJoint?Vector3.Lerp(knuckle.position,baseJoint.position,.28f):knuckle.position):GripPoint(false);
            }
        }
        public float EatingPinchGap
        {
            get
            {
                var thumb=Digit(Hand(false),false,13);
                return thumb?Vector3.Distance(thumb.TransformPoint(thumbTipLocal),EatingIndexContact+EatingGripNormal*.015f):0;
            }
        }
        public Transform Bone(HumanBodyBones bone)=>npc?npc.Bone(bone):actor.GetBoneTransform(bone);
        public void InitializeRig()
        {
            Initialize();
            if(!mouth&&npc)
            {
                var head=Bone(HumanBodyBones.Head);var go=new GameObject("Mouth contact");go.transform.SetParent(head,false);
                var le=Bone(HumanBodyBones.LeftEye);var re=Bone(HumanBodyBones.RightEye);
                go.transform.position=le&&re?(le.position+re.position)*.5f-npc.transform.up*.055f+npc.transform.forward*.015f:head.position+npc.transform.up*.015f+npc.transform.forward*.09f;mouth=go.transform;
            }
            if(tools)tools.contact=this;
            if(npc&&npc.customer&&npc.customer.OrderAccepted&&!heldMeal&&npc.library)
            {
                bool burger=npc.customer.order.burger;
                var prefab=burger?npc.library.customerBurger:npc.library.customerFries;
                if(prefab)
                {
                    heldMeal=MealModel(prefab,.14f,"Customer meal");
                    if(burger)bite=MealModel(prefab,.045f,"Burger bite");
                    else
                    {
                        var go=GameObject.CreatePrimitive(PrimitiveType.Cube);Destroy(go.GetComponent<Collider>());bite=go.transform;bite.SetParent(transform,false);bite.name="French fry bite";bite.localScale=new Vector3(.009f,.009f,.055f);
                        bite.GetComponent<Renderer>().material.color=new Color(1,.66f,.13f);
                    }
                    fingerFood=true;
                }
            }
        }
        Transform MealModel(GameObject prefab,float width,string name)
        {
            var root=new GameObject(name).transform;root.SetParent(transform,false);
            var model=Instantiate(prefab,root);var renderers=model.GetComponentsInChildren<Renderer>(true);
            var bounds=renderers[0].bounds;foreach(var renderer in renderers)bounds.Encapsulate(renderer.bounds);
            model.transform.localScale*=width/Mathf.Max(bounds.size.x,bounds.size.z);
            bounds=renderers[0].bounds;foreach(var renderer in renderers)bounds.Encapsulate(renderer.bounds);
            model.transform.position+=root.position-bounds.center;
            foreach(var collider in model.GetComponentsInChildren<Collider>(true))Destroy(collider);
            foreach(var t in root.GetComponentsInChildren<Transform>(true))t.gameObject.layer=2;
            return root;
        }

        public void Prepare(CookingTestAction action)
        {
            Initialize();
            if(npc&&npc.customer)InitializeRig();
            bool drink = action == CookingTestAction.Drinking;
            bool basic=(int)action<5;
            bowl.gameObject.SetActive(basic&&!drink); spoon.gameObject.SetActive(basic&&!drink); cup.gameObject.SetActive(drink);
            if(fingerFood)
            {
                bowl.gameObject.SetActive(false);spoon.gameObject.SetActive(false);
                heldMeal.gameObject.SetActive(basic&&!drink&&!(npc&&npc.customer&&npc.customer.DiningTray));
                bite.gameObject.SetActive(basic&&!drink);
            }
            bool plating = action == CookingTestAction.Serving || action == CookingTestAction.SelfServing;
            SetCounterHeight(preview&&(action==CookingTestAction.Grilling||action==CookingTestAction.Pan||action==CookingTestAction.Wok)?.20f:0);
            counter.gameObject.SetActive(preview&&(plating||(int)action>=5)); receivingPlate.gameObject.SetActive(plating);
            chair.gameObject.SetActive(action == CookingTestAction.Eating || action == CookingTestAction.EatingLoop);
            drinkCupRotation=actor.transform.rotation;
            var drinkGrip=Quaternion.LookRotation(new Vector3(-.65f,.60f,.45f),naturalGripReference*Vector3.up);
            cupBase=drink?Quaternion.Inverse(drinkGrip)*Quaternion.Euler(-35,0,0):Quaternion.Inverse(PalmFrame(false))*actor.transform.rotation;
            cupGripFitted=false;cupGripCorrection=Vector3.zero;
            System.Array.Clear(cupWrapSigns,0,cupWrapSigns.Length);
            if(tools)tools.Prepare(action);
        }
        void SetCounterHeight(float extra)
        {
            if(!counterHeightReady)
            {
                counterHeightReady=true;counterBasePosition=counter.localPosition;
                var legs=new List<Transform>();
                foreach(var t in counter.GetComponentsInChildren<Transform>(true))if(t.name=="Counter leg")legs.Add(t);
                counterHeightLegs=legs.ToArray();counterLegPositions=new Vector3[legs.Count];counterLegScales=new Vector3[legs.Count];
                for(int i=0;i<legs.Count;i++){counterLegPositions[i]=legs[i].localPosition;counterLegScales[i]=legs[i].localScale;}
            }
            counter.localPosition=counterBasePosition+Vector3.up*extra;
            for(int i=0;i<counterHeightLegs.Length;i++)
            {
                counterHeightLegs[i].localPosition=counterLegPositions[i]-Vector3.up*(extra*.5f);
                var scale=counterLegScales[i];scale.y+=extra;counterHeightLegs[i].localScale=scale;
            }
        }

        void Initialize()
        {
            if (initialized || !actor || (!npc&&!actor.isHuman)) return;
            foreach (bool left in new[] { true, false })
            {
                var hand = Hand(left); var normal = PalmFrame(left) * Vector3.up;
                for (int finger = 0; finger < 5; finger++)
                    for (int joint = 0; joint < 3; joint++)
                    {
                        var bone = Digit(hand, left, finger == 0 ? 11 + joint : (finger + 1) * 10 + joint + 2);
                        if (!bone) continue;
                        var forward = bone.childCount > 0 ? bone.GetChild(0).position - bone.position : bone.position - bone.parent.position;
                        var axis = Vector3.Cross(forward.normalized, -normal).normalized;
                        fingers.Add(new Finger { bone = bone, rest = bone.localRotation, axis = bone.InverseTransformDirection(axis), joint = joint,index=finger, left = left });
                    }
            }
            // A spoon lies across the pinch grip, rather than along the fingers.
            // Choose the roll with the thumb above the index to avoid an inverted wrist.
            var frame=PalmFrame(false);
            var thumbBase=Digit(Hand(false),false,11);var indexBase=Digit(Hand(false),false,22);
            var thumbSide=thumbBase&&indexBase?Quaternion.Inverse(frame)*(thumbBase.position-indexBase.position):Vector3.left;
            rightThumbSide=thumbSide;
            var leftFrame=PalmFrame(true);var leftThumb=Digit(Hand(true),true,11);var leftIndex=Digit(Hand(true),true,22);
            leftThumbSide=leftThumb&&leftIndex?Quaternion.Inverse(leftFrame)*(leftThumb.position-leftIndex.position):Vector3.right;
            var forwardReference=new Vector3(0,.7071068f,.7071068f);
            var a=Quaternion.LookRotation(forwardReference,Vector3.right);
            var b=Quaternion.LookRotation(forwardReference,Vector3.left);
            var handReference=(a*thumbSide).y>(b*thumbSide).y?a:b;
            naturalGripReference=handReference;
            eatingSpoonSocket=Quaternion.Inverse(handReference)*Quaternion.LookRotation(Vector3.left,Vector3.up);
            CacheThumbTip();
            initialized = true;
        }

        void CacheThumbTip()
        {
            for(int finger=0;finger<5;finger++)
            {
                var end=Digit(Hand(false),false,finger==0?13:(finger+1)*10+4);
                var previous=Digit(Hand(false),false,finger==0?12:(finger+1)*10+3);
                if(!end||!previous)continue;
                var offset=CacheFingerTip(end,previous);fingerTips[end]=offset;
                if(finger==0)thumbTipLocal=offset;
            }
        }
        Vector3 CacheFingerTip(Transform end,Transform previous)
        {
            var axis=(end.position-previous.position).normalized;
            var tipLocal=end.InverseTransformVector(axis*.018f);
            foreach(var renderer in actor.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                int boneIndex=System.Array.IndexOf(renderer.bones,end);
                if(boneIndex<0||!renderer.sharedMesh)continue;
                var baked=new UnityEngine.Mesh();renderer.BakeMesh(baked);
                var vertices=baked.vertices;var weights=renderer.sharedMesh.boneWeights;
                float furthest=0;var candidates=new List<Vector3>();
                for(int i=0;i<vertices.Length&&i<weights.Length;i++)
                {
                    var w=weights[i];
                    float influence=(w.boneIndex0==boneIndex?w.weight0:0)+(w.boneIndex1==boneIndex?w.weight1:0)
                        +(w.boneIndex2==boneIndex?w.weight2:0)+(w.boneIndex3==boneIndex?w.weight3:0);
                    if(influence<.5f)continue;
                    var point=renderer.transform.TransformPoint(vertices[i]);
                    if((point-end.position).sqrMagnitude>.0049f)continue;
                    candidates.Add(point);furthest=Mathf.Max(furthest,Vector3.Dot(point-end.position,axis));
                }
                if(furthest>.005f)
                {
                    var sum=Vector3.zero;int count=0;
                    foreach(var point in candidates)if(Vector3.Dot(point-end.position,axis)>=furthest-.003f){sum+=point;count++;}
                    if(count>0)tipLocal=end.InverseTransformPoint(sum/count);
                }
                if(Application.isPlaying)Destroy(baked);else DestroyImmediate(baked);
            }
            return tipLocal;
        }

        Transform Hand(bool left) => Bone(left ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand);
        Transform Digit(Transform hand, bool left, int number)
        {
            int key=number+(left?0:100);
            if(digits.TryGetValue(key,out var cached))return cached;
            int finger=number/10-1;int joint=number%10-(finger==0?1:2);
            if(finger>=0&&finger<5&&joint>=0&&joint<3)
            {
                var mapped=Bone((HumanBodyBones)((int)(left?HumanBodyBones.LeftThumbProximal:HumanBodyBones.RightThumbProximal)+finger*3+joint));
                if(mapped){digits[key]=mapped;return mapped;}
            }
            string name = "Base Human" + (left ? "L" : "R") + "Digit" + number;
            foreach (var t in hand.GetComponentsInChildren<Transform>()) if (t.name == name){digits[key]=t;return t;}
            digits[key]=null;
            return null;
        }
        public Quaternion PalmFrame(bool left)
        {
            var hand = Hand(left); var middle = Digit(hand, left, 32); var index = Digit(hand, left, 22); var pinky = Digit(hand, left, 52);
            if (!middle || !index || !pinky) return hand.rotation;
            var forward = (middle.position - hand.position).normalized;
            var across = (pinky.position - index.position).normalized;
            var normal = left ? Vector3.Cross(across, forward) : Vector3.Cross(forward, across);
            return Quaternion.LookRotation(forward, normal);
        }

        void LateUpdate()
        {
            if ((!preview&&!npc) || (preview&&!preview.Ready) || (npc&&!npc.IsActive) || !actor) return;
            Initialize();
            if(npc&&npc.HasWorkContact)receivingPlate.position=npc.WorkContact;
            bool drinking = CurrentAction == CookingTestAction.Drinking;
            if(drinking)
            {
                var head=Bone(HumanBodyBones.Head);var hand=Hand(false);
                float lift=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.35f,.18f,head.position.y-hand.position.y));
                drinkCupRotation=actor.transform.rotation*Quaternion.Euler(-35*lift,0,0);
            }
            bool basketGrip=npc&&npc.worker&&CurrentAction==CookingTestAction.Pan;
            foreach (var f in fingers)
            {
                float bend = f.left ? f.joint == 1 ? 25 : 15 : f.joint == 1 ? 55 : f.joint == 0 ? 20 : 35;
                if (drinking && f.left) bend = 0;
                if(basketGrip)bend=f.index==0?(f.joint==1?30:20):f.joint==1?70:f.joint==0?25:50;
                if(f.left&&(CurrentAction==CookingTestAction.Wok||preview&&CurrentAction==CookingTestAction.Pan))
                    bend=f.index==0?(f.joint==1?25:15):f.joint==1?65:f.joint==0?20:45;
                if(BowlEating&&!f.left)
                    bend=f.index==0?(f.joint==1?25:15):f.joint==1?70:f.joint==0?20:45;
                if(CurrentAction==CookingTestAction.Grilling&&!f.left)
                    bend=f.index==0?(f.joint==1?25:15):f.joint==1?75:f.joint==0?20:45;
                f.bone.localRotation = f.rest * Quaternion.AngleAxis(bend, f.axis);
            }
            if(BowlEating)
            {
                var thumb=Digit(Hand(false),false,11);
                var middle=Digit(Hand(false),false,12);
                var end=Digit(Hand(false),false,13);
                var index=Digit(Hand(false),false,23);
                if(thumb&&middle&&end&&index)
                {
                    var offset=end.TransformVector(thumbTipLocal);
                    SolveLimb(thumb,middle,end,EatingIndexContact+EatingGripNormal*.015f-offset,PalmFrame(false)*Vector3.right);
                }
            }
            if((int)CurrentAction>=5)
            {
                if(tools)tools.Step();
                if(preview){GroundFoot(true);GroundFoot(false);}
                return;
            }
            if(npc&&npc.HasWorkContact&&(CurrentAction==CookingTestAction.Serving||CurrentAction==CookingTestAction.SelfServing))
            {bowl.gameObject.SetActive(false);spoon.gameObject.SetActive(false);if(tools)tools.StepServing();return;}
            var left = Hand(true); var right = Hand(false);
            bool correctedEating=ApplyEatingMotion();
            float eatingLift=0;
            if(BowlEating&&!correctedEating)
            {
                var head=Bone(HumanBodyBones.Head);
                eatingLift=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.325f,.26f,Vector3.Distance(right.position,head.position)));
                // Keep the bowl near the lower chest and let the forearm lift the spoon.
                SolveLimb(Bone(HumanBodyBones.LeftUpperArm),Bone(HumanBodyBones.LeftLowerArm),left,
                    left.position-actor.transform.up*.10f,-actor.transform.up-actor.transform.right*.25f,true);
                var target=right.position-actor.transform.up*(.10f*(1-eatingLift));
                SolveLimb(Bone(HumanBodyBones.RightUpperArm),Bone(HumanBodyBones.RightLowerArm),right,
                    target,-actor.transform.up+actor.transform.right*.25f,true);
            }
            PlaceTools(drinking);
            if(BowlEating&&!correctedEating)
            {
                // Point the spoon towards the lips, leaving the wrist in front of the face.
                var towardsLips=-actor.transform.forward+actor.transform.up*.15f-actor.transform.right*.15f;
                var rotation=Quaternion.Slerp(spoon.rotation,Quaternion.LookRotation(towardsLips,actor.transform.up),eatingLift);
                right.rotation=rotation*Quaternion.Inverse(spoon.rotation)*right.rotation;
                PlaceTools(false);
            }
            if (mouth&&!correctedEating)
            {
                var head = Bone(HumanBodyBones.Head);
                Vector3 from, target; float weight;
                if (drinking)
                {
                    from = CupLip(); target = mouth.position;
                    weight = Mathf.SmoothStep(0,1,Mathf.InverseLerp(.35f,.18f,head.position.y-right.position.y));
                }
                else if (CurrentAction == CookingTestAction.Eating || CurrentAction == CookingTestAction.EatingLoop)
                {
                    from = EatingContact; target = mouth.position;
                    weight = BowlEating?eatingLift:Mathf.SmoothStep(0,1,Mathf.InverseLerp(.325f,.26f,Vector3.Distance(right.position,head.position)));
                }
                else
                {
                    from = spoon.TransformPoint(new Vector3(0,0,.12f)); target = receivingPlate.position+Vector3.up*.025f;
                    float forward = actor.transform.InverseTransformPoint(right.position).z;
                    weight = Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.29f,1.16f,right.position.y))*Mathf.SmoothStep(0,1,Mathf.InverseLerp(.15f,.24f,forward));
                }
                if(drinking)
                {
                    for(int i=0;i<7;i++)
                    {
                        var upper=Bone(HumanBodyBones.RightUpperArm);var lower=Bone(HumanBodyBones.RightLowerArm);
                        var wrist=right.position+Vector3.ClampMagnitude(mouth.position-CupLip(),.4f)*weight;
                        float length=Vector3.Distance(lower.position,right.position);
                        var elbow=wrist-PalmFrame(false)*Vector3.forward*length;
                        var local=actor.transform.InverseTransformPoint(elbow);
                        var shoulder=actor.transform.InverseTransformPoint(upper.position);
                        local.x=Mathf.Max(local.x,shoulder.x+.12f);
                        local.y=Mathf.Min(local.y,shoulder.y-.08f);
                        elbow=actor.transform.TransformPoint(local);
                        SolveLimb(upper,lower,right,wrist,elbow-upper.position,true);
                        PlaceTools(true);
                    }
                }
                else
                {
                    MoveRightArm(right.position + Vector3.ClampMagnitude(target-from,BowlEating?.45f:.3f)*weight);
                    PlaceTools(false);
                }
            }
            if (chair.gameObject.activeSelf)
            {
                var hips = Bone(HumanBodyBones.Hips).position;
                float height = Mathf.Max(.35f, hips.y - .11f);
                chair.position = new Vector3(hips.x, height, hips.z - .035f);
                foreach (var leg in chairLegs??new Transform[0])
                {
                    var at = leg.localPosition; at.y = -height * .5f; leg.localPosition = at;
                    leg.localScale = new Vector3(.045f, height, .045f);
                }
            }
            if (servedFood && servedFood.gameObject.activeInHierarchy)
            {
                float amount = Mathf.SmoothStep(.15f, 1, ActionTime / Mathf.Max(.01f, ActionDuration));
                servedFood.localScale = Vector3.one * amount;
            }
            if(preview){GroundFoot(true); GroundFoot(false);}
        }

        void PlaceTools(bool drinking)
        {
            var left=Hand(true); var right=Hand(false);
            if(drinking)
            {
                var desired=drinkCupRotation*Quaternion.Inverse(cupBase);
                right.rotation=desired*Quaternion.Inverse(PalmFrame(false))*right.rotation;
            }
            var lf = PalmFrame(true); var rf = PalmFrame(false);
            if (!drinking)
            {
                if(fingerFood)
                {
                    heldMeal.SetPositionAndRotation(GripPoint(true)+actor.transform.up*.035f,actor.transform.rotation);
                    bite.SetPositionAndRotation(GripPoint(false)+rf*Vector3.forward*.035f,rf);return;
                }
                bowl.position = left.position + lf * bowlGrip;
                bowl.rotation = actor.transform.rotation;
                var grip = GripPoint(false);
                if(BowlEating)
                {
                    grip=EatingHandlePoint;
                }
                spoon.SetPositionAndRotation(BowlEating?grip:grip + rf * spoonGrip,
                    BowlEating?rf*eatingSpoonSocket:rf * spoonRotation * Quaternion.Euler(spoonEulerOffset));
            }
            else
            {
                var middle = Digit(right, false, 32);
                var grip = (middle ? Vector3.Lerp(right.position, middle.position, .62f) : GripPoint(false)) - rf * Vector3.up * .015f;
                cup.rotation = drinkCupRotation;
                cup.position = grip - cup.up * .065f + rf * cupOffset;
                if(!cupGripFitted)FitCupGrip();
                cup.position+=cup.rotation*cupGripCorrection;
                ConformCupFingers();
            }
        }

        void FitCupGrip()
        {
            cupGripFitted=true;
            var hand=Hand(false);var points=new List<Vector3>();
            foreach(var renderer in actor.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if(!renderer.sharedMesh)continue;
                var selected=new bool[renderer.bones.Length];
                for(int i=0;i<selected.Length;i++)
                {
                    var bone=renderer.bones[i];
                    selected[i]=bone&&(bone==hand||bone==hand.parent||bone.parent==hand||bone.parent&&bone.parent.parent==hand);
                }
                var baked=new UnityEngine.Mesh();renderer.BakeMesh(baked);
                var vertices=baked.vertices;var weights=renderer.sharedMesh.boneWeights;
                for(int i=0;i<vertices.Length&&i<weights.Length;i++)
                {
                    var w=weights[i];
                    float influence=(selected[w.boneIndex0]?w.weight0:0)+(selected[w.boneIndex1]?w.weight1:0)
                        +(selected[w.boneIndex2]?w.weight2:0)+(selected[w.boneIndex3]?w.weight3:0);
                    if(influence<.55f)continue;
                    var world=renderer.transform.TransformPoint(vertices[i]);
                    if(Vector3.Distance(world,hand.position)>.19f)continue;
                    var point=cup.InverseTransformPoint(world);
                    if(point.y>.008f&&point.y<.112f)points.Add(point);
                }
                if(Application.isPlaying)Destroy(baked);else DestroyImmediate(baked);
            }
            if(points.Count==0)return;
            var palmSide=cup.InverseTransformDirection(PalmFrame(false)*Vector3.down);
            var away=new Vector3(palmSide.x,0,palmSide.z).normalized;
            if(away.sqrMagnitude<.1f)away=Vector3.forward;
            foreach(float distance in CupDistances())
            {
                foreach(float angle in new[]{0f,20f,-20f,40f,-40f})
                {
                    var correction=Quaternion.AngleAxis(angle,Vector3.up)*away*distance;
                    bool clear=true;
                    foreach(var point in points)
                    {
                        var delta=point-correction;
                        if(delta.x*delta.x+delta.z*delta.z<.048f*.048f){clear=false;break;}
                    }
                    if(clear){cupGripCorrection=correction;return;}
                }
            }
        }
        static IEnumerable<float> CupDistances(){for(int i=0;i<=150;i++)yield return i*.001f;}

        void ConformCupFingers() => ConformCupFingers(cup);
        void ConformCupFingers(Transform cup)
        {
            for(int finger=1;finger<=5;finger++)
            {
                int f=finger==5?0:finger;
                var upper=Digit(Hand(false),false,f==0?11:(f+1)*10+2);
                var lower=Digit(Hand(false),false,f==0?12:(f+1)*10+3);
                var end=Digit(Hand(false),false,f==0?13:(f+1)*10+4);
                if(!upper||!lower||!end)continue;
                var root=cup.InverseTransformPoint(upper.position);
                float angle=Mathf.Atan2(root.z,root.x);
                var tangent=new Vector3(-Mathf.Sin(angle),0,Mathf.Cos(angle));
                if(cupWrapSigns[f]==0)
                {
                    var forward=cup.InverseTransformDirection(lower.position-upper.position);
                    cupWrapSigns[f]=Vector3.Dot(forward,tangent)>=0?1:-1;
                    if(f==0)cupWrapSigns[f]*=-1;
                }
                float sign=cupWrapSigns[f];float tipAngle=angle+sign*(f==0?.5f:.7f);
                float height=Mathf.Clamp(root.y,.02f,.105f);
                var goal=cup.TransformPoint(new Vector3(Mathf.Cos(tipAngle)*.057f,height,Mathf.Sin(tipAngle)*.057f));
                var pole=cup.TransformDirection(new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle)));
                SolveLimb(upper,lower,end,goal,pole,true);
                var tipDirection=cup.TransformDirection(new Vector3(-Mathf.Sin(tipAngle)*sign,0,Mathf.Cos(tipAngle)*sign));
                var current=fingerTips.TryGetValue(end,out var offset)?end.TransformVector(offset):end.position-lower.position;
                if(current.sqrMagnitude>.000001f)
                    end.rotation=Quaternion.FromToRotation(current,tipDirection)*end.rotation;
            }
        }

        public void HoldToolAtContact(Transform tool,Quaternion rotation,Vector3 localTip,Vector3 target,bool palmDown=false)
        {
            var hand=Hand(false);
            for(int i=0;i<7;i++)
            {
                AlignToolWrist(false,palmDown);
                tool.SetPositionAndRotation(GripPoint(false),rotation);
                SolveLimb(Bone(HumanBodyBones.RightUpperArm),Bone(HumanBodyBones.RightLowerArm),hand,
                    hand.position+target-tool.TransformPoint(localTip),-actor.transform.up+actor.transform.right*.25f,true);
            }
            AlignToolWrist(false,palmDown);
            tool.SetPositionAndRotation(GripPoint(false),rotation);
        }
        public void HoldGripAtContact(bool left,Vector3 target,bool palmDown=false)
        {
            var hand=Hand(left);
            for(int i=0;i<8;i++)
            {
                AlignToolWrist(left,palmDown);
                SolveLimb(Bone(left?HumanBodyBones.LeftUpperArm:HumanBodyBones.RightUpperArm),
                    Bone(left?HumanBodyBones.LeftLowerArm:HumanBodyBones.RightLowerArm),hand,
                    hand.position+target-GripPoint(left),-actor.transform.up+actor.transform.right*(left?-.35f:.35f),true);
            }
            AlignToolWrist(left,palmDown);
        }
        public void HoldCarriedCup(Transform carriedCup,Vector3 gripTarget,Quaternion upright)
        {
            Initialize();
            foreach(var f in fingers)
                if(!f.left)f.bone.localRotation=f.rest*Quaternion.AngleAxis(f.index==0?20:f.joint==1?55:30,f.axis);
            HoldGripAtContact(false,gripTarget);
            carriedCup.rotation=upright;
            carriedCup.position=GripPoint(false)-Vector3.up*.075f-PalmFrame(false)*Vector3.up*.025f;
            ConformCupFingers(carriedCup);
        }
        public void ReleaseCarriedCup()
        {
            foreach(var f in fingers)if(!f.left&&f.bone)f.bone.localRotation=f.rest;
        }
        public void ReleaseServingPlate()
        {
            foreach(var finger in fingers)if(finger.bone)finger.bone.localRotation=finger.rest;
        }
        // Waiter carry: each palm turned up under the plate near its left/right edge, fingers pointing forward and
        // slightly inward, wrists in line with the forearms, elbows tucked down and back beside the torso.
        void SupportFromBelow(bool left,Vector3 palmTarget,Vector3 fingersDirection,Vector3 elbowPole)
        {
            var upper=Bone(left?HumanBodyBones.LeftUpperArm:HumanBodyBones.RightUpperArm);
            var lower=Bone(left?HumanBodyBones.LeftLowerArm:HumanBodyBones.RightLowerArm);
            var hand=Hand(left);if(!upper||!lower||!hand)return;
            float reach=(Vector3.Distance(upper.position,lower.position)+Vector3.Distance(lower.position,hand.position))*.97f;
            for(int i=0;i<4;i++)
            {
                PalmUp(left,fingersDirection);
                var desired=hand.position+palmTarget-PalmCenter(left);
                desired=upper.position+Vector3.ClampMagnitude(desired-upper.position,reach);
                SolveLimb(upper,lower,hand,desired,elbowPole,true);
            }
            PalmUp(left,fingersDirection);
        }
        // PalmFrame's up axis is the back of the hand, so "palm up" means that axis points down.
        void PalmUp(bool left,Vector3 fingersDirection)
        {
            var hand=Hand(left);
            hand.rotation=Quaternion.LookRotation(fingersDirection,Vector3.down)*Quaternion.Inverse(PalmFrame(left))*hand.rotation;
        }
        Vector3 PalmCenter(bool left)
        {
            var hand=Hand(left);var middle=Digit(hand,left,32);
            return middle?Vector3.Lerp(hand.position,middle.position,.6f):hand.position;
        }
        public void HoldServingPlate(Transform plate,Vector3 center,Quaternion rotation)
        {
            Initialize();
            // Nearly flat fingers: the plate rests on them instead of being clutched.
            foreach(var f in fingers)f.bone.localRotation=f.rest*Quaternion.AngleAxis(f.index==0?10:f.joint==0?4:8,f.axis);
            plate.SetPositionAndRotation(center,rotation);
            var renderers=plate.GetComponentsInChildren<Renderer>();
            float radius=.18f,bottom=center.y;
            if(renderers.Length>0)
            {
                var bounds=renderers[0].bounds;foreach(var renderer in renderers)bounds.Encapsulate(renderer.bounds);
                radius=Mathf.Clamp(Mathf.Max(bounds.extents.x,bounds.extents.z),.12f,.28f);bottom=bounds.min.y;
            }
            var right=rotation*Vector3.right;var forward=rotation*Vector3.forward;
            float side=Mathf.Clamp(radius-.07f,.08f,.16f);
            // Palm centre sits half a hand's thickness below the plate, a little behind its centre so the fingers reach under it.
            var under=new Vector3(center.x,bottom-.012f,center.z)-forward*.03f;
            for(int i=0;i<2;i++)
                foreach(bool left in new[]{true,false})
                {
                    float sign=left?-1:1;
                    var fingersDirection=Quaternion.AngleAxis(-15*sign,Vector3.up)*forward;
                    SupportFromBelow(left,under+right*side*sign,fingersDirection,-Vector3.up-forward*.35f+right*.3f*sign);
                }
            // The plate can be parented to an animated hand; IK may move that parent.
            plate.SetPositionAndRotation(center,rotation);
        }
        public void HoldFlashlight(Transform tool,Vector3 target,Quaternion rotation)
        {
            Initialize();foreach(var f in fingers)if(!f.left)f.bone.localRotation=f.rest*Quaternion.AngleAxis(f.index==0?20:f.joint==1?65:35,f.axis);
            HoldGripAtContact(false,target);tool.SetPositionAndRotation(GripPoint(false),rotation);
        }
        void AlignToolWrist(bool left=false,bool palmDown=false)
        {
            var hand=Hand(left);var desired=NaturalToolPalm(left,palmDown);
            hand.rotation=desired*Quaternion.Inverse(PalmFrame(left))*hand.rotation;
        }
        Quaternion NaturalToolPalm(bool left=false,bool palmDown=false)
        {
            var hand=Hand(left);var forearm=Bone(left?HumanBodyBones.LeftLowerArm:HumanBodyBones.RightLowerArm);
            var forward=(hand.position-forearm.position).normalized;
            if(palmDown)
            {
                // Keep the knuckles above the grip; finger flexion wraps under the handle.
                var dorsal=Vector3.ProjectOnPlane(actor.transform.up,forward);
                if(dorsal.sqrMagnitude<.01f)dorsal=Vector3.ProjectOnPlane(-actor.transform.forward,forward);
                return Quaternion.LookRotation(forward,dorsal.normalized);
            }
            var normal=Vector3.ProjectOnPlane(actor.transform.right*(left?-1:1),forward).normalized;
            if(normal.sqrMagnitude<.1f)normal=Vector3.ProjectOnPlane(actor.transform.forward,forward).normalized;
            var a=Quaternion.LookRotation(forward,normal);var b=Quaternion.LookRotation(forward,-normal);
            var thumbSide=left?leftThumbSide:rightThumbSide;
            return Vector3.Dot(a*thumbSide,actor.transform.up)>Vector3.Dot(b*thumbSide,actor.transform.up)?a:b;
        }

        bool ApplyEatingMotion()
        {
            EatingScoopPhase=false;
            EatingMouthPhase=false;
            if(!BowlEating||!CookingEatingPath.Evaluate(CurrentAction,ActionTime,ActionDuration,out var tip,out var rotation,out float mouthBlend))return false;
            var left=Hand(true);var right=Hand(false);
            SolveLimb(Bone(HumanBodyBones.LeftUpperArm),Bone(HumanBodyBones.LeftLowerArm),left,
                left.position-actor.transform.up*.10f,-actor.transform.up-actor.transform.right*.25f,true);
            PlaceTools(false);
            var desired=actor.transform.rotation*rotation;
            right.rotation=desired*Quaternion.Inverse(spoon.rotation)*right.rotation;
            PlaceTools(false);
            EatingGoal=Vector3.Lerp(bowl.TransformPoint(tip),mouth?mouth.position:bowl.TransformPoint(tip),mouthBlend);
            EatingScoopPhase=mouthBlend<.001f&&tip.y<.09f;
            EatingMouthPhase=mouthBlend>.999f;
            MoveRightArm(right.position+EatingGoal-EatingContact);
            PlaceTools(false);
            return true;
        }

        public Vector3 CupLip()
        {
            var best=cup.TransformPoint(new Vector3(0,.12f,0));float gap=float.PositiveInfinity;
            for(int i=0;i<16;i++)
            {
                float angle=i*Mathf.PI*2/16;
                var point=cup.TransformPoint(new Vector3(Mathf.Cos(angle)*.039f,.12f,Mathf.Sin(angle)*.039f));
                float distance=(point-mouth.position).sqrMagnitude;
                if(distance<gap){gap=distance;best=point;}
            }
            return best;
        }

        void MoveRightArm(Vector3 target)
        {
            var upper=Bone(HumanBodyBones.RightUpperArm);
            var lower=Bone(HumanBodyBones.RightLowerArm);
            SolveLimb(upper,lower,Hand(false),target,BowlEating?-actor.transform.up+actor.transform.right*.25f:actor.transform.right,BowlEating);
        }
        public Vector3 GripPoint(bool left)
        {
            var hand=Hand(left);var first=Digit(hand,left,32);var last=Digit(hand,left,34);
            return first&&last?(first.position+last.position)*.5f-PalmFrame(left)*Vector3.forward*.01f:hand.position;
        }
        public void Reach(bool left,Vector3 target)
        {
            SolveLimb(Bone(left?HumanBodyBones.LeftUpperArm:HumanBodyBones.RightUpperArm),
                Bone(left?HumanBodyBones.LeftLowerArm:HumanBodyBones.RightLowerArm),Hand(left),target,actor.transform.right*(left?-1:1));
        }
        public void ReachGrip(bool left,Vector3 target)=>Reach(left,Hand(left).position+Vector3.ClampMagnitude(target-GripPoint(left),.8f));

        void GroundFoot(bool left)
        {
            var foot=Bone(left?HumanBodyBones.LeftFoot:HumanBodyBones.RightFoot);
            if(foot.position.y>=.075f)return;
            var target=foot.position;target.y=.075f;
            SolveLimb(Bone(left?HumanBodyBones.LeftUpperLeg:HumanBodyBones.RightUpperLeg),
                Bone(left?HumanBodyBones.LeftLowerLeg:HumanBodyBones.RightLowerLeg),foot,target,actor.transform.forward);
        }

        static void SolveLimb(Transform upper,Transform lower,Transform hand,Vector3 target,Vector3 pole,bool preferPole=false)
        {
            var rotation=hand.rotation;
            Vector3 shoulder=upper.position;float l1=Vector3.Distance(shoulder,lower.position),l2=Vector3.Distance(lower.position,hand.position);
            var toTarget=target-shoulder;float distance=Mathf.Clamp(toTarget.magnitude,Mathf.Abs(l1-l2)+.001f,l1+l2-.001f);
            var direction=toTarget.normalized;var bend=Vector3.ProjectOnPlane(preferPole?pole:lower.position-shoulder,direction).normalized;
            if(bend.sqrMagnitude<.01f)bend=Vector3.ProjectOnPlane(pole,direction).normalized;
            float along=(l1*l1-l2*l2+distance*distance)/(2*distance);
            var elbow=shoulder+direction*along+bend*Mathf.Sqrt(Mathf.Max(0,l1*l1-along*along));
            upper.rotation=Quaternion.FromToRotation(lower.position-shoulder,elbow-shoulder)*upper.rotation;
            lower.rotation=Quaternion.FromToRotation(hand.position-lower.position,target-lower.position)*lower.rotation;
            hand.rotation=rotation;
        }

        void OnDisable() { foreach (var f in fingers) if (f.bone) f.bone.localRotation = f.rest; }
    }
}
