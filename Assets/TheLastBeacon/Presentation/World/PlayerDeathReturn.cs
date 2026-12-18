using TheLastBeacon.Domain.Animation;
using TheLastBeacon.Domain.World;
using TheLastBeacon.Presentation.Player;
using UnityEngine;

namespace TheLastBeacon.Presentation.World
{
    /// <summary>
    /// After a combat death, waits out the death clip and the death title and puts the body on the
    /// same checkpoint a fall uses. Enemies stay where they are. Only a rest
    /// restores them. A second death after the body is alive returns again.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public sealed class PlayerDeathReturn : MonoBehaviour
    {
        /// <summary>The body stays down at least this long so the death title can play out.</summary>
        public const float RespawnDelay = 4.5f;

        ThirdPersonPlayer _player;
        RespawnSite _site;
        Transform _entrance;
        float _diedAt = -1f;
        float _clipSeconds;

        public void Watch(ThirdPersonPlayer player, RespawnSite site, Transform entrance)
        {
            _player = player;
            _site = site;
            _entrance = entrance;
            AnimationClipBinding clip = AnimationConfiguration.CreatePlayer().Find(AnimationClipRole.Death);
            _clipSeconds = clip != null && clip.IsAssigned ? clip.LengthSeconds : 0f;
        }

        void LateUpdate()
        {
            if (_player == null || _player.Combat == null)
            {
                return;
            }

            if (!_player.Combat.IsDead)
            {
                _diedAt = -1f;
                _player.ReleaseDeath();
                return;
            }

            if (_diedAt < 0f)
            {
                _diedAt = Time.time;
            }

            if (Time.time - _diedAt < Mathf.Max(_clipSeconds, RespawnDelay) || _player.RecoveryInProgress)
            {
                return;
            }

            Transform point = CheckpointPose.Resolve(_site, _entrance);
            if (point == null)
            {
                return;
            }

            if (_player.RecoverFromDeath(point.position, point.eulerAngles.y))
            {
                _diedAt = -1f;
                _player.ReleaseDeath();
            }
        }
    }
}
