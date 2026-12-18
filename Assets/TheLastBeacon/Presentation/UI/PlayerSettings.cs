using UnityEngine;

namespace TheLastBeacon.Presentation.UI
{
    /// <summary>
    /// The player's volumes, mouse sensitivity and look inversion, kept in PlayerPrefs between runs.
    /// </summary>
    public static class PlayerSettings
    {
        public const float MinLookScale = 0.3f;
        public const float MaxLookScale = 3f;

        const string VolumeKey = "TheLastBeacon.Volume";
        const string MusicKey = "TheLastBeacon.MusicVolume";
        const string EffectsKey = "TheLastBeacon.EffectsVolume";
        const string LookScaleKey = "TheLastBeacon.LookScale";
        const string InvertYKey = "TheLastBeacon.InvertY";

        public static float Volume
        {
            get { return Mathf.Clamp01(PlayerPrefs.GetFloat(VolumeKey, 1f)); }
            set { PlayerPrefs.SetFloat(VolumeKey, Mathf.Clamp01(value)); }
        }

        public static float MusicVolume
        {
            get { return Mathf.Clamp01(PlayerPrefs.GetFloat(MusicKey, 1f)); }
            set { PlayerPrefs.SetFloat(MusicKey, Mathf.Clamp01(value)); }
        }

        public static float EffectsVolume
        {
            get { return Mathf.Clamp01(PlayerPrefs.GetFloat(EffectsKey, 1f)); }
            set { PlayerPrefs.SetFloat(EffectsKey, Mathf.Clamp01(value)); }
        }

        public static float LookScale
        {
            get { return Mathf.Clamp(PlayerPrefs.GetFloat(LookScaleKey, 1f), MinLookScale, MaxLookScale); }
            set { PlayerPrefs.SetFloat(LookScaleKey, Mathf.Clamp(value, MinLookScale, MaxLookScale)); }
        }

        public static bool InvertY
        {
            get { return PlayerPrefs.GetInt(InvertYKey, 0) == 1; }
            set { PlayerPrefs.SetInt(InvertYKey, value ? 1 : 0); }
        }

        public static void Save()
        {
            PlayerPrefs.Save();
        }
    }
}
