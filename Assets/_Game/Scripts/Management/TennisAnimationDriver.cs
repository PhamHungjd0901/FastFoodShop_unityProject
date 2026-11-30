using System;
using System.Collections.Generic;
using UnityEngine;

namespace FastFoodPrototype
{
    // Exact bone curves from Blender, with locomotion retained below the waist
    // during moving strokes. Right hand remains the racket hand for both strokes.
    [DefaultExecutionOrder(150)]
    public sealed class TennisAnimationDriver : MonoBehaviour
    {
        public Animator animator;
        public TennisMotionSet motions;
        public Transform racketSocket;
        public bool IsSwinging { get; private set; }
        public TennisShot LastShot { get; private set; }
        public int ContactCount { get; private set; }
        public AnimationClip CurrentMotion { get; private set; }
        public float SwingProgress => IsSwinging && stroke ? strokeTime / stroke.length : 0;
        public event Action<TennisShot> Contact;
        Transform[] bones, legs;
        Vector3[] fromPositions, legPositions;
        Quaternion[] fromRotations, legRotations;
        Transform pelvis;
        Vector3 movement;
        bool sprint, contactFired;
        AnimationClip locomotion, stroke;
        float locomotionTime, strokeTime, blendTime;

        public void Initialize()
        {
            if (!animator) animator = GetComponentInChildren<Animator>(true);
            animator.enabled = false; animator.avatar = null; animator.applyRootMotion = false;
            bones = animator.GetComponentsInChildren<Transform>(true);
            var lower = new List<Transform>();
            foreach (var t in bones)
            {
                if (t.name == "pelvis") pelvis = t;
                if (t.name.StartsWith("thigh_") || t.name.StartsWith("calf_") || t.name.StartsWith("foot_") || t.name.StartsWith("ball_")) lower.Add(t);
            }
            legs = lower.ToArray(); legPositions = new Vector3[legs.Length]; legRotations = new Quaternion[legs.Length];
            fromPositions = new Vector3[bones.Length]; fromRotations = new Quaternion[bones.Length];
            locomotion = CurrentMotion = motions.ready;
            locomotionTime = 0; IsSwinging = false; stroke = null; blendTime = 1;
            motions.ready.SampleAnimation(animator.gameObject, 0);
        }

        public void SetMovement(Vector2 input, bool running)
        {
            movement = input; sprint = running;
        }

        public bool Swing(TennisShot shot)
        {
            if (IsSwinging || !motions) return false;
            var clip = shot == TennisShot.Backhand ? motions.backhand : shot == TennisShot.Serve ? motions.serve : motions.forehand;
            if (!clip) return false;
            Capture(); stroke = CurrentMotion = clip; LastShot = shot;
            strokeTime = blendTime = 0; contactFired = false; IsSwinging = true;
            return true;
        }

        void Capture()
        {
            for (int i = 0; i < bones.Length; i++)
            { fromPositions[i] = bones[i].localPosition; fromRotations[i] = bones[i].localRotation; }
        }

        void LateUpdate()
        {
            if (!motions || bones == null) return;
            bool moving = movement.sqrMagnitude > .001f;
            var desired = !moving ? motions.ready : sprint && movement.y > Mathf.Abs(movement.x) ? motions.run : Mathf.Abs(movement.x) > Mathf.Abs(movement.y)
                ? movement.x < 0 ? motions.left : motions.right : movement.y < 0 ? motions.backward : motions.forward;
            if (desired != locomotion)
            {
                if (!IsSwinging) { Capture(); blendTime = 0; }
                locomotion = desired; locomotionTime = 0;
            }
            locomotionTime += Time.deltaTime * (sprint && moving && desired != motions.run ? 1.7f : 1f);
            locomotion.SampleAnimation(animator.gameObject, locomotionTime % locomotion.length);
            if (IsSwinging)
            {
                var pelvisPosition = pelvis ? pelvis.localPosition : Vector3.zero;
                if (moving) for (int i = 0; i < legs.Length; i++)
                { legPositions[i] = legs[i].localPosition; legRotations[i] = legs[i].localRotation; }
                strokeTime = Mathf.Min(strokeTime + Time.deltaTime, stroke.length);
                stroke.SampleAnimation(animator.gameObject, strokeTime);
                if (moving)
                {
                    for (int i = 0; i < legs.Length; i++)
                    { legs[i].localPosition = legPositions[i]; legs[i].localRotation = legRotations[i]; }
                    if (pelvis) pelvis.localPosition = pelvisPosition;
                }
                float contactTime = LastShot == TennisShot.Serve ? .62f : .53f;
                if (!contactFired && strokeTime >= stroke.length * contactTime)
                { contactFired = true; ContactCount++; Contact?.Invoke(LastShot); }
                if (strokeTime >= stroke.length)
                { IsSwinging = false; Capture(); blendTime = 0; CurrentMotion = locomotion; }
            }
            else CurrentMotion = locomotion;
            blendTime += Time.deltaTime;
            float w = Mathf.SmoothStep(0, 1, blendTime / .12f);
            if (w < 1) for (int i = 0; i < bones.Length; i++)
            {
                if (bones[i] == animator.transform) continue;
                bones[i].localPosition = Vector3.Lerp(fromPositions[i], bones[i].localPosition, w);
                bones[i].localRotation = Quaternion.Slerp(fromRotations[i], bones[i].localRotation, w);
            }
        }
    }
}
