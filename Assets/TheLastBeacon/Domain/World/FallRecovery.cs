using System;

namespace TheLastBeacon.Domain.World
{
    /// <summary>
    /// One fall starts one recovery. A second request is ignored until
    /// <see cref="Finish"/>, which the body calls after it has left the fall zone.
    /// The checkpoint is read from the shared <see cref="RespawnSite"/>, so a rest
    /// at a bonfire changes where the next fall returns.
    /// </summary>
    public sealed class FallRecovery
    {
        readonly RespawnSite _site;
        bool _handling;

        public FallRecovery()
            : this(new RespawnSite())
        {
        }

        public FallRecovery(RespawnSite site)
        {
            if (site == null)
            {
                throw new ArgumentNullException(nameof(site));
            }

            _site = site;
        }

        public bool UsesPlayerSpawn
        {
            get { return _site.UsesPlayerSpawn; }
        }

        public int BonfireId
        {
            get { return _site.BonfireId; }
        }

        public bool IsHandling
        {
            get { return _handling; }
        }

        public bool TryBegin()
        {
            if (_handling)
            {
                return false;
            }

            _handling = true;
            return true;
        }

        public void Finish()
        {
            _handling = false;
        }
    }
}
