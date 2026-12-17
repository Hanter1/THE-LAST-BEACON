using UnityEngine;

namespace TheLastBeacon.Presentation.Animation
{
    /// <summary>
    /// Drops a trigger when a state begins so an any-state transition
    /// does not play that trigger again after this state ends.
    /// </summary>
    public sealed class ResetTriggerOnEnter : StateMachineBehaviour
    {
        public string TriggerName;

        public override void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
        {
            if (animator != null && !string.IsNullOrEmpty(TriggerName))
            {
                animator.ResetTrigger(TriggerName);
            }
        }
    }
}
