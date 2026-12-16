using System;

namespace TheLastBeacon.Domain.Combat
{
    /// <summary>
    /// Picks a target id from candidates the caller already measured.
    /// Zero means the lock is clear. This type does not move a camera or start an attack.
    /// </summary>
    public static class LockOnSelector
    {
        public static int Evaluate(
            LockOnTuning tuning,
            int currentId,
            bool acquire,
            bool manualRelease,
            int switchDirection,
            LockOnCandidate[] candidates)
        {
            if (tuning == null)
            {
                throw new ArgumentNullException(nameof(tuning));
            }

            if (candidates == null)
            {
                throw new ArgumentNullException(nameof(candidates));
            }

            if (switchDirection < -1 || switchDirection > 1)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(switchDirection),
                    switchDirection,
                    "Switch direction is -1, 0, or 1.");
            }

            if (manualRelease || currentId < 0)
            {
                currentId = 0;
            }

            if (currentId > 0 && !TryHold(tuning, currentId, candidates))
            {
                currentId = 0;
            }

            if (currentId > 0 && switchDirection != 0)
            {
                int switched = FindSwitch(currentId, switchDirection, tuning, candidates);
                if (switched > 0)
                {
                    currentId = switched;
                }
            }

            if (currentId == 0 && acquire && !manualRelease)
            {
                currentId = FindNearest(tuning, candidates);
            }

            return currentId;
        }

        static bool TryHold(LockOnTuning tuning, int currentId, LockOnCandidate[] candidates)
        {
            for (int i = 0; i < candidates.Length; i++)
            {
                LockOnCandidate candidate = candidates[i];
                if (candidate.Id != currentId)
                {
                    continue;
                }

                return candidate.IsAlive
                    && candidate.IsVisible
                    && InRange(tuning, candidate.Distance);
            }

            return false;
        }

        static int FindNearest(LockOnTuning tuning, LockOnCandidate[] candidates)
        {
            int bestId = 0;
            float bestDistance = float.PositiveInfinity;
            float halfFov = tuning.FieldOfViewDegrees * 0.5f;
            for (int i = 0; i < candidates.Length; i++)
            {
                LockOnCandidate candidate = candidates[i];
                if (!candidate.IsAlive || !candidate.IsVisible || !InRange(tuning, candidate.Distance))
                {
                    continue;
                }

                float angle = candidate.SignedAngleDegrees;
                if (angle < 0f)
                {
                    angle = -angle;
                }

                if (angle > halfFov)
                {
                    continue;
                }

                if (candidate.Distance < bestDistance)
                {
                    bestDistance = candidate.Distance;
                    bestId = candidate.Id;
                }
            }

            return bestId;
        }

        static int FindSwitch(
            int currentId,
            int direction,
            LockOnTuning tuning,
            LockOnCandidate[] candidates)
        {
            float currentAngle = 0f;
            bool foundCurrent = false;
            for (int i = 0; i < candidates.Length; i++)
            {
                if (candidates[i].Id == currentId)
                {
                    currentAngle = candidates[i].SignedAngleDegrees;
                    foundCurrent = true;
                    break;
                }
            }

            if (!foundCurrent)
            {
                return 0;
            }

            int bestId = 0;
            float bestDelta = float.PositiveInfinity;
            for (int i = 0; i < candidates.Length; i++)
            {
                LockOnCandidate candidate = candidates[i];
                if (candidate.Id == currentId
                    || !candidate.IsAlive
                    || !candidate.IsVisible
                    || !InRange(tuning, candidate.Distance))
                {
                    continue;
                }

                float delta = DeltaAngle(currentAngle, candidate.SignedAngleDegrees);
                if (direction > 0 && delta <= 0f)
                {
                    continue;
                }

                if (direction < 0 && delta >= 0f)
                {
                    continue;
                }

                float magnitude = delta < 0f ? -delta : delta;
                if (magnitude < bestDelta)
                {
                    bestDelta = magnitude;
                    bestId = candidate.Id;
                }
            }

            return bestId;
        }

        static bool InRange(LockOnTuning tuning, float distance)
        {
            return distance >= tuning.MinimumDistance && distance <= tuning.MaximumDistance;
        }

        static float DeltaAngle(float from, float to)
        {
            float delta = to - from;
            while (delta > 180f)
            {
                delta -= 360f;
            }

            while (delta < -180f)
            {
                delta += 360f;
            }

            return delta;
        }
    }
}
