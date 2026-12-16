using System;
using TheLastBeacon.Domain.Combat;
using TheLastBeacon.Domain.Enemy;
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
        Renderer _renderer;
        MaterialPropertyBlock _block;
        bool _ready;

        public EnemyBrain Brain
        {
            get { return _brain; }
        }

        public void Initialize(
            EnemyBrain brain,
            CombatActor self,
            CombatActor player,
            Transform target,
            NavMeshAgent agent,
            MeleeHitQuery hits,
            Renderer renderer)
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

            _brain = brain;
            _self = self;
            _player = player;
            _target = target;
            _agent = agent;
            _hits = hits;
            _renderer = renderer;
            _block = new MaterialPropertyBlock();
            _ready = true;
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

            _brain.Tick(deltaTime, new EnemySense(living, distance));
            bool chase = _brain.WantsChase && living;
            _agent.updateRotation = chase;
            if (!chase && living && _brain.Mode != EnemyMode.Dead)
            {
                Vector3 flat = _target.position - transform.position;
                flat.y = 0f;
                if (flat.sqrMagnitude > 0.0001f)
                {
                    Quaternion look = Quaternion.LookRotation(flat);
                    transform.rotation = Quaternion.RotateTowards(
                        transform.rotation,
                        look,
                        540f * deltaTime);
                }
            }

            _hits.Resolve();
            _agent.isStopped = !chase;
            if (chase)
            {
                _agent.SetDestination(_target.position);
            }

            UrpTint.Apply(_renderer, _block, BodyColor());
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
            else if (_brain.Mode == EnemyMode.Attack)
            {
                color = new Color(0.95f, 0.55f, 0.28f);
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
