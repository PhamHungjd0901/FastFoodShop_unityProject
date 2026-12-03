using System;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.InputSystem;
using UnityEngine.Playables;

namespace FastFoodPrototype
{
    public enum CookingTestAction { Serving, SelfServing, Eating, EatingLoop, Drinking, Grilling, Pan, Wok, Cutting, CuttingLoop, Washing, WashingLoop, Pouring, Seasoning, Pepper, Stirring, StirringLoop, Blending }

    [Serializable]
    public sealed class CookingTestClip
    {
        public string label;
        public CookingTestAction action;
        public AnimationClip clip;
    }

    public sealed class CookingActionPreview : MonoBehaviour
    {
        public Animator actor;
        public CookingPropContact props;
        public Camera previewCamera;
        public CookingTestClip[] clips;
        public bool loop = true, paused;
        [Range(.1f, 1.5f)] public float playbackSpeed = 1;
        public int Selected { get; private set; }
        public float ClipTime { get; private set; }
        public float Duration => clips != null && clips.Length > 0 ? clips[Selected].clip.length : 0;
        public CookingTestAction Action => clips[Selected].action;
        public bool Ready => graph.IsValid();
        PlayableGraph graph;
        AnimationClipPlayable playable;
        Vector2 scroll;
        float yaw = 30, pitch = 12, distance = 3.3f;
        Vector3 cameraTarget = new Vector3(0, .95f, .1f);
        GUIStyle title;

        void Start() { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; Select(0); }

        public void Select(int index)
        {
            if (!actor || clips == null || index < 0 || index >= clips.Length || !clips[index].clip) return;
            if (graph.IsValid()) graph.Destroy();
            Selected = index; ClipTime = 0; paused = false;
            actor.Rebind(); actor.applyRootMotion = false; actor.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            graph = PlayableGraph.Create("Cooking action preview"); graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            playable = AnimationClipPlayable.Create(graph, clips[index].clip);
            playable.SetApplyFootIK(false); playable.SetApplyPlayableIK(false);
            var output = AnimationPlayableOutput.Create(graph, "IUH cooking", actor);
            output.SetSourcePlayable(playable); graph.Play(); graph.Evaluate(0);
            props.Prepare(Action);
        }

        public void Scrub(float seconds)
        {
            if (!graph.IsValid()) return;
            ClipTime = Mathf.Clamp(seconds, 0, Mathf.Max(0, Duration - .001f));
            playable.SetTime(ClipTime); graph.Evaluate(0);
        }

        void Update()
        {
            var key = Keyboard.current;
            if (key != null)
            {
                if (key.digit1Key.wasPressedThisFrame) Select(0);
                if (key.digit2Key.wasPressedThisFrame) Select(1);
                if (key.digit3Key.wasPressedThisFrame) Select(2);
                if (key.digit4Key.wasPressedThisFrame) Select(3);
                if (key.digit5Key.wasPressedThisFrame) Select(4);
                if (key.spaceKey.wasPressedThisFrame) paused = !paused;
                if (key.rKey.wasPressedThisFrame) Select(Selected);
            }
            if (graph.IsValid() && !paused)
            {
                float next = ClipTime + Time.deltaTime * playbackSpeed;
                if (next >= Duration)
                {
                    if (loop) next %= Duration;
                    else { next = Duration - .001f; paused = true; }
                }
                Scrub(next);
            }
            else if (graph.IsValid()) { playable.SetTime(ClipTime); graph.Evaluate(0); }
            var mouse = Mouse.current;
            if (mouse != null && mouse.position.ReadValue().x > 300)
            {
                if (mouse.rightButton.isPressed)
                {
                    yaw += mouse.delta.ReadValue().x * .2f;
                    pitch = Mathf.Clamp(pitch - mouse.delta.ReadValue().y * .15f, -5, 55);
                }
                distance = Mathf.Clamp(distance - mouse.scroll.ReadValue().y * .002f, 1.1f, 5);
            }
        }

        void LateUpdate()
        {
            if (!previewCamera) return;
            var target = transform.TransformPoint(cameraTarget);
            previewCamera.transform.position = target + Quaternion.Euler(-pitch, yaw, 0) * Vector3.forward * distance;
            previewCamera.transform.LookAt(target);
        }

        public void SetView(int index)
        {
            yaw = index == 1 ? 90 : index == 2 ? 35 : 0;
            pitch = index == 2 ? 10 : 12;
            distance = index == 2 ? 1.65f : 3.3f;
            cameraTarget = new Vector3(0, index == 2 ? 1.25f : .95f, .12f);
        }

        void OnGUI()
        {
            if (clips == null || clips.Length == 0) return;
            if (title == null) title = new GUIStyle(GUI.skin.label) { fontSize = 19, fontStyle = FontStyle.Bold, wordWrap = true };
            GUILayout.BeginArea(new Rect(12, 12, 280, Screen.height - 24), GUI.skin.box);
            scroll = GUILayout.BeginScrollView(scroll);
            GUILayout.Label("IUH · THỬ NẤU ĂN", title);
            GUILayout.Label("Toàn bộ bộ Cooking Animations");
            GUILayout.Space(8);
            for (int i = 0; i < clips.Length; i++)
                if (GUILayout.Button((i == Selected ? "▶ " : "") + (i + 1) + ". " + clips[i].label, GUILayout.Height(34))) Select(i);
            GUILayout.Space(10);
            GUILayout.Label(clips[Selected].label);
            GUILayout.Label($"{ClipTime:0.00} / {Duration:0.00} giây");
            float time = GUILayout.HorizontalSlider(ClipTime, 0, Mathf.Max(.001f, Duration - .001f));
            if (Mathf.Abs(time - ClipTime) > .03f) { paused = true; Scrub(time); }
            GUILayout.BeginHorizontal();
            if (GUILayout.Button(paused ? "Tiếp tục" : "Tạm dừng", GUILayout.Height(30))) paused = !paused;
            if (GUILayout.Button("Phát lại", GUILayout.Height(30))) Select(Selected);
            GUILayout.EndHorizontal();
            loop = GUILayout.Toggle(loop, "Lặp lại animation");
            GUILayout.Label($"Tốc độ: {playbackSpeed:0.00}x");
            playbackSpeed = GUILayout.HorizontalSlider(playbackSpeed, .1f, 1.5f);
            GUILayout.Space(8); GUILayout.Label("Góc xem");
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Trước")) SetView(0);
            if (GUILayout.Button("Bên hông")) SetView(1);
            if (GUILayout.Button("Cận tay")) SetView(2);
            GUILayout.EndHorizontal();
            GUILayout.Space(10);
            GUILayout.Label("1–5: chọn động tác\nSpace: tạm dừng · R: phát lại\nGiữ chuột phải: xoay · Lăn chuột: zoom");
            GUILayout.EndScrollView(); GUILayout.EndArea();
        }

        public void ReleaseGraph() { if (graph.IsValid()) graph.Destroy(); }
        void OnDisable() => ReleaseGraph();
    }
}
