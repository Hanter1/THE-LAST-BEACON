using System;
using TheLastBeacon.Domain.Combat;
using TheLastBeacon.Presentation.Audio;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace TheLastBeacon.Presentation.UI
{
    /// <summary>
    /// Close to death: a heartbeat that quickens and grows louder as health falls, and dark
    /// red edges that throb with each beat, or hold steady when screen flashes are off.
    /// It eases away on healing or death and only reads the player.
    /// </summary>
    public sealed class LowHealthMood : MonoBehaviour
    {
        const float Threshold = 0.3f;
        const float Critical = 0.05f;
        const float SlowBeat = 1.0f;
        const float FastBeat = 0.6f;
        const float QuietBeat = 0.35f;
        const float LoudBeat = 0.85f;
        const float ThrobFade = 0.35f;
        const float EaseSeconds = 0.8f;

        CombatActor _player;
        Volume _volume;
        AudioSource _heart;
        float _danger;
        float _throb;
        float _untilBeat;

        public float Danger
        {
            get { return _danger; }
        }

        public static LowHealthMood Create(Transform parent, CombatActor player)
        {
            if (parent == null)
            {
                throw new ArgumentNullException(nameof(parent));
            }

            var item = new GameObject("LowHealthMood");
            item.transform.SetParent(parent, false);
            var mood = item.AddComponent<LowHealthMood>();
            mood._player = player ?? throw new ArgumentNullException(nameof(player));
            mood._volume = CreateVolume(item);
            mood._heart = item.AddComponent<AudioSource>();
            mood._heart.clip = Resources.Load<AudioClip>("UIAudio/Heartbeat");
            mood._heart.playOnAwake = false;
            mood._heart.spatialBlend = 0f;
            mood._heart.priority = 24;
            mood._heart.bypassListenerEffects = true;
            SoundMix.Manage(mood._heart);
            return mood;
        }

        void Update()
        {
            float target = 0f;
            float maximum = _player.Health.Maximum;
            if (!_player.IsDead && maximum > 0f)
            {
                target = Mathf.InverseLerp(Threshold, Critical, _player.Health.Current / maximum);
            }

            _danger = Mathf.MoveTowards(_danger, target, Time.deltaTime / EaseSeconds);
            if (_danger > 0.001f && !_player.IsDead)
            {
                _untilBeat -= Time.deltaTime;
                if (_untilBeat <= 0f)
                {
                    Beat();
                }
            }
            else
            {
                _untilBeat = 0f;
            }

            _throb = Mathf.MoveTowards(_throb, 0f, Time.deltaTime / ThrobFade);
            ScreenGrade.SetWeight(_volume, _danger * (0.55f + (0.45f * _throb)));
        }

        void Beat()
        {
            _untilBeat = Mathf.Lerp(SlowBeat, FastBeat, _danger);
            _throb = PlayerSettings.ScreenFlashes ? 1f : 0f;
            if (_heart.clip != null)
            {
                _heart.PlayOneShot(_heart.clip, Mathf.Lerp(QuietBeat, LoudBeat, _danger) * SoundMix.Effects);
            }
        }

        static Volume CreateVolume(GameObject owner)
        {
            Volume volume = ScreenGrade.Create(owner, 46f, out VolumeProfile profile);
            ColorAdjustments color = profile.Add<ColorAdjustments>(true);
            color.saturation.Override(-25f);
            Vignette vignette = profile.Add<Vignette>(true);
            vignette.color.Override(new Color(0.32f, 0f, 0f, 1f));
            vignette.intensity.Override(0.6f);
            vignette.smoothness.Override(0.55f);
            return volume;
        }
    }
}
