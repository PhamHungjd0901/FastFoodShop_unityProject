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
    public static class CustomerExperienceBuilder
    {
        const string Output = "Assets/_Game/Customers/";
        [Serializable] public sealed class PoseFile { public int fps; public PoseClip[] clips; }
        [Serializable] public sealed class PoseClip { public string name; public float duration; public bool loop; public PoseFrame[] frames; }
        [Serializable] public sealed class PoseFrame { public float time; public PoseBone[] bones; }
        [Serializable] public sealed class PoseBone { public string name; public Quaternion rotation; public Vector3 offset; }

        [MenuItem("Fast Food Prototype/Customers/Bake Blender Motions and Configure Scene")]
        public static void Build()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play Mode before configuring customer motions.");
            var director = Object.FindFirstObjectByType<CustomerDirector>();
            if (!director) throw new InvalidOperationException("No CustomerDirector in this scene.");
            string backup = Path.GetFullPath("Temp/CustomerExperienceBackups");
            Directory.CreateDirectory(backup);
            if (!EditorSceneManager.SaveScene(director.gameObject.scene, Path.Combine(backup, director.gameObject.scene.name + "_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".unity"), true))
                throw new IOException("Could not back up the scene.");
            Directory.CreateDirectory(Output + "Animations");
            Directory.CreateDirectory(Output + "Resources");
            AssetDatabase.Refresh();
            var data = JsonUtility.FromJson<PoseFile>(File.ReadAllText(Output + "Source/customer_poses.json"));
            var go = Object.Instantiate(director.visualPrefab);
            go.hideFlags = HideFlags.HideAndDontSave;
            var animator = go.GetComponentInChildren<Animator>(true);
            animator.enabled = false;
            var root = animator.transform;
            var all = root.GetComponentsInChildren<Transform>(true);
            var names = new HashSet<string>(data.clips[0].frames[0].bones.Select(b => b.name));
            var bones = all.Where(t => names.Contains(t.name)).ToArray();
            var byName = bones.GroupBy(t => t.name).ToDictionary(g => g.Key, g => g.First());
            var restRotation = all.ToDictionary(t => t, t => t.rotation);
            var clips = new Dictionary<string, AnimationClip>();
            try
            {
                foreach (var source in data.clips)
                {
                    string path = Output + "Animations/" + source.name + ".anim";
                    var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
                    bool create = !clip;
                    if (!clip) clip = new AnimationClip();
                    clip.ClearCurves(); clip.name = source.name; clip.frameRate = data.fps;
                    var curves = new Dictionary<Transform, AnimationCurve[]>();
                    foreach (var bone in bones) curves[bone] = Enumerable.Range(0, 7).Select(i => new AnimationCurve()).ToArray();
                    foreach (var frame in source.frames)
                    {
                        var desired = new Dictionary<Transform, Quaternion>();
                        foreach (var item in frame.bones)
                            if (byName.TryGetValue(item.name, out var bone)) desired[bone] = item.rotation * restRotation[bone];
                        foreach (var item in frame.bones)
                        {
                            if (!byName.TryGetValue(item.name, out var bone)) continue;
                            var parentRotation = bone.parent ? (desired.TryGetValue(bone.parent, out var q) ? q : restRotation[bone.parent]) : Quaternion.identity;
                            var local = Quaternion.Inverse(parentRotation) * desired[bone];
                            var c = curves[bone];
                            c[0].AddKey(frame.time, local.x); c[1].AddKey(frame.time, local.y);
                            c[2].AddKey(frame.time, local.z); c[3].AddKey(frame.time, local.w);
                            if (c.Length == 7)
                            {
                                var delta = bone.name == "pelvis" ? Quaternion.Inverse(restRotation[bone.parent]) * item.offset * (root.lossyScale.y / bone.parent.lossyScale.y) : Vector3.zero;
                                var pos = bone.localPosition + delta;
                                c[4].AddKey(frame.time, pos.x); c[5].AddKey(frame.time, pos.y); c[6].AddKey(frame.time, pos.z);
                            }
                        }
                    }
                    foreach (var pair in curves)
                    {
                        string relative = AnimationUtility.CalculateTransformPath(pair.Key, root);
                        for (int i = 0; i < pair.Value.Length; i++)
                        {
                            string property = i < 4 ? "m_LocalRotation." + "xyzw"[i] : "m_LocalPosition." + "xyz"[i - 4];
                            // Dense Blender samples use linear interpolation to avoid quaternion overshoot.
                            var curve = pair.Value[i];
                            if (curve.length > 2 && curve.keys.Max(k => k.value) - curve.keys.Min(k => k.value) < .00005f)
                            {
                                // Rest-position and finger curves need two endpoint
                                // keys, rather than a dense sample at every frame.
                                var first = curve.keys[0]; var last = curve.keys[curve.length - 1];
                                last.value = first.value;
                                curve = new AnimationCurve(first, last);
                            }
                            for (int k = 0; k < curve.length; k++)
                            { AnimationUtility.SetKeyLeftTangentMode(curve, k, AnimationUtility.TangentMode.Linear); AnimationUtility.SetKeyRightTangentMode(curve, k, AnimationUtility.TangentMode.Linear); }
                            AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(relative, typeof(Transform), property), curve);
                        }
                    }
                    clip.EnsureQuaternionContinuity();
                    var settings = AnimationUtility.GetAnimationClipSettings(clip); settings.loopTime = source.loop;
                    AnimationUtility.SetAnimationClipSettings(clip, settings);
                    if (create) AssetDatabase.CreateAsset(clip, path); else EditorUtility.SetDirty(clip);
                    clips[source.name] = clip;
                }
            }
            finally { Object.DestroyImmediate(go); }
            string setPath = Output + "Resources/CustomerMotions.asset";
            var set = AssetDatabase.LoadAssetAtPath<CustomerMotionSet>(setPath);
            if (!set) { set = ScriptableObject.CreateInstance<CustomerMotionSet>(); AssetDatabase.CreateAsset(set, setPath); }
            set.idle = clips["CustomerIdle"]; set.order = clips["CustomerOrder"];
            set.sitDown = clips["CustomerSitDown"]; set.seated = clips["CustomerSeated"];
            set.tableTap = clips["CustomerTableTap"]; set.standUp = clips["CustomerStandUp"];
            set.angryStanding = clips["CustomerAngryStanding"];
            set.walkingController = director.town ? director.town.controller : director.walkingController;
            Undo.RecordObject(director, "Configure customer experience");
            director.customerMotions = set; director.walkingController = set.walkingController;
            director.patienceRange = new Vector2(20, 50);
            ConfigureSeats(director);
            EditorUtility.SetDirty(set); EditorUtility.SetDirty(director);
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(director.gameObject.scene);
            EditorSceneManager.SaveScene(director.gameObject.scene);
            Debug.Log("Customer experience configured: 7 Blender motions, " + director.seats.Length + " seats, patience 20–50 seconds.");
        }

        static void ConfigureSeats(CustomerDirector director)
        {
            var scene = director.gameObject.scene;
            var all = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).ToArray();
            var tables = all.Where(t => t.name.StartsWith("Movable / FFK_Table") && t.position.z > 1 && t.position.z < 12).ToArray();
            var chairs = all.Where(t => t.name.StartsWith("Movable / FFK_Chair_02") && t.position.z > 1 && t.position.z < 12).ToArray();
            var seats = new List<CustomerSeat>();
            foreach (var chair in chairs)
            {
                var table = tables.OrderBy(t => Vector3.Distance(t.position, chair.position)).FirstOrDefault();
                if (!table || Vector3.Distance(table.position, chair.position) > 1.8f) continue;
                var existing = chair.GetComponentInChildren<CustomerSeat>(true);
                if (!existing)
                {
                    var anchor = new GameObject("Customer seat anchor"); Undo.RegisterCreatedObjectUndo(anchor, "Add customer seating");
                    anchor.transform.SetParent(chair, false); existing = anchor.AddComponent<CustomerSeat>();
                }
                Undo.RecordObject(existing, "Configure seat");
                existing.table = table; existing.floorHeight = .1f; existing.approachOffset = new Vector3(.85f, 0, -.20f);
                MeasureSeatSurface(existing);
                seats.Add(existing); EditorUtility.SetDirty(existing);
            }
            director.seats = seats.ToArray();
        }

        [MenuItem("Fast Food Prototype/Customers/Align Chair Surfaces")]
        public static void AlignSeatSurfaces()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play Mode before configuring chairs.");
            foreach (var seat in Object.FindObjectsByType<CustomerSeat>(FindObjectsSortMode.None))
            {
                Undo.RecordObject(seat, "Align chair surface");
                MeasureSeatSurface(seat);
                EditorUtility.SetDirty(seat);
                EditorSceneManager.MarkSceneDirty(seat.gameObject.scene);
            }
            EditorSceneManager.SaveOpenScenes();
        }

        static void MeasureSeatSurface(CustomerSeat seat)
        {
            var filter = seat.transform.parent.GetComponentsInChildren<MeshFilter>()
                .FirstOrDefault(f => f.name.StartsWith("Seat.") && f.sharedMesh);
            if (!filter) return;
            var probe = new GameObject("Temporary chair surface measurement");
            probe.hideFlags = HideFlags.HideAndDontSave;
            try
            {
                probe.transform.SetParent(filter.transform, false);
                var collider = probe.AddComponent<MeshCollider>(); collider.sharedMesh = filter.sharedMesh;
                Physics.SyncTransforms();
                var ray = new Ray(seat.Floor + Vector3.up * 3, Vector3.down);
                if (collider.Raycast(ray, out var hit, 5) && hit.normal.y > .8f)
                    seat.surfaceLocalPosition = seat.transform.InverseTransformPoint(hit.point);
            }
            finally { Object.DestroyImmediate(probe); }
        }
    }
}
