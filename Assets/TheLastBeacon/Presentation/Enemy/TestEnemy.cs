using System;
using TheLastBeacon.Domain.Combat;
using TheLastBeacon.Domain.Enemy;
using TheLastBeacon.Presentation.Animation;
using TheLastBeacon.Presentation.Combat;
using UnityEngine;
using UnityEngine.AI;

namespace TheLastBeacon.Presentation.Enemy
{
    /// <summary>
    /// Feeds distance into <see cref="EnemyBrain"/> and follows with a NavMeshAgent.
    /// The melee query is the same one-mark swing the player uses.
    /// </summary>
    public sealed class TestEnemy : MonoBehaviour
    {
        EnemyBrain _brain;
        CombatActor _self;
        CombatActor _player;
        Transform _target;
        NavMeshAgent _agent;
        MeleeHitQuery _hits;
        CombatAnimationDriver _animation;
        CombatFeedback _feedback;
        Renderer[] _renderers;
        MaterialPropertyBlock _block;
        Vector3 _anchor;
        Quaternion _homeRotation;
        float _anchorRadius;
        bool _ready;
        bool _restoring;

        public EnemyBrain Brain
        {
            get { return _brain; }
        }

        public int EncounterId
        {
            get { return _self.Id; }
        }

        public Vector3 HomePosition
        {
            get { return _anchor; }
        }

        public bool IsDefeated
        {
            get { return _ready && _self.IsDead; }
        }

        public void Initialize(
            EnemyBrain brain,
            CombatActor self,
            CombatActor player,
            Transform target,
            NavMeshAgent agent,
            MeleeHitQuery hits,
            Renderer renderer,
            float anchorRadius)
        {
            if (brain == null)
            {
                throw new ArgumentNullException(nameof(brain));
            }

            if (self == null)
            {
                throw new ArgumentNullException(nameof(self));
            }

            if (player == null)
            {
                throw new ArgumentNullException(nameof(player));
            }

            if (target == null)
            {
                throw new ArgumentNullException(nameof(target));
            }

            if (agent == null)
            {
                throw new ArgumentNullException(nameof(agent));
            }

            if (hits == null)
            {
                throw new ArgumentNullException(nameof(hits));
            }

            if (renderer == null)
            {
                throw new ArgumentNullException(nameof(renderer));
            }

            if (float.IsNaN(anchorRadius) || anchorRadius <= 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(anchorRadius), anchorRadius, "Anchor radius must be positive.");
            }

            _brain = brain;
            _self = self;
            _player = player;
            _target = target;
            _agent = agent;
            _hits = hits;
            _renderers = GetComponentsInChildren<Renderer>(true);
            _block = new MaterialPropertyBlock();
            _anchor = transform.position;
            _homeRotation = transform.rotation;
            _anchorRadius = anchorRadius;
            _animation = GetComponent<CombatAnimationDriver>();
            _feedback = GetComponent<CombatFeedback>();
            _ready = true;
        }

        /// <summary>
        /// Health, the swing, and the brain return to the start of the level.
        /// The agent is warped to the spawn it was given and turned to that yaw.
        /// A second call from inside this one returns without moving the body again.
        /// </summary>
        public void RestoreAfterRest()
        {
            if (!_ready || _restoring)
            {
                return;
            }

            _restoring = true;
            try
            {
                _brain.RestoreToStart();
                PlaceAtHome();
                if (_animation != null)
                {
                    _animation.Present(0f, true, false);
                }
            }
            finally
            {
                _restoring = false;
            }
        }

        void PlaceAtHome()
        {
            if (!_agent.enabled)
            {
                _agent.enabled = true;
            }

            _agent.isStopped = true;
            _agent.ResetPath();
            Vector3 home = _anchor;
            NavMeshHit sampled;
            if (NavMesh.SamplePosition(_anchor, out sampled, 2f, NavMesh.AllAreas))
            {
                home = sampled.position;
            }

            if (!_agent.Warp(home))
            {
                transform.position = home;
            }

            transform.rotation = _homeRotation;
            _agent.updateRotation = false;
            _agent.velocity = Vector3.zero;
        }

        void Update()
        {
            if (!_ready)
            {
                throw new InvalidOperationException("TestEnemy is not initialized.");
            }

            float deltaTime = Time.deltaTime;
            bool living = !_player.IsDead;
            float distance = 0f;
            if (living)
            {
                Vector3 offset = _target.position - transform.position;
                offset.y = 0f;
                distance = offset.magnitude;
            }

            Vector3 home = _anchor - transform.position;
            home.y = 0f;
            bool atAnchor = home.magnitude <= _anchorRadius;
            _brain.Tick(deltaTime, new EnemySense(living, distance, atAnchor));
            bool chase = _brain.WantsChase && living;
            bool returning = _brain.WantsReturn;
            _agent.updateRotation = chase || returning;
            if (!chase && !returning && living && _brain.Mode != EnemyMode.Dead)
            {
                Vector3 flat = _target.position - transform.position;
                flat.y = 0f;
                if (flat.sqrMagnitude > 0.0001f)
                {
                    Quaternion look = Quaternion.LookRotation(flat);
                    bool committed = _brain.Mode == EnemyMode.Telegraph || _brain.Mode == EnemyMode.Attack;
                    transform.rotation = committed
                        ? look
                        : Quaternion.RotateTowards(transform.rotation, look, 540f * deltaTime);
                }
            }

            _hits.Resolve();
            if (_animation != null)
            {
                float speed = _agent.velocity.magnitude;
                _animation.Present(speed, true, false);
            }

            if (_feedback != null)
            {
                _feedback.Tick(false);
            }

            _agent.isStopped = !chase && !returning;
            if (chase)
            {
                _agent.SetDestination(_target.position);
            }
            else if (returning)
            {
                _agent.SetDestination(_anchor);
            }

            bool flash = _brain.Mode == EnemyMode.Stunned || _brain.Mode == EnemyMode.Dead || _self.IsDead;
            for (int i = 0; i < _renderers.Length; i++)
            {
                Renderer renderer = _renderers[i];
                if (renderer == null || renderer.GetComponentInParent<WeaponSocket>() != null)
                {
                    continue;
                }

                if (!flash)
                {
                    renderer.SetPropertyBlock(null);
                    continue;
                }

                UrpTint.Apply(renderer, _block, BodyColor());
            }
        }

        Color BodyColor()
        {
            if (_brain.Mode == EnemyMode.Dead || _self.IsDead)
            {
                return new Color(0.16f, 0.16f, 0.16f);
            }

            Color color;
            if (_brain.Mode == EnemyMode.Chase)
            {
                color = new Color(0.75f, 0.16f, 0.12f);
            }
            else if (_brain.Mode == EnemyMode.Telegraph)
            {
                color = new Color(0.95f, 0.75f, 0.2f);
            }
            else if (_brain.Mode == EnemyMode.Attack)
            {
                color = new Color(0.95f, 0.55f, 0.28f);
            }
            else if (_brain.Mode == EnemyMode.Patrol)
            {
                color = new Color(0.45f, 0.22f, 0.18f);
            }
            else if (_brain.Mode == EnemyMode.Recovery)
            {
                color = new Color(0.42f, 0.16f, 0.2f);
            }
            else if (_brain.Mode == EnemyMode.Stunned)
            {
                color = new Color(0.86f, 0.72f, 0.22f);
            }
            else
            {
                color = new Color(0.38f, 0.12f, 0.14f);
            }

            float fraction = _self.Health.Current / _self.Health.Maximum;
            return Color.Lerp(new Color(0.2f, 0.05f, 0.05f), color, fraction);
        }
    }
}
