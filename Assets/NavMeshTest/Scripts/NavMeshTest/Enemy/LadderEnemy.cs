using UnityEngine;
using DG.Tweening;

/// <summary>
/// 梯子を制作する敵の動作を管理するクラス。
/// </summary>
public class LadderEnemy : EnemyMove
{
    [Header("梯子設定")]
    [SerializeField] private float ladderMoveSpeed = 1f;
    [SerializeField] private float attackRange = 1f;
    [SerializeField] private float buildTime = 5f;
    [SerializeField] private GameObject ladderPrefab;
    [SerializeField] private float ladderOffset = 0.01f;

    private LadderPointManager pointManager;
    private Vector3 ladderTarget;
    private GameObject ladderObject;
    private LadderVisual ladderVisual;
    private Tween buildTween;
    private float obstacleHeight;
    private float buildProgress;
    private bool isBuilding;
    private bool isInitialized;

    /// <summary>
    /// 梯子敵を初期化する。
    /// </summary>
    public void Init(Transform target, LadderPointManager manager, Vector3 targetPoint)
    {
        InitializeBase(target);

        pointManager = manager;
        ladderTarget = targetPoint;

        if (this.target == null || agent == null || ladderPrefab == null)
        {
            Die();
            return;
        }

        agent.speed = speed;
        agent.SetDestination(ladderTarget);
        animator.SetBool(IsWalkHash, true);

        isInitialized = true;
    }

    private void Update()
    {
        if (!isInitialized || agent == null || isBuilding) return;

        agent.speed = agent.isOnOffMeshLink ? ladderMoveSpeed : speed;

        if (Vector3.Distance(transform.position, ladderTarget) <= attackRange)
            StartBuilding();
    }

    /// <summary>
    /// 梯子の制作を開始する。
    /// </summary>
    private void StartBuilding()
    {
        isBuilding = true;
        agent.isStopped = true;
        animator.SetBool(IsWalkHash, false);

        if (pointManager == null || !pointManager.TryGetObstacle(this, out BoxCollider obstacle))
        {
            Die();
            return;
        }

        // 保存されている梯子の情報を取得
        if (!pointManager.TryGetLadderData(this, out ladderObject, out buildProgress, out obstacleHeight))
        {
            Die();
            return;
        }

        // 梯子が存在しない場合は新しく生成
        if (ladderObject == null)
        {
            obstacleHeight = obstacle.bounds.size.y;
            buildProgress = 0f;

            CreateLadder(obstacle);

            if (ladderVisual == null) return;

            pointManager.SetLadderObject(this, ladderObject, obstacleHeight);
        }
        else
        {
            // 既存の梯子を取得
            ladderVisual = ladderObject.GetComponent<LadderVisual>();

            if (ladderVisual == null)
            {
                Debug.LogError("保存された梯子にLadderVisualがありません。", ladderObject);
                Die();
                return;
            }
        }

        // 保存された進捗を見た目に反映
        ladderVisual.SetHeight(obstacleHeight * buildProgress);

        // すでに完成している場合
        if (buildProgress >= 1f)
        {
            CompleteLadder();
            return;
        }

        // 残りの制作時間を計算
        float remainingTime = buildTime * (1f - buildProgress);

        // 梯子の制作を再開
        buildTween = DOVirtual.Float(buildProgress, 1f, remainingTime, value =>
        {
            buildProgress = value;

            ladderVisual.SetHeight(obstacleHeight * buildProgress);
            pointManager.SetBuildProgress(this, buildProgress);
        })
        .SetEase(Ease.Linear)
        .SetLink(gameObject, LinkBehaviour.KillOnDestroy)
        .OnComplete(CompleteLadder);
    }

    /// <summary>
    /// 梯子を生成する。
    /// </summary>
    private void CreateLadder(BoxCollider obstacle)
    {
        Vector3 position = ladderTarget;
        position.y = obstacle.bounds.min.y;

        Vector3 localTowerPosition = obstacle.transform.InverseTransformPoint(target.transform.position);
        Vector3 center = obstacle.center;

        bool useXFace = Mathf.Abs(localTowerPosition.x - center.x) > Mathf.Abs(localTowerPosition.z - center.z);

        Vector3 direction = useXFace
            ? obstacle.transform.right * (localTowerPosition.x > center.x ? -1f : 1f)
            : obstacle.transform.forward * (localTowerPosition.z > center.z ? -1f : 1f);

        Quaternion rotation = Quaternion.LookRotation(direction, obstacle.transform.up);

        position += direction * ladderOffset;

        ladderObject = Instantiate(ladderPrefab, position, rotation, pointManager.transform);
        ladderVisual = ladderObject.GetComponent<LadderVisual>();

        if (ladderVisual == null)
        {
            Debug.LogError("LadderPrefabにLadderVisualがありません。", ladderObject);
            Destroy(ladderObject);
            ladderObject = null;
            Die();
            return;
        }

        ladderVisual.SetHeight(0f);
    }

    /// <summary>
    /// 梯子の制作を完了する。
    /// </summary>
    private void CompleteLadder()
    {
        if (ladderVisual == null) return;

        buildProgress = 1f;

        pointManager.SetBuildProgress(this, 1f);
        ladderVisual.SetHeight(obstacleHeight);
        ladderVisual.CompleteLadder();

        pointManager.CompletePoint(this);

        Die();
    }

    /// <summary>
    /// 敵が死亡したときの処理。
    /// </summary>
    public override void Die()
    {
        if (isBuilding && pointManager != null)
            pointManager.SetBuildProgress(this, buildProgress);

        buildTween?.Kill(false);
        buildTween = null;

        if (pointManager != null)
            pointManager.ReleasePoint(this);

        base.Die();
    }
}
