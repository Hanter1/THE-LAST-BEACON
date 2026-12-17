using UnityEngine;

namespace TheLastBeacon.Presentation.Animation
{
    /// <summary>
    /// One correction when the rig is lying down, then it stops.
    /// A standing import is left alone. Turning it to match the feet tipped the body.
    /// </summary>
    [DefaultExecutionOrder(10000)]
    public sealed class RigUpright : MonoBehaviour
    {
        const float UprightDot = 0.45f;

        Transform _head;
        Transform _footL;
        Transform _footR;
        int _tries;

        void LateUpdate()
        {
            _tries++;
            if (!ResolveBones())
            {
                if (_tries > 5)
                {
                    enabled = false;
                }

                return;
            }

            AlignOnce();
            enabled = false;
        }

        void AlignOnce()
        {
            Vector3 feet = (_footL.position + _footR.position) * 0.5f;
            Vector3 bodyUp = _head.position - feet;
            if (bodyUp.sqrMagnitude < 0.0001f || transform.parent == null)
            {
                return;
            }

            if (Vector3.Dot(bodyUp.normalized, Vector3.up) < UprightDot)
            {
                transform.rotation = Quaternion.FromToRotation(bodyUp, Vector3.up) * transform.rotation;
            }

            float lowest = Mathf.Min(_footL.position.y, _footR.position.y);
            float lift = transform.parent.position.y - lowest;
            if (lift > 0.05f)
            {
                transform.position += Vector3.up * lift;
            }
        }

        bool ResolveBones()
        {
            if (_head != null && _footL != null && _footR != null)
            {
                return true;
            }

            if (_head == null)
            {
                _head = FindNamed(transform, "Head");
            }

            if (_footL == null)
            {
                _footL = FindNamed(transform, "foot_l");
            }

            if (_footR == null)
            {
                _footR = FindNamed(transform, "foot_r");
            }

            return _head != null && _footL != null && _footR != null;
        }

        static Transform FindNamed(Transform root, string name)
        {
            if (root.name == name || root.name.EndsWith(":" + name))
            {
                return root;
            }

            for (int i = 0; i < root.childCount; i++)
            {
                Transform found = FindNamed(root.GetChild(i), name);
                if (found != null)
                {
                    return found;
                }
            }

            return null;
        }
    }
}
