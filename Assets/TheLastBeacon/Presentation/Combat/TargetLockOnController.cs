using System;
using System.Collections.Generic;
using TheLastBeacon.Domain.Combat;
using UnityEngine;

namespace TheLastBeacon.Presentation.Combat
{
    /// <summary>
    /// Measures registered <see cref="ILockableTarget"/> objects and asks
    /// <see cref="LockOnSelector"/> which id to keep. It does not rotate the camera
    /// and it does not start attacks.
    /// </summary>
    public sealed class TargetLockOnController : MonoBehaviour
    {
        readonly List<ILockableTarget> _targets = new List<ILockableTarget>();
        readonly List<LockOnCandidate> _candidates = new List<LockOnCandidate>();
        LockOnTuning _tuning;
        Transform _view;
        int _playerLayer = -1;
        int _currentId;
        float _switchCooldown;
        bool _ready;

        public bool IsLocked
        {
            get { return _currentId > 0; }
        }

        public int CurrentId
        {
            get { return _currentId; }
        }

        public WorldPoint Focus { get; private set; }

        public void Initialize(LockOnTuning tuning, Transform view, int playerLayer)
        {
            if (tuning == null)
            {
                throw new ArgumentNullException(nameof(tuning));
            }

            if (view == null)
            {
                throw new ArgumentNullException(nameof(view));
            }

            _tuning = tuning;
            _view = view;
            _playerLayer = playerLayer;
            _ready = true;
        }

        public void Clear()
        {
            _currentId = 0;
            if (_view != null)
            {
                Focus = new WorldPoint(_view.position.x, _view.position.y, _view.position.z);
            }
        }

        public void Register(ILockableTarget target)
        {
            if (target == null)
            {
                throw new ArgumentNullException(nameof(target));
            }

            _targets.Add(target);
        }

        public void Tick(bool togglePressed, float lookX)
        {
            if (!_ready)
            {
                throw new InvalidOperationException("Target lock-on is not initialized.");
            }

            if (_switchCooldown > 0f)
            {
                _switchCooldown -= Time.deltaTime;
                if (_switchCooldown < 0f)
                {
                    _switchCooldown = 0f;
                }
            }

            BuildCandidates();
            bool locked = _currentId > 0;
            int direction = 0;
            if (locked && !togglePressed && _switchCooldown <= 0f)
            {
                float magnitude = lookX < 0f ? -lookX : lookX;
                if (magnitude >= _tuning.SwitchSensitivity && lookX != 0f)
                {
                    direction = lookX > 0f ? 1 : -1;
                    _switchCooldown = 0.28f;
                }
            }

            _currentId = LockOnSelector.Evaluate(
                _tuning,
                _currentId,
                togglePressed && !locked,
                togglePressed && locked,
                direction,
                _candidates.ToArray());
            Focus = FocusOf(_currentId);
        }

        void BuildCandidates()
        {
            _candidates.Clear();
            Vector3 origin = _view.position;
            Vector3 forward = _view.forward;
            forward.y = 0f;
            if (forward.sqrMagnitude < 0.0001f)
            {
                forward = Vector3.forward;
            }

            forward.Normalize();
            int mask = ~0;
            if (_playerLayer >= 0)
            {
                mask = ~(1 << _playerLayer);
            }

            for (int i = 0; i < _targets.Count; i++)
            {
                ILockableTarget target = _targets[i];
                if (target == null)
                {
                    continue;
                }

                WorldPoint point = target.Position;
                var world = new Vector3(point.X, point.Y, point.Z);
                Vector3 offset = world - origin;
                offset.y = 0f;
                float distance = offset.magnitude;
                float angle = 0f;
                if (distance > 0.0001f)
                {
                    angle = Vector3.SignedAngle(forward, offset.normalized, Vector3.up);
                }

                bool visible = target.IsAlive && CanSee(origin, world, mask);
                _candidates.Add(new LockOnCandidate(
                    target.TargetId,
                    target.IsAlive,
                    visible,
                    distance,
                    angle));
            }
        }

        static bool CanSee(Vector3 origin, Vector3 point, int mask)
        {
            Vector3 delta = point - origin;
            float length = delta.magnitude;
            if (length < 0.05f)
            {
                return true;
            }

            return !Physics.Raycast(
                origin,
                delta / length,
                length - 0.05f,
                mask,
                QueryTriggerInteraction.Ignore);
        }

        WorldPoint FocusOf(int id)
        {
            if (id <= 0)
            {
                return new WorldPoint(_view.position.x, _view.position.y, _view.position.z);
            }

            for (int i = 0; i < _targets.Count; i++)
            {
                ILockableTarget target = _targets[i];
                if (target != null && target.TargetId == id)
                {
                    return target.Position;
                }
            }

            return new WorldPoint(_view.position.x, _view.position.y, _view.position.z);
        }
    }
}
