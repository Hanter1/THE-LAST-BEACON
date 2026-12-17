using System;
using TheLastBeacon.Domain.Animation;
using TheLastBeacon.Domain.Combat;
using TheLastBeacon.Presentation.Combat;
using UnityEngine;

namespace TheLastBeacon.Presentation.Animation
{
    /// <summary>
    /// Puts a skinned model on a child of the body. The CharacterController stays on the root.
    /// A missing model leaves the placeholder renderer in place.
    /// </summary>
    public sealed class CharacterVisualMount : MonoBehaviour
    {
        WeaponSocket _socket;

        public bool HasModel { get; private set; }

        public WeaponSocket Socket
        {
            get { return _socket; }
        }

        public void Mount(
            Renderer placeholder,
            CombatActor actor,
            AttackWindow window,
            CombatAnimationDriver driver,
            PlayerAnimatorController presenter,
            AnimationConfiguration configuration)
        {
            if (actor == null)
            {
                throw new ArgumentNullException(nameof(actor));
            }

            if (window == null)
            {
                throw new ArgumentNullException(nameof(window));
            }

            if (driver == null)
            {
                throw new ArgumentNullException(nameof(driver));
            }

            if (presenter == null)
            {
                throw new ArgumentNullException(nameof(presenter));
            }

            if (configuration == null)
            {
                throw new ArgumentNullException(nameof(configuration));
            }

            GameObject prefab = Resources.Load<GameObject>(configuration.ModelResource);
            if (prefab == null)
            {
                return;
            }

            GameObject instance = Instantiate(prefab, transform, false);
            instance.name = "Visual";
            StripColliders(instance);
            StandUpright(instance);
            SetLayer(instance, gameObject.layer);
            if (placeholder != null)
            {
                placeholder.enabled = false;
            }

            Animator animator = instance.GetComponentInChildren<Animator>();
            if (animator == null)
            {
                animator = instance.AddComponent<Animator>();
            }

            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            RuntimeAnimatorController controller = Resources.Load<RuntimeAnimatorController>(configuration.ControllerResource);
            if (controller != null)
            {
                animator.runtimeAnimatorController = controller;
                window.UseAnimatorEvents();
            }

            presenter.Bind(animator);
            driver.BindPresenter(presenter);

            AnimationEventReceiver receiver = animator.GetComponent<AnimationEventReceiver>();
            if (receiver == null)
            {
                receiver = animator.gameObject.AddComponent<AnimationEventReceiver>();
            }

            receiver.Initialize(window, actor);
            _socket = animator.gameObject.AddComponent<WeaponSocket>();
            _socket.Attach(animator, configuration);
            HasModel = true;
        }

        /// <summary>
        /// The Quaternius file is Z-up, so the imported bind pose lies on the floor.
        /// Renderer bounds do not change until the frame ends, so the head and feet
        /// transforms are what decide the rotation.
        /// </summary>
        static void StandUpright(GameObject instance)
        {
            Transform visual = instance.transform;
            if (visual.parent == null)
            {
                return;
            }

            Transform head = FindNamed(visual, "Head");
            Transform footL = FindNamed(visual, "foot_l");
            Transform footR = FindNamed(visual, "foot_r");
            if (head == null || footL == null || footR == null)
            {
                visual.localRotation = visual.localRotation * Quaternion.Euler(-90f, 0f, 0f);
                return;
            }

            Vector3 feet = (footL.position + footR.position) * 0.5f;
            Vector3 bodyUp = head.position - feet;
            if (bodyUp.sqrMagnitude < 0.0001f)
            {
                return;
            }

            visual.rotation = Quaternion.FromToRotation(bodyUp, Vector3.up) * visual.rotation;

            Vector3 across = footR.position - footL.position;
            across.y = 0f;
            Vector3 parentForward = visual.parent.forward;
            parentForward.y = 0f;
            if (across.sqrMagnitude > 0.0001f && parentForward.sqrMagnitude > 0.0001f)
            {
                Vector3 facing = Vector3.Cross(Vector3.up, across.normalized);
                if (facing.sqrMagnitude > 0.0001f)
                {
                    visual.rotation = Quaternion.FromToRotation(facing, parentForward.normalized) * visual.rotation;
                }
            }

            feet = (footL.position + footR.position) * 0.5f;
            visual.position += Vector3.up * (visual.parent.position.y - feet.y);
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

        static void StripColliders(GameObject root)
        {
            Collider[] colliders = root.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < colliders.Length; i++)
            {
                Destroy(colliders[i]);
            }
        }

        static void SetLayer(GameObject root, int layer)
        {
            root.layer = layer;
            Transform transform = root.transform;
            for (int i = 0; i < transform.childCount; i++)
            {
                SetLayer(transform.GetChild(i).gameObject, layer);
            }
        }
    }
}
