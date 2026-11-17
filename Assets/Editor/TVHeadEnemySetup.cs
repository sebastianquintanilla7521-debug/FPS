using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.AI;

// Creates a separate enemy asset. EnemyAI remains the Week 12/13 class foundation.
public static class TVHeadEnemySetup
{
    const string Output = "Assets/Animations/TVHeadEnemy";
    const string PrefabPath = "Assets/PreFabs/TVHead_enemy.prefab";
    const string Source = "Assets/Animations/TVHeadAnimations/";

    [MenuItem("Tools/Enemies/Create TVHead Enemy Prefab")]
    public static void Build()
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) != null)
        {
            GameSystemsInstaller.Build();
            return;
        }
        if (!AssetDatabase.IsValidFolder(Output))
            AssetDatabase.CreateFolder("Assets/Animations", "TVHeadEnemy");

        var runPath = Source + "TV_RobotMaster_Animation_Running_loopable.fbx";
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(runPath);
        if (model == null || model.GetComponentsInChildren<SkinnedMeshRenderer>(true).Length == 0)
            throw new InvalidOperationException("Running FBX must contain the rigged TVHead mesh.");

        var root = new GameObject("TVHead_enemy");
        try
        {
            var visual = (GameObject)PrefabUtility.InstantiatePrefab(model);
            visual.transform.SetParent(root.transform, false);
            visual.name = "Visual";
            PrefabUtility.UnpackPrefabInstance(visual, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            foreach (var oldAnimator in visual.GetComponentsInChildren<Animator>(true))
                UnityEngine.Object.DestroyImmediate(oldAnimator);
            foreach (var camera in visual.GetComponentsInChildren<Camera>(true))
                UnityEngine.Object.DestroyImmediate(camera);
            foreach (var light in visual.GetComponentsInChildren<Light>(true))
                UnityEngine.Object.DestroyImmediate(light);

            var runSource = LoadClip(runPath);
            var attackSource = LoadClip(Source + "TV_RobotMaster_Animation_Attack_RightArmSlash.fbx");
            var idleSource = LoadClip(Source + "TV_RobotMaster_Animation_Idle_looking_AroundAnimation.fbx");
            var idle = CopyClip(idleSource, "TVHead_Idle", false, root.transform);
            var run = CopyClip(runSource, "TVHead_Run", false, root.transform);
            var attack = CopyClip(attackSource, "TVHead_Attack", false, root.transform);

            foreach (var clip in new[] { idle, run, attack })
                foreach (var binding in AnimationUtility.GetCurveBindings(clip))
                    if (root.transform.Find(binding.path) == null)
                        throw new InvalidOperationException("Animation bone missing: " + binding.path);

            idle.SampleAnimation(root, 0f);
            var renderers = visual.GetComponentsInChildren<Renderer>(true);
            var bounds = GetBounds(renderers);
            if (bounds.size.y < 0.001f) throw new InvalidOperationException("TVHead mesh has no height.");
            visual.transform.localScale *= 2f / bounds.size.y;
            bounds = GetBounds(renderers);
            visual.transform.position -= new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);

            var material = LoadTVHeadMaterial();
            foreach (var renderer in renderers)
                renderer.sharedMaterials = renderer.sharedMaterials.Select(_ => material).ToArray();

            var animator = root.AddComponent<Animator>();
            animator.applyRootMotion = false;
            var controller = AnimatorController.CreateAnimatorControllerAtPath(Output + "/TVHead_enemy.controller");
            controller.AddParameter("run", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("idle", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("attack", AnimatorControllerParameterType.Bool);
            var machine = controller.layers[0].stateMachine;
            var idleState = machine.AddState("Idle", new Vector3(200, 0));
            var runState = machine.AddState("Run", new Vector3(450, 0));
            var attackState = machine.AddState("Attack", new Vector3(700, 0));
            idleState.motion = idle;
            runState.motion = run;
            attackState.motion = attack;
            machine.defaultState = idleState;
            Transition(idleState, runState, "run", AnimatorConditionMode.If);
            Transition(runState, idleState, "idle", AnimatorConditionMode.If);
            Transition(runState, attackState, "attack", AnimatorConditionMode.If);
            Transition(attackState, runState, "attack", AnimatorConditionMode.IfNot);
            animator.runtimeAnimatorController = controller;

            var collider = root.AddComponent<CapsuleCollider>();
            collider.height = 2f;
            collider.radius = 0.5f;
            collider.center = Vector3.up;
            var agent = root.AddComponent<NavMeshAgent>();
            agent.agentTypeID = 0;
            agent.height = 2f;
            agent.radius = 0.5f;
            agent.baseOffset = 0f; // This prefab's origin is at its feet, unlike the class capsule.
            agent.speed = 3.5f;
            agent.acceleration = 8f;
            agent.angularSpeed = 120f;
            agent.stoppingDistance = 1f;
            agent.autoBraking = true;
            root.AddComponent<EnemyAI>();

            var saved = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            if (saved == null || saved.GetComponent<EnemyAI>() == null || saved.GetComponent<NavMeshAgent>() == null)
                throw new InvalidOperationException("TVHead prefab validation failed.");
            AssetDatabase.SaveAssets();
            Debug.Log("TVHEAD_SETUP_SUCCESS: " + PrefabPath + "; height=2, feet origin, class EnemyAI/NavMeshAgent, run/idle triggers and attack Bool; all animation paths verified. Model=" + runPath);
        }
        finally { UnityEngine.Object.DestroyImmediate(root); }
    }

    // Updates clips in place so controller, prefab and scene references retain their GUIDs.
    [MenuItem("Tools/Enemies/Update TVHead Animations %#u")]
    public static void UpdateAnimations()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        if (prefab == null) throw new InvalidOperationException("Create TVHead_enemy first.");
        var root = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        root.hideFlags = HideFlags.HideAndDontSave;
        try
        {
            var idle = CopyClip(LoadClip(Source + "TV_RobotMaster_Animation_Idle_looking_AroundAnimation.fbx"),
                "TVHead_Idle", false, root.transform);
            var run = CopyClip(LoadClip(Source + "TV_RobotMaster_Animation_Running_loopable.fbx"),
                "TVHead_Run", false, root.transform);
            foreach (var clip in new[] { idle, run })
                foreach (var binding in AnimationUtility.GetCurveBindings(clip))
                    if (root.transform.Find(binding.path) == null)
                        throw new InvalidOperationException("Animation bone missing: " + binding.path);
            ValidateInPlaceRun(root, run);
            if (AnimationUtility.GetCurveBindings(idle).All(b =>
                AnimationUtility.GetEditorCurve(idle, b).keys.All(k =>
                    Mathf.Approximately(k.value, AnimationUtility.GetEditorCurve(idle, b).keys[0].value))))
                throw new InvalidOperationException("Idle must contain animated look-around motion.");
            AssetDatabase.SaveAssets();
            Debug.Log("TVHEAD_ANIMATIONS_UPDATED: real look-around idle connected; run hip XZ travel removed, vertical bounce and limb motion retained. All bindings and loop displacement checks passed.");
        }
        finally { UnityEngine.Object.DestroyImmediate(root); }
    }

    [MenuItem("Tools/Enemies/Configure TVHead Extended Behavior %#&t")]
    public static void ConfigureBehavior()
    {
        UpdateAnimations();
        var root = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            var left = CopyClip(LoadClip(Source + "TV_RobotMaster_Animation_Attack_LeftArmSlash.fbx"),
                "TVHead_AttackLeft", false, root.transform);
            var right = CopyClip(LoadClip(Source + "TV_RobotMaster_Animation_Attack_RightArmSlash.fbx"),
                "TVHead_Attack", false, root.transform);
            var turnRight = CopyClip(LoadClip(Source + "TV_RobotMaster_Animation_Targeting_RightTurn.fbx"),
                "TVHead_TurnRight", false, root.transform);
            var turnLeft = MirrorTurn(turnRight, root.transform);
            var searchStart = CopyClip(LoadClip(Source + "TV_RobotMaster_Animation_Walking_Searching_StartingAnimation.fbx"),
                "TVHead_SearchStart", false, root.transform);
            var searchLoop = CopyClip(LoadClip(Source + "TV_RobotMaster_Animation_Walking_Searching_looping.fbx"),
                "TVHead_SearchLoop", false, root.transform);
            var deathForward = CopyClip(LoadClip(Source + "TV_RobotMaster_Animation_Dying_Fallingfoward.fbx"),
                "TVHead_DeathForward", false, root.transform);
            var deathBackward = CopyClip(LoadClip(Source + "TV_RobotMaster_Animation_Dying_FallingBackward.fbx"),
                "TVHead_DeathBackward", false, root.transform);
            SetLoop(deathForward, false);
            SetLoop(deathBackward, false);
            var idle = AssetDatabase.LoadAssetAtPath<AnimationClip>(Output + "/TVHead_Idle.anim");
            var run = AssetDatabase.LoadAssetAtPath<AnimationClip>(Output + "/TVHead_Run.anim");
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(Output + "/TVHead_enemy.controller");
            foreach (var parameter in new[] { "behaviorMode", "attackSide", "turnSide" })
                if (!controller.parameters.Any(p => p.name == parameter))
                    controller.AddParameter(parameter, AnimatorControllerParameterType.Int);
            if (!controller.parameters.Any(p => p.name == "searchMoving"))
                controller.AddParameter("searchMoving", AnimatorControllerParameterType.Bool);
            if (!controller.parameters.Any(p => p.name == "turnPlaybackSpeed"))
                controller.AddParameter("turnPlaybackSpeed", AnimatorControllerParameterType.Float);
            if (!controller.parameters.Any(p => p.name == "walkPlaybackSpeed"))
                controller.AddParameter("walkPlaybackSpeed", AnimatorControllerParameterType.Float);
            var machine = controller.layers[0].stateMachine;
            foreach (var transition in machine.anyStateTransitions.ToArray()) machine.RemoveAnyStateTransition(transition);
            foreach (var child in machine.states.ToArray()) machine.RemoveState(child.state);
            var idleState = AddBehaviorState(machine, "Idle", idle, 0, 0);
            machine.defaultState = idleState;
            AddBehaviorState(machine, "TurnRight", turnRight, 1, 1, "turnSide", 1);
            AddBehaviorState(machine, "TurnLeft", turnLeft, 1, 2, "turnSide", -1);
            AddBehaviorState(machine, "Run", run, 2, 3);
            AddBehaviorState(machine, "AttackRight", right, 3, 4, "attackSide", 1);
            AddBehaviorState(machine, "AttackLeft", left, 3, 5, "attackSide", -1);
            AddBehaviorState(machine, "SearchStart", searchStart, 4, 6);
            AddBehaviorState(machine, "SearchLoop", searchLoop, 5, 7);
            var deathForwardState = machine.AddState("DeathForward", new Vector3(850, 360));
            deathForwardState.motion = deathForward;
            var deathBackwardState = machine.AddState("DeathBackward", new Vector3(850, 480));
            deathBackwardState.motion = deathBackward;
            EditorUtility.SetDirty(controller);
            root.GetComponent<Animator>().runtimeAnimatorController = controller;
            var behavior = root.GetComponent<TVHeadEnemyBehavior>();
            if (behavior == null) behavior = root.AddComponent<TVHeadEnemyBehavior>();
            var serialized = new SerializedObject(behavior);
            serialized.FindProperty("turnClip").objectReferenceValue = turnRight;
            serialized.FindProperty("searchStartClip").objectReferenceValue = searchStart;
            serialized.FindProperty("leftAttackClip").objectReferenceValue = left;
            serialized.FindProperty("rightAttackClip").objectReferenceValue = right;
            run.SampleAnimation(root, 0f);
            var hips = root.transform.Find("Visual/SmartRigArmature/mixamorig:Hips");
            serialized.FindProperty("hipsForwardAxis").vector3Value = hips.InverseTransformDirection(root.transform.forward);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            var deathAnimation = root.GetComponent<TVHeadDeathAnimation>();
            if (!deathAnimation) deathAnimation = root.AddComponent<TVHeadDeathAnimation>();
            var deathSerialized = new SerializedObject(deathAnimation);
            deathSerialized.FindProperty("hitFromFrontClip").objectReferenceValue = deathBackward;
            deathSerialized.FindProperty("hitFromBackClip").objectReferenceValue = deathForward;
            deathSerialized.ApplyModifiedPropertiesWithoutUndo();
            GroundVisual(root, idle);
            foreach (var clip in new[] { idle, run, left, right, turnRight, turnLeft, searchStart, searchLoop, deathForward, deathBackward })
                GroundClip(root, clip);
            idle.SampleAnimation(root, 0f);
            var grounding = root.GetComponent<TVHeadGrounding>();
            if (grounding == null) grounding = root.AddComponent<TVHeadGrounding>();
            root.GetComponent<NavMeshAgent>().baseOffset = 0f;
            ValidateInPlaceRun(root, run);
            foreach (var clip in new[] { left, right, turnRight, turnLeft, searchStart, searchLoop, idle, run, deathForward, deathBackward })
                foreach (var binding in AnimationUtility.GetCurveBindings(clip))
                    if (root.transform.Find(binding.path) == null)
                        throw new InvalidOperationException("Animation bone missing: " + binding.path);
            InstallTuning(root, controller);
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            AssetDatabase.SaveAssets();
            Debug.Log("TVHEAD_BEHAVIOR_CONFIGURED: 10 states including directional death clips, left/right attacks and mirrored aggro turns, in-place search clips, 60-second search, movement-gated search animation, authored turn heading transfer and rear double turns, movement-matched search playback, per-clip foot contact and floor compensation. Class EnemyAI component preserved.");
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    static void SetLoop(AnimationClip clip, bool loop)
    {
        var settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = loop;
        AnimationUtility.SetAnimationClipSettings(clip, settings);
        EditorUtility.SetDirty(clip);
    }

    [MenuItem("Tools/Enemies/Install TVHead Tuning Sliders %#&y")]
    public static void InstallTuningSliders()
    {
        var root = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(Output + "/TVHead_enemy.controller");
            InstallTuning(root, controller);
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            AssetDatabase.SaveAssets();
            Debug.Log("TVHEAD_TUNING_INSTALLED: global/per-clip speed and cutoff sliders; automatic proximity detection, no aggro hotkey.");
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    static void InstallTuning(GameObject root, AnimatorController controller)
    {
        if (root.GetComponent<TVHeadAnimationTuning>() == null) root.AddComponent<TVHeadAnimationTuning>();
        var retired = root.GetComponent<TVHeadEnemyDevControls>();
        if (retired != null) UnityEngine.Object.DestroyImmediate(retired);
        foreach (var child in controller.layers[0].stateMachine.states)
        {
            string name = child.state.name;
            string parameter = char.ToLowerInvariant(name[0]) + name.Substring(1) + "PlaybackSpeed";
            if (!controller.parameters.Any(p => p.name == parameter))
                controller.AddParameter(parameter, AnimatorControllerParameterType.Float);
            child.state.speedParameter = parameter;
            child.state.speedParameterActive = true;
            EditorUtility.SetDirty(child.state);
        }
        EditorUtility.SetDirty(controller);
    }

    static AnimatorState AddBehaviorState(AnimatorStateMachine machine, string name, AnimationClip clip,
        int mode, int row, string sideParameter = null, int side = 0)
    {
        var state = machine.AddState(name, new Vector3(300 + (row % 2) * 280, (row / 2) * 120));
        state.motion = clip;
        if (mode == 1)
        {
            state.speedParameter = "turnPlaybackSpeed";
            state.speedParameterActive = true;
        }
        if (mode == 4 || mode == 5)
        {
            state.speedParameter = "walkPlaybackSpeed";
            state.speedParameterActive = true;
        }
        var transition = machine.AddAnyStateTransition(state);
        transition.hasExitTime = false;
        // Short crossfades make motion changes read as blends instead of pose snaps.
        // Keep arm attacks slightly quicker so their hit timing still feels responsive.
        transition.duration = mode == 3 ? 0.16f : 0.22f;
        transition.canTransitionToSelf = false;
        transition.AddCondition(AnimatorConditionMode.Equals, mode, "behaviorMode");
        if (sideParameter != null) transition.AddCondition(AnimatorConditionMode.Equals, side, sideParameter);
        if (mode == 4 || mode == 5)
            transition.AddCondition(AnimatorConditionMode.If, 0, "searchMoving");
        if (mode == 0)
        {
            foreach (int searchMode in new[] { 4, 5 })
            {
                var pause = machine.AddAnyStateTransition(state);
                pause.hasExitTime = false;
                pause.duration = 0.2f;
                pause.canTransitionToSelf = false;
                pause.AddCondition(AnimatorConditionMode.Equals, searchMode, "behaviorMode");
                pause.AddCondition(AnimatorConditionMode.IfNot, 0, "searchMoving");
            }
        }
        return state;
    }

    static AnimationClip MirrorTurn(AnimationClip source, Transform root)
    {
        var result = new AnimationClip { name = "TVHead_TurnLeft", frameRate = source.frameRate };
        foreach (var original in AnimationUtility.GetCurveBindings(source))
        {
            var binding = original;
            binding.path = original.path.Replace("Left", "__SIDE__").Replace("Right", "Left").Replace("__SIDE__", "Right");
            if (root.Find(binding.path) == null)
            {
                if (binding.path.Contains("Hand") || binding.path.Contains("Toe")) continue;
                throw new InvalidOperationException("Mirror bone missing: " + binding.path);
            }
            var curve = AnimationUtility.GetEditorCurve(source, original);
            bool negate = binding.propertyName == "m_LocalPosition.x" ||
                binding.propertyName == "m_LocalRotation.y" || binding.propertyName == "m_LocalRotation.z" ||
                binding.propertyName == "localEulerAnglesRaw.y" || binding.propertyName == "localEulerAnglesRaw.z";
            if (negate)
            {
                var keys = curve.keys;
                for (int i = 0; i < keys.Length; i++)
                {
                    keys[i].value *= -1;
                    keys[i].inTangent *= -1;
                    keys[i].outTangent *= -1;
                }
                curve.keys = keys;
            }
            AnimationUtility.SetEditorCurve(result, binding, curve);
        }
        result.EnsureQuaternionContinuity();
        var settings = AnimationUtility.GetAnimationClipSettings(result);
        settings.loopTime = false;
        AnimationUtility.SetAnimationClipSettings(result, settings);
        string path = Output + "/TVHead_TurnLeft.anim";
        var existing = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if (existing != null)
        {
            EditorUtility.CopySerialized(result, existing);
            UnityEngine.Object.DestroyImmediate(result);
            EditorUtility.SetDirty(existing);
            return existing;
        }
        AssetDatabase.CreateAsset(result, path);
        return result;
    }

    // Correct animated foot height throughout a clip, not just the initial pose.
    static void GroundClip(GameObject root, AnimationClip clip)
    {
        const string hipsPath = "Visual/SmartRigArmature/mixamorig:Hips";
        var hips = root.transform.Find(hipsPath);
        var binding = EditorCurveBinding.FloatCurve(hipsPath, typeof(Transform), "m_LocalPosition.y");
        var source = AnimationUtility.GetEditorCurve(clip, binding);
        if (hips == null || source == null) throw new InvalidOperationException("Cannot ground " + clip.name);
        int samples = Mathf.Max(2, Mathf.CeilToInt(clip.length * 30f));
        var keys = new Keyframe[samples + 1];
        var renderers = root.GetComponentsInChildren<SkinnedMeshRenderer>(true);
        var mesh = new Mesh();
        float largestGap = 0f;
        try
        {
            for (int i = 0; i <= samples; i++)
            {
                float time = clip.length * i / samples;
                clip.SampleAnimation(root, time);
                float minY = float.PositiveInfinity;
                foreach (var renderer in renderers)
                {
                    renderer.BakeMesh(mesh);
                    foreach (var vertex in mesh.vertices)
                        minY = Mathf.Min(minY, renderer.transform.TransformPoint(vertex).y);
                }
                if (float.IsInfinity(minY)) throw new InvalidOperationException("No skinned vertices in " + clip.name);
                largestGap = Mathf.Max(largestGap, minY - root.transform.position.y);
                float correction = root.transform.position.y - minY - 0.005f;
                float localCorrection = hips.parent.InverseTransformVector(Vector3.up * correction).y;
                keys[i] = new Keyframe(time, source.Evaluate(time) + localCorrection);
            }
            var curve = new AnimationCurve(keys);
            for (int i = 0; i < curve.length; i++)
            {
                AnimationUtility.SetKeyLeftTangentMode(curve, i, AnimationUtility.TangentMode.Linear);
                AnimationUtility.SetKeyRightTangentMode(curve, i, AnimationUtility.TangentMode.Linear);
            }
            AnimationUtility.SetEditorCurve(clip, binding, curve);
            EditorUtility.SetDirty(clip);
            Debug.Log(clip.name + ": grounded " + (samples + 1) + " poses; largest original foot gap=" + largestGap.ToString("F3"));
        }
        finally { UnityEngine.Object.DestroyImmediate(mesh); }
    }

    static void GroundVisual(GameObject root, AnimationClip idle)
    {
        idle.SampleAnimation(root, 0f);
        float minY = float.PositiveInfinity;
        foreach (var renderer in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            var mesh = new Mesh();
            renderer.BakeMesh(mesh);
            foreach (var vertex in mesh.vertices)
                minY = Mathf.Min(minY, renderer.transform.TransformPoint(vertex).y);
            UnityEngine.Object.DestroyImmediate(mesh);
        }
        if (float.IsInfinity(minY)) throw new InvalidOperationException("Cannot find TVHead feet.");
        // A tiny contact margin prevents a visible gap without moving the agent below the NavMesh.
        var visual = root.transform.Find("Visual");
        visual.position += Vector3.up * (root.transform.position.y - minY - 0.015f);
        Debug.Log("TVHead feet alignment adjustment: " + (root.transform.position.y - minY - 0.015f));
    }

    static void RemoveLinearTravel(AnimationCurve curve)
    {
        var keys = curve.keys;
        if (keys.Length < 2) return;
        float duration = keys[keys.Length - 1].time - keys[0].time;
        if (duration <= 0f) return;
        float speed = (keys[keys.Length - 1].value - keys[0].value) / duration;
        float startTime = keys[0].time;
        for (int i = 0; i < keys.Length; i++)
        {
            keys[i].value -= speed * (keys[i].time - startTime);
            keys[i].inTangent -= speed;
            keys[i].outTangent -= speed;
        }
        curve.keys = keys;
    }

    static void ValidateInPlaceRun(GameObject root, AnimationClip run)
    {
        var hips = root.transform.Find("Visual/SmartRigArmature/mixamorig:Hips");
        if (hips == null) throw new InvalidOperationException("Run hips missing.");
        Vector3 origin = root.transform.position;
        run.SampleAnimation(root, 0f);
        Vector3 start = hips.position;
        run.SampleAnimation(root, run.length);
        Vector3 end = hips.position;
        float drift = Vector2.Distance(new Vector2(start.x, start.z), new Vector2(end.x, end.z));
        if (drift > 0.001f || root.transform.position != origin)
            throw new InvalidOperationException("Run still translates the enemy: " + drift);
        var yBinding = AnimationUtility.GetCurveBindings(run).First(b =>
            b.path.EndsWith("/mixamorig:Hips") && b.propertyName == "m_LocalPosition.y");
        if (AnimationUtility.GetEditorCurve(run, yBinding).keys.Length < 2)
            throw new InvalidOperationException("Run vertical motion was lost.");
        Debug.Log("TVHead run loop horizontal displacement: " + drift.ToString("F8") + " world units; root unchanged; vertical motion preserved.");
    }

    static Bounds GetBounds(Renderer[] renderers)
    {
        if (renderers.Length == 0) throw new InvalidOperationException("Model has no renderers.");
        var bounds = renderers[0].bounds;
        foreach (var renderer in renderers.Skip(1)) bounds.Encapsulate(renderer.bounds);
        return bounds;
    }

    static AnimationClip LoadClip(string path)
    {
        var clip = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>()
            .FirstOrDefault(c => !c.name.StartsWith("__preview__"));
        if (clip == null) throw new InvalidOperationException("Animation missing: " + path);
        return clip;
    }

    static AnimationClip CopyClip(AnimationClip source, string name, bool holdPose, Transform root)
    {
        var result = new AnimationClip { name = name, frameRate = source.frameRate };
        int skipped = 0;
        foreach (var original in AnimationUtility.GetCurveBindings(source))
        {
            // Keep navigation and Visual alignment independent of imported object transforms.
            if (string.IsNullOrEmpty(original.path)) continue;
            var binding = original;
            binding.path = "Visual/" + original.path;
            if (root.Find(binding.path) == null)
            {
                string leaf = original.path.Split('/').Last();
                var candidates = root.GetComponentsInChildren<Transform>(true)
                    .Where(t => t.name == leaf).ToArray();
                if (candidates.Length == 1)
                    binding.path = AnimationUtility.CalculateTransformPath(candidates[0], root);
                else
                {
                    // Different exports include optional finger/end bones absent from the run rig.
                    // Never silently drop the main body animation.
                    if (!leaf.Contains("Hand") && !leaf.Contains("Toe") && !leaf.Contains("End"))
                        throw new InvalidOperationException("Required animation bone missing: " + original.path);
                    skipped++;
                    continue;
                }
            }
            var curve = AnimationUtility.GetEditorCurve(source, original);
            if (holdPose)
                curve = AnimationCurve.Constant(0f, 1f, curve.Evaluate(0f));
            if (name != "TVHead_Idle" && binding.path == "Visual/SmartRigArmature/mixamorig:Hips"
                && (binding.propertyName == "m_LocalPosition.x" || binding.propertyName == "m_LocalPosition.z"))
                RemoveLinearTravel(curve);
            AnimationUtility.SetEditorCurve(result, binding, curve);
        }
        if (AnimationUtility.GetCurveBindings(result).Length == 0)
            throw new InvalidOperationException("No skeletal curves in " + source.name);
        var settings = AnimationUtility.GetAnimationClipSettings(result);
        settings.loopTime = name != "TVHead_TurnRight" && name != "TVHead_TurnLeft" && name != "TVHead_SearchStart";
        settings.keepOriginalPositionY = true;
        settings.keepOriginalPositionXZ = true;
        settings.keepOriginalOrientation = true;
        AnimationUtility.SetAnimationClipSettings(result, settings);
        result.EnsureQuaternionContinuity();
        string path = Output + "/" + name + ".anim";
        var existing = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if (existing != null)
        {
            EditorUtility.CopySerialized(result, existing);
            UnityEngine.Object.DestroyImmediate(result);
            result = existing;
            EditorUtility.SetDirty(result);
        }
        else AssetDatabase.CreateAsset(result, path);
        Debug.Log(name + ": " + AnimationUtility.GetCurveBindings(result).Length + " bound curves; skipped " + skipped + " optional finger/end curves.");
        return result;
    }

    static Material LoadTVHeadMaterial()
    {
        var material = AssetDatabase.LoadAssetAtPath<Material>(
            "Assets/Models/textures/TVHeadTextures/Materials/tvheadrobot_standardSurface1_BaseMap 1.mat");
        if (material == null) throw new InvalidOperationException("Requested TVHead material is missing.");
        return material;
    }

    [MenuItem("Tools/Enemies/Restore TVHead Proximity Detection %#&r")]
    public static void RestoreProximityDetection()
    {
        var material = LoadTVHeadMaterial();
        var prefab = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            ApplyProximityAndMaterial(prefab, material, false);
            PrefabUtility.SaveAsPrefabAsset(prefab, PrefabPath);
        }
        finally { PrefabUtility.UnloadPrefabContents(prefab); }
        int count = 0;
        foreach (var behavior in UnityEngine.Object.FindObjectsByType<TVHeadEnemyBehavior>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (EditorUtility.IsPersistent(behavior) || !behavior.gameObject.scene.IsValid()) continue;
            Undo.RegisterFullObjectHierarchyUndo(behavior.gameObject, "Restore TVHead proximity detection and material");
            ApplyProximityAndMaterial(behavior.gameObject, material, true);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(behavior.gameObject.scene);
            count++;
        }
        AssetDatabase.SaveAssets();
        Debug.Log("TVHEAD_PROXIMITY_RESTORED: retired aggro controls removed; requested material assigned; updated " + count + " loaded scene enemies. All turn/tuning values preserved. Scene edits left unsaved for normal user save.");
    }

    static void ApplyProximityAndMaterial(GameObject root, Material material, bool report)
    {
        var retired = root.GetComponent<TVHeadEnemyDevControls>();
        if (retired != null) UnityEngine.Object.DestroyImmediate(retired);
        foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
        {
            renderer.sharedMaterials = renderer.sharedMaterials.Select(_ => material).ToArray();
            if (PrefabUtility.IsPartOfPrefabInstance(renderer)) PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
        }
        if (!report) return;
        var ai = root.GetComponent<EnemyAI>();
        var aiSettings = ai != null ? new SerializedObject(ai) : null;
        var targetProperty = aiSettings != null ? aiSettings.FindProperty("target") : null;
        var target = targetProperty != null ? targetProperty.objectReferenceValue : null;
        if (target == null && targetProperty != null)
        {
            foreach (var other in UnityEngine.Object.FindObjectsByType<EnemyAI>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (other.gameObject.scene != root.scene) continue;
                var existingTarget = new SerializedObject(other).FindProperty("target").objectReferenceValue as Transform;
                if (existingTarget == null) continue;
                target = existingTarget;
                break;
            }
            if (target == null)
            {
                var player = GameObject.FindGameObjectWithTag("Player");
                if (player != null && player.scene == root.scene) target = player.transform;
            }
            if (target != null)
            {
                Undo.RecordObject(ai, "Assign TVHead player target");
                targetProperty.objectReferenceValue = target;
                aiSettings.ApplyModifiedProperties();
                PrefabUtility.RecordPrefabInstancePropertyModifications(ai);
            }
        }
        var navigation = root.GetComponent<NavMeshAgent>();
        bool nearbyMesh = navigation != null && NavMesh.SamplePosition(root.transform.position, out var navHit, 2f,
            new NavMeshQueryFilter { agentTypeID = navigation.agentTypeID, areaMask = navigation.areaMask });
        Debug.Log("TVHead navigation " + root.name + ": AI enabled=" + (ai != null && ai.enabled) +
            ", agent enabled=" + (navigation != null && navigation.enabled) + ", NavMesh within 2m=" + nearbyMesh + ", position=" + root.transform.position);
        Debug.Log("TVHead audit " + root.name + ": target=" + (target != null ? target.name : "UNASSIGNED") +
            ", root scale=" + root.transform.lossyScale + ", colliders=" + root.GetComponentsInChildren<Collider>(true).Length);
        foreach (var collider in root.GetComponentsInChildren<Collider>(true))
            Debug.Log("TVHead collider " + collider.name + ": type=" + collider.GetType().Name + ", trigger=" + collider.isTrigger + ", world bounds=" + collider.bounds.size);
    }

    static void Transition(AnimatorState from, AnimatorState to, string parameter, AnimatorConditionMode condition)
    {
        var transition = from.AddTransition(to);
        transition.hasExitTime = false;
        transition.duration = 0.22f;
        transition.AddCondition(condition, 0f, parameter);
    }
}
