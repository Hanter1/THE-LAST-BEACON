using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace TheLastBeacon.Presentation.World
{
    /// <summary>
    /// Overcast fog and ambient colour for an authored shore scene.
    /// Each scene stores its own RenderSettings, so the prototype arena is left alone
    /// when that scene is opened.
    /// </summary>
    public sealed class ShoreAtmosphere : MonoBehaviour
    {
        [SerializeField] Color _fogColor = new Color(0.50f, 0.55f, 0.62f, 1f);
        [SerializeField] float _fogDensity = 0.0058f;
        [SerializeField] Color _skyColor = new Color(0.46f, 0.52f, 0.58f, 1f);
        [SerializeField] Color _equatorColor = new Color(0.32f, 0.34f, 0.36f, 1f);
        [SerializeField] Color _groundColor = new Color(0.16f, 0.16f, 0.15f, 1f);
        [SerializeField] Material _skybox;

        BeaconKindling _beacon;
        Light _sun;
        Color _overcastSun;
        float _overcastIntensity;
        float _daybreak;
        ShoreWeather _weather;

        public void BindBeacon(BeaconKindling beacon)
        {
            RestoreOvercast();
            _beacon = beacon;
        }

        void FindSun()
        {
            Transform sun = transform.parent?.Find("DirectionalLight");
            _sun = sun != null ? sun.GetComponent<Light>() : null;
            if (_sun != null)
            {
                _overcastSun = _sun.color;
                _overcastIntensity = _sun.intensity;
            }
        }

        void LateUpdate()
        {
            if (_weather == null)
                return;

            _weather.Tick(Time.deltaTime, _beacon != null && _beacon.IsInside ? null : Camera.main);
            // Let the lantern catch first. Its initial flicker must not flash the landscape.
            // A restored beacon already has full glow on its first frame.
            float daylight = _beacon != null && _beacon.IsLit
                ? Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.36f, 1f, _beacon.Glow))
                : 0f;
            ApplyLighting(daylight, _weather.Cloud, _weather.Flash);
        }

        void OnDisable()
        {
            RestoreOvercast();
            _weather?.Release();
            _weather = null;
        }

        void RestoreOvercast()
        {
            if (_daybreak > 0f || _weather != null)
            {
                ApplyLighting(0f, 0f, 0f);
            }
        }

        void ApplyLighting(float amount, float cloud, float flash)
        {
            _daybreak = amount;
            RenderSettings.fogDensity = _fogDensity * Mathf.Lerp(1f, 0.65f, amount) * Mathf.Lerp(1f, 1.5f, cloud);
            RenderSettings.fogColor = Color.Lerp(Color.Lerp(_fogColor, new Color(0.57f, 0.53f, 0.49f), amount),
                new Color(0.30f, 0.35f, 0.43f), cloud * 0.78f);
            RenderSettings.ambientEquatorColor = Color.Lerp(_equatorColor, new Color(0.43f, 0.38f, 0.35f), amount);
            if (_sun != null)
            {
                Color daylight = Color.Lerp(_overcastSun, new Color(1f, 0.79f, 0.55f), amount);
                _sun.color = Color.Lerp(daylight, new Color(0.72f, 0.80f, 0.97f), cloud * 0.85f);
                _sun.intensity = _overcastIntensity * Mathf.Lerp(1f, 1.42f, amount) * Mathf.Lerp(1f, 0.57f, cloud) + flash;
            }
        }

        public Color FogColor
        {
            get { return _fogColor; }
        }

        void OnEnable()
        {
            Apply();
            FindSun();
            if (UnityEngine.Application.isPlaying)
                _weather = new ShoreWeather(transform);
        }

        public void Apply()
        {
            RenderSettings.skybox = _skybox;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = _skyColor;
            RenderSettings.ambientEquatorColor = _equatorColor;
            RenderSettings.ambientGroundColor = _groundColor;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogColor = _fogColor;
            RenderSettings.fogDensity = _fogDensity;

            Camera camera = Camera.main;
            if (camera != null)
            {
                camera.clearFlags = _skybox != null
                    ? CameraClearFlags.Skybox
                    : CameraClearFlags.SolidColor;
                camera.backgroundColor = _fogColor;
                UniversalAdditionalCameraData data = camera.GetUniversalAdditionalCameraData();
                if (data != null)
                {
                    data.renderPostProcessing = true;
                }
            }
        }
    }
}
