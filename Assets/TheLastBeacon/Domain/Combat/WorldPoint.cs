namespace TheLastBeacon.Domain.Combat
{
    /// <summary>
    /// A world position Domain can store without a Unity vector type.
    /// </summary>
    public struct WorldPoint
    {
        public WorldPoint(float x, float y, float z)
        {
            X = x;
            Y = y;
            Z = z;
        }

        public float X { get; }

        public float Y { get; }

        public float Z { get; }
    }
}
