using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace FastFoodPrototype.Editor
{
    public static class TennisPracticeBuilder
    {
        const string Output = "Assets/_Game/Tennis/";
        // Reconnect after the district scenery is rebuilt without rebaking or replacing motions.
        public static void ReconnectCourt()
        {
            var practice = Object.FindFirstObjectByType<TennisPractice>();
            if (!practice) return;
            var court = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault(t => t.name == "Sân tennis");
            if (!court) return;
            var surface = court.Cast<Transform>().FirstOrDefault(t => t.name == "Mặt sân");
            if (!surface) return;
            practice.courtCenter = surface.position + Vector3.up * .03f;
            var gate = court.GetComponentInChildren<TennisGate>(true);
            if (!gate)
            {
                var post = GameObject.CreatePrimitive(PrimitiveType.Cube);
                post.name = "Tennis gate / Enter practice"; post.transform.SetParent(court, true);
                Undo.RegisterCreatedObjectUndo(post, "Restore tennis entrance");
                post.transform.position = practice.courtCenter + new Vector3(-14.6f, .92f, -.9f);
                post.transform.localScale = new Vector3(.25f, 1.8f, .35f);
                post.GetComponent<Renderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(Output + "Gate.mat");
                gate = post.AddComponent<TennisGate>();
            }
            gate.practice = practice;
            practice.gateReturn = practice.courtCenter + new Vector3(-15.95f, -.03f, 0);
            EditorUtility.SetDirty(practice); EditorUtility.SetDirty(gate);
        }
        [MenuItem("Fast Food Prototype/Tennis/Build Animation Practice")]
        public static void Build()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play before configuring tennis.");
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            Directory.CreateDirectory("Temp/TennisBackups");
            if (!EditorSceneManager.SaveScene(scene, Path.GetFullPath("Temp/TennisBackups/" + scene.name + "_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".unity"), true)) throw new IOException("Could not back up scene.");
            var customer = Object.FindFirstObjectByType<CustomerDirector>();
            var player = Object.FindFirstObjectByType<FPSController>();
            if (!customer || !player) throw new InvalidOperationException("Existing player and NPC rig are required.");
            Directory.CreateDirectory(Output + "Animations"); Directory.CreateDirectory(Output + "Resources");
            AssetDatabase.Refresh();
            var clips = Bake(customer.visualPrefab);
            string setPath = Output + "Resources/TennisMotions.asset";
            var set = AssetDatabase.LoadAssetAtPath<TennisMotionSet>(setPath);
            if (!set) { set = ScriptableObject.CreateInstance<TennisMotionSet>(); AssetDatabase.CreateAsset(set, setPath); }
            set.ready = clips["TennisReady"]; set.forward = clips["TennisForward"]; set.backward = clips["TennisBackward"];
            set.left = clips["TennisLeft"]; set.right = clips["TennisRight"]; set.run = clips["TennisRun"];
            set.forehand = clips["TennisForehand"]; set.backhand = clips["TennisBackhand"]; set.serve = clips["TennisServe"];
            EditorUtility.SetDirty(set);
            var practice = Object.FindFirstObjectByType<TennisPractice>();
            if (!practice)
            {
                var root = new GameObject("TENNIS / Animation practice"); Undo.RegisterCreatedObjectUndo(root, "Create tennis practice");
                practice = root.AddComponent<TennisPractice>();
            }
            Undo.RecordObject(practice, "Configure tennis practice"); practice.player = player; practice.font = customer.font;
            if (!practice.avatar)
            {
                var visual = (GameObject)PrefabUtility.InstantiatePrefab(customer.visualPrefab, practice.transform);
                Undo.RegisterCreatedObjectUndo(visual, "Create tennis player visual");
                visual.name = "Tennis player / Right-handed";
                var driver = visual.AddComponent<TennisAnimationDriver>();
                driver.animator = visual.GetComponentInChildren<Animator>(true); driver.motions = set;
                driver.animator.enabled = false; driver.animator.avatar = null;
                foreach (var collider in visual.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(collider);
                foreach (var t in visual.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 2;
                var rightHand = visual.GetComponentsInChildren<Transform>(true).First(t => t.name == "hand_r");
                var socket = new GameObject("RacketSocket_RightHand").transform; socket.SetParent(rightHand, false); socket.gameObject.layer = 2;
                driver.racketSocket = socket; practice.avatar = driver; visual.SetActive(false);
            }
            practice.avatar.motions = set;
            var court = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).Single(t => t.name == "Sân tennis");
            var surface = court.Cast<Transform>().Single(t => t.name == "Mặt sân");
            practice.courtCenter = surface.position + Vector3.up * .03f;
            var gate = court.GetComponentInChildren<TennisGate>();
            if (!gate)
            {
                var post = GameObject.CreatePrimitive(PrimitiveType.Cube); post.name = "Tennis gate / Press E"; post.transform.SetParent(court, true);
                Undo.RegisterCreatedObjectUndo(post, "Add tennis gate interaction");
                post.transform.position = new Vector3(24.15f, 1.1f, 26.35f); post.transform.localScale = new Vector3(.25f, 1.8f, .35f);
                gate = post.AddComponent<TennisGate>();
                var mat = new Material(Shader.Find("Universal Render Pipeline/Lit")); mat.color = new Color(.08f, .25f, .23f);
                string matPath = Output + "Gate.mat"; var existing = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                if (!existing) { AssetDatabase.CreateAsset(mat, matPath); existing = mat; } else Object.DestroyImmediate(mat);
                post.GetComponent<Renderer>().sharedMaterial = existing;
                var sign = new GameObject("E / Tennis practice").AddComponent<TMPro.TextMeshPro>(); sign.transform.SetParent(court, false);
                sign.transform.position = new Vector3(23.96f, 2.25f, 26.35f); sign.transform.rotation = Quaternion.Euler(0, 90, 0);
                sign.transform.localScale = Vector3.one; sign.font = customer.font; sign.fontSize = 3;
                sign.alignment = TMPro.TextAlignmentOptions.Center; sign.rectTransform.sizeDelta = new Vector2(1.8f, .8f); sign.text = "E · TENNIS\nTập động tác";
            }
            gate.practice = practice; gate.stationName = "Cổng sân tennis";
            EditorUtility.SetDirty(practice); EditorUtility.SetDirty(practice.avatar); EditorUtility.SetDirty(gate);
            AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
            Debug.Log("Tennis practice ready: 9 Blender clips, right-hand racket socket, WASD/Shift and left/right mouse strokes.");
        }

        static Dictionary<string, AnimationClip> Bake(GameObject prefab)
        {
            var data = JsonUtility.FromJson<CustomerExperienceBuilder.PoseFile>(File.ReadAllText(Output + "Source/tennis_poses.json"));
            var go = Object.Instantiate(prefab); go.hideFlags = HideFlags.HideAndDontSave;
            var animator = go.GetComponentInChildren<Animator>(true); animator.enabled = false;
            var root = animator.transform; var all = root.GetComponentsInChildren<Transform>(true);
            var wanted = new HashSet<string>(data.clips[0].frames[0].bones.Select(b => b.name));
            var bones = all.Where(t => wanted.Contains(t.name)).GroupBy(t => t.name).ToDictionary(g => g.Key, g => g.First());
            var rest = all.ToDictionary(t => t, t => t.rotation);
            var output = new Dictionary<string, AnimationClip>();
            try
            {
                foreach (var source in data.clips)
                {
                    var curves = bones.Values.ToDictionary(t => t, t => Enumerable.Range(0, 7).Select(i => new AnimationCurve()).ToArray());
                    foreach (var frame in source.frames)
                    {
                        var desired = frame.bones.Where(b => bones.ContainsKey(b.name)).ToDictionary(b => bones[b.name], b => b.rotation * rest[bones[b.name]]);
                        foreach (var b in frame.bones)
                        {
                            if (!bones.TryGetValue(b.name, out var t)) continue;
                            var parent = t.parent ? desired.TryGetValue(t.parent, out var q) ? q : rest[t.parent] : Quaternion.identity;
                            var rotation = Quaternion.Inverse(parent) * desired[t]; var c = curves[t];
                            var delta = t.name == "pelvis" ? Quaternion.Inverse(rest[t.parent]) * b.offset * (root.lossyScale.y / t.parent.lossyScale.y) : Vector3.zero;
                            var position = t.localPosition + delta;
                            float[] values = { rotation.x, rotation.y, rotation.z, rotation.w, position.x, position.y, position.z };
                            for (int i = 0; i < 7; i++) c[i].AddKey(frame.time, values[i]);
                        }
                    }
                    string path = Output + "Animations/" + source.name + ".anim";
                    var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path); bool create = !clip;
                    if (!clip) clip = new AnimationClip(); clip.ClearCurves(); clip.name = source.name; clip.frameRate = data.fps;
                    foreach (var pair in curves) for (int i = 0; i < 7; i++)
                    {
                        var curve = pair.Value[i];
                        if (curve.keys.Max(k => k.value) - curve.keys.Min(k => k.value) < .00005f)
                            curve = AnimationCurve.Linear(0, curve.keys[0].value, source.duration, curve.keys[0].value);
                        else for (int k = 0; k < curve.length; k++)
                        { AnimationUtility.SetKeyLeftTangentMode(curve, k, AnimationUtility.TangentMode.Linear); AnimationUtility.SetKeyRightTangentMode(curve, k, AnimationUtility.TangentMode.Linear); }
                        var property = i < 4 ? "m_LocalRotation." + "xyzw"[i] : "m_LocalPosition." + "xyz"[i - 4];
                        AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(AnimationUtility.CalculateTransformPath(pair.Key, root), typeof(Transform), property), curve);
                    }
                    clip.EnsureQuaternionContinuity(); var settings = AnimationUtility.GetAnimationClipSettings(clip); settings.loopTime = source.loop; AnimationUtility.SetAnimationClipSettings(clip, settings);
                    if (create) AssetDatabase.CreateAsset(clip, path); else EditorUtility.SetDirty(clip); output[source.name] = clip;
                }
            }
            finally { Object.DestroyImmediate(go); }
            return output;
        }
    }
}
