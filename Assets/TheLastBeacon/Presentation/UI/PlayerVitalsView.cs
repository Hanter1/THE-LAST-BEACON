using System;
using TheLastBeacon.Domain.Combat;
using UnityEngine;
using UnityEngine.UI;

namespace TheLastBeacon.Presentation.UI
{
    /// <summary>
    /// Screen readout of one <see cref="CombatActor"/>. Bars and labels are assigned
    /// by the composition root. There is nothing to drag in the Inspector.
    /// </summary>
    public sealed class PlayerVitalsView : MonoBehaviour
    {
        CombatActor _actor;
        Image _healthFill;
        Image _staminaFill;
        Text _healthLabel;
        Text _staminaLabel;
        bool _ready;

        public void Initialize(
            CombatActor actor,
            Image healthFill,
            Image staminaFill,
            Text healthLabel,
            Text staminaLabel)
        {
            if (actor == null)
            {
                throw new ArgumentNullException(nameof(actor));
            }

            if (healthFill == null)
            {
                throw new ArgumentNullException(nameof(healthFill));
            }

            if (staminaFill == null)
            {
                throw new ArgumentNullException(nameof(staminaFill));
            }

            if (healthLabel == null)
            {
                throw new ArgumentNullException(nameof(healthLabel));
            }

            if (staminaLabel == null)
            {
                throw new ArgumentNullException(nameof(staminaLabel));
            }

            _actor = actor;
            _healthFill = healthFill;
            _staminaFill = staminaFill;
            _healthLabel = healthLabel;
            _staminaLabel = staminaLabel;
            _ready = true;
            Refresh();
        }

        void Update()
        {
            if (!_ready)
            {
                throw new InvalidOperationException("PlayerVitalsView is not initialized.");
            }

            Refresh();
        }

        void Refresh()
        {
            _healthFill.fillAmount = Ratio(_actor.Health.Current, _actor.Health.Maximum);
            _staminaFill.fillAmount = Ratio(_actor.Stamina.Current, _actor.Stamina.Maximum);
            _healthLabel.text = "Health  " + Amount(_actor.Health.Current) + " / " + Amount(_actor.Health.Maximum);
            _staminaLabel.text = "Stamina  " + Amount(_actor.Stamina.Current) + " / " + Amount(_actor.Stamina.Maximum);
        }

        static float Ratio(float current, float maximum)
        {
            if (maximum <= 0f)
            {
                return 0f;
            }

            float ratio = current / maximum;
            if (ratio < 0f)
            {
                return 0f;
            }

            if (ratio > 1f)
            {
                return 1f;
            }

            return ratio;
        }

        static int Amount(float value)
        {
            return Mathf.RoundToInt(value);
        }
    }
}
