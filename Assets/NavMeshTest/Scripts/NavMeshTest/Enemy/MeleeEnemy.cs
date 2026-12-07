using UnityEngine;

/// <summary>
/// 近距離攻撃を行う敵の動作を管理するクラス。
/// </summary>
public class MeleeEnemy : EnemyMove
{
    [Header("近距離攻撃")]
    [SerializeField] private float attackRange = 1f;
    [SerializeField] private float attackInterval = 1f;
    [SerializeField] private int attackDamage = 1;

    private bool isAttacking;
    private float nextAttackTime;

    /// <summary>
    /// 近距離敵を初期化する。
    /// </summary>
    public void Init(Transform target)
    {
        InitializeBase(target);

        if (this.target == null || agent == null) return;

        MoveToTower();
    }

    private void Update()
    {
        if (target == null || agent == null) return;

        float distance = GetTargetDistance();

        if (distance <= attackRange && CanAttackTarget())
        {
            agent.isStopped = true;

            if (!isAttacking) Attack();

            return;
        }

        if (isAttacking) return;

        agent.isStopped = false;

        if (!agent.pathPending && !agent.hasPath) MoveToTower();
    }

    private void Attack()
    {
        if (Time.time < nextAttackTime) return;

        isAttacking = true;
        nextAttackTime = Time.time + attackInterval;

        animator.SetBool(IsWalkHash, false);
        animator.SetTrigger(SlashHash);
    }

    // Animation Eventから呼び出す
    public void OnAttackHit()
    {
        target.GetComponent<Tower>().TakeDamage(attackDamage);
    }

    // 攻撃アニメーションの終了時に呼び出す
    public void OnAttackEnd()
    {
        isAttacking = false;
    }
}
