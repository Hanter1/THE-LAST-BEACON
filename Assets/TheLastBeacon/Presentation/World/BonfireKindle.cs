using TheLastBeacon.Presentation.Audio;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace TheLastBeacon.Presentation.World
{
    /// <summary>
    /// The flare when the player rests: a column of embers, a short warm glow, the
    /// kindling sound with a soft chord over it, and a warm wash across the screen.
    /// Visual and audio only; resting itself is BonfireInteraction's job.
    /// </summary>
    public sealed class BonfireKindle : MonoBehaviour
    {
        const float WashIn = 0.3f;
        const float WashOut = 2.2f;
        const float WarmthVolume = 0.55f;

        ParticleSystem _embers;
        ParticleSystem _glow;
        AudioSource _audio;
        AudioClip _clip;
        AudioSource _warmth;
        Volume _wash;
        float _washAt = -1f;

        public float Wash
        {
            get { return _wash != null ? _wash.weight : 0f; }
        }

        public static BonfireKindle Create(Transform fire)
        {
            var host = new GameObject("BonfireKindle");
            host.transform.SetParent(fire, false);
            host.transform.localPosition = Vector3.up * 0.35f;
            host.transform.rotation = Quaternion.LookRotation(Vector3.up);
            var kindle = host.AddComponent<BonfireKindle>();
            Material spark = Resources.Load<Material>("HitFX/HitSpark");
            if (spark != null)
            {
                kindle._embers = Embers(host.transform, spark);
                kindle._glow = Glow(host.transform, spark);
            }

            kindle._clip = Resources.Load<AudioClip>("WorldAudio/BonfireKindle");
            kindle._audio = host.AddComponent<AudioSource>();
            kindle._audio.playOnAwake = false;
            kindle._audio.spatialBlend = 1f;
            kindle._audio.rolloffMode = AudioRolloffMode.Logarithmic;
            kindle._audio.minDistance = 3f;
            kindle._audio.maxDistance = 30f;
            kindle._audio.dopplerLevel = 0f;
            kindle._warmth = host.AddComponent<AudioSource>();
            kindle._warmth.clip = Resources.Load<AudioClip>("WorldAudio/RestWarmth");
            kindle._warmth.playOnAwake = false;
            kindle._warmth.spatialBlend = 0f;
            SoundMix.Manage(kindle._warmth);
            kindle._wash = CreateWash(host);
            return kindle;
        }

        public void Play()
        {
            if (_embers != null)
            {
                _embers.Emit(Random.Range(55, 70));
                _glow.Emit(1);
            }

            if (_clip != null)
            {
                _audio.PlayOneShot(_clip, 0.9f);
            }

            if (_warmth.clip != null)
            {
                _warmth.volume = WarmthVolume * SoundMix.Effects;
                _warmth.Play();
            }

            _washAt = Time.time;
        }

        void Update()
        {
            if (_washAt < 0f)
            {
                return;
            }

            float t = Time.time - _washAt;
            float weight = t < WashIn ? Smooth(t / WashIn) : 1f - Smooth((t - WashIn) / WashOut);
            if (t >= WashIn + WashOut)
            {
                _washAt = -1f;
                weight = 0f;
            }

            _wash.weight = weight;
            _wash.enabled = weight > 0.001f;
            Camera camera = Camera.main;
            if (camera != null)
            {
                camera.UpdateVolumeStack();
            }
        }

        static float Smooth(float x)
        {
            x = Mathf.Clamp01(x);
            return x * x * (3f - (2f * x));
        }

        static Volume CreateWash(GameObject owner)
        {
            VolumeProfile profile = ScriptableObject.CreateInstance<VolumeProfile>();
            ColorAdjustments color = profile.Add<ColorAdjustments>(true);
            color.colorFilter.Override(new Color(1f, 0.84f, 0.66f, 1f));
            color.postExposure.Override(0.35f);
            color.saturation.Override(12f);
            Vignette vignette = profile.Add<Vignette>(true);
            vignette.color.Override(new Color(0.35f, 0.12f, 0.02f, 1f));
            vignette.intensity.Override(0.3f);
            vignette.smoothness.Override(0.7f);

            Volume volume = owner.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 40f;
            volume.sharedProfile = profile;
            volume.weight = 0f;
            volume.enabled = false;
            return volume;
        }

        static ParticleSystem Embers(Transform parent, Material material)
        {
            ParticleSystem system = Make(parent, "Embers", material);
            ParticleSystem.MainModule main = system.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.2f, 2.6f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 4.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.07f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.75f, 0.35f), new Color(1f, 0.45f, 0.12f));
            main.gravityModifier = -0.05f;
            ParticleSystem.ShapeModule shape = system.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 22f;
            shape.radius = 0.35f;
            ParticleSystem.LimitVelocityOverLifetimeModule drag = system.limitVelocityOverLifetime;
            drag.enabled = true;
            drag.limit = 1.2f;
            drag.dampen = 0.08f;
            ParticleSystem.NoiseModule noise = system.noise;
            noise.enabled = true;
            noise.strength = 0.6f;
            noise.frequency = 0.8f;
            noise.scrollSpeed = 0.5f;
            Fade(system, new Color(1f, 0.9f, 0.7f), new Color(0.9f, 0.25f, 0.05f));
            var renderer = system.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.velocityScale = 0.05f;
            renderer.lengthScale = 1.5f;
            return system;
        }

        static ParticleSystem Glow(Transform parent, Material material)
        {
            ParticleSystem system = Make(parent, "Glow", material);
            ParticleSystem.MainModule main = system.main;
            main.startLifetime = 0.7f;
            main.startSpeed = 0f;
            main.startSize = 2.6f;
            main.startColor = new Color(1f, 0.55f, 0.2f, 0.55f);
            ParticleSystem.ShapeModule shape = system.shape;
            shape.enabled = false;
            ParticleSystem.SizeOverLifetimeModule size = system.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.6f, 1f, 1.3f));
            Fade(system, Color.white, Color.white);
            return system;
        }

        static ParticleSystem Make(Transform parent, string name, Material material)
        {
            var host = new GameObject(name);
            host.transform.SetParent(parent, false);
            var system = host.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule main = system.main;
            main.playOnAwake = false;
            main.loop = false;
            main.maxParticles = 128;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            ParticleSystem.EmissionModule emission = system.emission;
            emission.enabled = false;
            var renderer = host.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            renderer.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            return system;
        }

        static void Fade(ParticleSystem system, Color start, Color end)
        {
            ParticleSystem.ColorOverLifetimeModule color = system.colorOverLifetime;
            color.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(start, 0f), new GradientColorKey(end, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.08f), new GradientAlphaKey(0.7f, 0.6f), new GradientAlphaKey(0f, 1f) });
            color.color = gradient;
        }
    }
}
