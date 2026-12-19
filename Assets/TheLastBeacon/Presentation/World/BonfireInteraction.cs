using System;
using TheLastBeacon.Application.Input;
using TheLastBeacon.Domain.World;
using TheLastBeacon.Presentation.Player;
using TheLastBeacon.Presentation.UI;
using UnityEngine;

namespace TheLastBeacon.Presentation.World
{
    /// <summary>
    /// Reads distance and the interact button, then asks the player to rest.
    /// The prompt view only displays the string this component chooses.
    /// </summary>
    public sealed class BonfireInteraction : MonoBehaviour
    {
        public const float Range = 2.6f;
        public const float RestMessageSeconds = 2.4f;

        ThirdPersonPlayer _player;
        IPlayerInput _input;
        RespawnSite _site;
        BonfirePromptView _prompt;
        BonfireMarker _marker;
        Light _light;
        BonfireKindle _kindle;
        EncounterScreens _titles;
        BonfireMenu _menu;
        float _baseIntensity;
        float _pulse;
        float _restRemaining;
        bool _ready;

        public bool IsNear { get; private set; }

        public bool HasRested { get; private set; }

        public void Bind(
            ThirdPersonPlayer player,
            IPlayerInput input,
            RespawnSite site,
            BonfirePromptView prompt)
        {
            if (player == null)
            {
                throw new ArgumentNullException(nameof(player));
            }

            if (input == null)
            {
                throw new ArgumentNullException(nameof(input));
            }

            if (site == null)
            {
                throw new ArgumentNullException(nameof(site));
            }

            if (prompt == null)
            {
                throw new ArgumentNullException(nameof(prompt));
            }

            _marker = GetComponent<BonfireMarker>();
            if (_marker == null)
            {
                throw new InvalidOperationException(
                    "BonfireInteraction requires a BonfireMarker on the same object.");
            }

            _player = player;
            _input = input;
            _site = site;
            _prompt = prompt;
            Transform bonfire = transform.parent;
            if (bonfire != null)
            {
                _light = bonfire.GetComponentInChildren<Light>();
                if (_light != null)
                {
                    _baseIntensity = _light.intensity;
                }
            }

            _kindle = BonfireKindle.Create(bonfire != null ? bonfire : transform);
            _ready = true;
        }

        public void BindTitles(EncounterScreens titles)
        {
            _titles = titles;
        }

        /// <summary>The page that opens after resting with the interact button.</summary>
        public void BindMenu(BonfireMenu menu)
        {
            _menu = menu;
        }

        void Update()
        {
            if (!_ready)
            {
                return;
            }

            float deltaTime = Time.deltaTime;
            IsNear = WithinRange();
            if (IsNear && _input.InteractPressed)
            {
                Rest();
                if (_menu != null)
                {
                    _menu.Open();
                }
            }

            if (_menu != null && _menu.IsOpen)
            {
                _prompt.SetMessage(string.Empty);
            }
            else if (_restRemaining > 0f)
            {
                _restRemaining -= deltaTime;
                _prompt.SetMessage("Rested");
            }
            else if (IsNear)
            {
                _prompt.SetMessage("E  Rest");
            }
            else
            {
                _prompt.SetMessage(string.Empty);
            }

            PulseLight(deltaTime);
        }

        /// <summary>A flame lit in an earlier run: no kindling title on the next rest.</summary>
        public void MarkKindled()
        {
            HasRested = true;
        }

        public void Rest()
        {
            if (!_ready)
            {
                throw new InvalidOperationException("BonfireInteraction is not bound.");
            }

            _player.RestAtBonfire(_marker.Id);
            if (!HasRested && _titles != null)
            {
                _titles.Announce("FLAME KINDLED", EncounterScreens.KindleColor, 0.5f);
            }

            HasRested = true;
            _kindle.Play();
            _restRemaining = RestMessageSeconds;
            _pulse = 1f;
            _prompt.SetMessage("Rested");
            if (_light != null)
            {
                _light.intensity = _baseIntensity * 2.6f;
            }
        }

        bool WithinRange()
        {
            Vector3 delta = _player.transform.position - transform.position;
            delta.y = 0f;
            if (delta.magnitude > Range)
            {
                return false;
            }

            float vertical = Mathf.Abs(_player.transform.position.y - transform.position.y);
            return vertical <= Range;
        }

        void PulseLight(float deltaTime)
        {
            if (_light == null)
            {
                return;
            }

            if (_pulse > 0f)
            {
                _pulse -= deltaTime / 1.2f;
                if (_pulse < 0f)
                {
                    _pulse = 0f;
                }
            }

            _light.intensity = _baseIntensity * (1f + (1.6f * _pulse));
        }
    }
}
