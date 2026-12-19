using System;
using System.Collections.Generic;
using TheLastBeacon.Domain.Combat;
using UnityEngine;

namespace TheLastBeacon.Presentation.Audio
{
    /// <summary>
    /// Footsteps by surface, a push and a landing for a body on a CharacterController (the
    /// landing heavier after a long fall), a cloth rustle on the dodge, a blade swish when a swing
    /// goes live, plate and chain on an armoured body, the sound of a landed or blocked
    /// hit, and the body falling after death. Moving or dodging through bushes and grass rustles
    /// them, the bushes louder. A voiced body also breathes out on some
    /// swings and dodges, cries out when hurt, and on death. It only listens: it reads
    /// the actor and the transform and never changes timing, hits, or animation.
    /// </summary>
    public sealed class CharacterSounds : MonoBehaviour
    {
        const float MinStepSpeed = 0.6f;
        const float MinStepGap = 0.2f;
        const float FootLift = 0.07f;
        const float VoiceGap = 0.6f;
        const float JumpRise = 2f;
        const float MinAirTime = 0.3f;
        const float BushBrushGap = 0.8f;
        const float GrassBrushGap = 1.1f;

        static Dictionary<string, AudioClip[]> _clips;

        CombatActor _actor;
        bool _armored;
        float _volume;
        AudioSource[] _sources;
        AudioSource _voice;
        float _lastVoice = -10f;
        int _nextSource;
        ShoreSurfaceMap _map;
        ShoreFoliage _foliage;
        FoliageKind _inFoliage;
        float _brush;
        Transform[] _feet;
        float[] _footHeight;
        float[] _footLow;
        bool[] _footFalling;
        float _nextFootSearch;
        Vector3 _lastPosition;
        float _speed;
        float _stride;
        float _lastStep;
        int _stepCount;
        bool _sawDodge;
        bool _sawLive;
        bool _sawDead;
        int _seenHits;
        float _fallAt = -1f;
        CharacterController _controller;
        bool _airborne;
        bool _jumpHeard;
        float _airTime;
        float _fallSpeed;
        bool _ready;

        public void Initialize(CombatActor actor, bool armored, float volume, bool voiced = false)
        {
            _actor = actor ?? throw new ArgumentNullException(nameof(actor));
            _armored = armored;
            _volume = volume;
            _sources = new AudioSource[3];
            for (int i = 0; i < _sources.Length; i++)
            {
                _sources[i] = CreateSource();
            }

            _voice = voiced ? CreateSource() : null;
            SoundMix.Manage(_voice);

            ShoreSurface surface = FindAnyObjectByType<ShoreSurface>();
            _map = surface != null ? surface.Map : null;
            _foliage = ShoreFoliage.Collect();
            _lastPosition = transform.position;
            _controller = GetComponent<CharacterController>();
            _sawDodge = actor.DodgeBurst;
            _sawLive = actor.CanConnectHits;
            _sawDead = actor.IsDead;
            _seenHits = actor.ReceivedHitCount;
            LoadClips();
            _ready = true;
        }

        void LateUpdate()
        {
            if (!_ready || Time.deltaTime <= 0f)
            {
                return;
            }

            Vector3 position = transform.position;
            Vector3 delta = position - _lastPosition;
            _lastPosition = position;
            float vertical = delta.y / Time.deltaTime;
            delta.y = 0f;
            float speed = delta.magnitude / Time.deltaTime;
            if (speed > 20f || Mathf.Abs(vertical) > 40f)
            {
                _speed = 0f;
                _stride = 0f;
                _feet = null;
                _airborne = false;
                return;
            }

            _speed = Mathf.Lerp(_speed, speed, 1f - Mathf.Exp(-12f * Time.deltaTime));
            HearAir(vertical);

            bool dodge = _actor.DodgeBurst;
            if (dodge && !_sawDodge)
            {
                Play("Cloth", 0.55f, 0.95f, 1.1f);
                Step(0.6f);
                Say("VoiceDodge", 0.5f, 0.45f);
                Rustle(Foliage(position), 1.2f);
            }

            _sawDodge = dodge;

            bool live = _actor.CanConnectHits;
            if (live && !_sawLive)
            {
                Play("Swing", 0.5f, _armored ? 0.82f : 0.95f, _armored ? 0.95f : 1.1f);
                if (_armored)
                {
                    Play("Chain", 0.22f, 0.9f, 1.05f);
                }

                Say("VoiceEffort", 0.55f, 0.5f);
            }

            _sawLive = live;
            HearHits();
            Brush(position, speed, !_actor.IsDead && !_airborne && _speed > MinStepSpeed);

            bool walking = !_actor.IsDead && !dodge && !_airborne && Mathf.Abs(vertical) < 3f && _speed > MinStepSpeed;
            if (!walking)
            {
                _stride = 0f;
                return;
            }

            FindFeet();
            if (_feet != null)
            {
                TrackFeet(position.y);
                return;
            }

            _stride += speed * Time.deltaTime;
            float length = Mathf.Lerp(0.8f, 1.5f, Mathf.InverseLerp(1.5f, 6f, _speed));
            if (_stride >= length)
            {
                _stride -= length;
                Step(1f);
            }
        }

        void HearAir(float vertical)
        {
            if (_controller == null || _actor.IsDead)
            {
                _airborne = false;
                return;
            }

            if (!_controller.isGrounded)
            {
                if (!_airborne)
                {
                    _airborne = true;
                    _jumpHeard = false;
                    _airTime = 0f;
                    _fallSpeed = 0f;
                }

                _airTime += Time.deltaTime;
                _fallSpeed = Mathf.Max(_fallSpeed, -vertical);
                if (!_jumpHeard && _airTime < 0.15f && vertical > JumpRise)
                {
                    _jumpHeard = true;
                    Play("Cloth", 0.4f, 1f, 1.15f);
                    _lastStep = -1f;
                    Step(0.55f);
                    Say("VoiceEffort", 0.35f, 0.4f);
                }

                return;
            }

            if (!_airborne)
            {
                return;
            }

            _airborne = false;
            if (_airTime < MinAirTime)
            {
                return;
            }

            float impact = Mathf.InverseLerp(3f, 12f, _fallSpeed);
            _lastStep = -1f;
            Step(0.9f + (0.6f * impact), 0.85f);
            Play("Cloth", 0.45f, 0.85f, 0.95f);
            if (impact > 0.4f)
            {
                Play("Fall", 0.3f + (0.5f * impact), 0.95f, 1.05f);
                Say("VoiceEffort", 0.6f, 0.5f);
            }
        }

        FoliageKind Foliage(Vector3 position)
        {
            return _foliage != null ? _foliage.At(position) : FoliageKind.None;
        }

        /// <summary>A rustle on stepping into a plant, then one per stretch walked through it.</summary>
        void Brush(Vector3 position, float speed, bool moving)
        {
            FoliageKind kind = moving ? Foliage(position) : FoliageKind.None;
            float gap = kind == FoliageKind.Bush ? BushBrushGap : GrassBrushGap;
            if (kind != FoliageKind.None && kind != _inFoliage)
            {
                _brush = gap;
            }

            _inFoliage = kind;
            if (kind == FoliageKind.None)
            {
                return;
            }

            _brush += speed * Time.deltaTime;
            if (_brush >= gap)
            {
                _brush = Mathf.Min(_brush - gap, gap);
                Rustle(kind, Mathf.Lerp(0.5f, 1f, Mathf.InverseLerp(1f, 6f, _speed)));
            }
        }

        void Rustle(FoliageKind kind, float level)
        {
            if (kind == FoliageKind.Bush)
            {
                Play("RustleBush", 0.6f * level, 0.88f, 1.1f);
            }
            else if (kind == FoliageKind.Grass)
            {
                Play("RustleGrass", 0.4f * level, 0.9f, 1.15f);
            }
        }

        public void PlayNearMiss()
        {
            Play("Swing", 0.64f, 1.15f, 1.28f);
        }

        void HearHits()
        {
            if (_actor.ReceivedHitCount != _seenHits)
            {
                _seenHits = _actor.ReceivedHitCount;
                DamageResult hit = _actor.LastDamage;
                if (hit.Blocked)
                {
                    Play("Block", 0.9f, 0.9f, 1.05f);
                    Play("HitArmor", 0.35f, 1.15f, 1.3f);
                }
                else if (!hit.Ignored && hit.HealthLost > 0f)
                {
                    if (_armored)
                    {
                        Play("HitArmor", 0.9f, 0.85f, 1f);
                        Play("HitFlesh", 0.35f, 0.8f, 0.95f);
                    }
                    else
                    {
                        Play("HitFlesh", 0.9f, 0.9f, 1.05f);
                        Play("Slash", 0.3f, 0.95f, 1.1f);
                    }

                    if (!hit.Killed)
                    {
                        Say("VoicePain", 1f, 0.75f, true);
                    }
                }
            }

            bool dead = _actor.IsDead;
            if (dead && !_sawDead)
            {
                _fallAt = Time.time + 0.55f;
                Say("VoiceDeath", 1f, 0.9f, true);
            }
            else if (!dead)
            {
                _fallAt = -1f;
            }

            _sawDead = dead;
            if (_fallAt > 0f && Time.time >= _fallAt)
            {
                _fallAt = -1f;
                Play("Fall", 1f, 0.75f, 0.9f);
                if (_armored)
                {
                    Play("HitArmor", 0.45f, 0.7f, 0.8f);
                    Play("Chain", 0.4f, 0.85f, 0.95f);
                }
            }
        }

        void TrackFeet(float rootHeight)
        {
            for (int i = 0; i < _feet.Length; i++)
            {
                float height = _feet[i].position.y - rootHeight;
                _footLow[i] = Mathf.Min(_footLow[i] + (Time.deltaTime * 0.05f), height);
                bool falling = height < _footHeight[i] - 0.0005f;
                if (_footFalling[i] && !falling && height < _footLow[i] + FootLift)
                {
                    Step(1f);
                }

                _footFalling[i] = falling;
                _footHeight[i] = height;
            }
        }

        void FindFeet()
        {
            if (_feet != null || Time.time < _nextFootSearch)
            {
                return;
            }

            _nextFootSearch = Time.time + 1f;
            Transform left = null;
            Transform right = null;
            foreach (Transform bone in GetComponentsInChildren<Transform>())
            {
                string name = bone.name.ToLowerInvariant();
                if (!name.Contains("foot") || name.Contains("toe") || name.Contains("ik") || name.EndsWith("_end"))
                {
                    continue;
                }

                if (left == null && (name.EndsWith("_l") || name.EndsWith(".l") || name.Contains("left")))
                {
                    left = bone;
                }
                else if (right == null && (name.EndsWith("_r") || name.EndsWith(".r") || name.Contains("right")))
                {
                    right = bone;
                }
            }

            if (left == null || right == null)
            {
                return;
            }

            _feet = new[] { left, right };
            _footHeight = new float[2];
            _footLow = new float[2];
            _footFalling = new bool[2];
            for (int i = 0; i < 2; i++)
            {
                _footHeight[i] = _feet[i].position.y - transform.position.y;
                _footLow[i] = _footHeight[i];
            }
        }

        void Step(float weight, float pitch = 1f)
        {
            if (Time.time - _lastStep < MinStepGap)
            {
                return;
            }

            _lastStep = Time.time;
            _stepCount++;
            float pace = Mathf.InverseLerp(1f, 6f, _speed);
            float level = weight * Mathf.Lerp(0.55f, 1f, pace);
            FootSurface surface = _map != null ? _map.At(transform.position) : FootSurface.Earth;
            switch (surface)
            {
                case FootSurface.Stone:
                    Play("StepStone", 0.75f * level, 0.9f * pitch, 1.05f * pitch);
                    break;
                case FootSurface.Path:
                    Play("StepPath", 0.8f * level, 0.92f * pitch, 1.06f * pitch);
                    break;
                default:
                    Play("StepEarth", 0.7f * level, 0.9f * pitch, 1.08f * pitch);
                    break;
            }

            if (_armored)
            {
                Play("Plate", 0.16f * level, 0.85f, 1.05f);
                if ((_stepCount & 1) == 0)
                {
                    Play("Chain", 0.12f * level, 0.9f, 1.1f);
                }
            }
        }

        void Play(string set, float volume, float minPitch, float maxPitch)
        {
            if (!_clips.TryGetValue(set, out AudioClip[] clips) || clips.Length == 0)
            {
                return;
            }

            AudioSource source = _sources[_nextSource];
            _nextSource = (_nextSource + 1) % _sources.Length;
            source.pitch = UnityEngine.Random.Range(minPitch, maxPitch);
            source.PlayOneShot(clips[UnityEngine.Random.Range(0, clips.Length)], volume * _volume);
        }

        void Say(string set, float chance, float volume, bool interrupt = false)
        {
            if (_voice == null || !_clips.TryGetValue(set, out AudioClip[] clips) || clips.Length == 0)
            {
                return;
            }

            if (!interrupt && (Time.time - _lastVoice < VoiceGap || UnityEngine.Random.value > chance))
            {
                return;
            }

            _lastVoice = Time.time;
            _voice.Stop();
            _voice.clip = clips[UnityEngine.Random.Range(0, clips.Length)];
            _voice.pitch = UnityEngine.Random.Range(0.88f, 0.96f);
            _voice.volume = volume * _volume * SoundMix.Effects;
            _voice.Play();
        }

        AudioSource CreateSource()
        {
            AudioSource source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 1f;
            source.rolloffMode = AudioRolloffMode.Logarithmic;
            source.minDistance = 2.5f;
            source.maxDistance = 30f;
            source.dopplerLevel = 0f;
            return source;
        }

        static void LoadClips()
        {
            if (_clips != null)
            {
                return;
            }

            var groups = new Dictionary<string, List<AudioClip>>();
            foreach (AudioClip clip in Resources.LoadAll<AudioClip>("CharacterAudio"))
            {
                int cut = clip.name.IndexOf('_');
                string set = cut > 0 ? clip.name.Substring(0, cut) : clip.name;
                if (!groups.TryGetValue(set, out List<AudioClip> list))
                {
                    list = new List<AudioClip>();
                    groups[set] = list;
                }

                list.Add(clip);
            }

            _clips = new Dictionary<string, AudioClip[]>();
            foreach (KeyValuePair<string, List<AudioClip>> pair in groups)
            {
                _clips[pair.Key] = pair.Value.ToArray();
            }
        }
    }
}
