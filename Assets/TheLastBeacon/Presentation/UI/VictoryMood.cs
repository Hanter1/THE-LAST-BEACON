using System;
using TheLastBeacon.Domain.Combat;
using TheLastBeacon.Presentation.Audio;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace TheLastBeacon.Presentation.UI
{
    /// <summary>
    /// When the enemy falls and the player still stands: a resolving chord strikes as the
    /// victory title appears and a golden light washes over the screen, then fades. A death
    /// in the meantime cancels it. It only reads both actors.
    /// </summary>
    public sealed class VictoryMood : MonoBehaviour
    {
        const float StrikeOffset = 0.25f;
        const float RiseSeconds = 0.8f;
        const float HoldSeconds = 2.5f;
        const float FadeSeconds = 2.2f;
        const float SoundVolume = 0.8f;

        CombatActor _player;
        CombatActor _enemy;
        Volume _volume;
        AudioSource _sound;
        bool _enemyWasDead;
        float _titleAt = -1f;
        bool _played;

        public float Weight
        {
            get { return _volume.weight; }
        }

        public static VictoryMood Create(Transform parent, CombatActor player, CombatActor enemy)
        {
            if (parent == null)
            {
                throw new ArgumentNullException(nameof(parent));
            }

            var item = new GameObject("VictoryMood");
            item.transform.SetParent(parent, false);
            var mood = item.AddComponent<VictoryMood>();
            mood._player = player ?? throw new ArgumentNullException(nameof(player));
            mood._enemy = enemy ?? throw new ArgumentNullException(nameof(enemy));
            mood._enemyWasDead = enemy.IsDead;
            mood._volume = CreateVolume(item);
            mood._sound = item.AddComponent<AudioSource>();
            mood._sound.clip = Resources.Load<AudioClip>("UIAudio/Victory");
            mood._sound.playOnAwake = false;
            mood._sound.spatialBlend = 0f;
            mood._sound.priority = 16;
            SoundMix.Manage(mood._sound);
            return mood;
        }

        void Update()
        {
            bool enemyDead = _enemy.IsDead;
            if (enemyDead && !_enemyWasDead && !_player.IsDead)
            {
                _titleAt = Time.time + EncounterScreens.VictoryDelay;
                _played = false;
            }

            _enemyWasDead = enemyDead;
            if (_titleAt < 0f)
            {
                return;
            }

            if (_player.IsDead)
            {
                _titleAt = -1f;
                _sound.Stop();
                ScreenGrade.SetWeight(_volume, 0f);
                return;
            }

            float t = Time.time - _titleAt;
            if (!_played && t >= -StrikeOffset && _sound.clip != null)
            {
                _sound.volume = SoundVolume * SoundMix.Music;
                _sound.Play();
                _played = true;
            }

            float weight;
            if (t < 0f)
            {
                weight = 0f;
            }
            else if (t < RiseSeconds)
            {
                weight = Smooth(t / RiseSeconds);
            }
            else
            {
                weight = 1f - Smooth((t - RiseSeconds - HoldSeconds) / FadeSeconds);
            }

            if (t >= RiseSeconds + HoldSeconds + FadeSeconds)
            {
                _titleAt = -1f;
                weight = 0f;
            }

            ScreenGrade.SetWeight(_volume, weight);
        }

        static float Smooth(float x)
        {
            x = Mathf.Clamp01(x);
            return x * x * (3f - (2f * x));
        }

        static Volume CreateVolume(GameObject owner)
        {
            Volume volume = ScreenGrade.Create(owner, 45f, out VolumeProfile profile);
            ColorAdjustments color = profile.Add<ColorAdjustments>(true);
            color.colorFilter.Override(new Color(1f, 0.93f, 0.78f, 1f));
            color.postExposure.Override(0.3f);
            color.saturation.Override(10f);
            color.contrast.Override(6f);
            Vignette vignette = profile.Add<Vignette>(true);
            vignette.color.Override(new Color(0.3f, 0.2f, 0.05f, 1f));
            vignette.intensity.Override(0.22f);
            vignette.smoothness.Override(0.7f);
            return volume;
        }
    }
}
