using System;
using System.Collections.Generic;
using TheLastBeacon.Domain.Combat;
using TheLastBeacon.Domain.Enemy;
using TheLastBeacon.Presentation.Enemy;
using UnityEngine;

namespace TheLastBeacon.Presentation.Audio
{
    /// <summary>
    /// Sparse exploration music with silences between plays, ducked under a combat layer
    /// while the enemy hunts or fights the player. Lesser foes bring the same layer in
    /// quieter. It reads enemy modes and never changes them. Both layers are 2D and fade;
    /// nothing starts or stops abruptly.
    /// </summary>
    public sealed class MusicDirector : MonoBehaviour
    {
        const float ExploreVolume = 0.32f;
        const float ExploreDucked = 0.08f;
        const float CombatVolume = 0.42f;
        const float SkirmishVolume = 0.3f;
        const float CombatHold = 3f;

        readonly List<EnemyBrain> _lesser = new List<EnemyBrain>();
        EnemyBrain _enemy;
        EnemyBrain _skirmishFoe;
        CombatActor _player;
        AudioSource _explore;
        AudioSource _combat;
        float _nextExplore;
        float _lastEngaged = float.NegativeInfinity;
        float _lastSkirmish = float.NegativeInfinity;
        bool _foeFell;
        bool _ready;

        public void AddLesser(EnemyBrain brain)
        {
            _lesser.Add(brain ?? throw new ArgumentNullException(nameof(brain)));
        }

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

            if (EnemyEngagement.IsEngaged(_enemy))
            {
                _lastEngaged = Time.time;
            }

            for (int i = 0; i < _lesser.Count; i++)
            {
                if (EnemyEngagement.IsEngaged(_lesser[i]))
                {
                    _lastSkirmish = Time.time;
                    _skirmishFoe = _lesser[i];
                }
            }

            if (_skirmishFoe != null && _skirmishFoe.Mode == EnemyMode.Dead)
            {
                _lastSkirmish = float.NegativeInfinity;
                _skirmishFoe = null;
                _foeFell = true;
            }

            bool enemyDown = _enemy.Mode == EnemyMode.Dead;
            bool bossFight = !enemyDown && Time.time - _lastEngaged < CombatHold;
            bool skirmish = Time.time - _lastSkirmish < CombatHold;
            bool fighting = bossFight || skirmish;
            bool dead = _player.IsDead;

            if (_combat.clip != null)
            {
                float combatTarget = dead ? 0f : (bossFight ? CombatVolume : (skirmish ? SkirmishVolume : 0f));
                if (combatTarget > 0f)
                {
                    _foeFell = false;
                    if (!_combat.isPlaying)
                    {
                        _combat.volume = 0f;
                        _combat.Play();
                    }
                }

                bool cut = _foeFell || (enemyDown && !skirmish);
                Fade(_combat, combatTarget, combatTarget > 0f ? 0.7f : (cut ? 0.6f : 0.25f));
                if (_combat.isPlaying && combatTarget == 0f && _combat.volume < 0.005f)
                {
                    _combat.Stop();
                    _foeFell = false;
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

        AudioSource CreateSource(AudioClip clip, bool loop)
        {
            AudioSource source = gameObject.AddComponent<AudioSource>();
            source.clip = clip;
            source.loop = loop;
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            source.volume = 0f;
            source.priority = 32;
            SoundMix.Manage(source);
            return source;
        }

        static void Fade(AudioSource source, float target, float perSecond)
        {
            source.volume = Mathf.MoveTowards(source.volume, target * SoundMix.Music, perSecond * Time.deltaTime);
        }
    }
}
