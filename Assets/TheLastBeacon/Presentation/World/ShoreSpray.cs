using UnityEngine;
using UnityEngine.Rendering;

namespace TheLastBeacon.Presentation.World
{
    /// <summary>Two world-space emitters shared by all breaking waves on the island.</summary>
    internal sealed class ShoreSpray
    {
        readonly ParticleSystem _drops;
        readonly ParticleSystem _mist;
        readonly Material _mistMaterial;
        readonly Material _dropMaterial;
        readonly Texture2D _vapor;
        readonly System.Random _random = new System.Random(537);

        public ShoreSpray(Transform parent, Material softDot)
        {
            // The opaque sea writes depth in queue 3000. Composite spray after it.
            _dropMaterial = new Material(softDot) { renderQueue = 3011 };
            _vapor = VaporMask();
            _mistMaterial = new Material(softDot) { renderQueue = 3010 };
            _mistMaterial.SetTexture("_BaseMap", _vapor);
            _drops = Create(parent, _dropMaterial, true);
            _mist = Create(parent, _mistMaterial, false);
        }

        public void Release()
        {
            Object.Destroy(_dropMaterial);
            Object.Destroy(_mistMaterial);
            Object.Destroy(_vapor);
        }

        static Texture2D VaporMask()
        {
            const int size = 128;
            var mask = new Texture2D(size, size, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[size * size];
            for (int i = 0; i < pixels.Length; i++)
            {
                float x = (i % size + 0.5f) / size;
                float y = (i / size + 0.5f) / size;
                float dx = x - 0.5f;
                float dy = y - 0.5f;
                float edge = Mathf.Clamp01(1f - 4f * (dx * dx + dy * dy));
                float noise = Mathf.PerlinNoise(x * 6f, y * 6f) * 0.5f
                    + Mathf.PerlinNoise(x * 19f, y * 19f) * 0.3f
                    + Mathf.PerlinNoise(x * 48f, y * 48f) * 0.2f;
                float opacity = edge * edge * Mathf.InverseLerp(0.34f, 0.69f, noise);
                pixels[i] = new Color32(255, 255, 255, (byte)(opacity * 255f));
            }
            mask.SetPixels32(pixels);
            mask.Apply(true, true);
            return mask;
        }

        static ParticleSystem Create(Transform parent, Material material, bool drops)
        {
            var host = new GameObject(drops ? "BreakingSpray" : "SeaMist");
            host.transform.SetParent(parent, false);
            var system = host.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = system.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = drops ? 512 : 384;
            main.gravityModifier = drops ? 1.15f : 0f;
            main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
            var emission = system.emission;
            emission.enabled = false;
            var shape = system.shape;
            shape.enabled = false;
            var fade = system.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(0.72f, 0.82f, 0.92f), 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, drops ? 0.06f : 0.22f),
                    new GradientAlphaKey(0f, 1f) });
            fade.color = gradient;
            var size = system.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, drops ? 1f : 0.55f, 1f, drops ? 0.25f : 1.8f));
            var renderer = host.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            if (drops)
            {
                renderer.renderMode = ParticleSystemRenderMode.Stretch;
                renderer.velocityScale = 0.04f;
                renderer.lengthScale = 1.2f;
            }
            system.Play();
            return system;
        }

        float Range(float min, float max) => Mathf.Lerp(min, max, (float)_random.NextDouble());

        public void Drift(Vector3 point, Vector3 outward)
        {
            Vector3 tangent = Vector3.Cross(Vector3.up, outward);
            _mist.Emit(new ParticleSystem.EmitParams
            {
                position = point + outward * Range(2f, 6f) + tangent * Range(-7f, 7f) + Vector3.up * Range(0.6f, 1.9f),
                velocity = new Vector3(-0.48f, 0.15f, -0.72f),
                startColor = new Color(0.67f, 0.76f, 0.85f, 0.07f),
                startLifetime = Range(5f, 8f),
                rotation = Range(0f, 360f),
                startSize = Range(5f, 10f)
            }, 1);
        }

        public void Break(Vector3 point, Vector3 outward, float strength)
        {
            Vector3 tangent = Vector3.Cross(Vector3.up, outward);
            int count = Mathf.RoundToInt(42f + 64f * strength);
            for (int i = 0; i < count; i++)
            {
                bool drop = i % 5 != 0;
                float speed = Range(3f, 6f + strength * 4f);
                float side = Range(-1f, 1f);
                Vector3 velocity = outward * Range(0.4f, 2.8f) + tangent * (side * 2.3f) + Vector3.up * speed;
                var particle = new ParticleSystem.EmitParams
                {
                    position = point + tangent * (side * 1.6f) + outward * Range(0f, 0.55f),
                    velocity = drop ? velocity : velocity * 0.32f,
                    startColor = new Color(0.84f, 0.91f, 0.98f, drop ? 0.72f : 0.27f),
                    rotation = drop ? 0f : Range(0f, 360f),
                    startLifetime = drop ? speed * 0.18f : Range(1.2f, 2.5f),
                    startSize = drop ? Range(0.025f, 0.092f) : Range(1.1f, 2.6f)
                };
                (drop ? _drops : _mist).Emit(particle, 1);
            }
        }
    }
}
