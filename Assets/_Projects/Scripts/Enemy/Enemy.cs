using DG.Tweening;
using UnityEngine;

public abstract class Enemy : MonoBehaviour
{
    protected enum EnemyState
    {
        Wait,
        Move,
        Attack,
        Skill,
        Die
    }

    [SerializeField] float moveSpeed;
    [SerializeField] float maxHealth;
    [SerializeField] protected float attackDamage;
    [SerializeField] protected float attackRange;
    [SerializeField] protected float attackInterval;

    protected Tower tower;
    protected Transform target;
    protected EnemyState enemyState;
    float currentHealth;
    float attackTimer;

    void OnEnable()
    {
        // Towerスクリプトの検索、取得
        tower = FindAnyObjectByType<Tower>();
        if (tower == null)
        {
            Debug.LogError("Tower Not Found");
            Destroy(gameObject);
        }

        tower.OnTowerDestroyed += SetWaitState;

        // ステータスの初期化
        InitializeStatus();
    }

    void OnDisable()
    {
        tower.OnTowerDestroyed -= SetWaitState;
    }

    /// <summary>
    /// 各種初期化処理
    /// 最初はMoveステートから開始
    /// </summary>
    void InitializeStatus()
    {
        target = tower.transform;
        enemyState = EnemyState.Move;
        currentHealth = maxHealth;
        attackTimer = attackInterval;
    }

    void Update()
    {
        switch (enemyState)
        {
            case EnemyState.Wait:
                UpdateWait();
                break;

            case EnemyState.Move:
                UpdateMove();
                break;

            case EnemyState.Attack:
                UpdateAttack();
                break;

            case EnemyState.Skill:
            case EnemyState.Die:
            default:
                return;
        }
    }

    /// <summary>
    /// 待機中の処理
    /// </summary>
    protected virtual void UpdateWait()
    {
        Wait();
    }

    protected virtual void Wait()
    {
        LookTarget();
    }

    /// <summary>
    /// 移動中の処理
    /// </summary>
    protected virtual void UpdateMove()
    {
        Move();

        float distance = Vector3.Distance(transform.position, target.position);
        if (distance <= attackRange)
        {
            enemyState = EnemyState.Attack;
        }
    }

    protected virtual void Move()
    {
        transform.position = Vector3.MoveTowards(transform.position, LookTarget(), moveSpeed * Time.deltaTime);
    }

    /// <summary>
    /// 攻撃中の処理
    /// </summary>
    protected virtual void UpdateAttack()
    {
        attackTimer -= Time.deltaTime;
        if (attackTimer <= 0)
        {
            Attack();
            attackTimer = attackInterval;
        }

        float distance = Vector3.Distance(transform.position, target.position);
        if (distance > attackRange)
        {
            enemyState = EnemyState.Move;
        }
    }

    protected virtual void Attack()
    {
        tower.TakeDamage(attackDamage);
    }

    /// <summary>
    /// ターゲットの方向を向く処理
    /// </summary>
    /// <returns>高さを自分基準に補正した、ターゲット座標</returns>
    Vector3 LookTarget()
    {
        Vector3 targetPosition = target.position;
        targetPosition.y = transform.position.y;
        transform.LookAt(targetPosition);

        return targetPosition;
    }

    /// <summary>
    /// 被ダメージ処理
    /// </summary>
    /// <param name="damageAmount">被ダメージ量</param>
    public virtual void TakeDamage(float damageAmount)
    {
        if (enemyState == EnemyState.Die)
        {
            return;
        }

        // 0以下にならないように調整
        currentHealth = Mathf.Max(0, currentHealth - damageAmount);
        if (currentHealth <= 0)
        {
            enemyState = EnemyState.Die;
            Die();
        }
    }

    protected virtual void Die()
    {
        Destroy(gameObject);
    }

    void SetWaitState()
    {
        enemyState = EnemyState.Wait;
    }

    void OnDrawGizmos()
    {
        Gizmos.color = Color.orangeRed;
        Gizmos.DrawWireSphere(transform.position, attackRange);
    }
}
