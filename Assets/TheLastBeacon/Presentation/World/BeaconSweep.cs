using UnityEngine;

namespace TheLastBeacon.Presentation.World
{
    /// <summary>
    /// Turns the lighthouse beam. Visual only: the beam has no collider and no light.
    /// </summary>
    public sealed class BeaconSweep : MonoBehaviour
    {
        [SerializeField] float _degreesPerSecond = 24f;

        void Update()
        {
            transform.Rotate(0f, _degreesPerSecond * Time.deltaTime, 0f, Space.World);
        }
    }
}
