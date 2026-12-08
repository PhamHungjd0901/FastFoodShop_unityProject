#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

public static class TwoHandedCarrySetup
{
    const string ControllerPath = "Assets/_Game/IUHStudent/Animations/IUH_Student.controller";
    const string MaskPath = "Assets/_Game/IUHStudent/Animations/TwoHandedUpperBody.mask";
    [MenuItem("Fast Food Prototype/Player/Configure Two Handed Carry")]
    public static void Configure()
    {
        var controller=AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        if(!controller)throw new System.InvalidOperationException("Missing player animator controller");
        Configure(controller);
        EditorUtility.SetDirty(controller);AssetDatabase.SaveAssets();
    }
    public static void Configure(AnimatorController controller)
    {
        RemoveCarryStrafe(controller);
        var mask=AssetDatabase.LoadAssetAtPath<AvatarMask>(MaskPath);
        if(!mask){mask=new AvatarMask();AssetDatabase.CreateAsset(mask,MaskPath);}
        for(int i=0;i<(int)AvatarMaskBodyPart.LastBodyPart;i++)mask.SetHumanoidBodyPartActive((AvatarMaskBodyPart)i,false);
        mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.Body,true);
        mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.LeftArm,true);mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.RightArm,true);
        mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.LeftFingers,true);mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.RightFingers,true);
        EditorUtility.SetDirty(mask);
        bool found=false;foreach(var p in controller.parameters)if(p.name=="TwoHandedHold")found=true;
        if(!found)controller.AddParameter("TwoHandedHold",AnimatorControllerParameterType.Bool);
        foreach(var layer in controller.layers)if(layer.name=="Two Handed Carry")return;
        var machine=new AnimatorStateMachine{name="Two Handed Carry"};AssetDatabase.AddObjectToAsset(machine,controller);
        var empty=machine.AddState("Empty");var hold=machine.AddState("Hold");machine.defaultState=empty;
        hold.motion=AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/_Game/IUHStudent/Animations/Idle.anim");
        var enter=empty.AddTransition(hold);enter.hasExitTime=false;enter.duration=.15f;enter.AddCondition(AnimatorConditionMode.If,0,"TwoHandedHold");
        var exit=hold.AddTransition(empty);exit.hasExitTime=false;exit.duration=.15f;exit.AddCondition(AnimatorConditionMode.IfNot,0,"TwoHandedHold");
        controller.AddLayer(new AnimatorControllerLayer{name="Two Handed Carry",stateMachine=machine,avatarMask=mask,defaultWeight=0,blendingMode=AnimatorLayerBlendingMode.Override});
    }
    // The strafe/backpedal blend tree was dropped: carrying now uses the normal forward clips.
    static void RemoveCarryStrafe(AnimatorController controller)
    {
        var machine=controller.layers[0].stateMachine;
        foreach(var child in machine.states)
        {
            if(child.state.name!="CarryLocomotion")continue;
            var tree=child.state.motion as BlendTree;
            machine.RemoveState(child.state);
            if(tree&&AssetDatabase.IsSubAsset(tree))Object.DestroyImmediate(tree,true);
            break;
        }
        var parameters=controller.parameters;
        for(int i=parameters.Length-1;i>=0;i--)if(parameters[i].name=="MoveX"||parameters[i].name=="MoveZ")controller.RemoveParameter(i);
    }
}
#endif
