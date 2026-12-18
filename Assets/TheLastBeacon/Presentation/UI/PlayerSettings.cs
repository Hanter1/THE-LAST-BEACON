using UnityEngine;

namespace TheLastBeacon.Presentation.UI
{
    /// <summary>
    /// The player's volume and mouse sensitivity, kept in PlayerPrefs between runs.
    /// </summary>
    public static class PlayerSettings
    {
        public const float MinLookScale = 0.3f;
        public const float MaxLookScale = 3f;

        const string VolumeKey = "TheLastBeacon.Volume";
        const string LookScaleKey = "TheLastBeacon.LookScale";

        public static float Volume
        {
            get { return Mathf.Clamp01(PlayerPrefs.GetFloat(VolumeKey, 1f)); }
            set { PlayerPrefs.SetFloat(VolumeKey, Mathf.Clamp01(value)); }
        }

        public static float LookScale
        {
            get { return Mathf.Clamp(PlayerPrefs.GetFloat(LookScaleKey, 1f), MinLookScale, MaxLookScale); }
            set { PlayerPrefs.SetFloat(LookScaleKey, Mathf.Clamp(value, MinLookScale, MaxLookScale)); }
        }

        public static void Save()
        {
            PlayerPrefs.Save();
        }
    }
}
