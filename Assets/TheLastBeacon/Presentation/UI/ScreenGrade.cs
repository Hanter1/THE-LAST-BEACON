using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace TheLastBeacon.Presentation.UI
{
    /// <summary>
    /// A runtime global volume whose weight is eased by a mood (death, rest, victory).
    /// The project updates camera volume stacks only when asked, so every weight change
    /// refreshes the main camera's stack here.
    /// </summary>
    public static class ScreenGrade
    {
        public static Volume Create(GameObject owner, float priority, out VolumeProfile profile)
        {
            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            Volume volume = owner.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = priority;
            volume.sharedProfile = profile;
            volume.weight = 0f;
            volume.enabled = false;
            return volume;
        }

        public static void SetWeight(Volume volume, float weight)
        {
            if (Mathf.Approximately(weight, volume.weight) && volume.enabled == weight > 0.001f)
            {
                return;
            }

            volume.weight = weight;
            volume.enabled = weight > 0.001f;
            Camera camera = Camera.main;
            if (camera != null)
            {
                camera.UpdateVolumeStack();
            }
        }
    }
}
