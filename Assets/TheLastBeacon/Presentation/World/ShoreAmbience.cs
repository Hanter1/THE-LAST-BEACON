using UnityEngine;

namespace TheLastBeacon.Presentation.World
{
    /// <summary>
    /// Wave crashes at the cliff foot near the listener, and the odd gust of wind.
    /// The looping beds are plain AudioSources in the scene; this only adds the accents.
    /// Sound only: nothing in combat or movement reads it.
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

            _waveAt = Time.time + 0.6f;
            _gustAt = Time.time + Random.Range(_gustGap.x, _gustGap.y) * 0.5f;
        }

        void Update()
        {
            if (Time.time >= _waveAt)
            {
                PlayWave();
                _waveAt = Time.time + Random.Range(_waveGap.x, _waveGap.y);
            }

            if (Time.time >= _gustAt)
            {
                PlayGust();
                _gustAt = Time.time + Random.Range(_gustGap.x, _gustGap.y);
            }
        }

        void PlayWave()
        {
            if (_waves == null || _waves.Length == 0 || _surfPoints == null || _surfPoints.Length == 0)
            {
                return;
            }

            Transform point = PickSurfPoint();
            if (point == null)
            {
                return;
            }

            AudioSource voice = _wavePool[_next];
            _next = (_next + 1) % _wavePool.Length;
            voice.transform.position = point.position + new Vector3(Random.Range(-3f, 3f), 0f, Random.Range(-3f, 3f));
            voice.pitch = Random.Range(0.86f, 1.06f);
            voice.PlayOneShot(_waves[Random.Range(0, _waves.Length)], _waveVolume * Random.Range(0.7f, 1f));
        }

        Transform PickSurfPoint()
        {
            Vector3 ear = Listener();
            float total = 0f;
            for (int i = 0; i < _surfPoints.Length; i++)
            {
                total += Weight(_surfPoints[i], ear);
            }

            float roll = Random.value * total;
            for (int i = 0; i < _surfPoints.Length; i++)
            {
                roll -= Weight(_surfPoints[i], ear);
                if (roll <= 0f)
                {
                    return _surfPoints[i];
                }
            }

            return _surfPoints[_surfPoints.Length - 1];
        }

        static float Weight(Transform point, Vector3 ear)
        {
            if (point == null)
            {
                return 0f;
            }

            float distance = Vector3.Distance(point.position, ear);
            return 1f / (1f + (distance * distance / 900f));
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
