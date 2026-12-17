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

            var pivot = new GameObject("Visual");
            pivot.transform.SetParent(transform, false);
            GameObject instance = Instantiate(prefab, pivot.transform, false);
            instance.name = "Model";
            StripColliders(instance);
            pivot.AddComponent<RigUpright>();
            SetLayer(pivot, gameObject.layer);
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
            var socketObject = new GameObject("WeaponSocket");
            socketObject.transform.SetParent(pivot.transform, false);
            _socket = socketObject.AddComponent<WeaponSocket>();
            _socket.Attach(animator, configuration, transform);
            HasModel = true;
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
