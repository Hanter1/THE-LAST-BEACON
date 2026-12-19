using System;
using TheLastBeacon.Domain.Combat;
using UnityEngine;
using UnityEngine.UI;

namespace TheLastBeacon.Presentation.UI
{
    /// <summary>
    /// Screen readout of one <see cref="CombatActor"/>: health and stamina bars, each with
    /// a pale trail for what was just lost. Health pulses when low, and its bar grows longer
    /// as maximum health is raised. Bars are assigned by the composition root. There is
    /// nothing to drag in the Inspector.
    /// </summary>
    public sealed class PlayerVitalsView : MonoBehaviour
    {
        const float LowHealth = 0.25f;
        const float GrowPerSecond = 300f;

        static readonly Color RefillColor = new Color(1f, 0.78f, 0.4f, 1f);

        CombatActor _actor;
        Trail _health;
        Trail _stamina;
        Color _healthColor;
        RectTransform[] _healthParts;
        float[] _partPadding;
        float _baseWidth;
        float _baseMaximum;
        float _width;
        float _glow;
        bool _ready;

        public float HealthFill
        {
            get { return _health != null ? _health.Fill.fillAmount : 0f; }
        }

        public float HealthWidth
        {
            get { return _width; }
        }

        /// <summary>
        /// The health bar's parts keep their extra width over the fill; the fill is
        /// <paramref name="baseWidth"/> at <paramref name="baseMaximum"/> health and grows in proportion.
        /// </summary>
        public void BindHealthLength(RectTransform[] parts, float baseWidth, float baseMaximum)
        {
            _healthParts = parts ?? throw new ArgumentNullException(nameof(parts));
            _baseWidth = baseWidth;
            _baseMaximum = baseMaximum;
            _width = baseWidth;
            _partPadding = new float[parts.Length];
            for (int i = 0; i < parts.Length; i++)
            {
                _partPadding[i] = parts[i].sizeDelta.x - baseWidth;
            }
        }

        public float StaminaFill
        {
            get { return _stamina != null ? _stamina.Fill.fillAmount : 0f; }
        }

        public void Initialize(
            CombatActor actor,
            Image healthFill,
            Image healthTrail,
            Image staminaFill,
            Image staminaTrail)
        {
            _actor = actor ?? throw new ArgumentNullException(nameof(actor));
            _health = new Trail(healthFill, healthTrail, 0.7f, 0.6f);
            _stamina = new Trail(staminaFill, staminaTrail, 0.25f, 1.4f);
            _healthColor = healthFill.color;
            _health.Snap(Ratio(actor.Health.Current, actor.Health.Maximum));
            _stamina.Snap(Ratio(actor.Stamina.Current, actor.Stamina.Maximum));
            _ready = true;
        }

        void Update()
        {
            if (!_ready)
            {
                throw new InvalidOperationException("PlayerVitalsView is not initialized.");
            }

            float health = Ratio(_actor.Health.Current, _actor.Health.Maximum);
            _health.Tick(health, Time.deltaTime);
            _stamina.Tick(Ratio(_actor.Stamina.Current, _actor.Stamina.Maximum), Time.deltaTime);

            float pulse = health > 0f && health < LowHealth ? 0.5f + (0.5f * Mathf.Sin(Time.time * 6f)) : 0f;
            Color color = Color.Lerp(_healthColor, new Color(1f, 0.35f, 0.28f, 1f), pulse * 0.6f);
            _glow = Mathf.MoveTowards(_glow, _health.Refilling ? 1f : 0f, Time.deltaTime / (_health.Refilling ? 0.15f : 0.6f));
            _health.Fill.color = Color.Lerp(color, RefillColor, _glow * 0.75f);
            Lengthen();
        }

        void Lengthen()
        {
            if (_healthParts == null || _baseMaximum <= 0f)
            {
                return;
            }

            float target = _baseWidth * (_actor.Health.Maximum / _baseMaximum);
            if (Mathf.Approximately(_width, target))
            {
                return;
            }

            _width = Mathf.MoveTowards(_width, target, GrowPerSecond * Time.deltaTime);
            for (int i = 0; i < _healthParts.Length; i++)
            {
                Vector2 size = _healthParts[i].sizeDelta;
                size.x = _width + _partPadding[i];
                _healthParts[i].sizeDelta = size;
            }
        }

        static float Ratio(float current, float maximum)
        {
            return maximum > 0f ? Mathf.Clamp01(current / maximum) : 0f;
        }

        sealed class Trail
        {
            const float RefillJump = 0.02f;
            const float RefillSpeed = 0.9f;

            readonly float _hold;
            readonly float _speed;
            float _value;
            float _shown;
            float _trail;
            float _releaseAt;

            public Trail(Image fill, Image trail, float hold, float speed)
            {
                Fill = fill ?? throw new ArgumentNullException(nameof(fill));
                Back = trail ?? throw new ArgumentNullException(nameof(trail));
                _hold = hold;
                _speed = speed;
            }

            public Image Fill { get; }

            /// <summary>True while a large gain, such as resting, is still filling in.</summary>
            public bool Refilling { get; private set; }

            Image Back { get; }

            public void Snap(float value)
            {
                _value = value;
                _shown = value;
                _trail = value;
                Refilling = false;
                Apply();
            }

            public void Tick(float value, float deltaTime)
            {
                if (value < _value - 0.0001f)
                {
                    _releaseAt = Time.time + _hold;
                }

                if (value > _shown + RefillJump)
                {
                    Refilling = true;
                }

                _value = value;
                _shown = Refilling ? Mathf.Min(Mathf.MoveTowards(_shown, value, RefillSpeed * deltaTime), value) : value;
                if (_shown >= value - 0.0001f)
                {
                    Refilling = false;
                }

                if (Time.time >= _releaseAt)
                {
                    _trail = Mathf.MoveTowards(_trail, _shown, _speed * deltaTime);
                }

                _trail = Mathf.Max(_trail, _shown);
                Apply();
            }

            void Apply()
            {
                Fill.fillAmount = _shown;
                Back.fillAmount = _trail;
            }
        }
    }
}
