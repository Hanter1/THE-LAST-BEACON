using UnityEngine;

namespace TheLastBeacon.Presentation.World
{
    /// <summary>
    /// Visual pulse on the bonfire light. It does not move the checkpoint or change rest.
    /// </summary>
    public sealed class CampfireFlicker : MonoBehaviour
    {
        Light _light;
        float _baseIntensity;

        void Awake()
        {
            _light = GetComponent<Light>();
            if (_light != null)
            {
                _baseIntensity = _light.intensity;
            }
        }

        void Update()
        {
            if (_light == null)
            {
                return;
            }

            float slow = Mathf.PerlinNoise(Time.time * 2.6f, 0.37f);
            float fast = Mathf.PerlinNoise(0.18f, Time.time * 7.5f);
            _light.intensity = _baseIntensity * Mathf.Lerp(0.68f, 1.22f, slow) * Mathf.Lerp(0.9f, 1.08f, fast);
        }
    }
}
