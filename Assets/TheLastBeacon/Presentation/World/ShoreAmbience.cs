using UnityEngine;

namespace TheLastBeacon.Presentation.World
{
    /// <summary>
    /// Wave crashes at the cliff foot near the listener, and the odd gust of wind.
    /// The looping beds are plain AudioSources in the scene; this only adds the accents.
    /// Spray follows the same crests as the sound. No physics or gameplay dependencies.
    /// </summary>
    public sealed class ShoreAmbience : MonoBehaviour
    {
        [SerializeField] AudioClip[] _waves;
        [SerializeField] AudioClip[] _gusts;
        [SerializeField] Transform[] _surfPoints;
        [SerializeField] Vector2 _waveGap = new Vector2(2.2f, 5.5f);
        [SerializeField] Vector2 _gustGap = new Vector2(9f, 22f);
        [SerializeField] float _waveVolume = 0.75f;
        [SerializeField] float _gustVolume = 0.32f;

        AudioSource[] _wavePool;
        AudioSource _gust;
        int _next;
        float _waveAt;
        float _gustAt;
        static readonly int WeatherId = Shader.PropertyToID("_ShoreWeather");

        void Awake()
        {
            _wavePool = new AudioSource[4];
            for (int i = 0; i < _wavePool.Length; i++)
            {
                var voice = new GameObject("WaveVoice_" + i);
                voice.transform.SetParent(transform, false);
                AudioSource source = voice.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.spatialBlend = 1f;
                source.rolloffMode = AudioRolloffMode.Logarithmic;
                source.minDistance = 7f;
                source.maxDistance = 80f;
                source.dopplerLevel = 0f;
                _wavePool[i] = source;
            }

            _gust = gameObject.AddComponent<AudioSource>();
            _gust.playOnAwake = false;
            _gust.spatialBlend = 0f;

            PrepareSurf();
            _gustAt = Time.time + Random.Range(_gustGap.x, _gustGap.y) * 0.5f;
        }

        void OnDestroy()
        {
            _spray?.Release();
        }

        void Update()
        {
            UpdateSurf();

            Vector4 weather = Shader.GetGlobalVector(WeatherId);
            if (Time.time >= _gustAt && (weather.x < 0.45f || weather.z > 0.52f))
            {
                PlayGust();
                _gustAt = Time.time + Random.Range(_gustGap.x, _gustGap.y);
            }
        }

        // Outward distances from the 16 audio anchors to the scanned cliff faces at y=-1.15,
        // in ForgottenShoreAudio.Edge order. Keep the sound beds at their authored positions.
        static readonly float[] FaceOffsets =
        {
            6.61f, 2.93f, 4.19f, 4.90f, 7.29f, 6.18f, 6.23f, 6.30f,
            7.55f, 3.64f, 5.37f, 6.99f, 10.31f, 5.94f, 3.88f, 2.56f
        };

        const float AttackLead = 0.42f; // WaveCrash recordings swell before impact.
        struct Breaker
        {
            public Vector3 Point;
            public Vector3 Outward;
            public Vector4 Phase;
            public float Previous;
            public float Current;
            public float ImpactAt;
            public float Height;
            public float MistAt;
        }

        Breaker[] _breakers;
        ShoreSpray _spray;
        Vector4 _amplitude;
        Vector4 _speed;

        void PrepareSurf()
        {
            var water = transform.parent?.GetComponentInChildren<ShoreWater>();
            if (water == null || _surfPoints == null || _surfPoints.Length != FaceOffsets.Length)
                return;

            Material sea = water.GetComponent<MeshRenderer>().sharedMaterial;
            Vector4 a = sea.GetVector("_WaveA");
            Vector4 b = sea.GetVector("_WaveB");
            Vector2 dirA = sea.GetVector("_WaveDirA");
            Vector2 dirB = sea.GetVector("_WaveDirB");
            // Match Waves() in ShoreWater.shader, including the two shorter cross-swells.
            _amplitude = new Vector4(a.x, b.x, 0.18f, 0.10f);
            _speed = new Vector4(a.z, b.z, 1.14f, 1.68f);
            float level = water.GetComponent<MeshRenderer>().bounds.center.y;
            Material softDot = Resources.Load<Material>("HitFX/HitDust");
            if (softDot != null)
                _spray = new ShoreSpray(transform, softDot);

            _breakers = new Breaker[_surfPoints.Length];
            for (int i = 0; i < _breakers.Length; i++)
            {
                if (_surfPoints[i] == null)
                    continue;

                ref Breaker wave = ref _breakers[i];
                wave.Outward = i < 3 ? Vector3.back : i < 8 ? Vector3.right : i < 11 ? Vector3.forward : Vector3.left;
                wave.Point = _surfPoints[i].position + wave.Outward * (FaceOffsets[i] + 0.5f);
                wave.Point.y = level;
                Vector2 p = new Vector2(wave.Point.x, wave.Point.z);
                wave.Phase = new Vector4(Vector2.Dot(p, dirA.normalized) * a.y,
                    Vector2.Dot(p, dirB.normalized) * b.y,
                    Vector2.Dot(p, new Vector2(0.54f, 0.84f).normalized) * 0.32f,
                    Vector2.Dot(p, new Vector2(-0.47f, 0.88f).normalized) * 0.61f);
                wave.Current = wave.Previous = Height(wave.Phase, Time.time + AttackLead);
                wave.MistAt = Time.time + i * 0.055f;
            }
        }

        float Height(Vector4 phase, float time)
        {
            Vector4 t = phase + _speed * time;
            float h = Vector4.Dot(_amplitude, new Vector4(Mathf.Sin(t.x), Mathf.Sin(t.y), Mathf.Sin(t.z), Mathf.Sin(t.w)));
            return h + 0.45f * h * h - 0.04f;
        }

        void UpdateSurf()
        {
            if (_breakers == null || Time.deltaTime <= 0f)
                return;

            float now = Time.time;
            Vector3 ear = Listener();
            for (int i = 0; i < _breakers.Length; i++)
            {
                ref Breaker wave = ref _breakers[i];
                if (_surfPoints[i] == null)
                    continue;

                if (now >= wave.MistAt)
                {
                    _spray?.Drift(wave.Point, wave.Outward);
                    wave.MistAt = now + 0.95f;
                }

                if (wave.ImpactAt > 0f && now >= wave.ImpactAt)
                {
                    _spray?.Break(wave.Point + Vector3.up * wave.Height, wave.Outward, Mathf.InverseLerp(0.06f, 0.68f, wave.Height));
                    wave.ImpactAt = 0f;
                }

                float next = Height(wave.Phase, now + AttackLead);
                if (wave.Current > 0.06f && wave.Current > wave.Previous && wave.Current >= next)
                {
                    wave.Height = wave.Current;
                    wave.ImpactAt = now + Mathf.Max(0f, AttackLead - Time.deltaTime);
                    float distance = Vector3.Distance(ear, wave.Point);
                    if (now >= _waveAt && (distance < 48f || (distance < 80f && now >= _waveAt + _waveGap.y - _waveGap.x)))
                    {
                        PlayWave(wave.Point + Vector3.up * wave.Height, Mathf.InverseLerp(0.06f, 0.68f, wave.Height));
                        _waveAt = now + _waveGap.x;
                    }
                }

                wave.Previous = wave.Current;
                wave.Current = next;
            }
        }

        void PlayWave(Vector3 position, float strength)
        {
            if (_waves == null || _waves.Length == 0)
                return;

            AudioSource voice = _wavePool[_next];
            _next = (_next + 1) % _wavePool.Length;
            voice.transform.position = position;
            voice.PlayOneShot(_waves[Random.Range(0, _waves.Length)], _waveVolume * Mathf.Lerp(0.65f, 1f, strength));
        }

        void PlayGust()
        {
            if (_gusts == null || _gusts.Length == 0)
            {
                return;
            }

            _gust.pitch = Random.Range(0.8f, 1.05f);
            _gust.panStereo = Random.Range(-0.6f, 0.6f);
            _gust.PlayOneShot(_gusts[Random.Range(0, _gusts.Length)], _gustVolume * Random.Range(0.6f, 1f));
        }

        static Vector3 Listener()
        {
            Camera camera = Camera.main;
            return camera != null ? camera.transform.position : Vector3.zero;
        }
    }
}
