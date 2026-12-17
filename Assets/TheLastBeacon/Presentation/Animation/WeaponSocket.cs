using System;
using TheLastBeacon.Domain.Animation;
using UnityEngine;

namespace TheLastBeacon.Presentation.Animation
{
    /// <summary>
    /// Parents a weapon to the right hand. The blade mesh is a placeholder cube.
    /// </summary>
    public sealed class WeaponSocket : MonoBehaviour
    {
        AnimationConfiguration _configuration;
        Transform _blade;
        bool _attached;

        public WeaponGrip Current { get; private set; }

        public void Attach(Animator animator, AnimationConfiguration configuration)
        {
            if (animator == null)
            {
                throw new ArgumentNullException(nameof(animator));
            }

            if (configuration == null)
            {
                throw new ArgumentNullException(nameof(configuration));
            }

            _configuration = configuration;
            Transform bone = null;
            if (animator.avatar != null && animator.avatar.isHuman)
            {
                bone = animator.GetBoneTransform(HumanBodyBones.RightHand);
            }

            if (bone == null)
            {
                bone = FindNamed(animator.transform, configuration.HandBoneNames);
            }

            if (bone != null)
            {
                transform.SetParent(bone, false);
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

        public void Equip(string weaponId)
        {
            if (!_attached || _configuration == null)
            {
                throw new InvalidOperationException("Weapon socket is not attached.");
            }

            WeaponGrip grip = _configuration.FindWeapon(weaponId);
            Current = grip;
            transform.localPosition = new Vector3(grip.LocalX, grip.LocalY, grip.LocalZ);
            transform.localRotation = Quaternion.Euler(grip.EulerX, grip.EulerY, grip.EulerZ);
            EnsureBlade();
            _blade.localScale = new Vector3(grip.ScaleX, grip.ScaleY, grip.ScaleZ);
        }

        void EnsureBlade()
        {
            if (_blade != null)
            {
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
                    material.SetColor("_BaseColor", new Color(0.72f, 0.74f, 0.78f));
                }

                renderer.sharedMaterial = material;
            }

            _blade = blade.transform;
        }

        static Transform FindNamed(Transform root, System.Collections.Generic.IReadOnlyList<string> names)
        {
            for (int i = 0; i < names.Count; i++)
            {
                Transform found = FindRecursive(root, names[i]);
                if (found != null)
                {
                    return found;
                }
            }

            return null;
        }

        static Transform FindRecursive(Transform root, string name)
        {
            if (root.name == name)
            {
                return root;
            }

            for (int i = 0; i < root.childCount; i++)
            {
                Transform found = FindRecursive(root.GetChild(i), name);
                if (found != null)
                {
                    return found;
                }
            }

            return null;
        }
    }
}
