using System;
using System.Collections.Generic;
using TheLastBeacon.Application.Input;
using TheLastBeacon.Domain.Combat;
using TheLastBeacon.Domain.World;
using TheLastBeacon.Presentation.Player;
using TheLastBeacon.Presentation.UI;
using UnityEngine;

namespace TheLastBeacon.Presentation.World
{
    /// <summary>
    /// Feeds the player's purse: each fallen enemy pays its bounty, a combat death leaves the
    /// purse as a pale glowing stain where the body fell, and standing at that stain with the
    /// interact button takes it back. Falls are not deaths and leave nothing.
    /// </summary>
    public sealed class SoulHarvest : MonoBehaviour
    {
        public const int GuardReward = 250;
        public const int MinionReward = 50;
        public const int BruteReward = 120;
        public const float Range = 1.8f;
        const float MessageSeconds = 2f;
        const float FlareSeconds = 1.2f;

        static readonly Color StainColor = new Color(0.62f, 0.95f, 0.85f, 1f);

        sealed class Bounty
        {
            public CombatActor Actor;
            public int Reward;
            public bool WasDead;
        }

        readonly List<Bounty> _bounties = new List<Bounty>();
        ThirdPersonPlayer _player;
        IPlayerInput _input;
        BonfirePromptView _prompt;
        SoulPurse _purse;
        GameObject _stain;
        Light _light;
        ParticleSystem _burst;
        AudioSource _chime;
        Vector3 _deathPoint;
        bool _playerWasDead;
        int _stainsShown;
        float _messageRemaining;
        float _flareAt = -1f;

        public bool IsNear { get; private set; }

        public Vector3 StainPosition
        {
            get { return _stain.transform.position; }
        }

        public bool StainVisible
        {
            get { return _stain.activeSelf; }
        }

        /// <summary>Where the body fell for the current stain.</summary>
        public Vector3 DeathPoint
        {
            get { return _deathPoint; }
        }

        public void RestoreStain(int amount, Vector3 deathPoint)
        {
            _deathPoint = deathPoint;
            _purse.RestoreStain(amount);
        }

        public static SoulHarvest Create(
            Transform parent,
            ThirdPersonPlayer player,
            IPlayerInput input,
            BonfirePromptView prompt)
        {
            if (parent == null)
            {
                throw new ArgumentNullException(nameof(parent));
            }

            var item = new GameObject("SoulHarvest");
            item.transform.SetParent(parent, false);
            var harvest = item.AddComponent<SoulHarvest>();
            harvest._player = player ?? throw new ArgumentNullException(nameof(player));
            harvest._input = input ?? throw new ArgumentNullException(nameof(input));
            harvest._prompt = prompt ?? throw new ArgumentNullException(nameof(prompt));
            harvest._purse = player.Souls;
            harvest._playerWasDead = player.Combat.IsDead;
            harvest._stainsShown = harvest._purse.StainsLeft;
            harvest.BuildStain(item.transform);
            harvest._chime = item.AddComponent<AudioSource>();
            harvest._chime.clip = Resources.Load<AudioClip>("WorldAudio/SoulGain");
            harvest._chime.playOnAwake = false;
            harvest._chime.spatialBlend = 0f;
            harvest._chime.volume = 0.7f;
            return harvest;
        }

        public void AddBounty(CombatActor actor, int reward)
        {
            if (actor == null)
            {
                throw new ArgumentNullException(nameof(actor));
            }

            if (reward <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(reward), reward, "A bounty must be positive.");
            }

            _bounties.Add(new Bounty { Actor = actor, Reward = reward, WasDead = actor.IsDead });
        }

        void Update()
        {
            for (int i = 0; i < _bounties.Count; i++)
            {
                Bounty bounty = _bounties[i];
                bool dead = bounty.Actor.IsDead;
                if (dead && !bounty.WasDead)
                {
                    _purse.Gain(bounty.Reward);
                    PlayChime();
                }

                bounty.WasDead = dead;
            }

            bool playerDead = _player.Combat.IsDead;
            if (playerDead && !_playerWasDead)
            {
                _deathPoint = _player.transform.position;
                _purse.Drop();
            }

            _playerWasDead = playerDead;

            if (_purse.StainsLeft != _stainsShown)
            {
                _stainsShown = _purse.StainsLeft;
                _stain.transform.position = _deathPoint + (Vector3.up * 0.35f);
            }

            if (_stain.activeSelf != _purse.HasStain)
            {
                _stain.SetActive(_purse.HasStain);
            }

            IsNear = _purse.HasStain && !playerDead && WithinRange();
            if (IsNear && _input.InteractPressed)
            {
                Retrieve();
            }

            if (_messageRemaining > 0f)
            {
                _messageRemaining -= Time.deltaTime;
                _prompt.SetMessage("Souls retrieved");
            }
            else
            {
                _prompt.SetMessage(IsNear ? "E  Retrieve souls" : string.Empty);
            }

            if (_stain.activeSelf)
            {
                _light.intensity = 1.4f + (0.5f * Mathf.Sin(Time.time * 2.2f));
            }

            Flare();
        }

        public void Retrieve()
        {
            if (!_purse.HasStain)
            {
                return;
            }

            _burst.transform.position = _stain.transform.position;
            _purse.Recover();
            _stain.SetActive(false);
            _burst.Emit(60);
            _flareAt = Time.time;
            _messageRemaining = MessageSeconds;
            PlayChime();
        }

        void PlayChime()
        {
            if (_chime.clip != null)
            {
                _chime.Play();
            }
        }

        void Flare()
        {
            if (_flareAt < 0f)
            {
                return;
            }

            float t = (Time.time - _flareAt) / FlareSeconds;
            Light flare = _burst.GetComponent<Light>();
            float glow = t < 0.15f ? t / 0.15f : 1f - Mathf.Clamp01((t - 0.15f) / 0.85f);
            flare.intensity = 3f * glow;
            flare.enabled = glow > 0.001f;
            if (t >= 1f)
            {
                _flareAt = -1f;
                flare.enabled = false;
            }
        }

        bool WithinRange()
        {
            Vector3 delta = _player.transform.position - _stain.transform.position;
            float vertical = Mathf.Abs(delta.y);
            delta.y = 0f;
            return delta.magnitude <= Range && vertical <= 2f;
        }

        void BuildStain(Transform parent)
        {
            Material spark = Resources.Load<Material>("HitFX/HitSpark");
            _stain = new GameObject("SoulStain");
            _stain.transform.SetParent(parent, false);
            _light = _stain.AddComponent<Light>();
            _light.type = LightType.Point;
            _light.color = StainColor;
            _light.range = 3.5f;
            _light.intensity = 1.4f;
            _light.shadows = LightShadows.None;
            Particles(_stain.transform, "SoulWisps", spark, true);

            AudioSource hum = _stain.AddComponent<AudioSource>();
            hum.clip = Resources.Load<AudioClip>("WorldAudio/SoulStain");
            hum.loop = true;
            hum.playOnAwake = true;
            hum.spatialBlend = 1f;
            hum.rolloffMode = AudioRolloffMode.Linear;
            hum.minDistance = 1f;
            hum.maxDistance = 12f;
            hum.dopplerLevel = 0f;
            hum.volume = 0.55f;

            var burstHost = new GameObject("SoulBurst");
            burstHost.transform.SetParent(parent, false);
            Light flare = burstHost.AddComponent<Light>();
            flare.type = LightType.Point;
            flare.color = StainColor;
            flare.range = 5f;
            flare.shadows = LightShadows.None;
            flare.enabled = false;
            _burst = Particles(burstHost.transform, "SoulBurstMotes", spark, false);
            _stain.SetActive(false);
        }

        static ParticleSystem Particles(Transform parent, string name, Material material, bool looping)
        {
            var host = new GameObject(name);
            host.transform.SetParent(parent, false);
            var system = host.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule main = system.main;
            main.playOnAwake = looping;
            main.loop = looping;
            main.maxParticles = 96;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = looping ? new ParticleSystem.MinMaxCurve(1.4f, 2.2f) : new ParticleSystem.MinMaxCurve(0.8f, 1.4f);
            main.startSpeed = looping ? new ParticleSystem.MinMaxCurve(0.05f, 0.2f) : new ParticleSystem.MinMaxCurve(0.8f, 2f);
            main.startSize = looping ? new ParticleSystem.MinMaxCurve(0.05f, 0.11f) : new ParticleSystem.MinMaxCurve(0.06f, 0.13f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.85f, 1f, 0.95f), StainColor);
            main.gravityModifier = looping ? -0.06f : -0.25f;
            ParticleSystem.EmissionModule emission = system.emission;
            emission.enabled = looping;
            emission.rateOverTime = 16f;
            ParticleSystem.ShapeModule shape = system.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = looping ? 0.3f : 0.2f;
            ParticleSystem.NoiseModule noise = system.noise;
            noise.enabled = true;
            noise.strength = 0.25f;
            noise.frequency = 0.9f;
            ParticleSystem.ColorOverLifetimeModule color = system.colorOverLifetime;
            color.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(StainColor, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(0f, 1f) });
            color.color = gradient;
            var renderer = host.GetComponent<ParticleSystemRenderer>();
            if (material != null)
            {
                renderer.sharedMaterial = material;
            }

            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            if (looping)
            {
                system.Play();
            }

            return system;
        }
    }
}
