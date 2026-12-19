using System;
using System.Collections.Generic;
using TheLastBeacon.Presentation.Audio;
using UnityEngine;

namespace TheLastBeacon.Presentation.World
{
    /// <summary>
    /// Bushes and grass lean away from a body moving through them and spring back with a few
    /// fading wobbles. Only the plant's rotation around its base changes, and only while playing;
    /// a plant left alone returns exactly to the rotation it was dressed with.
    /// </summary>
    public sealed class FoliageSway : MonoBehaviour
    {
        const float Stiffness = 60f;
        const float Damping = 3.5f;
        const float BushPush = 90f;
        const float GrassPush = 150f;
        const float BushMaxTilt = 7f;
        const float GrassMaxTilt = 12f;
        const float MinSpeed = 0.5f;
        const float MaxSpeed = 20f;

        readonly Dictionary<int, Wobble> _wobbles = new Dictionary<int, Wobble>();
        readonly List<int> _touching = new List<int>();
        readonly List<int> _settled = new List<int>();
        readonly List<(Transform Stem, Quaternion Rotation)> _windPoses = new List<(Transform, Quaternion)>();
        static readonly int WeatherId = Shader.PropertyToID("_ShoreWeather");
        ShoreFoliage _foliage;
        Transform[] _bodies;
        Vector3[] _lastPositions;

        public int Swaying
        {
            get { return _wobbles.Count; }
        }

        /// <summary>Null when the scene has no plants.</summary>
        public static FoliageSway Create(Transform parent, IReadOnlyList<Transform> bodies)
        {
            if (parent == null)
            {
                throw new ArgumentNullException(nameof(parent));
            }

            if (bodies == null)
            {
                throw new ArgumentNullException(nameof(bodies));
            }

            ShoreFoliage foliage = ShoreFoliage.Collect();
            if (foliage == null)
            {
                return null;
            }

            var item = new GameObject("FoliageSway");
            item.transform.SetParent(parent, false);
            var sway = item.AddComponent<FoliageSway>();
            sway._foliage = foliage;
            sway._bodies = new Transform[bodies.Count];
            sway._lastPositions = new Vector3[bodies.Count];
            for (int i = 0; i < bodies.Count; i++)
            {
                sway._bodies[i] = bodies[i] ?? throw new ArgumentNullException(nameof(bodies));
                sway._lastPositions[i] = bodies[i].position;
            }

            return sway;
        }

        void Update()
        {
            float deltaTime = Time.deltaTime;
            if (deltaTime <= 0f)
            {
                return;
            }

            RestoreWindPoses();
            for (int i = 0; i < _bodies.Length; i++)
            {
                Push(i, deltaTime);
            }

            Settle(deltaTime);
            ApplyWind();
        }

        void OnDisable()
        {
            RestoreWindPoses();
        }

        void RestoreWindPoses()
        {
            foreach (var pose in _windPoses)
            {
                if (pose.Stem != null)
                    pose.Stem.rotation = pose.Rotation;
            }
            _windPoses.Clear();
        }

        void ApplyWind()
        {
            Vector4 weather = Shader.GetGlobalVector(WeatherId);
            Camera camera = Camera.main;
            if (weather.x <= 0.001f || camera == null)
                return;

            Vector3 eye = camera.transform.position;
            Vector3 axis = Vector3.Cross(Vector3.up, ShoreWeather.WindDirection);
            for (int i = 0; i < _foliage.Count; i++)
            {
                Transform stem = _foliage.BodyOf(i);
                if (stem == null || (stem.position - eye).sqrMagnitude > 1600f)
                    continue;

                float ripple = 0.6f + 0.4f * Mathf.Sin(Time.time * 4.9f - Vector3.Dot(stem.position, ShoreWeather.WindDirection) * 0.51f);
                float limit = _foliage.KindOf(i) == FoliageKind.Bush ? 4f : 8f;
                float tilt = limit * (weather.x * 0.18f + weather.z * ripple);
                Quaternion rotation = stem.rotation;
                _windPoses.Add((stem, rotation));
                stem.rotation = Quaternion.AngleAxis(tilt, axis) * rotation;
            }
        }

        void Push(int index, float deltaTime)
        {
            Transform body = _bodies[index];
            if (body == null || !body.gameObject.activeInHierarchy)
            {
                return;
            }

            Vector3 position = body.position;
            Vector3 travel = position - _lastPositions[index];
            _lastPositions[index] = position;
            travel.y = 0f;
            float speed = travel.magnitude / deltaTime;
            if (speed < MinSpeed || speed > MaxSpeed)
            {
                return;
            }

            _foliage.Touching(position, _touching);
            if (_touching.Count == 0)
            {
                return;
            }

            Vector3 lean = Vector3.Cross(Vector3.up, travel / travel.magnitude);
            for (int i = 0; i < _touching.Count; i++)
            {
                int plant = _touching[i];
                if (!_wobbles.TryGetValue(plant, out Wobble wobble))
                {
                    Transform stem = _foliage.BodyOf(plant);
                    wobble = new Wobble(stem, stem.rotation, _foliage.KindOf(plant) == FoliageKind.Bush);
                    _wobbles[plant] = wobble;
                }

                wobble.Velocity += lean * (wobble.Bush ? BushPush : GrassPush) * Mathf.Min(speed, 6f) * deltaTime;
            }
        }

        void Settle(float deltaTime)
        {
            _settled.Clear();
            foreach (KeyValuePair<int, Wobble> pair in _wobbles)
            {
                Wobble wobble = pair.Value;
                if (wobble.Stem == null)
                {
                    _settled.Add(pair.Key);
                    continue;
                }

                Vector3 pull = (-Stiffness * wobble.Tilt) - (Damping * wobble.Velocity);
                wobble.Velocity += pull * deltaTime;
                wobble.Tilt = Vector3.ClampMagnitude(wobble.Tilt + (wobble.Velocity * deltaTime), wobble.Bush ? BushMaxTilt : GrassMaxTilt);
                float angle = wobble.Tilt.magnitude;
                if (angle < 0.05f && wobble.Velocity.magnitude < 0.2f)
                {
                    wobble.Stem.rotation = wobble.Rest;
                    _settled.Add(pair.Key);
                    continue;
                }

                wobble.Stem.rotation = Quaternion.AngleAxis(angle, wobble.Tilt / angle) * wobble.Rest;
            }

            for (int i = 0; i < _settled.Count; i++)
            {
                _wobbles.Remove(_settled[i]);
            }
        }

        sealed class Wobble
        {
            public Wobble(Transform stem, Quaternion rest, bool bush)
            {
                Stem = stem;
                Rest = rest;
                Bush = bush;
            }

            public Transform Stem { get; }

            public Quaternion Rest { get; }

            public bool Bush { get; }

            public Vector3 Tilt { get; set; }

            public Vector3 Velocity { get; set; }
        }
    }
}
