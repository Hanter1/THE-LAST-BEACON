using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace TheLastBeacon.Presentation.World
{
    /// <summary>
    /// Asks the shore camera for a depth texture so the water can find the rocks.
    /// The arena has no water, and this does not change the shared pipeline asset.
    /// </summary>
    public sealed class ShoreWater : MonoBehaviour
    {
        Camera _camera;

        void LateUpdate()
        {
            Camera camera = Camera.main;
            if (camera == null || camera == _camera)
            {
                return;
            }

            UniversalAdditionalCameraData data = camera.GetUniversalAdditionalCameraData();
            if (data != null)
            {
                data.requiresDepthTexture = true;
            }

            _camera = camera;
        }
    }
}
