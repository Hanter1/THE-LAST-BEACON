using System;
using TheLastBeacon.Domain.World;
using UnityEngine;

namespace TheLastBeacon.Presentation.Enemy
{
    /// <summary>
    /// Registers one <see cref="TestEnemy"/> with the rest roster.
    /// A destroyed body reports itself absent, so a rest does not call it.
    /// </summary>
    public sealed class EnemyEncounterLink : IEncounterMember
    {
        readonly TestEnemy _enemy;
        readonly int _id;

        public EnemyEncounterLink(TestEnemy enemy)
        {
            if (enemy == null)
            {
                throw new ArgumentNullException(nameof(enemy));
            }

            _enemy = enemy;
            _id = enemy.EncounterId;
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

            _enemy.RestoreAfterRest();
        }
    }
}
