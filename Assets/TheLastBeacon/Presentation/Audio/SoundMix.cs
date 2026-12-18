using System.Collections.Generic;
using UnityEngine;

namespace TheLastBeacon.Presentation.Audio
{
    /// <summary>
    /// Music and effects levels without a mixer. Every loaded AudioSource counts as an
    /// effect: <see cref="Refresh"/> remembers its authored volume once and scales it.
    /// Sources that drive their own volume register through <see cref="Manage"/> and
    /// multiply by <see cref="Music"/> or <see cref="Effects"/> themselves.
    /// </summary>
    public static class SoundMix
    {
        static readonly Dictionary<AudioSource, float> Authored = new Dictionary<AudioSource, float>();
        static readonly HashSet<AudioSource> Managed = new HashSet<AudioSource>();
        static readonly List<AudioSource> Gone = new List<AudioSource>();

        public static float Music { get; private set; } = 1f;

        public static float Effects { get; private set; } = 1f;

        public static void Manage(AudioSource source)
        {
            if (source != null)
            {
                Managed.Add(source);
            }
        }

        public static void Set(float music, float effects)
        {
            Music = Mathf.Clamp01(music);
            Effects = Mathf.Clamp01(effects);
            Refresh();
        }

        public static void Refresh()
        {
            Gone.Clear();
            foreach (KeyValuePair<AudioSource, float> pair in Authored)
            {
                if (pair.Key == null)
                {
                    Gone.Add(pair.Key);
                }
            }

            for (int i = 0; i < Gone.Count; i++)
            {
                Authored.Remove(Gone[i]);
            }

            Managed.RemoveWhere(source => source == null);
            foreach (AudioSource source in Object.FindObjectsByType<AudioSource>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (Managed.Contains(source))
                {
                    continue;
                }

                if (!Authored.TryGetValue(source, out float authored))
                {
                    authored = source.volume;
                    Authored[source] = authored;
                }

                source.volume = authored * Effects;
            }
        }
    }
}
