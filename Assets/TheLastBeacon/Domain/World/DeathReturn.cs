namespace TheLastBeacon.Domain.World
{
    /// <summary>
    /// One combat death starts one return. Further requests are ignored until
    /// the body is alive again, which clears the latch for the next death.
    /// The checkpoint itself stays on <see cref="RespawnSite"/>. This type does
    /// not move the body and does not restore enemies.
    /// </summary>
    public sealed class DeathReturn
    {
        bool _returned;

        public bool HasReturned
        {
            get { return _returned; }
        }

        public bool TryBegin(bool isDead)
        {
            if (!isDead)
            {
                _returned = false;
                return false;
            }

            if (_returned)
            {
                return false;
            }

            _returned = true;
            return true;
        }
    }
}
