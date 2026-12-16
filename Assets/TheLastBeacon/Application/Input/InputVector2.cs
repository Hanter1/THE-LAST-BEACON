namespace TheLastBeacon.Application.Input
{
    /// <summary>
    /// Two axes from the player device. Move is the WASD composite, roughly -1 to 1
    /// on each axis, and a diagonal can have length greater than 1. Look is the
    /// mouse delta for the current frame, in pixels. Gameplay normalizes and scales.
    /// </summary>
    public readonly struct InputVector2
    {
        public InputVector2(float x, float y)
        {
            X = x;
            Y = y;
        }

        public float X { get; }

        public float Y { get; }

        public static InputVector2 Zero
        {
            get { return new InputVector2(0f, 0f); }
        }
    }
}
