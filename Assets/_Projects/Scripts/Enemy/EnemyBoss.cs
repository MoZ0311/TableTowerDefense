using UnityEngine;

public class EnemyBoss : Enemy
{
    [SerializeField] Animator animator;
    [SerializeField] float destroyDelay;
    private static readonly int IsMovingHash = Animator.StringToHash("isMoving");
    private static readonly int AttackTriggerHash = Animator.StringToHash("attackTrigger");
    private static readonly int DamageTriggerHash = Animator.StringToHash("damageTrigger");

    const float AttackAnimationLength = 1.6f;
    const float AttackedAnimationTime = 0.35f;
    bool hasAttacked;

    protected override void UpdateWait()
    {
        animator.SetBool(IsMovingHash, false);
        base.UpdateWait();
    }

    protected override void UpdateMove()
    {
        animator.SetBool(IsMovingHash, true);
        base.UpdateMove();
    }

    protected override void UpdateAttack()
    {
        animator.SetBool(IsMovingHash, false);
        var animationInfo = animator.GetCurrentAnimatorStateInfo(0);
        if (animationInfo.IsName("Attack"))
        {
            if (!hasAttacked && animationInfo.normalizedTime >= AttackedAnimationTime)
            {
                hasAttacked = true;
                base.Attack();
            }
        }
        else
        {
            hasAttacked = false;
            animator.speed = 1;
        }
        base.UpdateAttack();
    }

    protected override void Attack()
    {
        if (attackInterval <= 0)
        {
            attackInterval = 0.01f;
        }
        animator.speed = AttackAnimationLength / attackInterval;
        animator.SetTrigger(AttackTriggerHash);
    }

    protected override void Die()
    {
        animator.speed = 1;
        animator.SetTrigger(DamageTriggerHash);

        Invoke(nameof(DestroyObject), destroyDelay);
    }

    void DestroyObject()
    {
        Destroy(gameObject);
    }
}
