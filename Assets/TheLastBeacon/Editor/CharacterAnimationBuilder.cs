using System.Collections.Generic;
using TheLastBeacon.Domain.Animation;
using TheLastBeacon.Domain.Combat;
using TheLastBeacon.Presentation.Animation;
using TheLastBeacon.Presentation.Combat;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace TheLastBeacon.EditorTools
{
    /// <summary>
    /// Imports the Quaternius rig as Generic and builds the two animator controllers
    /// from the clips named in <see cref="AnimationConfiguration"/>. Slots with no clip are left empty.
    /// </summary>
    [InitializeOnLoad]
    public sealed class CharacterAnimationBuilder : AssetPostprocessor
    {
        static CharacterAnimationBuilder()
        {
            EditorApplication.delayCall += () =>
            {
                bool reimported = EnsureBakedAxis();
                reimported |= EnsureLocomotionLoops();
                BuildNow(reimported);
            };
        }

        const string ArtRoot = "Assets/TheLastBeacon/Art/Quaternius/Resources/";

        const string LocomotionFbx = ArtRoot + "UAL1_Standard.fbx";

        const string CombatFbx = ArtRoot + "UAL2_Standard.fbx";

        const string EnemyFbx = ArtRoot + "Mannequin_F.fbx";

        const string PlayerControllerPath = ArtRoot + "BeaconPlayerAnimator.controller";

        const string EnemyControllerPath = ArtRoot + "BeaconEnemyAnimator.controller";

        const string PlayerMotionRoot = "Assets/TheLastBeacon/Art/Quaternius/PlayerMotion/";

        static bool _building;

        void OnPreprocessModel()
        {
            if (!IsQuaternius(assetPath))
            {
                return;
            }

            var importer = (ModelImporter)assetImporter;
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.importAnimation = true;
            importer.optimizeGameObjects = false;
            importer.bakeAxisConversion = true;
            try
            {
                ApplyClipSettings(importer);
            }
            catch (System.Exception)
            {
                // The file still imports. Loop flags are set again when the controller is built.
            }
        }

        static void OnPostprocessAllAssets(
            string[] importedAssets,
            string[] deletedAssets,
            string[] movedAssets,
            string[] movedFromAssetPaths)
        {
            bool relevant = false;
            for (int i = 0; i < importedAssets.Length; i++)
            {
                if (IsQuaternius(importedAssets[i]) && importedAssets[i].EndsWith(".fbx"))
                {
                    relevant = true;
                    break;
                }
            }

            if (!relevant || _building)
            {
                return;
            }

            EditorApplication.delayCall += () => BuildNow(false);
        }

        [MenuItem("The Last Beacon/Build Character Animators")]
        public static void RebuildFromMenu()
        {
            BuildNow(true);
        }

        static bool EnsureBakedAxis()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                return false;
            }

            bool changed = false;
            changed |= ReimportIfNeeded(LocomotionFbx);
            changed |= ReimportIfNeeded(CombatFbx);
            changed |= ReimportIfNeeded(EnemyFbx);
            if (changed)
            {
                Debug.Log("The Last Beacon: reimporting the character models as Generic so the mesh stays intact.");
            }

            return changed;
        }

        static bool ReimportIfNeeded(string path)
        {
            var importer = AssetImporter.GetAtPath(path) as ModelImporter;
            if (importer == null)
            {
                return false;
            }

            if (importer.bakeAxisConversion
                && importer.animationType == ModelImporterAnimationType.Generic
                && !importer.optimizeGameObjects)
            {
                return false;
            }

            importer.bakeAxisConversion = true;
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.optimizeGameObjects = false;
            importer.SaveAndReimport();
            return true;
        }

        /// <summary>
        /// Walk, idle, sprint, and the fall loop were imported once-through.
        /// The clip name in the file is "Armature|Walk_Loop", so an exact match
        /// on "Walk_Loop" never turned looping on. The step played, then the legs
        /// held the last frame while the body kept moving.
        /// </summary>
        static bool EnsureLocomotionLoops()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || !LocomotionClipNeedsLoop())
            {
                return false;
            }

            var importer = AssetImporter.GetAtPath(LocomotionFbx) as ModelImporter;
            if (importer == null)
            {
                return false;
            }

            // OnPreprocessModel often sees no takes yet, so the loop flags have to be
            // written onto the importer here, where defaultClipAnimations is filled in.
            ApplyClipSettings(importer);
            importer.SaveAndReimport();
            return true;
        }

        static bool LocomotionClipNeedsLoop()
        {
            Dictionary<string, AnimationClip> clips = LoadClips();
            AnimationClip walk;
            if (!clips.TryGetValue("Walk_Loop", out walk))
            {
                return false;
            }

            return !AnimationUtility.GetAnimationClipSettings(walk).loopTime;
        }

        public static void BuildNow(bool force)
        {
            if (_building)
            {
                return;
            }

            _building = true;
            try
            {
                var clips = LoadClips();
                var player = AnimationConfiguration.CreatePlayer();
                var enemy = AnimationConfiguration.CreateEnemy();
                if (!HasAll(player, clips) || !HasAll(enemy, clips))
                {
                    Debug.LogWarning(
                        "The Last Beacon animation: not every connected clip is imported yet. "
                        + Missing(player, clips)
                        + Missing(enemy, clips));
                    return;
                }

                BuildController(PlayerControllerPath, player, CombatTuning.CreateDefault(), clips, force);
                ApplyPlayerMotion();
                BuildController(EnemyControllerPath, enemy, CombatTuning.CreateEnemy(), clips, force);
                AssetDatabase.SaveAssets();
            }
            finally
            {
                _building = false;
            }
        }

        static void ApplyPlayerMotion()
        {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(PlayerControllerPath);
            if (controller == null)
            {
                return;
            }

            foreach (ChildAnimatorState child in controller.layers[0].stateMachine.states)
            {
                string clipName;
                switch (child.state.name)
                {
                    case "DodgeForward":
                        clipName = "ShoulderRoll";
                        break;
                    case "Landing":
                        clipName = "SoftLanding";
                        break;
                    default:
                        continue;
                }

                // The shoulder roll is authored to the same length as Roll, so the
                // existing action-derived playback rate continues to apply.
                var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(PlayerMotionRoot + clipName + ".anim");
                if (clip != null && child.state.motion != clip)
                {
                    child.state.motion = clip;
                    EditorUtility.SetDirty(child.state);
                    EditorUtility.SetDirty(controller);
                }
            }
        }

        static void BuildController(
            string path,
            AnimationConfiguration configuration,
            CombatTuning tuning,
            Dictionary<string, AnimationClip> clips,
            bool force)
        {
            if (!force && !ControllerIsStale(path))
            {
                return;
            }

            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(path) != null)
            {
                AssetDatabase.DeleteAsset(path);
            }

            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(path);
            AddParameters(controller);
            AnimatorStateMachine machine = controller.layers[0].stateMachine;
            AnimatorState locomotion = AddLocomotion(controller, machine, configuration, clips);
            machine.defaultState = locomotion;

            var states = new Dictionary<AnimationClipRole, AnimatorState>();
            AddClipState(states, machine, configuration, clips, AnimationClipRole.Jump, "Jump");
            AddClipState(states, machine, configuration, clips, AnimationClipRole.Fall, "Fall");
            AddClipState(states, machine, configuration, clips, AnimationClipRole.Landing, "Landing");
            AddAttackState(states, machine, configuration, clips, tuning, AnimationClipRole.LightAttack, "LightAttack");
            AddAttackState(states, machine, configuration, clips, tuning, AnimationClipRole.HeavyAttack, "HeavyAttack");
            AddClipState(states, machine, configuration, clips, AnimationClipRole.BlockLoop, "Block");
            AddDodgeState(states, machine, configuration, clips, tuning, AnimationClipRole.DodgeForward, "DodgeForward");
            AddClipState(states, machine, configuration, clips, AnimationClipRole.HitReaction, "HitReaction");
            AddClipState(states, machine, configuration, clips, AnimationClipRole.Death, "Death");
            AnimatorState stunned = machine.AddState("Stunned");
            stunned.writeDefaultValues = false;
            AnimationClip stunClip = RequireClip(configuration, clips, AnimationClipRole.Stunned);
            if (stunClip != null)
            {
                stunned.motion = stunClip;
            }
            else
            {
                AnimationClip flinch = RequireClip(configuration, clips, AnimationClipRole.HitReaction);
                if (flinch != null)
                {
                    stunned.motion = flinch;
                }
            }

            ResetTriggerOnEnter clearHit = stunned.AddStateMachineBehaviour<ResetTriggerOnEnter>();
            clearHit.TriggerName = CombatAnimationParameters.HitReaction;
            states[AnimationClipRole.Stunned] = stunned;

            if (states.ContainsKey(AnimationClipRole.Death))
            {
                Any(machine, states[AnimationClipRole.Death], 0.05f)
                    .AddCondition(AnimatorConditionMode.If, 0f, CombatAnimationParameters.IsDead);
                LeaveWhenBoolClears(
                    states,
                    AnimationClipRole.Death,
                    locomotion,
                    CombatAnimationParameters.IsDead);
            }

            if (states.ContainsKey(AnimationClipRole.HitReaction))
            {
                AnimatorStateTransition hit = Any(machine, states[AnimationClipRole.HitReaction], 0.05f);
                hit.AddCondition(AnimatorConditionMode.If, 0f, CombatAnimationParameters.HitReaction);
                hit.AddCondition(AnimatorConditionMode.IfNot, 0f, CombatAnimationParameters.IsDead);
                hit.AddCondition(AnimatorConditionMode.IfNot, 0f, CombatAnimationParameters.IsStunned);
                AnimatorStateTransition hitDone = When(states[AnimationClipRole.HitReaction], locomotion, 0.08f);
                hitDone.hasExitTime = true;
                hitDone.exitTime = 0.9f;
            }

            AnimatorStateTransition stun = Any(machine, stunned, 0.05f);
            stun.AddCondition(AnimatorConditionMode.If, 0f, CombatAnimationParameters.IsStunned);
            stun.AddCondition(AnimatorConditionMode.IfNot, 0f, CombatAnimationParameters.IsDead);

            WhenBool(locomotion, states, AnimationClipRole.DodgeForward, CombatAnimationParameters.IsDodging, true);
            WhenInt(locomotion, states, AnimationClipRole.LightAttack, CombatAnimationParameters.AttackType, 1);
            WhenInt(locomotion, states, AnimationClipRole.HeavyAttack, CombatAnimationParameters.AttackType, 2);
            WhenBool(locomotion, states, AnimationClipRole.BlockLoop, CombatAnimationParameters.IsBlocking, true);
            WhenInt(locomotion, states, AnimationClipRole.Jump, CombatAnimationParameters.Locomotion, (int)LocomotionMode.Jump);
            WhenInt(locomotion, states, AnimationClipRole.Fall, CombatAnimationParameters.Locomotion, (int)LocomotionMode.Fall);
            if (states.ContainsKey(AnimationClipRole.Landing))
            {
                AnimatorStateTransition land = When(locomotion, states[AnimationClipRole.Landing], 0.08f);
                land.AddCondition(AnimatorConditionMode.If, 0f, CombatAnimationParameters.JustLanded);
            }

            LeaveWhenIntClears(states, AnimationClipRole.LightAttack, locomotion, CombatAnimationParameters.AttackType);
            LeaveWhenIntClears(states, AnimationClipRole.HeavyAttack, locomotion, CombatAnimationParameters.AttackType);
            LeaveWhenBoolClears(states, AnimationClipRole.DodgeForward, locomotion, CombatAnimationParameters.IsDodging);
            LeaveWhenBoolClears(states, AnimationClipRole.BlockLoop, locomotion, CombatAnimationParameters.IsBlocking);
            LandFromAir(states, AnimationClipRole.Jump);
            LandFromAir(states, AnimationClipRole.Fall);
            LeaveWhenGrounded(states, AnimationClipRole.Jump, locomotion);
            LeaveWhenGrounded(states, AnimationClipRole.Fall, locomotion);
            if (states.ContainsKey(AnimationClipRole.Jump) && states.ContainsKey(AnimationClipRole.Fall))
            {
                AnimatorStateTransition falling = When(states[AnimationClipRole.Jump], states[AnimationClipRole.Fall], 0.15f);
                falling.AddCondition(
                    AnimatorConditionMode.Equals,
                    (int)LocomotionMode.Fall,
                    CombatAnimationParameters.Locomotion);
            }
            if (states.ContainsKey(AnimationClipRole.Landing))
            {
                AnimatorStateTransition done = When(states[AnimationClipRole.Landing], locomotion, 0.1f);
                done.hasExitTime = true;
                done.exitTime = 0.9f;
                AnimatorStateTransition moving = When(states[AnimationClipRole.Landing], locomotion, 0.08f);
                moving.AddCondition(
                    AnimatorConditionMode.Greater,
                    configuration.LandingMoveSpeed,
                    CombatAnimationParameters.Speed);
            }

            AnimatorStateTransition stunDone = When(stunned, locomotion, 0.08f);
            stunDone.AddCondition(AnimatorConditionMode.IfNot, 0f, CombatAnimationParameters.IsStunned);

            Debug.Log("The Last Beacon animation: built " + path + ".");
        }

        static AnimatorState AddLocomotion(
            AnimatorController controller,
            AnimatorStateMachine machine,
            AnimationConfiguration configuration,
            Dictionary<string, AnimationClip> clips)
        {
            var tree = new BlendTree
            {
                name = "Locomotion",
                blendType = BlendTreeType.Simple1D,
                blendParameter = CombatAnimationParameters.Speed,
                useAutomaticThresholds = false
            };
            AssetDatabase.AddObjectToAsset(tree, controller);
            AddChild(tree, clips, configuration, AnimationClipRole.Idle, 0f);
            AddChild(tree, clips, configuration, AnimationClipRole.Walk, configuration.WalkSpeed);
            AddChild(tree, clips, configuration, AnimationClipRole.Run, configuration.RunSpeed);
            AnimatorState state = machine.AddState("Locomotion");
            state.motion = tree;
            return state;
        }

        static void AddChild(
            BlendTree tree,
            Dictionary<string, AnimationClip> clips,
            AnimationConfiguration configuration,
            AnimationClipRole role,
            float threshold)
        {
            AnimationClip clip = RequireClip(configuration, clips, role);
            if (clip == null)
            {
                return;
            }

            SetLoop(clip, configuration.Find(role).Loop);
            tree.AddChild(clip, threshold);
        }

        static void AddClipState(
            Dictionary<AnimationClipRole, AnimatorState> states,
            AnimatorStateMachine machine,
            AnimationConfiguration configuration,
            Dictionary<string, AnimationClip> clips,
            AnimationClipRole role,
            string stateName)
        {
            AnimationClip clip = RequireClip(configuration, clips, role);
            if (clip == null)
            {
                return;
            }

            SetLoop(clip, configuration.Find(role).Loop);
            AnimatorState state = machine.AddState(stateName);
            state.motion = clip;
            states[role] = state;
        }

        static void AddAttackState(
            Dictionary<AnimationClipRole, AnimatorState> states,
            AnimatorStateMachine machine,
            AnimationConfiguration configuration,
            Dictionary<string, AnimationClip> clips,
            CombatTuning tuning,
            AnimationClipRole role,
            string stateName)
        {
            AnimationClip clip = RequireClip(configuration, clips, role);
            if (clip == null)
            {
                return;
            }

            SetLoop(clip, false);
            AnimatorState state = machine.AddState(stateName);
            state.motion = clip;
            AnimationClipBinding configured = configuration.Find(role);
            var measured = new AnimationClipBinding(role, configured.ClipName, clip.length, false, configured.SourceFile);
            ActionProfile profile = role == AnimationClipRole.HeavyAttack ? tuning.HeavyAttack : tuning.LightAttack;
            AttackTimingReport report = AttackTimingCheck.Compare(profile, measured);
            float action = profile.Startup + profile.Active + profile.Recovery;
            if (action > 0.05f && clip.length > 0.05f)
            {
                state.speed = clip.length / action;
            }

            AttackWindowStateBehaviour behaviour = state.AddStateMachineBehaviour<AttackWindowStateBehaviour>();
            float open = action > 0.05f ? profile.Startup / action : report.OpenNormalized;
            float close = action > 0.05f ? (profile.Startup + profile.Active) / action : report.CloseNormalized;
            behaviour.OpenNormalized = open;
            behaviour.CloseNormalized = close < open ? open : close;
            Debug.Log(
                "The Last Beacon animation: "
                + report.Note
                + " Playback is fit to the action, so the hit is the active slice of that swing.");
            states[role] = state;
        }

        static void AddDodgeState(
            Dictionary<AnimationClipRole, AnimatorState> states,
            AnimatorStateMachine machine,
            AnimationConfiguration configuration,
            Dictionary<string, AnimationClip> clips,
            CombatTuning tuning,
            AnimationClipRole role,
            string stateName)
        {
            AnimationClip clip = RequireClip(configuration, clips, role);
            if (clip == null)
            {
                return;
            }

            SetLoop(clip, false);
            AnimatorState state = machine.AddState(stateName);
            state.motion = clip;
            float action = tuning.Dodge.Startup + tuning.Dodge.Active + tuning.Dodge.Recovery;
            if (action > 0.05f && clip.length > 0.05f)
            {
                state.speed = clip.length / action;
            }

            Debug.Log(
                "The Last Beacon animation: "
                + stateName
                + " clip is "
                + clip.length.ToString("0.00")
                + "s and the dodge action is "
                + action.ToString("0.00")
                + "s. Playback speed is "
                + state.speed.ToString("0.00")
                + ". Dodge startup, active time, and recovery are unchanged.");
            states[role] = state;
        }

        static AnimationClip RequireClip(
            AnimationConfiguration configuration,
            Dictionary<string, AnimationClip> clips,
            AnimationClipRole role)
        {
            AnimationClipBinding binding = configuration.Find(role);
            if (!binding.IsAssigned)
            {
                return null;
            }

            AnimationClip clip;
            if (clips.TryGetValue(binding.ClipName, out clip))
            {
                return clip;
            }

            Debug.LogWarning("The Last Beacon animation: missing clip " + binding.ClipName + " for " + role + ".");
            return null;
        }

        static void SetLoop(AnimationClip clip, bool loop)
        {
            AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
            if (settings.loopTime == loop)
            {
                return;
            }

            settings.loopTime = loop;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
        }

        static void AddParameters(AnimatorController controller)
        {
            controller.AddParameter(CombatAnimationParameters.Speed, AnimatorControllerParameterType.Float);
            controller.AddParameter(CombatAnimationParameters.VerticalSpeed, AnimatorControllerParameterType.Float);
            controller.AddParameter(CombatAnimationParameters.IsGrounded, AnimatorControllerParameterType.Bool);
            controller.AddParameter(CombatAnimationParameters.IsBlocking, AnimatorControllerParameterType.Bool);
            controller.AddParameter(CombatAnimationParameters.IsDodging, AnimatorControllerParameterType.Bool);
            controller.AddParameter(CombatAnimationParameters.IsLockedOn, AnimatorControllerParameterType.Bool);
            controller.AddParameter(CombatAnimationParameters.IsDead, AnimatorControllerParameterType.Bool);
            controller.AddParameter(CombatAnimationParameters.IsStunned, AnimatorControllerParameterType.Bool);
            controller.AddParameter(CombatAnimationParameters.AttackType, AnimatorControllerParameterType.Int);
            controller.AddParameter(CombatAnimationParameters.DodgeDirection, AnimatorControllerParameterType.Int);
            controller.AddParameter(CombatAnimationParameters.Locomotion, AnimatorControllerParameterType.Int);
            controller.AddParameter(CombatAnimationParameters.BlockPhase, AnimatorControllerParameterType.Int);
            controller.AddParameter(CombatAnimationParameters.HitReaction, AnimatorControllerParameterType.Trigger);
            controller.AddParameter(CombatAnimationParameters.JustLanded, AnimatorControllerParameterType.Trigger);
            controller.AddParameter("RollFinish", AnimatorControllerParameterType.Float);
        }

        static bool ControllerIsStale(string path)
        {
            AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            if (controller == null)
            {
                return true;
            }

            AnimatorControllerParameter[] parameters = controller.parameters;
            for (int i = 0; i < parameters.Length; i++)
            {
                if (parameters[i].name == "RollFinish")
                {
                    return false;
                }
            }

            return true;
        }

        static void WhenBool(
            AnimatorState from,
            Dictionary<AnimationClipRole, AnimatorState> states,
            AnimationClipRole role,
            string parameter,
            bool value)
        {
            if (!states.ContainsKey(role))
            {
                return;
            }

            AnimatorStateTransition transition = When(from, states[role], 0.06f);
            transition.AddCondition(value ? AnimatorConditionMode.If : AnimatorConditionMode.IfNot, 0f, parameter);
        }

        static void WhenInt(
            AnimatorState from,
            Dictionary<AnimationClipRole, AnimatorState> states,
            AnimationClipRole role,
            string parameter,
            int value)
        {
            if (!states.ContainsKey(role))
            {
                return;
            }

            AnimatorStateTransition transition = When(from, states[role], 0.05f);
            transition.AddCondition(AnimatorConditionMode.Equals, value, parameter);
        }

        static void LeaveWhenIntClears(
            Dictionary<AnimationClipRole, AnimatorState> states,
            AnimationClipRole role,
            AnimatorState locomotion,
            string parameter)
        {
            if (!states.ContainsKey(role))
            {
                return;
            }

            AnimatorStateTransition transition = When(states[role], locomotion, 0.08f);
            transition.AddCondition(AnimatorConditionMode.Equals, 0f, parameter);
        }

        static void LeaveWhenBoolClears(
            Dictionary<AnimationClipRole, AnimatorState> states,
            AnimationClipRole role,
            AnimatorState locomotion,
            string parameter)
        {
            if (!states.ContainsKey(role))
            {
                return;
            }

            AnimatorStateTransition transition = When(states[role], locomotion, 0.06f);
            transition.AddCondition(AnimatorConditionMode.IfNot, 0f, parameter);
        }

        static void LeaveWhenClipEnds(
            Dictionary<AnimationClipRole, AnimatorState> states,
            AnimationClipRole role,
            AnimatorState locomotion)
        {
            if (!states.ContainsKey(role))
            {
                return;
            }

            AnimatorStateTransition transition = When(states[role], locomotion, 0.15f);
            transition.hasExitTime = true;
            transition.exitTime = 0.96f;
        }

        static void LandFromAir(Dictionary<AnimationClipRole, AnimatorState> states, AnimationClipRole role)
        {
            if (!states.ContainsKey(role) || !states.ContainsKey(AnimationClipRole.Landing))
            {
                return;
            }

            AnimatorStateTransition transition = When(states[role], states[AnimationClipRole.Landing], 0.05f);
            transition.AddCondition(AnimatorConditionMode.If, 0f, CombatAnimationParameters.JustLanded);
        }

        static void LeaveWhenGrounded(
            Dictionary<AnimationClipRole, AnimatorState> states,
            AnimationClipRole role,
            AnimatorState locomotion)
        {
            if (!states.ContainsKey(role))
            {
                return;
            }

            AnimatorStateTransition transition = When(states[role], locomotion, 0.08f);
            transition.AddCondition(AnimatorConditionMode.If, 0f, CombatAnimationParameters.IsGrounded);
        }

        static AnimatorStateTransition When(AnimatorState from, AnimatorState to, float duration)
        {
            AnimatorStateTransition transition = from.AddTransition(to);
            transition.hasExitTime = false;
            transition.hasFixedDuration = true;
            transition.duration = duration;
            transition.exitTime = 0f;
            return transition;
        }

        static AnimatorStateTransition Any(AnimatorStateMachine machine, AnimatorState to, float duration)
        {
            AnimatorStateTransition transition = machine.AddAnyStateTransition(to);
            transition.hasExitTime = false;
            transition.hasFixedDuration = true;
            transition.duration = duration;
            transition.canTransitionToSelf = false;
            return transition;
        }

        static bool HasAll(AnimationConfiguration configuration, Dictionary<string, AnimationClip> clips)
        {
            for (int i = 0; i < configuration.Clips.Count; i++)
            {
                AnimationClipBinding binding = configuration.Clips[i];
                if (binding.IsAssigned && !clips.ContainsKey(binding.ClipName))
                {
                    return false;
                }
            }

            return true;
        }

        static string Missing(AnimationConfiguration configuration, Dictionary<string, AnimationClip> clips)
        {
            string text = "";
            for (int i = 0; i < configuration.Clips.Count; i++)
            {
                AnimationClipBinding binding = configuration.Clips[i];
                if (binding.IsAssigned && !clips.ContainsKey(binding.ClipName))
                {
                    text += binding.ClipName + " ";
                }
            }

            return text;
        }

        static Dictionary<string, AnimationClip> LoadClips()
        {
            var clips = new Dictionary<string, AnimationClip>();
            AddClips(clips, LocomotionFbx);
            AddClips(clips, CombatFbx);
            return clips;
        }

        static void AddClips(Dictionary<string, AnimationClip> clips, string path)
        {
            Object[] assets = AssetDatabase.LoadAllAssetsAtPath(path);
            for (int i = 0; i < assets.Length; i++)
            {
                var clip = assets[i] as AnimationClip;
                if (clip == null || clip.name.StartsWith("__preview"))
                {
                    continue;
                }

                clips[clip.name] = clip;
                int bar = clip.name.LastIndexOf('|');
                if (bar >= 0 && bar < clip.name.Length - 1)
                {
                    clips[clip.name.Substring(bar + 1)] = clip;
                }
            }
        }

        static void ApplyClipSettings(ModelImporter importer)
        {
            ModelImporterClipAnimation[] clips = importer.defaultClipAnimations;
            if (clips == null || clips.Length == 0)
            {
                return;
            }

            for (int i = 0; i < clips.Length; i++)
            {
                clips[i].loopTime = ClipShouldLoop(clips[i].name);
                clips[i].lockRootRotation = true;
                clips[i].lockRootHeightY = true;
                clips[i].keepOriginalOrientation = true;
                clips[i].keepOriginalPositionY = true;
                clips[i].keepOriginalPositionXZ = true;
            }

            importer.clipAnimations = clips;
        }

        static bool ClipShouldLoop(string clipName)
        {
            return BindingLoops(AnimationConfiguration.CreatePlayer(), clipName)
                || BindingLoops(AnimationConfiguration.CreateEnemy(), clipName);
        }

        static bool BindingLoops(AnimationConfiguration configuration, string clipName)
        {
            string name = clipName;
            int bar = name.LastIndexOf('|');
            if (bar >= 0 && bar < name.Length - 1)
            {
                name = name.Substring(bar + 1);
            }

            for (int i = 0; i < configuration.Clips.Count; i++)
            {
                AnimationClipBinding binding = configuration.Clips[i];
                if (binding.IsAssigned && binding.Loop && binding.ClipName == name)
                {
                    return true;
                }
            }

            return false;
        }

        static bool IsQuaternius(string path)
        {
            if (string.IsNullOrEmpty(path))
            {
                return false;
            }

            return path.Replace('\\', '/').Contains("/Art/Quaternius/");
        }
    }
}
