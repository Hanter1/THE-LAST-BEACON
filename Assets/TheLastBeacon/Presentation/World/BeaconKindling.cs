using System;
using System.Collections.Generic;
using TheLastBeacon.Application.Input;
using TheLastBeacon.Domain.Combat;
using TheLastBeacon.Domain.World;
using TheLastBeacon.Presentation.Audio;
using TheLastBeacon.Presentation.Player;
using TheLastBeacon.Presentation.UI;
using UnityEngine;

namespace TheLastBeacon.Presentation.World
{
    /// <summary>
    /// The lighthouse stays dark while the guard holds the shore. Once he has fallen, the
    /// interact button at the foot of the tower kindles it: the lantern, windows and light
    /// swell back and the beam returns over the sea. Glow is switched per renderer, so the
    /// shared materials are never edited. While the tower waits to be kindled, a breathing
    /// ember glow, rising sparks and a low hum at the door call the player to it.
    /// </summary>
    public sealed class BeaconKindling : MonoBehaviour
    {
        public const float Range = 3.2f;
        const float KindleSeconds = 3.5f;
        const float CallFadeSeconds = 1.5f;
        const float CallBreathSeconds = 4f;
        const float CallLightPeak = 4.5f;
        const float CallVolume = 0.6f;
        const float SmoulderLevel = 0.15f;
        const float SmoulderFlicker = 0.3f;
        static readonly Color CallColor = new Color(1f, 0.58f, 0.22f);
        const string ColdLine = "The beacon lies cold";
        const string KindleLine = "E  Kindle the beacon";

        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
        static readonly int IntensityId = Shader.PropertyToID("_Intensity");

        ThirdPersonPlayer _player;
        IPlayerInput _input;
        BonfirePromptView _prompt;
        EncounterScreens _titles;
        Func<bool> _guardFallen;
        Renderer[] _glowing;
        Color[] _emission;
        Renderer[] _beams;
        float[] _beamIntensity;
        Light _light;
        float _lightIntensity;
        AudioSource _audio;
        MaterialPropertyBlock _block;
        float _kindleAt = -1f;
        Light _callLight;
        ParticleSystem _callSparks;
        ParticleSystem _lanternEmbers;
        bool _flashReleased;
        BeaconInterior _interior;
        ShoreQuestProgress _quest;
        AudioSource _callHum;
        float _smoulder;

        /// <summary>Raised when the player kindles the beacon, not when a save lights it.</summary>
        public event Action Kindled;

        public bool IsLit { get; private set; }

        public bool IsNear { get; private set; }
        public bool IsInside => _interior != null && _interior.IsInside;
        internal bool GuardQuestCompleted => _quest != null && _quest.GuardDefeated;
        internal bool HasLanternOil => _quest != null && _quest.HasLanternOil;

        /// <summary>0 while dark, 1 once fully lit.</summary>
        public float Glow { get; private set; }

        /// <summary>0 while the door is silent, 1 while it fully calls the player.</summary>
        public float Call { get; private set; }

        /// <summary>How brightly the cold lantern flickers while it waits; 0 once lit.</summary>
        public float Smouldering
        {
            get { return _smoulder; }
        }

        public string Prompt
        {
            get { return _prompt.Message; }
        }

        public static BeaconKindling Create(
            Transform parent,
            Transform lighthouse,
            Vector3 door,
            ThirdPersonPlayer player,
            IPlayerInput input,
            EncounterScreens titles,
            Func<bool> guardFallen)
        {
            if (lighthouse == null)
            {
                throw new ArgumentNullException(nameof(lighthouse));
            }

            var item = new GameObject("BeaconKindling");
            item.transform.SetParent(parent, false);
            item.transform.position = door;
            var beacon = item.AddComponent<BeaconKindling>();
            beacon._player = player ?? throw new ArgumentNullException(nameof(player));
            beacon._input = input ?? throw new ArgumentNullException(nameof(input));
            beacon._titles = titles;
            beacon._guardFallen = guardFallen ?? throw new ArgumentNullException(nameof(guardFallen));
            beacon._prompt = BonfirePromptView.Create(item.transform);
            beacon._block = new MaterialPropertyBlock();
            beacon.Gather(lighthouse);
            if (lighthouse.Find("BeaconApproach") != null)
            {
                beacon._quest = new ShoreQuestProgress();
                Vector3 facing = Vector3.ProjectOnPlane(door - lighthouse.position, Vector3.up);
                beacon._interior = BeaconInterior.Create(item.transform, player, input, beacon._quest, lighthouse, door, facing);
            }
            beacon._audio = item.AddComponent<AudioSource>();
            beacon._audio.clip = Resources.Load<AudioClip>("WorldAudio/BeaconKindle");
            beacon._audio.playOnAwake = false;
            beacon._audio.spatialBlend = 0f;
            beacon.BuildCall();
            Material sparkMaterial = Resources.Load<Material>("HitFX/HitSpark");
            if (beacon._light != null && sparkMaterial != null)
            {
                beacon._lanternEmbers = Sparks(beacon._light.transform, sparkMaterial);
                beacon._lanternEmbers.name = "LanternIgnitionEmbers";
                var main = beacon._lanternEmbers.main;
                main.startSpeed = new ParticleSystem.MinMaxCurve(2.8f, 5.4f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.10f, 0.22f);
                var shape = beacon._lanternEmbers.shape;
                shape.angle = 34f;
                shape.radius = 0.72f;
            }
            beacon.Apply(0f);
            return beacon;
        }

        public void Kindle()
        {
            if (IsLit)
            {
                return;
            }

            IsLit = true;
            _kindleAt = Time.time;
            if (_titles != null)
            {
                _titles.Announce("BEACON REKINDLED", EncounterScreens.KindleColor, 1.4f);
            }

            if (_audio.clip != null)
            {
                _audio.volume = SoundMix.Effects;
                _audio.Play();
            }

            Kindled?.Invoke();
        }

        /// <summary>A beacon lit in an earlier run burns from the start, without the ceremony.</summary>
        public void LightAtOnce()
        {
            IsLit = true;
            _kindleAt = -1f;
            Apply(1f);
        }

        internal void RestoreQuest(bool guardDefeated, bool hasOil, bool beaconLit)
        {
            _quest?.Restore(guardDefeated, hasOil, beaconLit);
        }

        void Update()
        {
            IsNear = WithinRange();
            bool fallen = _guardFallen();
            if (_quest != null)
            {
                _quest.ObserveGuard(fallen);
                fallen = _quest.GuardDefeated;
            }
            bool interact = !_input.Suspended && _input.InteractPressed && !_player.Combat.IsDead
                && !_player.RecoveryInProgress && _player.Combat.Phase == CombatPhase.Idle;
            if (_interior != null)
            {
                string prompt = string.Empty;
                if (IsInside)
                {
                    prompt = _interior.InteractInside(IsLit, interact, out bool kindle);
                    if (kindle)
                        Kindle();
                }
                else if (IsNear)
                {
                    prompt = fallen || IsLit ? "E  Enter the lighthouse" : "Locked while the Fallen Guard holds the shore";
                    if ((fallen || IsLit) && interact)
                        _interior.Enter();
                }
                _interior.UpdateJournal(fallen, IsLit);
                _prompt.SetMessage(_input.Suspended ? string.Empty : prompt);
            }
            else
            {
                if (IsNear && !IsLit && fallen && interact)
                    Kindle();
                _prompt.SetMessage(IsNear && !IsLit ? (fallen ? KindleLine : ColdLine) : string.Empty);
            }
            UpdateCall(fallen && !IsLit);
            if (!IsLit)
            {
                Smoulder(Call * (SmoulderLevel + (SmoulderFlicker * Mathf.PerlinNoise(Time.time * 2.3f, 0.37f))));
            }
            if (_kindleAt >= 0f)
            {
                float t = (Time.time - _kindleAt) / KindleSeconds;
                if (t >= 1f)
                {
                    _kindleAt = -1f;
                    Apply(1f);
                }
                else
                {
                    float warmup = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, 0.63f, t));
                    float flash = Mathf.Exp(-Mathf.Pow((t - 0.60f) / 0.092f, 2f));
                    if (!_flashReleased && t >= 0.54f)
                    {
                        _flashReleased = true;
                        if (_lanternEmbers != null)
                            _lanternEmbers.Emit(96);
                    }
                    Apply(warmup, flash);
                }
            }
        }

        bool WithinRange()
        {
            Vector3 delta = _player.transform.position - transform.position;
            float vertical = Mathf.Abs(delta.y);
            delta.y = 0f;
            return delta.magnitude <= Range && vertical <= Range;
        }

        void UpdateCall(bool calling)
        {
            Call = Mathf.MoveTowards(Call, calling ? 1f : 0f, Time.deltaTime / CallFadeSeconds);
            float breath = 0.55f + (0.45f * Mathf.Sin(Time.time * (2f * Mathf.PI / CallBreathSeconds)));
            _callLight.intensity = CallLightPeak * Call * breath;
            _callLight.enabled = Call > 0.001f;
            if (_callSparks != null)
            {
                ParticleSystem.EmissionModule emission = _callSparks.emission;
                emission.rateOverTime = 22f * Call;
            }

            if (_callHum.clip != null)
            {
                _callHum.volume = CallVolume * SoundMix.Effects * Call;
                if (Call > 0.001f && !_callHum.isPlaying)
                {
                    _callHum.Play();
                }
                else if (Call <= 0.001f && _callHum.isPlaying)
                {
                    _callHum.Stop();
                }
            }
        }

        void BuildCall()
        {
            var host = new GameObject("BeaconCall");
            host.transform.SetParent(transform, false);
            host.transform.localPosition = new Vector3(0f, 1.4f, 0f);
            _callLight = host.AddComponent<Light>();
            _callLight.type = LightType.Point;
            _callLight.color = CallColor;
            _callLight.range = 8f;
            _callLight.shadows = LightShadows.None;
            _callLight.enabled = false;

            _callHum = host.AddComponent<AudioSource>();
            _callHum.clip = Resources.Load<AudioClip>("WorldAudio/BeaconCall");
            _callHum.loop = true;
            _callHum.playOnAwake = false;
            _callHum.spatialBlend = 1f;
            _callHum.rolloffMode = AudioRolloffMode.Linear;
            _callHum.minDistance = 2f;
            _callHum.maxDistance = 24f;
            _callHum.dopplerLevel = 0f;
            _callHum.volume = 0f;

            Material spark = Resources.Load<Material>("HitFX/HitSpark");
            if (spark != null)
            {
                _callSparks = Sparks(transform, spark);
            }
        }

        static ParticleSystem Sparks(Transform parent, Material material)
        {
            var host = new GameObject("BeaconCallSparks");
            host.transform.SetParent(parent, false);
            host.transform.localPosition = new Vector3(0f, 0.2f, 0f);
            var system = host.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule main = system.main;
            main.playOnAwake = false;
            main.loop = true;
            main.maxParticles = 120;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(2.5f, 3.5f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, 1.3f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.07f, 0.14f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.8f, 0.45f), CallColor);
            main.gravityModifier = -0.05f;
            ParticleSystem.EmissionModule emission = system.emission;
            emission.enabled = true;
            emission.rateOverTime = 0f;
            ParticleSystem.ShapeModule shape = system.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 8f;
            shape.radius = 0.5f;
            shape.rotation = new Vector3(-90f, 0f, 0f);
            ParticleSystem.NoiseModule noise = system.noise;
            noise.enabled = true;
            noise.strength = 0.35f;
            noise.frequency = 0.8f;
            ParticleSystem.ColorOverLifetimeModule color = system.colorOverLifetime;
            color.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(new Color(1f, 0.9f, 0.6f), 0f), new GradientColorKey(new Color(1f, 0.4f, 0.1f), 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0f, 1f) });
            color.color = gradient;
            var renderer = host.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            system.Play();
            return system;
        }

        void Gather(Transform lighthouse)
        {
            var glowing = new List<Renderer>();
            var emission = new List<Color>();
            var beams = new List<Renderer>();
            var intensity = new List<float>();
            foreach (Renderer renderer in lighthouse.GetComponentsInChildren<Renderer>(true))
            {
                Material material = renderer.sharedMaterial;
                if (material == null)
                {
                    continue;
                }

                if (material.HasProperty(IntensityId) && renderer.GetComponentInParent<BeaconSweep>() != null)
                {
                    beams.Add(renderer);
                    intensity.Add(material.GetFloat(IntensityId));
                }
                else if (material.IsKeywordEnabled("_EMISSION") && material.HasProperty(EmissionId))
                {
                    glowing.Add(renderer);
                    emission.Add(material.GetColor(EmissionId));
                }
            }

            _glowing = glowing.ToArray();
            _emission = emission.ToArray();
            _beams = beams.ToArray();
            _beamIntensity = intensity.ToArray();
            _light = lighthouse.GetComponentInChildren<Light>(true);
            _lightIntensity = _light != null ? _light.intensity : 0f;
        }

        // Emission only: the lantern light on top of the door light overflows the shore
        // terrain's additional-light budget and blacks out the camp lanterns.
        void Smoulder(float level)
        {
            if (level <= 0.001f && _smoulder <= 0.001f)
            {
                return;
            }

            _smoulder = level;
            for (int i = 0; i < _glowing.Length; i++)
            {
                _glowing[i].GetPropertyBlock(_block);
                _block.SetColor(EmissionId, _emission[i] * level);
                _glowing[i].SetPropertyBlock(_block);
            }
        }

        void Apply(float glow, float flash = 0f)
        {
            Glow = glow;
            _smoulder = 0f;
            for (int i = 0; i < _glowing.Length; i++)
            {
                _glowing[i].GetPropertyBlock(_block);
                _block.SetColor(EmissionId, _emission[i] * (glow + flash * 1.5f));
                _glowing[i].SetPropertyBlock(_block);
            }

            for (int i = 0; i < _beams.Length; i++)
            {
                _beams[i].enabled = glow > 0.001f;
                _beams[i].GetPropertyBlock(_block);
                float beam = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.38f, 1f, glow));
                _block.SetFloat(IntensityId, _beamIntensity[i] * (beam + flash * 0.85f));
                _beams[i].SetPropertyBlock(_block);
            }

            if (_light != null)
            {
                _light.enabled = glow > 0.001f;
                _light.intensity = _lightIntensity * glow;
            }
        }
    }
}
