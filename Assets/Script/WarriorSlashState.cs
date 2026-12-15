using UnityEngine;

public class WarriorSlashState : StateMachineBehaviour
{
    private static readonly int IsAttacking = Animator.StringToHash("isAttacking");
    private static readonly int SlashFinished = Animator.StringToHash("SlashFinished");

    public override void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (stateInfo.normalizedTime >= 1f)
        {
            animator.SetBool(IsAttacking, false);
            animator.SetTrigger(SlashFinished);
        }
    }
}
