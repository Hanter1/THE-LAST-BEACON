using System;
using TheLastBeacon.Domain.Combat;
using TheLastBeacon.Presentation.UI;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace TheLastBeacon.Presentation.Combat
{
    /// <summary>
    /// How a hit feels from the player's seat: the camera jolts when the player is hurt,
    /// harder for bigger wounds, and the screen edges flash red; a block gives a light
    /// knock and a landed blow a faint one. It reads both actors' hit counters and moves
    /// only the camera's impulse offset, never the rig angles.
    /// </summary>
    public sealed class HitFeel : MonoBehaviour
    {
        const float HurtShake = 0.12f;
        const float HurtShakePerHealth = 0.3f;
        const float BlockShake = 0.06f;
        const float LandShake = 0.035f;
        const float FlashFade = 0.45f;

        CombatActor _player;
        CombatActor _enemy;
        CinemachineImpulseSource _impulse;
        Volume _volume;
        int _playerHits;
        int _enemyHits;
        float _flash;

        public float Flash
        {
            get { return _flash; }
        }

        public static HitFeel Create(Transform parent, CombatActor player, CombatActor enemy)
        {
            if (parent == null)
            {
                throw new ArgumentNullException(nameof(parent));
            }

            var item = new GameObject("HitFeel");
            item.transform.SetParent(parent, false);
            var feel = item.AddComponent<HitFeel>();
            feel._player = player ?? throw new ArgumentNullException(nameof(player));
            feel._enemy = enemy;
            feel._playerHits = player.ReceivedHitCount;
            feel._enemyHits = enemy != null ? enemy.ReceivedHitCount : 0;
            feel._impulse = item.AddComponent<CinemachineImpulseSource>();
            feel._impulse.ImpulseDefinition = new CinemachineImpulseDefinition
            {
                ImpulseChannel = 1,
                ImpulseShape = CinemachineImpulseDefinition.ImpulseShapes.Bump,
                ImpulseDuration = 0.22f,
                ImpulseType = CinemachineImpulseDefinition.ImpulseTypes.Uniform,
            };
            feel._volume = CreateVolume(item);
            return feel;
        }

        /// <summary>Gives the virtual camera the listener the jolts need.</summary>
        public static void Listen(GameObject virtualCamera)
        {
            var listener = virtualCamera.AddComponent<CinemachineImpulseListener>();
            listener.ChannelMask = 1;
            listener.Gain = 1f;
            listener.UseCameraSpace = true;
            listener.ReactionSettings = new CinemachineImpulseListener.ImpulseReaction
            {
                AmplitudeGain = 1f,
                FrequencyGain = 1f,
                Duration = 1f,
            };
        }

        void Update()
        {
            if (_player.ReceivedHitCount != _playerHits)
            {
                _playerHits = _player.ReceivedHitCount;
                OnPlayerHit(_player.LastDamage);
            }

            if (_enemy != null && _enemy.ReceivedHitCount != _enemyHits)
            {
                _enemyHits = _enemy.ReceivedHitCount;
                DamageResult hit = _enemy.LastDamage;
                if (!hit.Ignored && hit.HealthLost > 0f)
                {
                    Jolt(LandShake);
                }
            }

            _flash = Mathf.MoveTowards(_flash, 0f, Time.deltaTime / FlashFade);
            ScreenGrade.SetWeight(_volume, _flash * _flash);
        }

        void OnPlayerHit(DamageResult hit)
        {
            if (hit.Ignored)
            {
                return;
            }

            if (hit.Blocked && hit.HealthLost <= 0f)
            {
                Jolt(BlockShake);
                return;
            }

            if (hit.HealthLost <= 0f)
            {
                return;
            }

            float share = _player.Health.Maximum > 0f ? Mathf.Clamp01(hit.HealthLost / _player.Health.Maximum) : 0f;
            Jolt(HurtShake + (HurtShakePerHealth * share));
            if (PlayerSettings.ScreenFlashes)
            {
                _flash = Mathf.Max(_flash, Mathf.Lerp(0.75f, 1f, share * 2f));
            }
        }

        void Jolt(float strength)
        {
            if (!PlayerSettings.CameraShake)
            {
                return;
            }

            Vector2 side = UnityEngine.Random.insideUnitCircle * 0.5f;
            _impulse.GenerateImpulseWithVelocity(new Vector3(side.x, -1f + side.y, 0f).normalized * strength);
        }

        static Volume CreateVolume(GameObject owner)
        {
            Volume volume = ScreenGrade.Create(owner, 48f, out VolumeProfile profile);
            Vignette vignette = profile.Add<Vignette>(true);
            vignette.color.Override(new Color(0.5f, 0.02f, 0.01f, 1f));
            vignette.intensity.Override(0.45f);
            vignette.smoothness.Override(0.5f);
            return volume;
        }
    }
}
