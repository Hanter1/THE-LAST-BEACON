using System;
using TheLastBeacon.Domain.Animation;
using UnityEngine;

namespace TheLastBeacon.Presentation.Animation
{
    /// <summary>
    /// Parents a weapon to the right hand. A loaded sword stays a visual;
    /// a missing model falls back to the placeholder cube.
    /// </summary>
    public sealed class WeaponSocket : MonoBehaviour
    {
        const string SwordResource = "RangerSword";

        AnimationConfiguration _configuration;
        Transform _blade;
        Transform _body;
        Transform _hand;
        bool _attached;
        bool _authoredSword;
        Vector3 _authoredScale;
        int _frames;

        public WeaponGrip Current { get; private set; }

        public void Attach(Animator animator, AnimationConfiguration configuration, Transform body)
        {
            if (animator == null)
            {
                throw new ArgumentNullException(nameof(animator));
            }

            if (configuration == null)
            {
                throw new ArgumentNullException(nameof(configuration));
            }

            if (body == null)
            {
                throw new ArgumentNullException(nameof(body));
            }

            _configuration = configuration;
            _body = body;
            _hand = FindHand(body);
            if (_hand == null)
            {
                _hand = FindHand(animator.transform);
            }

            if (CanHold(_hand))
            {
                transform.SetParent(_hand, false);
            }

            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;
            transform.localScale = Vector3.one;
            _attached = true;
            if (configuration.Weapons.Count > 0)
            {
                Equip(configuration.Weapons[0].Id);
            }
        }

        void LateUpdate()
        {
            _frames++;
            if (_hand == null && _body != null)
            {
                _hand = FindHand(_body);
                if (_hand != null && CanHold(_hand))
                {
                    transform.SetParent(_hand, false);
                }
            }

            if (_hand == null || _body == null || _frames < 2)
            {
                if (_frames > 8)
                {
                    enabled = false;
                }

                return;
            }

            if (_hand.name == "Palm.R")
            {
                GripInPalm();
            }
            else
            {
                AimWithBody();
            }

            enabled = false;
        }

        public void Equip(string weaponId)
        {
            if (!_attached || _configuration == null)
            {
                throw new InvalidOperationException("Weapon socket is not attached.");
            }

            WeaponGrip grip = _configuration.FindWeapon(weaponId);
            Current = grip;
            EnsureBlade();
            if (_authoredSword)
            {
                _authoredScale = _blade.localScale;
                Vector3 authoredPosition = _blade.localPosition;
                Vector3 handScale = _hand != null ? _hand.lossyScale : Vector3.one;
                float sx = Mathf.Max(0.0001f, handScale.x);
                float sy = Mathf.Max(0.0001f, handScale.y);
                float sz = Mathf.Max(0.0001f, handScale.z);
                _blade.localScale = new Vector3(
                    _authoredScale.x / sx,
                    _authoredScale.y / sy,
                    _authoredScale.z / sz);
                _blade.localPosition = new Vector3(
                    authoredPosition.x / sx,
                    authoredPosition.y / sy,
                    (authoredPosition.z / sz) + (0.02f / sz));
            }
            else
            {
                float length = grip.ScaleZ < 0.7f ? 0.72f : grip.ScaleZ;
                _blade.localScale = new Vector3(0.07f, 0.07f, length);
                _blade.localPosition = new Vector3(0f, 0f, length * 0.5f);
            }
            if (_hand != null && _body != null && _frames >= 2)
            {
                AimWithBody();
            }
        }

        /// <summary>
        /// The socket is its own object. Parenting the animator to the hand folds the skeleton.
        /// </summary>
        bool CanHold(Transform bone)
        {
            return bone != null && bone != transform && !bone.IsChildOf(transform);
        }

        /// <summary>
        /// The idle fingers point at the floor, so aiming along them lays the blade
        /// at the feet. Aim once along the body forward; later hand motion carries it.
        /// </summary>
        /// <summary>
        /// The guard's grip is the finger bone of Palm.R, in that bone's space.
        /// The socket's forward becomes the finger direction, so the blade leaves the hand.
        /// </summary>
        void GripInPalm()
        {
            Transform fingers = FindNamed(_hand, "MiddleHand.R");
            if (fingers == null)
            {
                fingers = FindNamed(_hand, "Fingers.R");
            }

            if (fingers == null)
            {
                return;
            }

            Vector3 along = _hand.InverseTransformPoint(fingers.position);
            if (along.sqrMagnitude < 0.000001f)
            {
                return;
            }

            transform.localRotation = Quaternion.FromToRotation(Vector3.forward, along.normalized);
            transform.localScale = Vector3.one;
            SeatBladeAlongSocket();
            transform.localPosition = along * 0.25f;
        }

        /// <summary>
        /// The sword mesh is not centered on its transform. Put the grip at the socket
        /// and the long axis down the socket forward, which already points along the fingers.
        /// </summary>
        void SeatBladeAlongSocket()
        {
            if (_blade == null)
            {
                return;
            }

            MeshFilter filter = _blade.GetComponentInChildren<MeshFilter>();
            if (filter == null || filter.sharedMesh == null)
            {
                return;
            }

            Bounds bounds = filter.sharedMesh.bounds;
            Vector3 size = bounds.size;
            Vector3 axis = Vector3.up;
            float length = size.y;
            if (size.x >= size.y && size.x >= size.z)
            {
                axis = Vector3.right;
                length = size.x;
            }
            else if (size.z >= size.y && size.z >= size.x)
            {
                axis = Vector3.forward;
                length = size.z;
            }

            _blade.localRotation = Quaternion.FromToRotation(axis, Vector3.forward);
            Vector3 center = Vector3.Scale(_blade.localRotation * bounds.center, _blade.localScale);
            Vector3 half = Vector3.Scale(_blade.localRotation * (axis * (length * 0.5f)), _blade.localScale);
            Vector3 grip = center - new Vector3(0f, 0f, Mathf.Abs(half.z));
            _blade.localPosition = new Vector3(-grip.x, -grip.y, -grip.z);
        }

        static Transform FindNamed(Transform root, string name)
        {
            if (root.name == name)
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

        void AimWithBody()
        {
            Vector3 aim = _body.forward + (Vector3.up * 0.2f);
            if (aim.sqrMagnitude < 0.0001f)
            {
                return;
            }

            Vector3 localAim = _hand.InverseTransformDirection(aim.normalized);
            if (localAim.sqrMagnitude < 0.0001f)
            {
                return;
            }

            transform.localRotation = Quaternion.FromToRotation(Vector3.forward, localAim.normalized);
            transform.localPosition = new Vector3(0.008f, 0f, -0.06f);
        }

        void EnsureBlade()
        {
            if (_blade != null)
            {
                return;
            }

            string resource = SwordResource;
            if (_configuration.ModelResource == "FallenGuard")
            {
                resource = "GuardSword";
            }

            GameObject authored = Resources.Load<GameObject>(resource);
            if (authored != null)
            {
                GameObject sword = Instantiate(authored, transform, false);
                sword.name = resource;
                Collider[] colliders = sword.GetComponentsInChildren<Collider>(true);
                for (int i = 0; i < colliders.Length; i++)
                {
                    Destroy(colliders[i]);
                }

                _blade = sword.transform;
                _authoredSword = true;
                return;
            }

            var blade = GameObject.CreatePrimitive(PrimitiveType.Cube);
            blade.name = "PracticeBlade";
            blade.transform.SetParent(transform, false);
            Collider collider = blade.GetComponent<Collider>();
            if (collider != null)
            {
                Destroy(collider);
            }

            Renderer renderer = blade.GetComponent<Renderer>();
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader != null && renderer != null)
            {
                var material = new Material(shader);
                if (material.HasProperty("_BaseColor"))
                {
                    material.SetColor("_BaseColor", new Color(0.22f, 0.24f, 0.27f));
                }

                renderer.sharedMaterial = material;
            }

            _blade = blade.transform;
        }

        static Transform FindHand(Transform root)
        {
            if (root == null)
            {
                return null;
            }

            SkinnedMeshRenderer[] skinned = root.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            for (int i = 0; i < skinned.Length; i++)
            {
                Transform[] bones = skinned[i].bones;
                if (bones == null)
                {
                    continue;
                }

                for (int b = 0; b < bones.Length; b++)
                {
                    if (bones[b] != null && IsRightHand(bones[b].name))
                    {
                        return bones[b];
                    }
                }
            }

            return FindLoose(root);
        }

        static bool IsRightHand(string name)
        {
            return string.Equals(name, "hand_r", System.StringComparison.OrdinalIgnoreCase)
                || name.EndsWith(":hand_r", System.StringComparison.OrdinalIgnoreCase)
                || name.EndsWith("_hand_r", System.StringComparison.OrdinalIgnoreCase)
                || string.Equals(name, "Palm.R", System.StringComparison.Ordinal);
        }

        static Transform FindLoose(Transform root)
        {
            if (IsRightHand(root.name))
            {
                return root;
            }

            for (int i = 0; i < root.childCount; i++)
            {
                Transform found = FindLoose(root.GetChild(i));
                if (found != null)
                {
                    return found;
                }
            }

            return null;
        }
    }
}
