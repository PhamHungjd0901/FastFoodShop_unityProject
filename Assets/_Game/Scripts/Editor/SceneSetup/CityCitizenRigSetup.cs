using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace FastFoodPrototype.Editor
{
    // The downloaded glTFs are static meshes. Keep them intact and author skinned copies.
    public static class CityCitizenRigSetup
    {
        public const string Folder = "Assets/_Game/District1/Characters/Animated";
        public const string Source = "Assets/_Game/District1/Characters";
        const string WalkController = "Assets/Survivalist/StarterAssets/ThirdPersonController/Character/Animations/StarterAssetsThirdPerson.controller";
        static readonly Dictionary<HumanBodyBones, Transform> bones = new Dictionary<HumanBodyBones, Transform>();
        static Transform rig;
        static float height, centerZ;

        static Transform Bone(HumanBodyBones id, HumanBodyBones parent, Vector3 position)
        {
            var t = new GameObject(id.ToString()).transform;
            t.SetParent(bones.TryGetValue(parent, out var p) ? p : rig, false);
            t.position = new Vector3(position.x * height, position.y * height, position.z * height + centerZ);
            bones.Add(id, t);
            return t;
        }

        static void Skeleton(GameObject root, float shoulderWidth)
        {
            bones.Clear(); rig = root.transform;
            Bone(HumanBodyBones.Hips, HumanBodyBones.LastBone, new Vector3(0, .52f, 0));
            Bone(HumanBodyBones.Spine, HumanBodyBones.Hips, new Vector3(0, .60f, 0));
            Bone(HumanBodyBones.Chest, HumanBodyBones.Spine, new Vector3(0, .70f, 0));
            Bone(HumanBodyBones.UpperChest, HumanBodyBones.Chest, new Vector3(0, .765f, 0));
            Bone(HumanBodyBones.Neck, HumanBodyBones.UpperChest, new Vector3(0, .835f, 0));
            Bone(HumanBodyBones.Head, HumanBodyBones.Neck, new Vector3(0, .89f, 0));
            for (int side = 0; side < 2; side++)
            {
                bool left = side == 0; float sign = left ? -1 : 1;
                var shoulder = left ? HumanBodyBones.LeftShoulder : HumanBodyBones.RightShoulder;
                var upperArm = left ? HumanBodyBones.LeftUpperArm : HumanBodyBones.RightUpperArm;
                var lowerArm = left ? HumanBodyBones.LeftLowerArm : HumanBodyBones.RightLowerArm;
                var hand = left ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand;
                var upperLeg = left ? HumanBodyBones.LeftUpperLeg : HumanBodyBones.RightUpperLeg;
                var lowerLeg = left ? HumanBodyBones.LeftLowerLeg : HumanBodyBones.RightLowerLeg;
                var foot = left ? HumanBodyBones.LeftFoot : HumanBodyBones.RightFoot;
                var toes = left ? HumanBodyBones.LeftToes : HumanBodyBones.RightToes;
                Bone(shoulder, HumanBodyBones.UpperChest, new Vector3(sign * .065f, .78f, 0));
                Bone(upperArm, shoulder, new Vector3(sign * shoulderWidth, .78f, 0));
                Bone(lowerArm, upperArm, new Vector3(sign * (shoulderWidth + .16f), .78f, 0));
                Bone(hand, lowerArm, new Vector3(sign * (shoulderWidth + .30f), .78f, 0));
                Bone(upperLeg, HumanBodyBones.Hips, new Vector3(sign * .06f, .52f, 0));
                Bone(lowerLeg, upperLeg, new Vector3(sign * .065f, .285f, .005f));
                Bone(foot, lowerLeg, new Vector3(sign * .065f, .065f, -.012f));
                Bone(toes, foot, new Vector3(sign * .065f, .027f, .065f));
            }
        }

        static float SegmentDistance(Vector3 p, Vector3 a, Vector3 b)
        {
            var d = b - a;
            return Vector3.Distance(p, a + d * Mathf.Clamp01(Vector3.Dot(p - a, d) / d.sqrMagnitude));
        }

        static BoneWeight Weight(Vector3 vertex, HumanBodyBones[] ids, bool skirt)
        {
            float y = vertex.y / height, x = Mathf.Abs(vertex.x) / height;
            bool left = vertex.x < 0;
            HumanBodyBones upper = left ? HumanBodyBones.LeftUpperArm : HumanBodyBones.RightUpperArm;
            HumanBodyBones lower = left ? HumanBodyBones.LeftLowerArm : HumanBodyBones.RightLowerArm;
            HumanBodyBones hand = left ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand;
            var a = bones[upper].position; var b = bones[lower].position; var c = bones[hand].position;
            var armDirection = (c - b).normalized;
            float armDistance = Mathf.Min(SegmentDistance(vertex, a, b), SegmentDistance(vertex, b, c + armDirection * height * .12f));
            var candidates = new List<HumanBodyBones>();
            if (y > .84f) candidates.Add(HumanBodyBones.Head);
            else if (y > .32f && (x > .15f || (x > .115f && armDistance < height * .045f)))
            {
                float wristAlong = Vector3.Dot(vertex - c, armDirection);
                if (wristAlong >= -height * .012f) candidates.Add(hand);
                else if (wristAlong > -height * .045f) { candidates.Add(lower); candidates.Add(hand); }
                else { candidates.Add(upper); candidates.Add(lower); }
                if (Vector3.Distance(vertex, a) < height * .055f) candidates.Add(HumanBodyBones.UpperChest);
            }
            else if (y < .52f)
            {
                var thigh = left ? HumanBodyBones.LeftUpperLeg : HumanBodyBones.RightUpperLeg;
                var calf = left ? HumanBodyBones.LeftLowerLeg : HumanBodyBones.RightLowerLeg;
                var foot = left ? HumanBodyBones.LeftFoot : HumanBodyBones.RightFoot;
                if (skirt && y > .36f) { candidates.Add(HumanBodyBones.Hips); candidates.Add(HumanBodyBones.LeftUpperLeg); candidates.Add(HumanBodyBones.RightUpperLeg); }
                else if (y > .46f) { candidates.Add(HumanBodyBones.Hips); candidates.Add(thigh); }
                else if (y > .24f) { candidates.Add(thigh); candidates.Add(calf); }
                else { candidates.Add(calf); candidates.Add(foot); }
            }
            else
            {
                candidates.Add(HumanBodyBones.Hips); candidates.Add(HumanBodyBones.Spine);
                candidates.Add(HumanBodyBones.Chest); candidates.Add(HumanBodyBones.UpperChest);
                if (y > .77f) { candidates.RemoveAt(0); candidates.Add(HumanBodyBones.Neck); candidates.Add(HumanBodyBones.Head); }
            }
            // Smooth envelopes around joints; a segment belongs to its proximal bone.
            float Distance(HumanBodyBones id)
            {
                var t = bones[id];
                var next = id == upper ? bones[lower] : id == lower ? bones[hand] :
                    id == HumanBodyBones.LeftUpperLeg ? bones[HumanBodyBones.LeftLowerLeg] : id == HumanBodyBones.RightUpperLeg ? bones[HumanBodyBones.RightLowerLeg] :
                    id == HumanBodyBones.LeftLowerLeg ? bones[HumanBodyBones.LeftFoot] : id == HumanBodyBones.RightLowerLeg ? bones[HumanBodyBones.RightFoot] :
                    id == HumanBodyBones.Hips ? bones[HumanBodyBones.Spine] : id == HumanBodyBones.Spine ? bones[HumanBodyBones.Chest] :
                    id == HumanBodyBones.Chest ? bones[HumanBodyBones.UpperChest] : id == HumanBodyBones.UpperChest ? bones[HumanBodyBones.Neck] : id == HumanBodyBones.Neck ? bones[HumanBodyBones.Head] : null;
                if (next) return SegmentDistance(vertex, t.position, next.position);
                return Vector3.Distance(vertex, t.position);
            }
            var best = candidates.Select(id => new { id, distance = Distance(id) }).OrderBy(v => v.distance).Take(4).ToArray();
            float sigma = height * .026f;
            var values = best.Select(v => Mathf.Exp(-(v.distance * v.distance - best[0].distance * best[0].distance) / (2 * sigma * sigma))).ToArray();
            float sum = values.Sum(); var result = new BoneWeight();
            for (int i = 0; i < best.Length; i++)
            {
                int index = Array.IndexOf(ids, best[i].id); float value = values[i] / sum;
                if (i == 0) { result.boneIndex0 = index; result.weight0 = value; }
                if (i == 1) { result.boneIndex1 = index; result.weight1 = value; }
                if (i == 2) { result.boneIndex2 = index; result.weight2 = value; }
                if (i == 3) { result.boneIndex3 = index; result.weight3 = value; }
            }
            return result;
        }

        [MenuItem("Fast Food Prototype/City NPCs/Create Animated Citizens")]
        public static void Build()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play first.");
            Directory.CreateDirectory(Folder); AssetDatabase.Refresh();
            var sourcePaths = AssetDatabase.FindAssets("t:Prefab", new[] { Source }).Select(AssetDatabase.GUIDToAssetPath).Where(p => !p.StartsWith(Folder + "/")).OrderBy(p => p).ToArray();
            var controller = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(WalkController);
            foreach (var path in sourcePaths) Create(path, controller);
            AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
            Debug.Log("Created " + sourcePaths.Length + " skinned citizen prefabs in " + Folder);
        }

        static void Create(string path, RuntimeAnimatorController controller)
        {
            var source = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path));
            source.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            var renderers = source.GetComponentsInChildren<MeshRenderer>();
            var bounds = renderers[0].bounds; foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
            height = bounds.size.y; centerZ = bounds.center.z;
            string name = Path.GetFileNameWithoutExtension(path);
            var root = new GameObject(name + "_Animated");
            try
            {
                float shoulder = name == "CyberpunkCharacter" ? .112f : .115f;
                Skeleton(root, shoulder);
                var ids = bones.Keys.ToArray(); var transforms = ids.Select(id => bones[id]).ToArray();
                var description = new HumanDescription
                {
                    human = ids.Select(id => new HumanBone { boneName = bones[id].name, humanName = HumanTrait.BoneName[(int)id], limit = new HumanLimit { useDefaultValues = true } }).ToArray(),
                    skeleton = root.GetComponentsInChildren<Transform>().Select(t => new SkeletonBone { name = t.name, position = t.localPosition, rotation = t.localRotation, scale = t.localScale }).ToArray(),
                    upperArmTwist = .5f, lowerArmTwist = .5f, upperLegTwist = .5f, lowerLegTwist = .5f, armStretch = .02f, legStretch = .02f, feetSpacing = 0
                };
                var avatar = AvatarBuilder.BuildHumanAvatar(root, description);
                avatar.name = name + "Avatar";
                if (!avatar.isValid || !avatar.isHuman) throw new InvalidOperationException("Invalid avatar: " + name);
                SaveAsset(avatar, Folder + "/" + name + "Avatar.asset");
                // Bind in the downloaded A-pose; Animator then retargets from the canonical T-pose avatar.
                float extent = bounds.extents.x / height;
                float angle = Mathf.Acos(Mathf.Clamp((extent - shoulder) / .355f, .05f, .98f)) * Mathf.Rad2Deg;
                bones[HumanBodyBones.LeftUpperArm].localRotation = Quaternion.Euler(0, 0, angle);
                bones[HumanBodyBones.RightUpperArm].localRotation = Quaternion.Euler(0, 0, -angle);
                var bindposes = transforms.Select(t => t.worldToLocalMatrix * root.transform.localToWorldMatrix).ToArray();
                bool skirt = new[] { "Citizen_02", "Citizen_05", "Citizen_07", "Citizen_09", "Citizen_13" }.Contains(name);
                for (int i = 0; i < renderers.Length; i++)
                {
                    var renderer = renderers[i]; var filter = renderer.GetComponent<MeshFilter>();
                    var mesh = Object.Instantiate(filter.sharedMesh); mesh.name = name + "Skin" + i;
                    var vertices = mesh.vertices.Select(v => filter.transform.TransformPoint(v)).ToArray();
                    mesh.vertices = vertices;
                    mesh.normals = mesh.normals.Select(v => filter.transform.TransformDirection(v).normalized).ToArray();
                    var tangents = mesh.tangents;
                    for (int j = 0; j < tangents.Length; j++) { Vector3 v = filter.transform.TransformDirection(tangents[j]); tangents[j] = new Vector4(v.x, v.y, v.z, tangents[j].w); }
                    mesh.tangents = tangents;
                    mesh.boneWeights = vertices.Select(v => Weight(v, ids, skirt)).ToArray(); mesh.bindposes = bindposes; mesh.RecalculateBounds();
                    SaveAsset(mesh, Folder + "/" + name + "Skin" + i + ".asset");
                    mesh = AssetDatabase.LoadAssetAtPath<Mesh>(Folder + "/" + name + "Skin" + i + ".asset");
                    var child = new GameObject(renderer.name); child.transform.SetParent(root.transform, false);
                    var skin = child.AddComponent<SkinnedMeshRenderer>(); skin.sharedMesh = mesh; skin.sharedMaterials = renderer.sharedMaterials;
                    skin.bones = transforms; skin.rootBone = bones[HumanBodyBones.Hips]; skin.localBounds = new Bounds(new Vector3(0, height * .5f, 0), new Vector3(height * 1.5f, height * 1.3f, height));
                    skin.quality = SkinQuality.Bone4;
                }
                bones[HumanBodyBones.LeftUpperArm].localRotation = Quaternion.identity;
                bones[HumanBodyBones.RightUpperArm].localRotation = Quaternion.identity;
                var animator = root.AddComponent<Animator>(); animator.avatar = AssetDatabase.LoadAssetAtPath<Avatar>(Folder + "/" + name + "Avatar.asset");
                animator.runtimeAnimatorController = controller; animator.applyRootMotion = false;
                root.AddComponent<CitizenAmbientAnimation>();
                var collider = root.AddComponent<CapsuleCollider>(); collider.center = new Vector3(0, height * .5f, 0); collider.height = height; collider.radius = .22f;
                PrefabUtility.SaveAsPrefabAsset(root, Folder + "/" + name + "_Animated.prefab");
            }
            finally { Object.DestroyImmediate(source); Object.DestroyImmediate(root); }
        }

        static void SaveAsset(Object asset, string path)
        {
            var existing = AssetDatabase.LoadMainAssetAtPath(path);
            if (existing) { EditorUtility.CopySerialized(asset, existing); Object.DestroyImmediate(asset); }
            else AssetDatabase.CreateAsset(asset, path);
        }

        [MenuItem("Fast Food Prototype/City NPCs/Install Animated Citizens in District 1")]
        public static void Install()
        {
            if (EditorApplication.isPlaying || SceneManager.GetActiveScene().name != "Restaurant_District1") throw new InvalidOperationException("Open District 1 outside Play first.");
            var paths = AssetDatabase.FindAssets("t:Prefab", new[] { Folder }).Select(AssetDatabase.GUIDToAssetPath).OrderBy(p => p).ToArray();
            var prefabs = paths.Select(AssetDatabase.LoadAssetAtPath<GameObject>).ToArray();
            if (prefabs.Length != 15) throw new InvalidOperationException("Build the 15 animated citizen copies first.");
            var instances = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .Where(t => PrefabUtility.IsAnyPrefabInstanceRoot(t.gameObject))
                .Where(t => { var p = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(t.gameObject); return p.StartsWith(Source + "/") && !p.StartsWith(Folder + "/"); }).ToArray();
            foreach (var old in instances)
            {
                string original = Path.GetFileNameWithoutExtension(PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(old.gameObject));
                var prefab = prefabs.FirstOrDefault(p => p.name == original + "_Animated");
                if (!prefab) continue;
                var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, old.parent);
                Undo.RegisterCreatedObjectUndo(go, "Animate city citizen");
                go.name = old.name; go.transform.SetPositionAndRotation(old.position, old.rotation); go.transform.localScale = old.localScale;
                go.SetActive(old.gameObject.activeSelf); Undo.DestroyObjectImmediate(old.gameObject);
            }
            var town = Object.FindFirstObjectByType<TownPedestrians>();
            if (!town) throw new InvalidOperationException("Town pedestrians not found.");
            Undo.RecordObject(town, "Assign citizen street population");
            town.citizenVisualPrefabs = prefabs; town.strollers = Mathf.Max(town.strollers, prefabs.Length);
            PrefabUtility.RecordPrefabInstancePropertyModifications(town);
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            Debug.Log("Animated " + instances.Length + " placed citizens and assigned " + prefabs.Length + " walking citizen variants.");
        }
    }
}
