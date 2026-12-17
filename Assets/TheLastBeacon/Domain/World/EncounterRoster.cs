using System;
using System.Collections.Generic;

namespace TheLastBeacon.Domain.World
{
    /// <summary>
    /// The enemies a rest puts back. Built in the composition root and passed in.
    /// There is no global lookup. One rest restores each id once. A rest that
    /// starts while another rest is still walking the list returns immediately.
    /// </summary>
    public sealed class EncounterRoster
    {
        readonly List<IEncounterMember> _members = new List<IEncounterMember>();
        bool _restoring;

        public int Count
        {
            get { return _members.Count; }
        }

        public void Register(IEncounterMember member)
        {
            if (member == null)
            {
                throw new ArgumentNullException(nameof(member));
            }

            if (member.Id <= 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(member),
                    member.Id,
                    "Encounter id must be positive.");
            }

            for (int i = 0; i < _members.Count; i++)
            {
                if (_members[i].Id == member.Id || ReferenceEquals(_members[i], member))
                {
                    return;
                }
            }

            _members.Add(member);
        }

        public void RestoreAll()
        {
            if (_restoring)
            {
                return;
            }

            _restoring = true;
            try
            {
                for (int i = 0; i < _members.Count; i++)
                {
                    IEncounterMember member = _members[i];
                    if (member == null || !member.IsPresent)
                    {
                        continue;
                    }

                    member.RestoreAfterRest();
                }
            }
            finally
            {
                _restoring = false;
            }
        }
    }
}
