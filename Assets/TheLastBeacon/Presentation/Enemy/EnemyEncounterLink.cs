using System;
using TheLastBeacon.Domain.World;
using UnityEngine;

namespace TheLastBeacon.Presentation.Enemy
{
    /// <summary>
    /// Registers one <see cref="TestEnemy"/> with the rest roster.
    /// A destroyed body reports itself absent, so a rest does not call it.
    /// A boss that stays down is left alone by a rest once defeated or put away.
    /// </summary>
    public sealed class EnemyEncounterLink : IEncounterMember
    {
        readonly TestEnemy _enemy;
        readonly int _id;
        readonly bool _staysDown;

        public EnemyEncounterLink(TestEnemy enemy, bool staysDown = false)
        {
            if (enemy == null)
            {
                throw new ArgumentNullException(nameof(enemy));
            }

            _enemy = enemy;
            _id = enemy.EncounterId;
            _staysDown = staysDown;
        }

        public int Id
        {
            get { return _id; }
        }

        public bool IsPresent
        {
            get { return _enemy != null; }
        }

        public void RestoreAfterRest()
        {
            if (_enemy == null)
            {
                return;
            }

            if (_staysDown && (_enemy.IsDefeated || !_enemy.gameObject.activeSelf))
            {
                return;
            }

            _enemy.RestoreAfterRest();
        }
    }
}
