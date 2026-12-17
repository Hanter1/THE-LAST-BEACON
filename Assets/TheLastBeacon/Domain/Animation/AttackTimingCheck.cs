using System;
using System.Globalization;
using TheLastBeacon.Domain.Combat;

namespace TheLastBeacon.Domain.Animation
{
    /// <summary>
    /// Compares one action profile with one clip. It does not change either of them.
    /// </summary>
    public static class AttackTimingCheck
    {
        public const float LengthTolerance = 0.02f;

        public static AttackTimingReport Compare(ActionProfile profile, AnimationClipBinding clip)
        {
            if (profile == null)
            {
                throw new ArgumentNullException(nameof(profile));
            }

            if (clip == null)
            {
                throw new ArgumentNullException(nameof(clip));
            }

            float open = profile.Startup;
            float close = profile.Startup + profile.Active;
            float total = close + profile.Recovery;
            if (!clip.IsAssigned)
            {
                return new AttackTimingReport(
                    false,
                    false,
                    total,
                    0f,
                    open,
                    close,
                    0f,
                    0f,
                    clip.Role + " has no clip.");
            }

            bool covers = clip.LengthSeconds + LengthTolerance >= close;
            float openNormalized = Clamp01(open / clip.LengthSeconds);
            float closeNormalized = Clamp01(close / clip.LengthSeconds);
            string note;
            if (!covers)
            {
                note = clip.ClipName
                    + " is "
                    + Format(clip.LengthSeconds)
                    + " s. The active window ends at "
                    + Format(close)
                    + " s, so the clip ends before that window closes.";
            }
            else if (Math.Abs(clip.LengthSeconds - total) > LengthTolerance)
            {
                note = clip.ClipName
                    + " is "
                    + Format(clip.LengthSeconds)
                    + " s and the action is "
                    + Format(total)
                    + " s. The hit window fits. The state ends with the action, so the clip can be cut or can hold.";
            }
            else
            {
                note = clip.ClipName + " matches the action length.";
            }

            return new AttackTimingReport(
                true,
                covers,
                total,
                clip.LengthSeconds,
                open,
                close,
                openNormalized,
                closeNormalized,
                note);
        }

        static float Clamp01(float value)
        {
            if (value < 0f)
            {
                return 0f;
            }

            if (value > 1f)
            {
                return 1f;
            }

            return value;
        }

        static string Format(float value)
        {
            return value.ToString("0.000", CultureInfo.InvariantCulture);
        }
    }

    public sealed class AttackTimingReport
    {
        public AttackTimingReport(
            bool clipAssigned,
            bool coversActiveWindow,
            float profileTotal,
            float clipLength,
            float openSeconds,
            float closeSeconds,
            float openNormalized,
            float closeNormalized,
            string note)
        {
            ClipAssigned = clipAssigned;
            CoversActiveWindow = coversActiveWindow;
            ProfileTotal = profileTotal;
            ClipLength = clipLength;
            OpenSeconds = openSeconds;
            CloseSeconds = closeSeconds;
            OpenNormalized = openNormalized;
            CloseNormalized = closeNormalized;
            Note = note;
        }

        public bool ClipAssigned { get; }

        public bool CoversActiveWindow { get; }

        public float ProfileTotal { get; }

        public float ClipLength { get; }

        public float OpenSeconds { get; }

        public float CloseSeconds { get; }

        public float OpenNormalized { get; }

        public float CloseNormalized { get; }

        public string Note { get; }
    }
}
