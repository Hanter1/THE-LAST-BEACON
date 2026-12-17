using UnityEngine;
using UnityEngine.Rendering;

namespace TheLastBeacon.Presentation.World
{
    /// <summary>
    /// Overcast fog and ambient colour for an authored shore scene.
    /// Each scene stores its own RenderSettings, so the prototype arena is left alone
    /// when that scene is opened.
    /// </summary>
    public sealed class ShoreAtmosphere : MonoBehaviour
    {
        [SerializeField] Color _fogColor = new Color(0.56f, 0.61f, 0.66f, 1f);
        [SerializeField] float _fogDensity = 0.0075f;
        [SerializeField] Color _skyColor = new Color(0.48f, 0.54f, 0.60f, 1f);
        [SerializeField] Color _equatorColor = new Color(0.34f, 0.36f, 0.38f, 1f);
        [SerializeField] Color _groundColor = new Color(0.17f, 0.16f, 0.15f, 1f);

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
            RenderSettings.skybox = null;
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
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = _fogColor;
            }
        }
    }
}
