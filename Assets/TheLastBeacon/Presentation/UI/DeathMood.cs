using System;
using TheLastBeacon.Domain.Combat;
using TheLastBeacon.Presentation.Audio;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace TheLastBeacon.Presentation.UI
{
    /// <summary>
    /// What the world does while the player is dead: a low toll sounds, colour drains
    /// out of the picture, the edges darken and every other sound sinks under a low-pass
    /// filter. All of it eases back once the body is up. It only reads the player.
    /// </summary>
    public sealed class DeathMood : MonoBehaviour
    {
        const float SinkSeconds = 1.6f;
        const float RiseSeconds = 1.4f;
        const float TollVolume = 0.85f;
        const float OpenCutoff = 22000f;
        const float SunkCutoff = 650f;

        CombatActor _player;
        Volume _volume;
        AudioSource _toll;
        AudioLowPassFilter _muffle;
        bool _wasDead;
        float _weight;

        public float Weight
        {
            get { return _weight; }
        }

        public static DeathMood Create(Transform parent, CombatActor player)
        {
            if (parent == null)
            {
                throw new ArgumentNullException(nameof(parent));
            }

            var item = new GameObject("DeathMood");
            item.transform.SetParent(parent, false);
            var mood = item.AddComponent<DeathMood>();
            mood._player = player ?? throw new ArgumentNullException(nameof(player));
            mood._wasDead = player.IsDead;
            mood._volume = CreateVolume(item);
            mood._toll = item.AddComponent<AudioSource>();
            mood._toll.clip = Resources.Load<AudioClip>("UIAudio/DeathToll");
            mood._toll.playOnAwake = false;
            mood._toll.spatialBlend = 0f;
            mood._toll.priority = 16;
            mood._toll.bypassListenerEffects = true;
            SoundMix.Manage(mood._toll);
            return mood;
        }

        void Update()
        {
            bool dead = _player.IsDead;
            if (dead && !_wasDead && _toll.clip != null)
            {
                _toll.volume = TollVolume * SoundMix.Music;
                _toll.Play();
            }

            _wasDead = dead;
            float speed = 1f / (dead ? SinkSeconds : RiseSeconds);
            _weight = Mathf.MoveTowards(_weight, dead ? 1f : 0f, speed * Time.deltaTime);
            float eased = _weight * _weight * (3f - (2f * _weight));
            if (!Mathf.Approximately(eased, _volume.weight))
            {
                _volume.weight = eased;
                _volume.enabled = eased > 0.001f;
                RefreshCameraGrade();
            }

            ApplyMuffle(eased);
        }

        static void RefreshCameraGrade()
        {
            Camera camera = Camera.main;
            if (camera != null)
            {
                camera.UpdateVolumeStack();
            }
        }

        void OnDisable()
        {
            if (_muffle != null)
            {
                _muffle.enabled = false;
            }
        }

        void ApplyMuffle(float amount)
        {
            if (_muffle == null)
            {
                if (amount <= 0.001f)
                {
                    return;
                }

                AudioListener listener = FindAnyObjectByType<AudioListener>();
                if (listener == null)
                {
                    return;
                }

                _muffle = listener.GetComponent<AudioLowPassFilter>();
                if (_muffle == null)
                {
                    _muffle = listener.gameObject.AddComponent<AudioLowPassFilter>();
                }
            }

            _muffle.cutoffFrequency = OpenCutoff * Mathf.Pow(SunkCutoff / OpenCutoff, amount);
            _muffle.enabled = amount > 0.001f;
        }

        static Volume CreateVolume(GameObject owner)
        {
            VolumeProfile profile = ScriptableObject.CreateInstance<VolumeProfile>();
            ColorAdjustments color = profile.Add<ColorAdjustments>(true);
            color.saturation.Override(-85f);
            color.postExposure.Override(-0.15f);
            color.contrast.Override(12f);
            Vignette vignette = profile.Add<Vignette>(true);
            vignette.color.Override(Color.black);
            vignette.intensity.Override(0.35f);
            vignette.smoothness.Override(0.6f);

            Volume volume = owner.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 50f;
            volume.sharedProfile = profile;
            volume.weight = 0f;
            volume.enabled = false;
            return volume;
        }
    }
}
