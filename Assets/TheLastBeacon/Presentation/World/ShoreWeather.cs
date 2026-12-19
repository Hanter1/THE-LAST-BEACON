using UnityEngine;
using UnityEngine.Rendering;

namespace TheLastBeacon.Presentation.World
{
    /// <summary>Presentation-only weather for the playable shore.</summary>
    internal sealed class ShoreWeather
    {
        static readonly int WeatherId = Shader.PropertyToID("_ShoreWeather");
        static readonly int LightningId = Shader.PropertyToID("_ShoreLightning");
        static readonly int DriftId = Shader.PropertyToID("_ShoreCloudDrift");
        readonly ParticleSystem _rain;
        readonly Material _rainMaterial;
        readonly System.Random _random = new System.Random(633);

        float _elapsed;
        float _wetness;
        float _strikeAt = 36f;
        float _azimuth = 0.85f;
        float _cloudDrift;

        public float Cloud { get; private set; }
        public float Flash { get; private set; }
        public static Vector3 WindDirection => new Vector3(0.84f, 0f, -0.54f);

        public ShoreWeather(Transform parent)
        {
            var dots = Resources.Load<Material>("HitFX/HitDust");
            if (dots == null)
                return;

            var host = new GameObject("Shore Rain");
            host.transform.SetParent(parent, false);
            _rain = host.AddComponent<ParticleSystem>();
            _rain.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = _rain.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.55f, 0.83f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.013f, 0.026f);
            main.startSpeed = 18f;
            main.startColor = new Color(0.68f, 0.78f, 0.92f, 0.28f);
            main.maxParticles = 2300;

            var shape = _rain.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(22f, 22f, 0.3f);
            var emission = _rain.emission;
            emission.rateOverTime = 0f;
            var renderer = host.GetComponent<ParticleSystemRenderer>();
            _rainMaterial = new Material(dots) { renderQueue = 3012 };
            renderer.sharedMaterial = _rainMaterial;
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.velocityScale = 0.028f;
            renderer.lengthScale = 2f;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;

            // Kill drops on the authored terrain using the gameplay colliders.
            var collision = _rain.collision;
            collision.enabled = true;
            collision.type = ParticleSystemCollisionType.World;
            collision.quality = ParticleSystemCollisionQuality.Medium;
            collision.enableDynamicColliders = false;
            collision.lifetimeLoss = 1f;
            collision.maxCollisionShapes = 32;
        }

        public void Tick(float dt, Camera camera)
        {
            _elapsed += dt;
            float cycle = Mathf.Repeat(_elapsed, 155f);
            Cloud = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(6f, 27f, cycle))
                * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(78f, 105f, cycle)));
            float rain = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(17f, 35f, cycle))
                * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(70f, 91f, cycle)));
            _wetness = Mathf.MoveTowards(_wetness, rain, dt * (rain > _wetness ? 0.065f : 0.018f));
            float gust = Cloud * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.27f, 0.79f, Mathf.PerlinNoise(_elapsed * 0.31f, 4.8f)));
            _cloudDrift += dt * Mathf.Lerp(0.024f, 0.092f, gust);

            if (cycle > _strikeAt + 0.34f)
            {
                _strikeAt = cycle + Mathf.Lerp(8f, 17f, (float)_random.NextDouble());
                _azimuth = Mathf.Lerp(0.46f, 2.55f, (float)_random.NextDouble());
            }
            if (cycle < 1f)
                _strikeAt = 36f;

            float age = cycle - _strikeAt;
            float bolt = rain > 0.65f && age >= 0f && age < 0.24f
                ? Mathf.Max(Mathf.Exp(-age * 28f), 0.45f * Mathf.Exp(-Mathf.Abs(age - 0.13f) * 49f))
                : 0f;
            Flash = bolt * 0.65f;
            Shader.SetGlobalVector(WeatherId, new Vector4(Cloud, _wetness, gust, rain));
            Shader.SetGlobalVector(LightningId, new Vector4(Mathf.Cos(_azimuth), Mathf.Sin(_azimuth), bolt, _azimuth));
            Shader.SetGlobalFloat(DriftId, _cloudDrift);

            if (_rain == null)
                return;

            var emission = _rain.emission;
            emission.rateOverTime = camera != null ? rain * 2100f : 0f;
            if (camera != null)
            {
                Vector3 fall = Vector3.down + WindDirection * Mathf.Lerp(0.12f, 0.54f, gust);
                Vector3 position = camera.transform.position + camera.transform.forward * 4f + Vector3.up * 9f - WindDirection * 2f;
                _rain.transform.SetPositionAndRotation(position, Quaternion.LookRotation(fall, WindDirection));
                if (rain > 0f && !_rain.isPlaying)
                    _rain.Play();
            }
        }

        public void Release()
        {
            Shader.SetGlobalVector(WeatherId, Vector4.zero);
            Shader.SetGlobalVector(LightningId, Vector4.zero);
            Shader.SetGlobalFloat(DriftId, 0f);
            if (_rain != null)
                Object.Destroy(_rain.gameObject);
            if (_rainMaterial != null)
                Object.Destroy(_rainMaterial);
        }
    }
}
