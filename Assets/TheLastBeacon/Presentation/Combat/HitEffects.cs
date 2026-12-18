using UnityEngine;

namespace TheLastBeacon.Presentation.Combat
{
    /// <summary>
    /// Pooled particle bursts for one combatant: sparks off armour, dark drops and dust
    /// off flesh, a bright spray on a block. Visual only, no colliders, no shadows.
    /// Without the Resources/HitFX materials it does nothing.
    /// </summary>
    public sealed class HitEffects : MonoBehaviour
    {
        static Material _spark;
        static Material _blood;
        static Material _dust;
        static bool _loaded;

        ParticleSystem _sparks;
        ParticleSystem _flash;
        ParticleSystem _drops;
        ParticleSystem _puff;

        public static HitEffects Create(Transform owner)
        {
            Load();
            if (_spark == null || _blood == null || _dust == null)
            {
                return null;
            }

            var root = new GameObject("HitEffects_" + owner.name);
            root.transform.SetParent(owner.parent, false);
            var effects = root.AddComponent<HitEffects>();
            effects._sparks = Make(root.transform, "Sparks", _spark, true, 50f);
            effects._flash = Make(root.transform, "Flash", _spark, false, 0f);
            effects._drops = Make(root.transform, "Drops", _blood, false, 38f);
            effects._puff = Make(root.transform, "Puff", _dust, false, 65f);
            Configure(effects);
            return effects;
        }

        public void Armor(Vector3 point, Vector3 outward)
        {
            Place(point, outward);
            Burst(_sparks, Random.Range(16, 24), new Color(1f, 0.82f, 0.45f), 3f, 6.5f, 0.14f, 0.3f);
            Burst(_flash, 1, new Color(1f, 0.7f, 0.35f, 0.8f), 0f, 0f, 0.06f, 0.08f);
            Burst(_puff, 2, new Color(0.2f, 0.19f, 0.18f, 0.18f), 0.3f, 0.7f, 0.45f, 0.7f);
        }

        public void Flesh(Vector3 point, Vector3 outward)
        {
            Place(point, outward);
            Burst(_drops, Random.Range(12, 18), new Color(0.32f, 0.02f, 0.02f, 1f), 1.6f, 3.6f, 0.35f, 0.6f);
            Burst(_puff, 3, new Color(0.22f, 0.2f, 0.18f, 0.2f), 0.3f, 0.8f, 0.5f, 0.8f);
        }

        public void Block(Vector3 point, Vector3 outward)
        {
            Place(point, outward);
            Burst(_sparks, Random.Range(26, 36), new Color(0.85f, 0.92f, 1f), 5f, 11f, 0.08f, 0.2f);
            Burst(_flash, 1, new Color(0.75f, 0.85f, 1f, 1f), 0f, 0f, 0.07f, 0.09f);
        }

        void Place(Vector3 point, Vector3 outward)
        {
            transform.position = point;
            transform.rotation = Quaternion.LookRotation(outward.sqrMagnitude > 0.0001f ? outward : Vector3.up);
        }

        static void Burst(ParticleSystem system, int count, Color color, float minSpeed, float maxSpeed, float minLife, float maxLife)
        {
            ParticleSystem.MainModule main = system.main;
            main.startColor = color;
            main.startSpeed = new ParticleSystem.MinMaxCurve(minSpeed, maxSpeed);
            main.startLifetime = new ParticleSystem.MinMaxCurve(minLife, maxLife);
            system.Emit(count);
        }

        static ParticleSystem Make(Transform parent, string name, Material material, bool stretch, float cone)
        {
            var host = new GameObject(name);
            host.transform.SetParent(parent, false);
            var system = host.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule main = system.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 1f;
            main.maxParticles = 96;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            ParticleSystem.EmissionModule emission = system.emission;
            emission.enabled = false;
            ParticleSystem.ShapeModule shape = system.shape;
            shape.enabled = cone > 0f;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = cone;
            shape.radius = 0.06f;
            var renderer = host.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.renderMode = stretch ? ParticleSystemRenderMode.Stretch : ParticleSystemRenderMode.Billboard;
            renderer.velocityScale = 0.035f;
            renderer.lengthScale = 1.2f;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            renderer.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            return system;
        }

        static void Configure(HitEffects effects)
        {
            ParticleSystem.MainModule sparks = effects._sparks.main;
            sparks.startSize = new ParticleSystem.MinMaxCurve(0.025f, 0.05f);
            sparks.gravityModifier = 1.1f;
            Fade(effects._sparks, new Color(1f, 0.95f, 0.8f), new Color(1f, 0.45f, 0.12f));
            Shrink(effects._sparks, 1f, 0.3f);

            ParticleSystem.MainModule flash = effects._flash.main;
            flash.startSize = new ParticleSystem.MinMaxCurve(0.55f, 0.75f);
            flash.startSpeed = 0f;
            Shrink(effects._flash, 0.6f, 1.2f);
            Fade(effects._flash, Color.white, Color.white);

            ParticleSystem.MainModule drops = effects._drops.main;
            drops.startSize = new ParticleSystem.MinMaxCurve(0.045f, 0.09f);
            drops.gravityModifier = 2.2f;
            Fade(effects._drops, Color.white, new Color(0.6f, 0.6f, 0.6f));
            Shrink(effects._drops, 1f, 0.6f);

            ParticleSystem.MainModule puff = effects._puff.main;
            puff.startSize = new ParticleSystem.MinMaxCurve(0.25f, 0.45f);
            puff.gravityModifier = -0.04f;
            puff.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            Fade(effects._puff, Color.white, Color.white);
            Shrink(effects._puff, 0.6f, 1.5f);
        }

        static void Fade(ParticleSystem system, Color start, Color end)
        {
            ParticleSystem.ColorOverLifetimeModule color = system.colorOverLifetime;
            color.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(start, 0f), new GradientColorKey(end, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.8f, 0.5f), new GradientAlphaKey(0f, 1f) });
            color.color = gradient;
        }

        static void Shrink(ParticleSystem system, float from, float to)
        {
            ParticleSystem.SizeOverLifetimeModule size = system.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, from, 1f, to));
        }

        static void Load()
        {
            if (_loaded)
            {
                return;
            }

            _loaded = true;
            _spark = Resources.Load<Material>("HitFX/HitSpark");
            _blood = Resources.Load<Material>("HitFX/HitBlood");
            _dust = Resources.Load<Material>("HitFX/HitDust");
        }
    }
}
