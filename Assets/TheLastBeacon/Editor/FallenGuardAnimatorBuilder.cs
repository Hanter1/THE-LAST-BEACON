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
    /// Builds the Fallen Guard controller from the knight clips that already
    /// target HumanArmature. It does not touch BeaconEnemyAnimator.
    /// </summary>
    public static class FallenGuardAnimatorBuilder
    {
        const string KnightPath = "Assets/TheLastBeacon/Art/Enemies/FallenGuard/KnightCharacter.fbx";
        const string ControllerPath = "Assets/TheLastBeacon/Art/Enemies/Resources/FallenGuardAnimator.controller";

        public static string Build()
        {
            Dictionary<string, AnimationClip> clips = Load();
            AnimationClip idle = Require(clips, "Idle_swordRight");
            AnimationClip walk = Require(clips, "Walking");
            AnimationClip run = Require(clips, "Run_swordRight");
            AnimationClip attack = Require(clips, "Run_swordAttack");
            AnimationClip death = Require(clips, "Death");
            AnimationConfiguration configuration = AnimationConfiguration.CreateEnemy();
            CombatTuning tuning = CombatTuning.CreateEnemy();

            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath) != null)
            {
                AssetDatabase.DeleteAsset(ControllerPath);
            }

            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            AddParameters(controller);
            AnimatorStateMachine machine = controller.layers[0].stateMachine;
            AnimatorState locomotion = AddLocomotion(controller, machine, configuration, idle, walk, run);
            machine.defaultState = locomotion;

            AnimatorState light = AddAttack(machine, attack, "LightAttack", tuning.LightAttack);
            AnimatorState heavy = AddAttack(machine, attack, "HeavyAttack", tuning.HeavyAttack);
            AnimatorState dead = machine.AddState("Death");
            dead.motion = death;
            dead.writeDefaultValues = false;

            AnimatorStateTransition toDeath = machine.AddAnyStateTransition(dead);
            toDeath.duration = 0.05f;
            toDeath.hasExitTime = false;
            toDeath.canTransitionToSelf = false;
            toDeath.AddCondition(AnimatorConditionMode.If, 0f, CombatAnimationParameters.IsDead);

            AnimatorStateTransition revive = dead.AddTransition(locomotion);
            revive.duration = 0.05f;
            revive.hasExitTime = false;
            revive.AddCondition(AnimatorConditionMode.IfNot, 0f, CombatAnimationParameters.IsDead);

            EnterWhen(locomotion, light, CombatAnimationParameters.AttackType, CombatAnimationParameters.AttackLight);
            EnterWhen(locomotion, heavy, CombatAnimationParameters.AttackType, CombatAnimationParameters.AttackHeavy);
            LeaveWhenCleared(light, locomotion);
            LeaveWhenCleared(heavy, locomotion);

            AssetDatabase.SaveAssets();
            return "idle " + idle.length.ToString("F2")
                + " walk " + walk.length.ToString("F2")
                + " run " + run.length.ToString("F2")
                + " attack " + attack.length.ToString("F2")
                + " death " + death.length.ToString("F2")
                + " hit missing stun missing";
        }

        static AnimatorState AddLocomotion(
            AnimatorController controller,
            AnimatorStateMachine machine,
            AnimationConfiguration configuration,
            AnimationClip idle,
            AnimationClip walk,
            AnimationClip run)
        {
            var tree = new BlendTree
            {
                name = "Locomotion",
                blendType = BlendTreeType.Simple1D,
                blendParameter = CombatAnimationParameters.Speed,
                useAutomaticThresholds = false
            };
            AssetDatabase.AddObjectToAsset(tree, controller);
            tree.AddChild(idle, 0f);
            tree.AddChild(walk, configuration.WalkSpeed);
            tree.AddChild(run, configuration.RunSpeed);
            AnimatorState state = machine.AddState("Locomotion");
            state.motion = tree;
            return state;
        }

        static AnimatorState AddAttack(
            AnimatorStateMachine machine,
            AnimationClip clip,
            string stateName,
            ActionProfile profile)
        {
            AnimatorState state = machine.AddState(stateName);
            state.motion = clip;
            float action = profile.Startup + profile.Active + profile.Recovery;
            if (action > 0.05f && clip.length > 0.05f)
            {
                state.speed = clip.length / action;
            }

            AttackWindowStateBehaviour window = state.AddStateMachineBehaviour<AttackWindowStateBehaviour>();
            window.OpenNormalized = profile.Startup / action;
            window.CloseNormalized = (profile.Startup + profile.Active) / action;
            return state;
        }

        static void EnterWhen(AnimatorState from, AnimatorState to, string parameter, int value)
        {
            AnimatorStateTransition transition = from.AddTransition(to);
            transition.duration = 0.05f;
            transition.hasExitTime = false;
            transition.AddCondition(AnimatorConditionMode.Equals, value, parameter);
        }

        static void LeaveWhenCleared(AnimatorState from, AnimatorState to)
        {
            AnimatorStateTransition transition = from.AddTransition(to);
            transition.duration = 0.08f;
            transition.hasExitTime = false;
            transition.AddCondition(AnimatorConditionMode.Equals, 0f, CombatAnimationParameters.AttackType);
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
        }

        static Dictionary<string, AnimationClip> Load()
        {
            var clips = new Dictionary<string, AnimationClip>();
            Object[] assets = AssetDatabase.LoadAllAssetsAtPath(KnightPath);
            for (int i = 0; i < assets.Length; i++)
            {
                var clip = assets[i] as AnimationClip;
                if (clip == null || clip.name.StartsWith("__preview"))
                {
                    continue;
                }

                int bar = clip.name.LastIndexOf('|');
                string name = bar >= 0 ? clip.name.Substring(bar + 1) : clip.name;
                clips[name] = clip;
            }

            return clips;
        }

        static AnimationClip Require(Dictionary<string, AnimationClip> clips, string name)
        {
            AnimationClip clip;
            if (!clips.TryGetValue(name, out clip))
            {
                throw new System.InvalidOperationException("Knight clip is missing: " + name);
            }

            return clip;
        }
    }
}
