using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

// Frame-by-frame Play Mode checks on a temporary NavMesh; never saves the user's scene.
public static class TVHeadBehaviorValidation
{
    const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;

    [MenuItem("Tools/Enemies/Validate TVHead Behavior %#&v")]
    public static void Validate()
    {
        if (!EditorApplication.isPlaying)
        {
            SessionState.SetBool("TVHeadValidationPending", true);
            EditorApplication.isPlaying = true;
            return;
        }
        StartValidation();
    }

    [InitializeOnLoadMethod]
    static void RegisterValidation()
    {
        EditorApplication.playModeStateChanged -= OnPlayModeChanged;
        EditorApplication.playModeStateChanged += OnPlayModeChanged;
    }

    static void OnPlayModeChanged(PlayModeStateChange state)
    {
        if (state != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool("TVHeadValidationPending", false)) return;
        SessionState.SetBool("TVHeadValidationPending", false);
        EditorApplication.delayCall += StartValidation;
    }

    static IEnumerator routine;
    static int lastFrame;

    static void StartValidation()
    {
        routine = ValidateRuntime();
        lastFrame = -1;
        EditorApplication.update -= AdvanceValidation;
        EditorApplication.update += AdvanceValidation;
    }

    static void AdvanceValidation()
    {
        if (!EditorApplication.isPlaying || routine == null)
        {
            EditorApplication.update -= AdvanceValidation;
            (routine as IDisposable)?.Dispose();
            routine = null;
            return;
        }
        if (Time.frameCount == lastFrame) return;
        lastFrame = Time.frameCount;
        try
        {
            if (routine.MoveNext()) return;
        }
        catch (Exception error) { Debug.LogException(error); }
        EditorApplication.update -= AdvanceValidation;
        (routine as IDisposable)?.Dispose();
        routine = null;
        EditorApplication.isPlaying = false;
    }

    static IEnumerator ValidateRuntime()
    {
        var scene = SceneManager.CreateScene("TVHead_Behavior_Validation");
        var navInstance = default(NavMeshDataInstance);
        NavMeshData navData = null;
        GameObject enemy = null;
        try
        {
            var source = new NavMeshBuildSource
            {
                shape = NavMeshBuildSourceShape.Box,
                transform = Matrix4x4.Translate(new Vector3(0f, -0.1f, 0f)),
                size = new Vector3(40f, 0.2f, 40f),
                area = 0
            };
            navData = NavMeshBuilder.BuildNavMeshData(NavMesh.GetSettingsByID(0),
                new List<NavMeshBuildSource> { source }, new Bounds(Vector3.zero, new Vector3(42, 4, 42)),
                Vector3.zero, Quaternion.identity);
            if (navData == null) throw new Exception("Validation NavMesh could not be built.");
            Vector3 origin = new Vector3(10000f, 0f, 10000f);
            navInstance = NavMesh.AddNavMeshData(navData, origin, Quaternion.identity);
            enemy = UnityEngine.Object.Instantiate(
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/PreFabs/TVHead_enemy.prefab"), origin, Quaternion.identity);
            SceneManager.MoveGameObjectToScene(enemy, scene);
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            SceneManager.MoveGameObjectToScene(floor, scene);
            floor.transform.position = origin + Vector3.down * 0.2f;
            floor.transform.localScale = new Vector3(40f, 0.2f, 40f);
            Physics.SyncTransforms();
            var agent = enemy.GetComponent<NavMeshAgent>();
            agent.enabled = false;
            enemy.transform.position = origin;
            agent.enabled = true;
            if (!agent.Warp(origin)) throw new Exception("Validation agent could not bind to its test NavMesh.");
            var target = new GameObject("ValidationTarget");
            SceneManager.MoveGameObjectToScene(target, scene);
            var ai = enemy.GetComponent<EnemyAI>();
            var behavior = enemy.GetComponent<TVHeadEnemyBehavior>();
            var animator = enemy.GetComponent<Animator>();
            typeof(EnemyAI).GetField("target", Private).SetValue(ai, target.transform);
            typeof(EnemyAI).GetMethod("Start", Private).Invoke(ai, null);
            animator.Rebind();
            animator.Update(0f);
            Action tick = () => typeof(EnemyAI).GetMethod("Update", Private).Invoke(ai, null);
            Action<string> expire = field => typeof(TVHeadEnemyBehavior).GetField(field, Private).SetValue(behavior, Time.time - 1f);
            Action<TVHeadEnemyBehavior.BehaviorState, string> expect = (state, label) =>
            {
                if (behavior.State != state) throw new Exception(label + ": got " + behavior.State + ", expected " + state);
            };
            Action reset = () =>
            {
                typeof(TVHeadEnemyBehavior).GetMethod("OnDisable", Private).Invoke(behavior, null);
                agent.Warp(origin);
                enemy.transform.rotation = Quaternion.identity;
            };
            target.transform.position = origin + Vector3.forward * 3f;
            tick();
            yield return null;
            expect(TVHeadEnemyBehavior.BehaviorState.Chasing, "Front aggro skips turn");
            if ((agent.destination - target.transform.position).sqrMagnitude > 0.01f)
                throw new Exception("Class SetDestination did not track player position.");
            target.transform.position = origin + Vector3.right * 0.7f;
            tick();
            yield return null;
            expect(TVHeadEnemyBehavior.BehaviorState.Attacking, "Close player attacks");
            if (animator.GetInteger("attackSide") != 1 || !agent.isStopped) throw new Exception("Right attack/stop failed: side=" + animator.GetInteger("attackSide") + ", stopped=" + agent.isStopped + ", forward=" + enemy.transform.forward + ", position=" + enemy.transform.position + ", target=" + target.transform.position);
            target.transform.position = origin - Vector3.right * 0.7f;
            tick();
            yield return null;
            if (animator.GetInteger("attackSide") != 1) throw new Exception("Attack changed side mid-swing.");
            expire("nextAttackChoiceAt");
            tick();
            yield return null;
            if (animator.GetInteger("attackSide") != -1) throw new Exception("Left attack selection failed.");
            target.transform.position = origin + Vector3.forward * 20f;
            tick();
            yield return null;
            expect(TVHeadEnemyBehavior.BehaviorState.SearchStart, "Player leaves vicinity");
            if (behavior.IsProvoked) throw new Exception("Aggro did not clear.");
            float timeout = (float)typeof(TVHeadEnemyBehavior).GetField("searchEndsAt", Private).GetValue(behavior);
            if (Mathf.Abs(timeout - Time.time - 60f) > 0.1f) throw new Exception("Search duration is not 60 seconds.");
            expire("stateEndsAt");
            tick();
            yield return null;
            expect(TVHeadEnemyBehavior.BehaviorState.Searching, "Search start finishes into loop");
            if (agent.isStopped || Mathf.Abs(agent.speed - 1.2f) > 0.01f) throw new Exception("Search walking movement failed.");
            float deadline = (float)typeof(TVHeadEnemyBehavior).GetField("searchEndsAt", Private).GetValue(behavior);
            agent.isStopped = true;
            yield return null;
            tick();
            yield return null;
            if (animator.GetBool("searchMoving")) throw new Exception("Stationary search is still walking.");
            for (int i = 0; i < 80 && !animator.GetCurrentAnimatorStateInfo(0).IsName("Idle"); i++) yield return null;
            if (!animator.GetCurrentAnimatorStateInfo(0).IsName("Idle")) throw new Exception("Stopped search did not show idle: mode=" + animator.GetInteger("behaviorMode") + ", moving=" + animator.GetBool("searchMoving") + ", state=" + animator.GetCurrentAnimatorStateInfo(0).shortNameHash + ", transitioning=" + animator.IsInTransition(0));
            agent.isStopped = false;
            agent.SetDestination(origin + Vector3.forward * 8f);
            for (int i = 0; i < 25 && !animator.GetBool("searchMoving"); i++) yield return null;
            if (!animator.GetBool("searchMoving")) throw new Exception("Moving search did not resume walking.");
            typeof(TVHeadEnemyBehavior).GetMethod("UpdateSearchAnimation", Private).Invoke(behavior, null);
            float actualWalkSpeed = new Vector2(agent.velocity.x, agent.velocity.z).magnitude;
            float expectedPlayback = Mathf.Clamp(actualWalkSpeed / 0.6f, 0.1f, 8f);
            if (Mathf.Abs(animator.GetFloat("walkPlaybackSpeed") - expectedPlayback) > 0.1f)
                throw new Exception("Search playback is not following navigation speed.");
            float resumedDeadline = (float)typeof(TVHeadEnemyBehavior).GetField("searchEndsAt", Private).GetValue(behavior);
            if (deadline != resumedDeadline) throw new Exception("Search animation pause reset the cooldown.");
            var visual = enemy.transform.Find("Visual");
            var grounding = enemy.GetComponent<TVHeadGrounding>();
            Vector3 visualBase = (Vector3)typeof(TVHeadGrounding).GetField("visualBasePosition", Private).GetValue(grounding);
            typeof(TVHeadGrounding).GetMethod("LateUpdate", Private).Invoke(grounding, null);
            float expectedGroundOffset = floor.GetComponent<Collider>().bounds.max.y - enemy.transform.position.y;
            if (Mathf.Abs((visual.localPosition.y - visualBase.y) - expectedGroundOffset) > 0.025f)
                throw new Exception("Visible-floor grounding did not compensate NavMesh height.");
            target.transform.position = origin + Vector3.forward * 3f;
            tick();
            yield return null;
            expect(TVHeadEnemyBehavior.BehaviorState.Chasing, "Reacquisition interrupts search");
            target.transform.position = origin + Vector3.forward * 20f;
            tick();
            yield return null;
            expire("searchEndsAt");
            tick();
            yield return null;
            expect(TVHeadEnemyBehavior.BehaviorState.Idle, "Search timeout returns to idle");
            if (!agent.isStopped) throw new Exception("Enemy did not stop after search timeout.");
            foreach (int side in new[] { 1, -1 })
            {
                reset();
                target.transform.position = origin + Vector3.right * (3f * side);
                tick();
                yield return null;
                yield return null;
                expect(TVHeadEnemyBehavior.BehaviorState.Turning, "Side aggro telegraph");
                if (animator.GetInteger("turnSide") != side) throw new Exception("Aggro turn side failed.");
                float cutoff = (float)typeof(TVHeadEnemyBehavior).GetMethod("EffectiveTurnCutoff", Private).Invoke(behavior, null);
                if (cutoff > 0.45f) throw new Exception("Aggro turn still waits for the long clip tail.");
                Quaternion beforeTurnTick = enemy.transform.rotation;
                tick();
                if (Quaternion.Angle(beforeTurnTick, enemy.transform.rotation) > 0.001f)
                    throw new Exception("Script rotated the enemy during its authored turn.");
                var turnClip = (AnimationClip)typeof(TVHeadEnemyBehavior).GetField("turnClip", Private).GetValue(behavior);
                if (side < 0) turnClip = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Animations/TVHeadEnemy/TVHead_TurnLeft.anim");
                turnClip.SampleAnimation(enemy, turnClip.length * 0.45f);
                var hips = enemy.transform.Find("Visual/SmartRigArmature/mixamorig:Hips");
                Quaternion visibleRotation = hips.rotation;
                Vector3 visiblePosition = hips.position;
                Vector3 authoredFacing = (Vector3)typeof(TVHeadEnemyBehavior).GetMethod("AnimatedForward", Private).Invoke(behavior, null);
                expire("stateEndsAt");
                tick();
                if (Quaternion.Angle(visibleRotation, hips.rotation) > 0.02f || Vector3.Distance(visiblePosition, hips.position) > 0.005f)
                    throw new Exception("Turn/run heading transfer changed the visible pose.");
                if (Vector3.Dot(enemy.transform.forward, authoredFacing) < 0.999f)
                    throw new Exception("Run did not inherit the authored turn direction.");
                yield return null;
                yield return null;
                expect(TVHeadEnemyBehavior.BehaviorState.Chasing, "Aggro turn completes");
            }
            reset();
            target.transform.position = origin - Vector3.forward * 3f;
            tick();
            if ((int)typeof(TVHeadEnemyBehavior).GetField("turnPassesRemaining", Private).GetValue(behavior) != 2)
                throw new Exception("Rear aggro did not request two turns.");
            var rearTuning = enemy.GetComponent<TVHeadAnimationTuning>();
            Quaternion rearStart = enemy.transform.rotation;
            rearTuning.rearFirstTurnSpeed = 0.75f;
            rearTuning.rearSecondTurnSpeed = 1.8f;
            rearTuning.Apply(1.5f, 2f);
            if (Mathf.Abs(animator.GetFloat("turnRightPlaybackSpeed") - 1.125f) > 0.001f)
                throw new Exception("First rear-turn speed slider did not apply independently.");
            rearTuning.rearFirstTurnPlaySeconds = 0.7f;
            rearTuning.rearSecondTurnPlaySeconds = 1.1f;
            rearTuning.rearSecondTurnStartSeconds = 0.25f;
            var rearClip = (AnimationClip)typeof(TVHeadEnemyBehavior).GetField("turnClip", Private).GetValue(behavior);
            float firstRearCut = (float)typeof(TVHeadEnemyBehavior).GetMethod("EffectiveTurnCutoff", Private).Invoke(behavior, null);
            if (Mathf.Abs(firstRearCut * rearClip.length - 0.7f) > 0.001f) throw new Exception("First rear turn ignored its exact cutoff.");
            expire("stateEndsAt");
            tick();
            expect(TVHeadEnemyBehavior.BehaviorState.Turning, "Rear aggro replays turn before chasing");
            if (Quaternion.Angle(enemy.transform.rotation, rearStart * Quaternion.Euler(0, 90, 0)) > 0.02f)
                throw new Exception("Early first rear turn did not hand off at exactly 90 degrees.");
            if (Mathf.Abs(animator.GetFloat("turnRightPlaybackSpeed") - 2.7f) > 0.001f)
                throw new Exception("Second rear-turn speed slider did not apply independently.");
            float secondRearStart = (float)typeof(TVHeadEnemyBehavior).GetMethod("SecondTurnStartSeconds", Private).Invoke(behavior, null);
            if (Mathf.Abs(secondRearStart - 0.25f) > 0.001f) throw new Exception("Second rear turn ignored its start trim.");
            rearTuning.rearSecondTurnStartSeconds = 4f;
            float clampedStart = (float)typeof(TVHeadEnemyBehavior).GetMethod("SecondTurnStartSeconds", Private).Invoke(behavior, null);
            if (Mathf.Abs(clampedStart - 1.05f) > 0.001f) throw new Exception("Second rear-turn start was not clamped before the end cutoff.");
            rearTuning.rearSecondTurnStartSeconds = 0.25f;
            float secondRearCut = (float)typeof(TVHeadEnemyBehavior).GetMethod("EffectiveTurnCutoff", Private).Invoke(behavior, null);
            if (Mathf.Abs(secondRearCut * rearClip.length - 1.1f) > 0.001f) throw new Exception("Second rear turn ignored its exact cutoff.");
            if ((int)typeof(TVHeadEnemyBehavior).GetField("turnPassesRemaining", Private).GetValue(behavior) != 1)
                throw new Exception("Rear aggro did not finish its first pass.");
            expire("stateEndsAt");
            tick();
            expect(TVHeadEnemyBehavior.BehaviorState.Chasing, "Rear aggro chases after second turn");
            if (Quaternion.Angle(enemy.transform.rotation, rearStart * Quaternion.Euler(0, 180, 0)) > 0.02f)
                throw new Exception("Early second rear turn did not finish at exactly 180 degrees.");
            var tuning = enemy.GetComponent<TVHeadAnimationTuning>();
            if (tuning == null) throw new Exception("Animation tuning component missing.");
            tuning.allAnimationSpeed = 2f;
            tuning.run.speed = 1.5f;
            tuning.allAnimationPlayUntil = 0.5f;
            tuning.turnRight.playUntil = 0.8f;
            tuning.Apply(1.5f, 2f);
            if (Mathf.Abs(animator.speed - 2f) > 0.001f || Mathf.Abs(animator.GetFloat("runPlaybackSpeed") - 1.5f) > 0.001f)
                throw new Exception("Global/per-clip speed sliders did not apply.");
            if (Mathf.Abs(tuning.Cutoff("TurnRight") - 0.4f) > 0.001f)
                throw new Exception("Global/per-clip cutoff sliders did not compose.");
            reset();
            target.transform.position = origin + Vector3.right * 3f;
            tick();
            float adjustedTurnCutoff = (float)typeof(TVHeadEnemyBehavior).GetMethod("EffectiveTurnCutoff", Private).Invoke(behavior, null);
            if (Mathf.Abs(adjustedTurnCutoff - 0.18f) > 0.001f) throw new Exception("Turn timing ignored early cutoff sliders.");
            tuning.allAnimationSpeed = 1f;
            tuning.run.speed = 1f;
            tuning.allAnimationPlayUntil = 1f;
            tuning.turnRight.playUntil = 1f;
            reset();
            target.transform.position = origin + Vector3.forward * 20f;
            tick();
            if (behavior.IsProvoked) throw new Exception("Enemy detected player outside the class chase range.");
            target.transform.position = origin + Vector3.forward * 3f;
            tick();
            if (!behavior.IsProvoked) throw new Exception("Professor proximity detection did not reacquire the player.");
            foreach (var renderer in enemy.GetComponentsInChildren<Renderer>(true))
                foreach (var material in renderer.sharedMaterials)
                    if (AssetDatabase.GetAssetPath(material) != "Assets/Models/textures/TVHeadTextures/Materials/tvheadrobot_standardSurface1_BaseMap 1.mat")
                        throw new Exception("TVHead is not using the requested material.");
            Debug.Log("TVHEAD_BEHAVIOR_VALIDATION_PASS: second rear turn start trim and valid start/end bounds, independent first/second rear turn speeds and cutoffs, exact 90/180-degree early-cut handoffs, global/per-clip speed and cutoff sliders, automatic professor proximity detection without a hotkey override; requested TVHead material; class NavMesh chase, directional attacks, authored turn direction transferred without visible pose jump, rear double turn, movement-matched walking, stopped-search idle/resume with unchanged cooldown, visible-floor grounding, timeout and reacquisition. Isolated runtime test NavMesh; user scene edits unchanged.");
        }
        finally
        {
            if (enemy != null) UnityEngine.Object.DestroyImmediate(enemy);
            if (navInstance.valid) navInstance.Remove();
            if (navData != null) UnityEngine.Object.DestroyImmediate(navData);
            SceneManager.UnloadSceneAsync(scene);
        }
    }
}
