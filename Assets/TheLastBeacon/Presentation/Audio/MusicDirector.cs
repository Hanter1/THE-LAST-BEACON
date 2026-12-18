using System;
using TheLastBeacon.Domain.Combat;
using TheLastBeacon.Domain.Enemy;
using UnityEngine;

namespace TheLastBeacon.Presentation.Audio
{
    /// <summary>
    /// Sparse exploration music with silences between plays, ducked under a combat layer
    /// while the enemy hunts or fights the player. It reads the enemy mode and never
    /// changes it. Both layers are 2D and fade; nothing starts or stops abruptly.
    /// </summary>
    public sealed class MusicDirector : MonoBehaviour
    {
        const float ExploreVolume = 0.32f;
        const float ExploreDucked = 0.08f;
        const float CombatVolume = 0.42f;
        const float CombatHold = 3f;

        EnemyBrain _enemy;
        CombatActor _player;
        AudioSource _explore;
        AudioSource _combat;
        float _nextExplore;
        float _lastEngaged = float.NegativeInfinity;
        bool _ready;

        public void Initialize(EnemyBrain enemy, CombatActor player)
        {
            _enemy = enemy ?? throw new ArgumentNullException(nameof(enemy));
            _player = player ?? throw new ArgumentNullException(nameof(player));
            _explore = CreateSource(Resources.Load<AudioClip>("Music/ColdSilence"), false);
            _combat = CreateSource(Resources.Load<AudioClip>("Music/CombatPulse"), true);
            _nextExplore = Time.time + 6f;
            _ready = true;
        }

        void Update()
        {
            if (!_ready)
            {
                return;
            }

            if (Engaged())
            {
                _lastEngaged = Time.time;
            }

            bool fighting = Time.time - _lastEngaged < CombatHold;
            bool dead = _player.IsDead;

            if (_combat.clip != null)
            {
                float combatTarget = fighting && !dead ? CombatVolume : 0f;
                if (combatTarget > 0f && !_combat.isPlaying)
                {
                    _combat.volume = 0f;
                    _combat.Play();
                }

                Fade(_combat, combatTarget, combatTarget > 0f ? 0.7f : 0.25f);
                if (_combat.isPlaying && combatTarget == 0f && _combat.volume < 0.005f)
                {
                    _combat.Stop();
                }
            }

            if (_explore.clip == null)
            {
                return;
            }

            if (dead)
            {
                Fade(_explore, 0f, 0.5f);
                if (_explore.isPlaying && _explore.volume < 0.005f)
                {
                    _explore.Stop();
                    _nextExplore = Time.time + 8f;
                }

                return;
            }

            if (!_explore.isPlaying && Time.time >= _nextExplore && !fighting)
            {
                _explore.volume = 0f;
                _explore.time = 0f;
                _explore.Play();
                _nextExplore = Time.time + _explore.clip.length + UnityEngine.Random.Range(45f, 90f);
            }

            Fade(_explore, fighting ? ExploreDucked : ExploreVolume, fighting ? 0.5f : 0.12f);
        }

        bool Engaged()
        {
            switch (_enemy.Mode)
            {
                case EnemyMode.Chase:
                case EnemyMode.Telegraph:
                case EnemyMode.Attack:
                case EnemyMode.Recovery:
                case EnemyMode.Stunned:
                    return !_enemy.WantsReturn;
                default:
                    return false;
            }
        }

        AudioSource CreateSource(AudioClip clip, bool loop)
        {
            AudioSource source = gameObject.AddComponent<AudioSource>();
            source.clip = clip;
            source.loop = loop;
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            source.volume = 0f;
            source.priority = 32;
            return source;
        }

        static void Fade(AudioSource source, float target, float perSecond)
        {
            source.volume = Mathf.MoveTowards(source.volume, target, perSecond * Time.deltaTime);
        }
    }
}
