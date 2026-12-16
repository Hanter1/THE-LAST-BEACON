using UnityEngine;

namespace TheLastBeacon.Presentation.Combat
{
    static class UrpTint
    {
        public static void Apply(Renderer renderer, MaterialPropertyBlock block, Color color)
        {
            renderer.GetPropertyBlock(block);
            block.SetColor("_BaseColor", color);
            block.SetColor("_Color", color);
            renderer.SetPropertyBlock(block);
        }
    }
}
