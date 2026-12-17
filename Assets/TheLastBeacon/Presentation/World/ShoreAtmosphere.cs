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

        public Color FogColor
        {
            get { return _fogColor; }
        }

        void OnEnable()
        {
            Apply();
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
