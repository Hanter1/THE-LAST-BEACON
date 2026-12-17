using System;
using System.Collections.Generic;

namespace TheLastBeacon.Domain.Animation
{
    /// <summary>
    /// Which clip fills each slot, plus the speed thresholds the bridge uses.
    /// Lengths are the glTF durations of the non-root-motion Quaternius packs
    /// dated 2026-06-16. The Editor builder prefers the imported clip length when it differs.
    /// </summary>
    public sealed class AnimationConfiguration
    {
        readonly AnimationClipBinding[] _clips;
        readonly WeaponGrip[] _weapons;
        readonly string[] _handBoneNames;

        public AnimationConfiguration(
            string modelResource,
            string controllerResource,
            float idleMaxSpeed,
            float walkSpeed,
            float runSpeed,
            float jumpVerticalSpeed,
            float landingHoldSeconds,
            float landingMoveSpeed,
            float blockStartSeconds,
            float blockEndSeconds,
            AnimationClipBinding[] clips,
            WeaponGrip[] weapons,
            string[] handBoneNames)
        {
            if (string.IsNullOrEmpty(modelResource))
            {
                throw new ArgumentException("Model resource is required.", nameof(modelResource));
            }

            if (string.IsNullOrEmpty(controllerResource))
            {
                throw new ArgumentException("Controller resource is required.", nameof(controllerResource));
            }

            if (clips == null)
            {
                throw new ArgumentNullException(nameof(clips));
            }

            if (weapons == null)
            {
                throw new ArgumentNullException(nameof(weapons));
            }

            if (handBoneNames == null || handBoneNames.Length == 0)
            {
                throw new ArgumentException("At least one hand bone name is required.", nameof(handBoneNames));
            }

            RequireRange(idleMaxSpeed, 0f, walkSpeed, nameof(idleMaxSpeed));
            if (walkSpeed >= runSpeed)
            {
                throw new ArgumentOutOfRangeException(nameof(walkSpeed), walkSpeed, "Walk speed must be below run speed.");
            }

            RequireNonNegative(jumpVerticalSpeed, nameof(jumpVerticalSpeed));
            RequireNonNegative(landingHoldSeconds, nameof(landingHoldSeconds));
            RequireNonNegative(landingMoveSpeed, nameof(landingMoveSpeed));
            RequireNonNegative(blockStartSeconds, nameof(blockStartSeconds));
            RequireNonNegative(blockEndSeconds, nameof(blockEndSeconds));

            var seen = new HashSet<AnimationClipRole>();
            for (int i = 0; i < clips.Length; i++)
            {
                if (clips[i] == null)
                {
                    throw new ArgumentException("Clip binding is missing.", nameof(clips));
                }

                if (!seen.Add(clips[i].Role))
                {
                    throw new ArgumentException("Clip role " + clips[i].Role + " is listed twice.", nameof(clips));
                }
            }

            ModelResource = modelResource;
            ControllerResource = controllerResource;
            IdleMaxSpeed = idleMaxSpeed;
            WalkSpeed = walkSpeed;
            RunSpeed = runSpeed;
            JumpVerticalSpeed = jumpVerticalSpeed;
            LandingHoldSeconds = landingHoldSeconds;
            LandingMoveSpeed = landingMoveSpeed;
            BlockStartSeconds = blockStartSeconds;
            BlockEndSeconds = blockEndSeconds;
            _clips = clips;
            _weapons = weapons;
            _handBoneNames = handBoneNames;
        }

        public string ModelResource { get; }

        public string ControllerResource { get; }

        public float IdleMaxSpeed { get; }

        public float WalkSpeed { get; }

        public float RunSpeed { get; }

        public float JumpVerticalSpeed { get; }

        public float LandingHoldSeconds { get; }

        public float LandingMoveSpeed { get; }

        public float BlockStartSeconds { get; }

        public float BlockEndSeconds { get; }

        public IReadOnlyList<AnimationClipBinding> Clips
        {
            get { return _clips; }
        }

        public IReadOnlyList<WeaponGrip> Weapons
        {
            get { return _weapons; }
        }

        public IReadOnlyList<string> HandBoneNames
        {
            get { return _handBoneNames; }
        }

        public AnimationClipBinding Find(AnimationClipRole role)
        {
            for (int i = 0; i < _clips.Length; i++)
            {
                if (_clips[i].Role == role)
                {
                    return _clips[i];
                }
            }

            throw new ArgumentOutOfRangeException(nameof(role), role, "Role is not in this configuration.");
        }

        public WeaponGrip FindWeapon(string id)
        {
            for (int i = 0; i < _weapons.Length; i++)
            {
                if (_weapons[i].Id == id)
                {
                    return _weapons[i];
                }
            }

            throw new ArgumentOutOfRangeException(nameof(id), id, "Weapon id is not in this configuration.");
        }

        public static AnimationConfiguration CreatePlayer()
        {
            return new AnimationConfiguration(
                "UAL1_Standard",
                "BeaconPlayerAnimator",
                0.2f,
                4.5f,
                7.5f,
                1f,
                1.267f,
                0.75f,
                0f,
                0f,
                new[]
                {
                    Clip(AnimationClipRole.Idle, "Idle_Loop", 2.500f, true, "UAL1_Standard.fbx"),
                    Clip(AnimationClipRole.Walk, "Walk_Loop", 1.333f, true, "UAL1_Standard.fbx"),
                    Clip(AnimationClipRole.Run, "Sprint_Loop", 0.667f, true, "UAL1_Standard.fbx"),
                    Clip(AnimationClipRole.Jump, "Jump_Start", 1.333f, false, "UAL1_Standard.fbx"),
                    Clip(AnimationClipRole.Fall, "Jump_Loop", 2.500f, true, "UAL1_Standard.fbx"),
                    Clip(AnimationClipRole.Landing, "Jump_Land", 1.267f, false, "UAL1_Standard.fbx"),
                    Clip(AnimationClipRole.LightAttack, "Sword_Regular_A", 0.433f, false, "UAL2_Standard.fbx"),
                    Clip(AnimationClipRole.HeavyAttack, "Sword_Attack", 1.533f, false, "UAL1_Standard.fbx"),
                    Empty(AnimationClipRole.BlockStart),
                    Clip(AnimationClipRole.BlockLoop, "Sword_Block", 1.233f, false, "UAL2_Standard.fbx"),
                    Empty(AnimationClipRole.BlockEnd),
                    Clip(AnimationClipRole.DodgeForward, "Roll", 1.467f, false, "UAL1_Standard.fbx"),
                    Empty(AnimationClipRole.DodgeBackward),
                    Empty(AnimationClipRole.DodgeLeft),
                    Empty(AnimationClipRole.DodgeRight),
                    Clip(AnimationClipRole.HitReaction, "Hit_Chest", 0.333f, false, "UAL1_Standard.fbx"),
                    Empty(AnimationClipRole.Stunned),
                    Clip(AnimationClipRole.Death, "Death01", 2.400f, false, "UAL1_Standard.fbx")
                },
                new[] { WeaponGrip.CreatePractice(), WeaponGrip.CreatePracticeLong() },
                DefaultHandBones());
        }

        public static AnimationConfiguration CreateEnemy()
        {
            return new AnimationConfiguration(
                "Mannequin_F",
                "BeaconEnemyAnimator",
                0.2f,
                3.25f,
                6.5f,
                1f,
                0f,
                0.75f,
                0f,
                0f,
                new[]
                {
                    Clip(AnimationClipRole.Idle, "Idle_Loop", 2.500f, true, "UAL1_Standard.fbx"),
                    Clip(AnimationClipRole.Walk, "Walk_Loop", 1.333f, true, "UAL1_Standard.fbx"),
                    Clip(AnimationClipRole.Run, "Sprint_Loop", 0.667f, true, "UAL1_Standard.fbx"),
                    Empty(AnimationClipRole.Jump),
                    Empty(AnimationClipRole.Fall),
                    Empty(AnimationClipRole.Landing),
                    Clip(AnimationClipRole.LightAttack, "Sword_Attack", 1.533f, false, "UAL1_Standard.fbx"),
                    Clip(AnimationClipRole.HeavyAttack, "Sword_Regular_C", 2.000f, false, "UAL2_Standard.fbx"),
                    Empty(AnimationClipRole.BlockStart),
                    Empty(AnimationClipRole.BlockLoop),
                    Empty(AnimationClipRole.BlockEnd),
                    Empty(AnimationClipRole.DodgeForward),
                    Empty(AnimationClipRole.DodgeBackward),
                    Empty(AnimationClipRole.DodgeLeft),
                    Empty(AnimationClipRole.DodgeRight),
                    Clip(AnimationClipRole.HitReaction, "Hit_Chest", 0.333f, false, "UAL1_Standard.fbx"),
                    Empty(AnimationClipRole.Stunned),
                    Clip(AnimationClipRole.Death, "Death01", 2.400f, false, "UAL1_Standard.fbx")
                },
                new[] { WeaponGrip.CreatePractice() },
                DefaultHandBones());
        }

        static AnimationClipBinding Clip(
            AnimationClipRole role,
            string name,
            float length,
            bool loop,
            string source)
        {
            return new AnimationClipBinding(role, name, length, loop, source);
        }

        static AnimationClipBinding Empty(AnimationClipRole role)
        {
            return new AnimationClipBinding(role, null, 0f, false, null);
        }

        static string[] DefaultHandBones()
        {
            return new[] { "hand_r", "RightHand", "mixamorig:RightHand" };
        }

        static void RequireNonNegative(float value, string name)
        {
            if (float.IsNaN(value) || float.IsInfinity(value) || value < 0f)
            {
                throw new ArgumentOutOfRangeException(name, value, "Must be a non-negative finite number.");
            }
        }

        static void RequireRange(float value, float min, float max, string name)
        {
            if (float.IsNaN(value) || float.IsInfinity(value) || value < min || value >= max)
            {
                throw new ArgumentOutOfRangeException(name, value, "Must be finite and inside the speed band.");
            }
        }
    }
}
