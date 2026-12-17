using System;

namespace TheLastBeacon.Domain.Animation
{
    /// <summary>
    /// A clip name measured from a source file. An empty name means the slot is not connected.
    /// </summary>
    public sealed class AnimationClipBinding
    {
        public AnimationClipBinding(
            AnimationClipRole role,
            string clipName,
            float lengthSeconds,
            bool loop,
            string sourceFile)
        {
            Role = role;
            if (string.IsNullOrEmpty(clipName))
            {
                ClipName = null;
                LengthSeconds = 0f;
                Loop = false;
                SourceFile = null;
                return;
            }

            if (float.IsNaN(lengthSeconds) || float.IsInfinity(lengthSeconds) || lengthSeconds <= 0f)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(lengthSeconds),
                    lengthSeconds,
                    "A connected clip needs a positive length.");
            }

            ClipName = clipName;
            LengthSeconds = lengthSeconds;
            Loop = loop;
            SourceFile = sourceFile;
        }

        public AnimationClipRole Role { get; }

        public string ClipName { get; }

        public float LengthSeconds { get; }

        public bool Loop { get; }

        public string SourceFile { get; }

        public bool IsAssigned
        {
            get { return ClipName != null; }
        }
    }
}
