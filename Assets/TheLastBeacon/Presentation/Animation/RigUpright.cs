using UnityEngine;

namespace TheLastBeacon.Presentation.Animation
{
    /// <summary>
    /// Turns the whole posed rig so the head stays above the feet.
    /// Quaternius clips are Z-up. The animator writes that pose first, and this
    /// runs afterwards, on a parent the clip does not rotate.
    /// </summary>
    [DefaultExecutionOrder(10000)]
    public sealed class RigUpright : MonoBehaviour
    {
        const float UprightDot = 0.98f;

        Transform _head;
        Transform _footL;
        Transform _footR;
        bool _gaveUp;

        void LateUpdate()
        {
            if (_gaveUp)
            {
                return;
            }

            if (!ResolveBones())
            {
                return;
            }

            Vector3 feet = (_footL.position + _footR.position) * 0.5f;
            Vector3 bodyUp = _head.position - feet;
            if (bodyUp.sqrMagnitude < 0.0001f)
            {
                return;
            }

            if (Vector3.Dot(bodyUp.normalized, Vector3.up) < UprightDot)
            {
                transform.rotation = Quaternion.FromToRotation(bodyUp, Vector3.up) * transform.rotation;
            }

            if (transform.parent == null)
            {
                return;
            }

            Vector3 across = _footR.position - _footL.position;
            across.y = 0f;
            Vector3 parentForward = transform.parent.forward;
            parentForward.y = 0f;
            if (across.sqrMagnitude > 0.0001f && parentForward.sqrMagnitude > 0.0001f)
            {
                Vector3 facing = Vector3.Cross(Vector3.up, across.normalized);
                if (facing.sqrMagnitude > 0.0001f
                    && Vector3.Dot(facing.normalized, parentForward.normalized) < 0.85f)
                {
                    Quaternion yaw = Quaternion.FromToRotation(facing, parentForward.normalized);
                    transform.rotation = yaw * transform.rotation;
                }
            }

            float lowest = Mathf.Min(_footL.position.y, _footR.position.y);
            float lift = transform.parent.position.y - lowest;
            if (Mathf.Abs(lift) > 0.02f)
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

            Animator animator = GetComponentInChildren<Animator>();
            if (animator != null && animator.isHuman)
            {
                _head = animator.GetBoneTransform(HumanBodyBones.Head);
                _footL = animator.GetBoneTransform(HumanBodyBones.LeftFoot);
                _footR = animator.GetBoneTransform(HumanBodyBones.RightFoot);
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

            if (_head != null && _footL != null && _footR != null)
            {
                return true;
            }

            if (Time.frameCount > 3)
            {
                transform.localRotation = transform.localRotation * Quaternion.Euler(-90f, 0f, 0f);
                _gaveUp = true;
            }

            return false;
        }

        static Transform FindNamed(Transform root, string name)
        {
            if (root.name == name || root.name.EndsWith(":" + name) || root.name.EndsWith("_" + name))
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
