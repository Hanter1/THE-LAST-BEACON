using System;
using TheLastBeacon.Domain.Combat;
using UnityEngine;

namespace TheLastBeacon.Presentation.Combat
{
    /// <summary>
    /// What a sip from the flask looks and sounds like on the body: the drink sound from the
    /// first gulp, cut short if a wound wastes the sip, and a rise of amber motes with a warm
    /// light when health comes back. It only reads the flask.
    /// </summary>
    public sealed class FlaskPresence : MonoBehaviour
    {
        const float LightPeak = 3f;
        const float LightSeconds = 0.9f;

        HealingFlask _flask;
        AudioSource _audio;
        AudioClip _clip;
        ParticleSystem _motes;
        Light _light;
        bool _wasDrinking;
        int _heals;
        int _healsAtSip;
        float _lightAt = -1f;

        public void Initialize(HealingFlask flask)
        {
            _flask = flask ?? throw new ArgumentNullException(nameof(flask));
            _heals = flask.HealCount;
            _clip = Resources.Load<AudioClip>("CharacterAudio/FlaskDrink");
            _audio = gameObject.AddComponent<AudioSource>();
            _audio.playOnAwake = false;
            _audio.spatialBlend = 0.6f;
            _audio.minDistance = 2f;
            _audio.maxDistance = 20f;
            _audio.dopplerLevel = 0f;
            _audio.volume = 0.8f;

            var host = new GameObject("FlaskGlow");
            host.transform.SetParent(transform, false);
            host.transform.localPosition = new Vector3(0f, 0.9f, 0f);
            _light = host.AddComponent<Light>();
            _light.type = LightType.Point;
            _light.color = new Color(1f, 0.7f, 0.35f);
            _light.range = 5f;
            _light.intensity = 0f;
            _light.shadows = LightShadows.None;
            _light.enabled = false;
            Material spark = Resources.Load<Material>("HitFX/HitSpark");
            if (spark != null)
            {
                _motes = Motes(host.transform, spark);
            }
        }

        void Update()
        {
            if (_flask == null)
            {
                return;
            }

            bool drinking = _flask.IsDrinking;
            if (drinking && !_wasDrinking)
            {
                _healsAtSip = _flask.HealCount;
                if (_clip != null)
                {
                    _audio.clip = _clip;
                    _audio.Play();
                }
            }
            else if (!drinking && _wasDrinking && _flask.HealCount == _healsAtSip)
            {
                _audio.Stop();
            }

            _wasDrinking = drinking;
            if (_flask.HealCount != _heals)
            {
                _heals = _flask.HealCount;
                _lightAt = Time.time;
                if (_motes != null)
                {
                    _motes.Emit(50);
                }
            }

            if (_lightAt >= 0f)
            {
                float t = (Time.time - _lightAt) / LightSeconds;
                float glow = t < 0.2f ? t / 0.2f : 1f - Mathf.Clamp01((t - 0.2f) / 0.8f);
                _light.intensity = LightPeak * glow;
                _light.enabled = glow > 0.001f;
                if (t >= 1f)
                {
                    _lightAt = -1f;
                    _light.enabled = false;
                }
            }
        }

        static ParticleSystem Motes(Transform parent, Material material)
        {
            var host = new GameObject("FlaskMotes");
            host.transform.SetParent(parent, false);
            var system = host.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule main = system.main;
            main.playOnAwake = false;
            main.loop = false;
            main.maxParticles = 64;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.4f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.2f, 0.6f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.12f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.85f, 0.5f), new Color(1f, 0.6f, 0.2f));
            main.gravityModifier = -0.12f;
            ParticleSystem.EmissionModule emission = system.emission;
            emission.enabled = false;
            ParticleSystem.ShapeModule shape = system.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.45f;
            ParticleSystem.NoiseModule noise = system.noise;
            noise.enabled = true;
            noise.strength = 0.3f;
            noise.frequency = 1.2f;
            ParticleSystem.ColorOverLifetimeModule color = system.colorOverLifetime;
            color.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(new Color(1f, 0.9f, 0.6f), 0f), new GradientColorKey(new Color(1f, 0.45f, 0.1f), 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0f, 1f) });
            color.color = gradient;
            var renderer = host.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return system;
        }
    }
}
