using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace FastFoodPrototype.EditorTools
{
    /// <summary>
    /// Biến người chơi trong scene đang mở thành nhân vật Adventure_Character góc nhìn thứ 3.
    /// Animation: Assets/_Game/Models/Player/Player_Anims.fbx (ArtSource/Player/create_player_animations.py).
    /// </summary>
    public static class ThirdPersonPlayerBuilder
    {
        const string ManMesh = "Assets/Adventure_Character/Mesh/Man_Mesh.FBX";
        const string ModelPrefab = "Assets/Adventure_Character/Prefabs/Man_03.prefab";
        const string AnimFbx = "Assets/_Game/Models/Player/Player_Anims.fbx";
        const string Folder = "Assets/_Game/Animations/Player";
        const string ControllerPath = Folder + "/PlayerThirdPerson.controller";
        const string MaskPath = Folder + "/PlayerArmsOnly.mask";
        const float WalkSpeed = 1.6f, RunSpeed = 4f;
        const string KevinMale = "Assets/Kevin Iglesias/Human Animations/Animations/Male/Movement/";
        const string KevinRun = KevinMale + "Run/HumanM@Run01_Forward.fbx";        // Human Basic Motions FREE, 3,8 m/s
        const string KevinJumpBegin = KevinMale + "Jump/HumanM@Jump01 - Begin.fbx";
        const string KevinFall = KevinMale + "Jump/HumanM@Fall01.fbx";
        const string KevinLand = KevinMale + "Jump/HumanM@Jump01 - Land.fbx";
        const float KevinRunSpeed = 3.8f;
        static readonly string[] LoopClips = { "Idle", "Walk" };
        static readonly string[] RootMotionClips = { "Vault", "ClimbUp", "ClimbDown" };

        [MenuItem("Fast Food Prototype/Build Third Person Player")]
        public static void Build()
        {
            var avatar = AssetDatabase.LoadAllAssetsAtPath(ManMesh).OfType<Avatar>().First();
            ConvertCharacterMaterialsToUrp();
            ConfigureAnimations(avatar);
            var controller = BuildController();
            SetupScene(avatar, controller);
        }

        /// <summary>Gói Adventure_Character dùng shader Standard (Built-in) → hiện màu hồng trong URP.</summary>
        static void ConvertCharacterMaterialsToUrp()
        {
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            if (!lit) return;
            foreach (var guid in AssetDatabase.FindAssets("t:Material", new[] { "Assets/Adventure_Character/Materials" }))
            {
                var mat = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
                if (!mat || mat.shader == lit) continue;
                Texture Tex(string p) => mat.HasProperty(p) ? mat.GetTexture(p) : null;
                var albedo = Tex("_MainTex"); var normal = Tex("_BumpMap"); var metallic = Tex("_MetallicGlossMap"); var ao = Tex("_OcclusionMap");
                var color = mat.HasProperty("_Color") ? mat.GetColor("_Color") : Color.white;
                float gloss = metallic ? (mat.HasProperty("_GlossMapScale") ? mat.GetFloat("_GlossMapScale") : 1f) : (mat.HasProperty("_Glossiness") ? mat.GetFloat("_Glossiness") : .5f);
                mat.shader = lit;
                mat.SetTexture("_BaseMap", albedo); mat.SetColor("_BaseColor", color);
                mat.SetTexture("_BumpMap", normal); mat.SetFloat("_BumpScale", 1f);
                mat.SetTexture("_MetallicGlossMap", metallic); mat.SetFloat("_Metallic", metallic ? 1f : 0f);
                mat.SetFloat("_Smoothness", gloss); mat.SetFloat("_SmoothnessTextureChannel", 0f);
                mat.SetTexture("_OcclusionMap", ao); mat.SetFloat("_OcclusionStrength", 1f);
                SetKeyword(mat, "_NORMALMAP", normal); SetKeyword(mat, "_METALLICSPECGLOSSMAP", metallic); SetKeyword(mat, "_OCCLUSIONMAP", ao);
                EditorUtility.SetDirty(mat);
            }
            AssetDatabase.SaveAssets();
        }

        static void SetKeyword(Material mat, string keyword, bool on)
        {
            if (on) mat.EnableKeyword(keyword); else mat.DisableKeyword(keyword);
        }

        static void ConfigureAnimations(Avatar avatar)
        {
            var importer = (ModelImporter)AssetImporter.GetAtPath(AnimFbx);
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.importAnimation = true;
            importer.animationType = ModelImporterAnimationType.Human;
            // FBX từ Blender có thêm node "Armature" nên không copy được avatar của Man_Mesh;
            // tạo avatar từ chính file (cùng bộ xương UE4, cùng tư thế A nên retarget khớp).
            importer.sourceAvatar = null;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.SaveAndReimport();
            var own = AssetDatabase.LoadAllAssetsAtPath(AnimFbx).OfType<Avatar>().FirstOrDefault();
            if (!own || !own.isValid || !own.isHuman) Debug.LogError("Player_Anims.fbx: không tạo được avatar Humanoid.");
            var clips = importer.defaultClipAnimations;
            foreach (var clip in clips)
            {
                clip.name = clip.takeName.Split('|').Last();
                bool loop = LoopClips.Contains(clip.name);
                clip.loopTime = loop;
                clip.loopPose = false;
                clip.lockRootRotation = true; clip.keepOriginalOrientation = true;
                // Vault/Climb: hông di chuyển thật → root motion (PlayerActions co giãn theo vật cản).
                // Các clip khác tại chỗ: giữ hông theo tư thế gốc, không sinh root motion.
                bool move = RootMotionClips.Contains(clip.name);
                // Y theo bàn chân (Feet): thân không bị lún xuống mức root, trèo lên thì root nâng theo chân.
                clip.lockRootHeightY = !move; clip.keepOriginalPositionY = !move; clip.heightFromFeet = move;
                clip.lockRootPositionXZ = !move; clip.keepOriginalPositionXZ = !move;
            }
            importer.clipAnimations = clips;
            importer.SaveAndReimport();
        }

        static AnimationClip Clip(string name) =>
            AssetDatabase.LoadAllAssetsAtPath(AnimFbx).OfType<AnimationClip>().First(c => c.name == name);

        static AnimationClip FileClip(string path) =>
            AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().First(c => !c.name.StartsWith("__preview"));

        /// <summary>Tiến độ theo hướng đi 0→1 theo normalized time, lấy từ đường cong thân RootT.z của clip.</summary>
        static AnimationCurve ForwardCurve(string name)
        {
            var clip = Clip(name);
            var binding = AnimationUtility.GetCurveBindings(clip).FirstOrDefault(b => b.propertyName == "RootT.z");
            if (binding.propertyName == null) return AnimationCurve.Linear(0, 0, 1, 1);
            var source = AnimationUtility.GetEditorCurve(clip, binding);
            float first = source.Evaluate(0f), last = source.Evaluate(clip.length);
            if (Mathf.Abs(last - first) < 0.01f) return AnimationCurve.Linear(0, 0, 1, 1);
            const int samples = 40;
            var keys = new Keyframe[samples + 1];
            for (int i = 0; i <= samples; i++)
            {
                float t = i / (float)samples;
                keys[i] = new Keyframe(t, (source.Evaluate(t * clip.length) - first) / (last - first));
            }
            var curve = new AnimationCurve(keys);
            for (int i = 0; i < keys.Length; i++)
            {
                AnimationUtility.SetKeyLeftTangentMode(curve, i, AnimationUtility.TangentMode.Linear);
                AnimationUtility.SetKeyRightTangentMode(curve, i, AnimationUtility.TangentMode.Linear);
            }
            return curve;
        }

        /// <summary>Tổng root motion (tiến, lên) của clip, theo đơn vị humanoid.</summary>
        static Vector2 ClipMotion(string name)
        {
            var clip = Clip(name);
            var total = clip.averageSpeed * clip.length;
            return new Vector2(total.z, total.y);
        }

        static AnimatorController BuildController()
        {
            if (!AssetDatabase.IsValidFolder("Assets/_Game/Animations")) AssetDatabase.CreateFolder("Assets/_Game", "Animations");
            if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/_Game/Animations", "Player");
            AssetDatabase.DeleteAsset(ControllerPath);
            AssetDatabase.DeleteAsset(MaskPath);

            // Mask chỉ tay + đầu: đấm khi đang chạy thì chân vẫn chạy bình thường.
            var mask = new AvatarMask();
            for (var part = AvatarMaskBodyPart.Root; part < AvatarMaskBodyPart.LastBodyPart; part++)
                mask.SetHumanoidBodyPartActive(part, part is AvatarMaskBodyPart.Head or AvatarMaskBodyPart.LeftArm or AvatarMaskBodyPart.RightArm
                    or AvatarMaskBodyPart.LeftFingers or AvatarMaskBodyPart.RightFingers or AvatarMaskBodyPart.LeftHandIK or AvatarMaskBodyPart.RightHandIK);
            AssetDatabase.CreateAsset(mask, MaskPath);

            var controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
            controller.AddParameter("Push", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("Punch", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("PunchMoving", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("Grounded", AnimatorControllerParameterType.Bool);
            controller.AddParameter("Jump", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("Vault", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("ClimbUp", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("ClimbOver", AnimatorControllerParameterType.Bool);

            var sm = controller.layers[0].stateMachine;
            var locomotion = controller.CreateBlendTreeInController("Locomotion", out var tree, 0);
            tree.blendType = BlendTreeType.Simple1D;
            tree.blendParameter = "Speed";
            tree.useAutomaticThresholds = false;
            tree.AddChild(Clip("Idle"), 0f);
            tree.AddChild(Clip("Walk"), WalkSpeed);
            tree.AddChild(FileClip(KevinRun), RunSpeed); // chạy: Kevin Iglesias Human Basic Motions
            // Khớp bước chân với tốc độ CharacterController: đi (clip Blender) nhanh 1,2×, chạy theo tốc độ gốc 3,8 m/s.
            var children = tree.children;
            children[1].timeScale = 1.2f;
            children[2].timeScale = RunSpeed / KevinRunSpeed;
            tree.children = children;
            locomotion.speed = 1f;
            sm.defaultState = locomotion;

            // Nhảy thường: Jump01 - Begin → Fall (lặp khi còn trên không) → Land.
            var jumpStart = sm.AddState("JumpStart", new Vector3(560, -80));
            jumpStart.motion = FileClip(KevinJumpBegin);
            jumpStart.speed = 1.25f; // clip 0,67 s ≈ 0,5 s trên không với jumpSpeed 5 m/s, trọng lực -20
            var fall = sm.AddState("Fall", new Vector3(760, -80));
            fall.motion = FileClip(KevinFall);
            var land = sm.AddState("Land", new Vector3(760, 40));
            land.motion = FileClip(KevinLand);
            land.speed = 1.3f;
            var toJump = locomotion.AddTransition(jumpStart);
            toJump.hasExitTime = false; toJump.duration = 0.05f; toJump.AddCondition(AnimatorConditionMode.If, 0, "Jump");
            var toFallFromJump = jumpStart.AddTransition(fall);
            toFallFromJump.hasExitTime = true; toFallFromJump.exitTime = 0.9f; toFallFromJump.duration = 0.15f;
            var jumpLand = jumpStart.AddTransition(land);
            // Chạm đất lúc nào thì tiếp đất lúc đó (TryJump đã đặt Grounded = false ngay khi bật).
            jumpLand.hasExitTime = false; jumpLand.duration = 0.08f; jumpLand.AddCondition(AnimatorConditionMode.If, 0, "Grounded");
            var walkOff = locomotion.AddTransition(fall);
            walkOff.hasExitTime = false; walkOff.duration = 0.2f; walkOff.AddCondition(AnimatorConditionMode.IfNot, 0, "Grounded");
            var touchDown = fall.AddTransition(land);
            touchDown.hasExitTime = false; touchDown.duration = 0.06f; touchDown.AddCondition(AnimatorConditionMode.If, 0, "Grounded");
            Back(land, locomotion, 0.5f, 0.2f);
            var landMove = land.AddTransition(locomotion);
            landMove.hasExitTime = false; landMove.duration = 0.15f; landMove.AddCondition(AnimatorConditionMode.Greater, 0.5f, "Speed");

            // Vượt chướng ngại (root motion, PlayerActions co giãn theo vật cản thật).
            var vault = sm.AddState("Vault", new Vector3(560, 320));
            vault.motion = Clip("Vault");
            var climbUp = sm.AddState("ClimbUp", new Vector3(560, 420));
            climbUp.motion = Clip("ClimbUp");
            var climbDown = sm.AddState("ClimbDown", new Vector3(760, 420));
            climbDown.motion = Clip("ClimbDown");
            AnyTo(sm, vault, "Vault", 0.08f, selfTransition: false);
            AnyTo(sm, climbUp, "ClimbUp", 0.1f, selfTransition: false);
            Back(vault, locomotion, 0.92f, 0.12f);
            var over = climbUp.AddTransition(climbDown);
            over.hasExitTime = true; over.exitTime = 0.98f; over.duration = 0.04f; over.AddCondition(AnimatorConditionMode.If, 0, "ClimbOver");
            var stay = climbUp.AddTransition(locomotion);
            stay.hasExitTime = true; stay.exitTime = 0.95f; stay.duration = 0.1f; stay.AddCondition(AnimatorConditionMode.IfNot, 0, "ClimbOver");
            Back(climbDown, locomotion, 0.92f, 0.12f);

            var push = sm.AddState("PushDoor", new Vector3(300, 120));
            push.motion = Clip("PushDoor");
            var punch = sm.AddState("Punch", new Vector3(300, 220));
            punch.motion = Clip("Punch");
            punch.speed = 1.4f;

            AnyTo(sm, push, "Push", 0.1f);
            AnyTo(sm, punch, "Punch", 0.05f);
            Back(push, locomotion, 0.85f, 0.2f);
            Back(punch, locomotion, 0.8f, 0.2f);
            var interrupt = punch.AddTransition(locomotion);
            interrupt.hasExitTime = false; interrupt.duration = 0.15f;
            interrupt.AddCondition(AnimatorConditionMode.Greater, 0.5f, "Speed");

            var upper = new AnimatorControllerLayer
            {
                name = "ArmsActions", defaultWeight = 1f, avatarMask = mask, blendingMode = AnimatorLayerBlendingMode.Override,
                stateMachine = new AnimatorStateMachine { name = "ArmsActions", hideFlags = HideFlags.HideInHierarchy },
            };
            AssetDatabase.AddObjectToAsset(upper.stateMachine, controller);
            controller.AddLayer(upper);
            var empty = upper.stateMachine.AddState("Empty", new Vector3(300, 0));
            upper.stateMachine.defaultState = empty;
            var punchArms = upper.stateMachine.AddState("PunchMoving", new Vector3(300, 120));
            punchArms.motion = Clip("Punch");
            punchArms.speed = 1.4f;
            AnyTo(upper.stateMachine, punchArms, "PunchMoving", 0.05f);
            Back(punchArms, empty, 0.8f, 0.2f);

            // IK pass ở layer gốc: ghim tay vào mép vật khi chống/bám.
            var layers = controller.layers;
            layers[0].iKPass = true;
            controller.layers = layers;

            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            return controller;
        }

        static void AnyTo(AnimatorStateMachine sm, AnimatorState state, string trigger, float duration, bool selfTransition = true)
        {
            var t = sm.AddAnyStateTransition(state);
            t.AddCondition(AnimatorConditionMode.If, 0, trigger);
            t.hasExitTime = false; t.duration = duration; t.canTransitionToSelf = selfTransition;
        }

        static void Back(AnimatorState from, AnimatorState to, float exitTime, float duration)
        {
            var t = from.AddTransition(to);
            t.hasExitTime = true; t.exitTime = exitTime; t.duration = duration;
        }

        static void SetupScene(Avatar avatar, AnimatorController controller)
        {
            var player = Object.FindFirstObjectByType<FPSController>();
            if (!player) { Debug.LogWarning("Scene không có FPSController (Player)."); return; }
            Undo.RegisterFullObjectHierarchyUndo(player.gameObject, "Third Person Player");

            var old = player.transform.Find("PlayerModel");
            if (old) Object.DestroyImmediate(old.gameObject);
            var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(ModelPrefab), player.transform);
            model.name = "PlayerModel";
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;
            model.transform.localScale = Vector3.one;
            var animator = model.GetComponent<Animator>();
            if (!animator) animator = model.AddComponent<Animator>();
            animator.avatar = avatar;
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            // Đảm bảo nhân vật nhìn theo +Z của Player (mũi giày phía trước gót).
            var foot = animator.GetBoneTransform(HumanBodyBones.LeftFoot);
            var toes = animator.GetBoneTransform(HumanBodyBones.LeftToes);
            if (foot && toes && Vector3.Dot(toes.position - foot.position, player.transform.forward) < 0)
                model.transform.localRotation = Quaternion.Euler(0, 180, 0);

            // Điểm ngắm (FPSCamera) dời sang vai phải; camera thật đặt phía sau nó.
            var pivot = player.cameraTransform;
            pivot.localPosition = new Vector3(0.45f, 1.62f, 0f);
            var fpsCamera = pivot.GetComponent<Camera>();
            // Camera đã có thì giữ nguyên (có thể đã được chỉnh bầu trời/hậu kỳ), chỉ tạo khi thiếu.
            if (!pivot.Find("ThirdPersonCamera"))
            {
                var camGo = new GameObject("ThirdPersonCamera");
                camGo.transform.SetParent(pivot, false);
                camGo.transform.localPosition = new Vector3(0, 0, -2.6f);
                camGo.tag = "MainCamera";
                var cam = camGo.AddComponent<Camera>();
                EditorUtility.CopySerialized(fpsCamera, cam);
                cam.enabled = true;
                cam.fieldOfView = 60f;
                cam.nearClipPlane = 0.1f;
                var urpData = pivot.GetComponents<Component>().FirstOrDefault(c => c && c.GetType().Name == "UniversalAdditionalCameraData");
                if (urpData)
                {
                    var dst = camGo.GetComponent(urpData.GetType());
                    if (!dst) dst = camGo.AddComponent(urpData.GetType());
                    EditorUtility.CopySerialized(urpData, dst);
                }
                var follow = camGo.AddComponent<ThirdPersonCamera>();
                follow.pivot = pivot;
                follow.ignoreRoot = player.transform;
            }
            fpsCamera.enabled = false;

            player.thirdPerson = true;
            player.characterModel = model.transform;
            player.animator = animator;
            player.moveSpeed = WalkSpeed;
            player.runSpeed = RunSpeed;

            var interaction = player.GetComponent<PlayerInteraction>();
            var actions = player.GetComponent<PlayerActions>();
            if (!actions) actions = player.gameObject.AddComponent<PlayerActions>();
            actions.controller = player;
            actions.interaction = interaction;
            actions.animator = animator;
            actions.vaultClipMotion = ClipMotion("Vault");
            actions.climbUpClipMotion = ClipMotion("ClimbUp");
            actions.climbDownClipMotion = ClipMotion("ClimbDown");
            actions.vaultForward = ForwardCurve("Vault");
            actions.climbUpForward = ForwardCurve("ClimbUp");
            actions.climbDownForward = ForwardCurve("ClimbDown");
            if (interaction) interaction.actions = actions;
            var relay = model.GetComponent<PlayerAnimatorRelay>();
            if (!relay) relay = model.AddComponent<PlayerAnimatorRelay>();
            relay.actions = actions;
            EditorUtility.SetDirty(actions);
            Debug.Log($"Root motion clip (tiến, lên): Vault {actions.vaultClipMotion}, ClimbUp {actions.climbUpClipMotion}, ClimbDown {actions.climbDownClipMotion}");

            EditorUtility.SetDirty(player);
            if (interaction) EditorUtility.SetDirty(interaction);
            EditorSceneManager.MarkSceneDirty(player.gameObject.scene);
            EditorSceneManager.SaveScene(player.gameObject.scene);
            Debug.Log($"Third person player ready in {player.gameObject.scene.path}");
        }
    }
}
