using System;

namespace TheLastBeacon.Domain.World
{
    /// <summary>
    /// The checkpoint a fall returns to. Id 0 is the level entrance
    /// (<c>PlayerSpawn</c>). A positive id is one bonfire. Activating the same
    /// id again leaves the checkpoint as it is.
    /// </summary>
    public sealed class RespawnSite
    {
        int _bonfireId;

        public bool UsesPlayerSpawn
        {
            get { return _bonfireId == 0; }
        }

        public int BonfireId
        {
            get { return _bonfireId; }
        }

        public void Activate(int bonfireId)
        {
            if (bonfireId <= 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(bonfireId),
                    bonfireId,
                    "A bonfire id must be positive. Zero is the level entrance.");
            }

            _bonfireId = bonfireId;
        }
    }
}
