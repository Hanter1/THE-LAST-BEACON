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
        /// The Quaternius Unity export is Z-up. Imported without a baked conversion, the
        /// bind pose lies on the floor. Pick the pitch that makes the mesh tallest and
        /// keeps its volume above the feet, then plant the lowest vertex on the parent.
        /// </summary>
        static void StandUpright(GameObject instance)
        {
            Transform visual = instance.transform;
            if (visual.parent == null)
            {
                return;
            }

            Renderer[] renderers = instance.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0)
            {
                return;
            }

            Quaternion imported = visual.localRotation;
            float bestScore = float.NegativeInfinity;
            Quaternion best = imported;
            float[] pitches = { 0f, 90f, -90f, 180f };
            for (int i = 0; i < pitches.Length; i++)
            {
                visual.localRotation = imported * Quaternion.Euler(pitches[i], 0f, 0f);
                Bounds bounds = Encapsulate(renderers);
                float above = bounds.center.y - visual.parent.position.y;
                float score = bounds.size.y + (above * 0.25f);
                if (score > bestScore)
                {
                    bestScore = score;
                    best = visual.localRotation;
                }
            }

            visual.localRotation = best;
            Bounds planted = Encapsulate(renderers);
            float lift = visual.parent.position.y - planted.min.y;
            visual.position += Vector3.up * lift;
        }

        static Bounds Encapsulate(Renderer[] renderers)
        {
            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
            {
                bounds.Encapsulate(renderers[i].bounds);
            }

            return bounds;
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
