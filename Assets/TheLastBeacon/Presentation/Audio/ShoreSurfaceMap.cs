using UnityEngine;

namespace TheLastBeacon.Presentation.Audio
{
    public enum FootSurface : byte
    {
        Earth = 0,
        Path = 1,
        Stone = 2
    }

    /// <summary>
    /// A baked top-down grid of what lies underfoot, used only to pick step sounds.
    /// </summary>
    public sealed class ShoreSurfaceMap : ScriptableObject
    {
        [SerializeField] Vector2 _origin;
        [SerializeField] float _cell = 0.5f;
        [SerializeField] int _width;
        [SerializeField] int _height;
        [SerializeField] byte[] _cells;

        public void Fill(Vector2 origin, float cell, int width, int height, byte[] cells)
        {
            _origin = origin;
            _cell = cell;
            _width = width;
            _height = height;
            _cells = cells;
        }

        public FootSurface At(Vector3 position)
        {
            if (_cells == null || _cells.Length != _width * _height || _cell <= 0f)
            {
                return FootSurface.Earth;
            }

            int x = Mathf.FloorToInt((position.x - _origin.x) / _cell);
            int z = Mathf.FloorToInt((position.z - _origin.y) / _cell);
            if (x < 0 || z < 0 || x >= _width || z >= _height)
            {
                return FootSurface.Earth;
            }

            return (FootSurface)_cells[(z * _width) + x];
        }
    }
}
