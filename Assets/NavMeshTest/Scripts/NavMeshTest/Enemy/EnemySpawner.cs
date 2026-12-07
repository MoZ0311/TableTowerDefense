using UnityEngine;

/// <summary>
/// 敵の生成を管理するクラス。
/// </summary>
namespace NavMeshTest
{
    public class EnemySpawner : MonoBehaviour
    {
        [Header("敵Prefab")]
        [SerializeField] private GameObject ladderEnemyPrefab;
        [SerializeField] private GameObject meleeEnemyPrefab;
        [SerializeField] private GameObject rangedEnemyPrefab;

        [Header("参照")]
        [SerializeField] private Transform target;
        [SerializeField] private Transform arraws;
        [SerializeField] private StageManager stageManager;
        [SerializeField] private LadderPointManager ladderPointManager;
        [SerializeField] private RangedAttackPointManager rangedAttackPointManager;

        private void Start()
        {
            stageManager.UpdateNavMesh();

            ladderPointManager.Initialize(stageManager.GetObstacles());
            rangedAttackPointManager.Initialize(stageManager.GetObstacles());
        }

        [ContextMenu("梯子敵を生成")]
        private void SpawnLadderEnemy()
        {
            LadderEnemy enemy = CreateEnemy<LadderEnemy>(ladderEnemyPrefab);
            if (enemy == null) return;

            if (!ladderPointManager.TryReservePoint(transform.position, enemy, out Vector3 targetPoint))
            {
                Destroy(enemy.gameObject);
                return;
            }

            enemy.Init(target.transform, ladderPointManager, targetPoint);
        }

        [ContextMenu("近距離敵を生成")]
        private void SpawnMeleeEnemy()
        {
            MeleeEnemy enemy = CreateEnemy<MeleeEnemy>(meleeEnemyPrefab);
            if (enemy == null) return;

            enemy.Init(target.transform);
        }

        [ContextMenu("遠距離敵を生成")]
        private void SpawnRangedEnemy()
        {
            RangedEnemy enemy = CreateEnemy<RangedEnemy>(rangedEnemyPrefab);
            if (enemy == null) return;

            enemy.Init(target.transform, arraws, rangedAttackPointManager);
        }

        /// <summary>
        /// 指定されたPrefabから敵を生成する。
        /// </summary>
        private T CreateEnemy<T>(GameObject prefab) where T : Component
        {
            if (prefab == null) return null;

            GameObject obj = Instantiate(prefab, transform.position, Quaternion.identity, transform);

            T enemy = obj.GetComponent<T>();

            if (enemy == null)
            {
                Debug.LogError($"敵Prefabに{typeof(T).Name}がありません。", obj);
                Destroy(obj);
                return null;
            }

            return enemy;
        }
    }
}
