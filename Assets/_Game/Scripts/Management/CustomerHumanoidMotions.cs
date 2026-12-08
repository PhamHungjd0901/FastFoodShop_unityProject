using System;
using UnityEngine;
namespace FastFoodPrototype
{
    [Serializable] public sealed class CustomerHumanFrame {public float[] muscles;public Vector3 bodyOffset;public Quaternion rotation;}
    [Serializable] public sealed class CustomerHumanMotion {public AnimationClip clip;public CustomerHumanFrame[] frames;}
    public sealed class CustomerHumanoidMotions:ScriptableObject
    {
        public CustomerHumanMotion[] motions;
        public bool Sample(AnimationClip clip,float time,ref HumanPose pose)
        {
            if(motions==null)return false;
            var motion=Array.Find(motions,m=>m.clip==clip);if(motion==null||motion.frames==null||motion.frames.Length==0)return false;
            float frame=Mathf.Clamp01(time/Mathf.Max(.001f,clip.length))*(motion.frames.Length-1);int index=Mathf.FloorToInt(frame);var a=motion.frames[index];var b=motion.frames[Mathf.Min(index+1,motion.frames.Length-1)];float t=frame-index;
            for(int i=0;i<pose.muscles.Length;i++)pose.muscles[i]=Mathf.Lerp(a.muscles[i],b.muscles[i],t);
            pose.bodyPosition=Vector3.Lerp(a.bodyOffset,b.bodyOffset,t);pose.bodyRotation=Quaternion.Slerp(a.rotation,b.rotation,t);return true;
        }
    }
}
