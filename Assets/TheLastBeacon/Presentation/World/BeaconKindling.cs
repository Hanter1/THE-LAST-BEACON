using System;
using System.Collections.Generic;
using TheLastBeacon.Application.Input;
using TheLastBeacon.Presentation.Audio;
using TheLastBeacon.Presentation.Player;
using TheLastBeacon.Presentation.UI;
using UnityEngine;

namespace TheLastBeacon.Presentation.World
{
    /// <summary>
    /// The lighthouse stays dark while the guard holds the shore. Once he has fallen, the
    /// interact button at the foot of the tower kindles it: the lantern, windows and light
    /// swell back and the beam returns over the sea. Glow is switched per renderer, so the
    /// shared materials are never edited.
    /// </summary>
    public sealed class BeaconKindling : MonoBehaviour
    {
        public const float Range = 3.2f;
        const float KindleSeconds = 3.5f;
        const string ColdLine = "The beacon lies cold";
        const string KindleLine = "E  Kindle the beacon";

        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
        static readonly int IntensityId = Shader.PropertyToID("_Intensity");

        ThirdPersonPlayer _player;
        IPlayerInput _input;
        BonfirePromptView _prompt;
        EncounterScreens _titles;
        Func<bool> _guardFallen;
        Renderer[] _glowing;
        Color[] _emission;
        Renderer[] _beams;
        float[] _beamIntensity;
        Light _light;
        float _lightIntensity;
        AudioSource _audio;
        MaterialPropertyBlock _block;
        float _kindleAt = -1f;

        /// <summary>Raised when the player kindles the beacon, not when a save lights it.</summary>
        public event Action Kindled;

        public bool IsLit { get; private set; }

        public bool IsNear { get; private set; }

        /// <summary>0 while dark, 1 once fully lit.</summary>
        public float Glow { get; private set; }

        public string Prompt
        {
            get { return _prompt.Message; }
        }

        public static BeaconKindling Create(
            Transform parent,
            Transform lighthouse,
            Vector3 door,
            ThirdPersonPlayer player,
            IPlayerInput input,
            EncounterScreens titles,
            Func<bool> guardFallen)
        {
            if (lighthouse == null)
            {
                throw new ArgumentNullException(nameof(lighthouse));
            }

            var item = new GameObject("BeaconKindling");
            item.transform.SetParent(parent, false);
            item.transform.position = door;
            var beacon = item.AddComponent<BeaconKindling>();
            beacon._player = player ?? throw new ArgumentNullException(nameof(player));
            beacon._input = input ?? throw new ArgumentNullException(nameof(input));
            beacon._titles = titles;
            beacon._guardFallen = guardFallen ?? throw new ArgumentNullException(nameof(guardFallen));
            beacon._prompt = BonfirePromptView.Create(item.transform);
            beacon._block = new MaterialPropertyBlock();
            beacon.Gather(lighthouse);
            beacon._audio = item.AddComponent<AudioSource>();
            beacon._audio.clip = Resources.Load<AudioClip>("WorldAudio/BeaconKindle");
            beacon._audio.playOnAwake = false;
            beacon._audio.spatialBlend = 0f;
            beacon.Apply(0f);
            return beacon;
        }

        public void Kindle()
        {
            if (IsLit)
            {
                return;
            }

            IsLit = true;
            _kindleAt = Time.time;
            if (_titles != null)
            {
                _titles.Announce("BEACON REKINDLED", EncounterScreens.KindleColor, 1.4f);
            }

            if (_audio.clip != null)
            {
                _audio.volume = SoundMix.Effects;
                _audio.Play();
            }

            Kindled?.Invoke();
        }

        /// <summary>A beacon lit in an earlier run burns from the start, without the ceremony.</summary>
        public void LightAtOnce()
        {
            IsLit = true;
            _kindleAt = -1f;
            Apply(1f);
        }

        void Update()
        {
            IsNear = WithinRange();
            bool fallen = _guardFallen();
            if (IsNear && !IsLit && fallen && _input.InteractPressed && !_player.Combat.IsDead)
            {
                Kindle();
            }

            _prompt.SetMessage(IsNear && !IsLit ? (fallen ? KindleLine : ColdLine) : string.Empty);
            if (_kindleAt >= 0f)
            {
                float t = (Time.time - _kindleAt) / KindleSeconds;
                if (t >= 1f)
                {
                    _kindleAt = -1f;
                    Apply(1f);
                }
                else
                {
                    float flicker = t < 0.4f ? 0.75f + (0.25f * Mathf.Sin(Time.time * 37f)) : 1f;
                    Apply(Mathf.SmoothStep(0f, 1f, t) * flicker);
                }
            }
        }

        bool WithinRange()
        {
            Vector3 delta = _player.transform.position - transform.position;
            float vertical = Mathf.Abs(delta.y);
            delta.y = 0f;
            return delta.magnitude <= Range && vertical <= Range;
        }

        void Gather(Transform lighthouse)
        {
            var glowing = new List<Renderer>();
            var emission = new List<Color>();
            var beams = new List<Renderer>();
            var intensity = new List<float>();
            foreach (Renderer renderer in lighthouse.GetComponentsInChildren<Renderer>(true))
            {
                Material material = renderer.sharedMaterial;
                if (material == null)
                {
                    continue;
                }

                if (material.HasProperty(IntensityId) && renderer.GetComponentInParent<BeaconSweep>() != null)
                {
                    beams.Add(renderer);
                    intensity.Add(material.GetFloat(IntensityId));
                }
                else if (material.IsKeywordEnabled("_EMISSION") && material.HasProperty(EmissionId))
                {
                    glowing.Add(renderer);
                    emission.Add(material.GetColor(EmissionId));
                }
            }

            _glowing = glowing.ToArray();
            _emission = emission.ToArray();
            _beams = beams.ToArray();
            _beamIntensity = intensity.ToArray();
            _light = lighthouse.GetComponentInChildren<Light>(true);
            _lightIntensity = _light != null ? _light.intensity : 0f;
        }

        void Apply(float glow)
        {
            Glow = glow;
            for (int i = 0; i < _glowing.Length; i++)
            {
                _glowing[i].GetPropertyBlock(_block);
                _block.SetColor(EmissionId, _emission[i] * glow);
                _glowing[i].SetPropertyBlock(_block);
            }

            for (int i = 0; i < _beams.Length; i++)
            {
                _beams[i].enabled = glow > 0.001f;
                _beams[i].GetPropertyBlock(_block);
                _block.SetFloat(IntensityId, _beamIntensity[i] * glow);
                _beams[i].SetPropertyBlock(_block);
            }

            if (_light != null)
            {
                _light.enabled = glow > 0.001f;
                _light.intensity = _lightIntensity * glow;
            }
        }
    }
}
