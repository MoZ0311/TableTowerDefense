using UnityEngine;
using UnityEngine.AI;
using DG.Tweening;

/// <summary>
/// 遠距離攻撃を行う敵の動作を管理するクラス。
/// </summary>
public class RangedEnemy : EnemyMove
{
    [Header("攻撃設定")]
    [SerializeField] private float attackRange = 5f;
    [SerializeField] private float attackInterval = 1f;
    [SerializeField] private int attackDamage = 1;

    [Header("矢の設定")]
    [SerializeField] private GameObject arrowPrefab;
    [SerializeField] private Transform firePoint;
    [SerializeField] private float arrowSpeed = 5f;

    private RangedAttackPointManager pointManager;
    private Vector3 attackPoint;
    private float nextAttackTime;
    private bool hasAttackPoint;
    private bool arrivedAtAttackPoint;
    private bool isAttacking;
    private GameObject preparedArrow;
    private Transform arrows;

    /// <summary>
    /// 遠距離敵を初期化する。
    /// </summary>
    public void Init(Transform target, Transform arrows, RangedAttackPointManager manager)
    {
        InitializeBase(target);
        this.arrows = arrows;
        pointManager = manager;

        if (this.target == null || agent == null) return;

        if (pointManager != null &&
            pointManager.TryReserveAttackPoint(transform.position, this, out attackPoint))
        {
            hasAttackPoint = true;
            agent.SetDestination(attackPoint);
            animator.SetBool(IsWalkHash, true);
        }
        else
        {
            MoveToTower();
        }
    }

    private void Update()
    {
        if (target == null || agent == null || !agent.isOnNavMesh) return;

        if (hasAttackPoint)
        {
            UpdateAttackPoint();
            return;
        }

        float distance = GetTargetDistance();

        if (distance <= attackRange && CanAttackTarget())
        {
            agent.isStopped = true;

            if (!LookAtTarget()) return;

            if (!isAttacking) Attack();

            return;
        }

        if (isAttacking) return;

        agent.isStopped = false;

        if (!agent.pathPending && !agent.hasPath) MoveToTower();
    }

    /// <summary>
    /// 狙撃ポイントでの行動を管理する。
    /// </summary>
    private void UpdateAttackPoint()
    {
        if (!arrivedAtAttackPoint)
        {
            if (agent.pathPending) return;

            if (agent.pathStatus != NavMeshPathStatus.PathComplete)
            {
                AbandonAttackPoint();
                return;
            }

            if (!agent.hasPath || agent.remainingDistance > agent.stoppingDistance + 0.05f) return;

            arrivedAtAttackPoint = true;
            agent.isStopped = true;
            agent.ResetPath();
            animator.SetBool(IsWalkHash, false);
        }

        agent.isStopped = true;

        if (!LookAtTarget()) return;

        if (!isAttacking) Attack();
    }

    private void AbandonAttackPoint()
    {
        pointManager?.ReleaseAttackPoint(this);
        hasAttackPoint = false;
        arrivedAtAttackPoint = false;
        agent.isStopped = false;
        MoveToTower();
    }

    private void Attack()
    {
        if (Time.time < nextAttackTime) return;

        isAttacking = true;
        nextAttackTime = Time.time + attackInterval;

        animator.SetBool(IsWalkHash, false);
        animator.SetTrigger(AimHash);

        if (arrowPrefab == null || firePoint == null) return;

        // 矢を生成してfirePointの子オブジェクトにする
        preparedArrow = Instantiate(arrowPrefab, firePoint.position, Quaternion.Euler(0f, 90f, 0f), arrows);
    }

    // Animation Eventから呼び出す
    public void OnAttackHit()
    {
        if (preparedArrow == null || target == null) return;

        // 発射位置からターゲットまでの距離を計算する
        float distance = Vector3.Distance(firePoint.position, target.transform.position);

        // 距離と矢の速度から移動にかかる時間を計算する
        float duration = distance / arrowSpeed;

        // 距離5で高さ0.1、距離10で高さ1.0になるように調整する
        float dynamicArcHeight = Mathf.Lerp(0.1f, 1f, Mathf.InverseLerp(5f, 10f, distance));

        // 矢の移動開始位置を保存する（移動方向の計算用）
        Vector3 previousPosition = preparedArrow.transform.position;

        // DOJumpを使用して矢をターゲットの位置まで弧を描くように移動させる
        preparedArrow.transform.DOJump(target.transform.position, dynamicArcHeight, 1, duration)
            .SetEase(Ease.Linear)
            .OnUpdate(() =>
            {
                // 前回の位置から現在の位置への移動方向を計算する
                Vector3 direction = preparedArrow.transform.position - previousPosition;

                // 矢の向きを移動方向に合わせる
                if (direction.sqrMagnitude > 0.0001f)
                    preparedArrow.transform.rotation = Quaternion.LookRotation(direction);

                // 現在の位置を次回の移動方向計算用に保存する
                previousPosition = preparedArrow.transform.position;
            })
            .OnComplete(() =>
            {
                target.GetComponent<Tower>().TakeDamage(attackDamage);
                Destroy(preparedArrow);
            });
    }

    // 攻撃アニメーションの終了時に呼び出す
    public void OnAttackEnd()
    {
        isAttacking = false;

        // 発射されずに残った矢があれば削除する
        if (preparedArrow != null)
        {
            Destroy(preparedArrow);
            preparedArrow = null;
        }
    }

    private bool LookAtTarget()
    {
        Vector3 direction = target.transform.position - transform.position;
        direction.y = 0f;

        if (direction.sqrMagnitude < 0.001f) return true;

        Quaternion rotation = Quaternion.LookRotation(direction) * Quaternion.Euler(0f, 90f, 0f);

        transform.rotation = Quaternion.RotateTowards(transform.rotation, rotation, agent.angularSpeed * Time.deltaTime);

        return Quaternion.Angle(transform.rotation, rotation) < 0.5f;
    }

    private void OnDestroy()
    {
        if (pointManager != null) pointManager.ReleaseAttackPoint(this);
    }
}
