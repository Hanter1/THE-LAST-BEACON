using UnityEngine;

namespace TheLastBeacon.Presentation.Animation
{
    /// <summary>
    /// One correction after the first posed frame, then it stops.
    /// Repeating the turn every frame twists a Z-up clip into a pile of limbs.
    /// </summary>
    [DefaultExecutionOrder(10000)]
    public sealed class RigUpright : MonoBehaviour
    {
        const float UprightDot = 0.85f;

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

            Vector3 across = _footR.position - _footL.position;
            across.y = 0f;
            Vector3 parentForward = transform.parent.forward;
            parentForward.y = 0f;
            if (across.sqrMagnitude > 0.0001f && parentForward.sqrMagnitude > 0.0001f)
            {
                Vector3 facing = Vector3.Cross(Vector3.up, across.normalized);
                if (facing.sqrMagnitude > 0.0001f
                    && Vector3.Dot(facing.normalized, parentForward.normalized) < 0.5f)
                {
                    transform.rotation = Quaternion.FromToRotation(facing, parentForward.normalized) * transform.rotation;
                }
            }

            float lowest = Mathf.Min(_footL.position.y, _footR.position.y);
            transform.position += Vector3.up * (transform.parent.position.y - lowest);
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
