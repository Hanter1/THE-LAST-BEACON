using UnityEngine;

namespace TheLastBeacon.Presentation.Animation
{
    /// <summary>
    /// Calls <see cref="AnimationEventReceiver"/> from the attack state.
    /// Leaving the state closes the window, including when the action is interrupted.
    /// </summary>
    public sealed class AttackWindowStateBehaviour : StateMachineBehaviour
    {
        public float OpenNormalized = 0.3f;

        public float CloseNormalized = 0.6f;

        bool _opened;

        public override void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
        {
            _opened = false;
        }

        public override void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
        {
            AnimationEventReceiver receiver = Find(animator);
            if (receiver == null)
            {
                return;
            }

            float time = stateInfo.normalizedTime;
            if (time < 0f)
            {
                return;
            }

            if (!_opened && time >= OpenNormalized && time < CloseNormalized)
            {
                if (receiver.TryOpenWindow())
                {
                    _opened = true;
                }
            }

            if (_opened && time >= CloseNormalized)
            {
                receiver.OnAttackWindowClosed();
                _opened = false;
            }
        }

        public override void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
        {
            AnimationEventReceiver receiver = Find(animator);
            if (receiver != null)
            {
                receiver.OnAttackInterrupted();
            }

            _opened = false;
        }

        static AnimationEventReceiver Find(Animator animator)
        {
            if (animator == null)
            {
                return null;
            }

            AnimationEventReceiver receiver = animator.GetComponent<AnimationEventReceiver>();
            if (receiver != null)
            {
                return receiver;
            }

            return animator.GetComponentInParent<AnimationEventReceiver>();
        }
    }
}
