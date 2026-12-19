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

        void OnEnable()
        {
            // Keep displaced crests visible when the flat mesh is below the frustum.
            if (TryGetComponent<MeshRenderer>(out var water))
            {
                Bounds bounds = water.localBounds;
                bounds.extents = new Vector3(bounds.extents.x, 1.5f, bounds.extents.z);
                water.localBounds = bounds;
            }
        }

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
