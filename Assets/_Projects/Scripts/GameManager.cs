using System.Collections.Generic;
using UnityEngine;
using EnemyType = EnemySpawner.EnemyType;

public class GameManager : MonoBehaviour
{
    public enum GameState
    {
        None,
        StageDetection,
        StandardBattle,
        BossBattle,
        Result
    }

    [Header("Scripts")]
    [SerializeField] StageManager stageManager;
    [SerializeField] Tower towerInGamePrefab;
    [SerializeField] Transform towerRoot;
    [SerializeField] EnemySpawner enemySpawner;

    [Header("Game")]
    [SerializeField] float timeLimit;
    [SerializeField] int maxEnemyCount;
    [SerializeField] int spawnCount;
    [SerializeField] float spawnInterval;

    [Header("UI")]
    [SerializeField] GameUIManager gameUI;
    [SerializeField] TableBoundingUIManager tableBoundingUI;
    [SerializeField] ResultUIManager resultUI;

    public float CurrentTime { get; private set; }
    public bool HasWonGame { get; private set; }

    readonly List<Enemy> enemyList = new();
    GameState gameState;
    Tower tower = null;
    float spawnTimer;

    void OnEnable()
    {
        stageManager.OnStageFinalized += StartGame;

        if (tower != null)
        {
            tower.OnTowerDestroyed += LoseGame;
        }
    }

    void OnDisable()
    {
        stageManager.OnStageFinalized -= StartGame;

        if (tower != null)
        {
            tower.OnTowerDestroyed -= LoseGame;
        }
    }

    void Start()
    {
        gameState = GameState.StageDetection;
    }

    void Update()
    {
        switch (gameState)
        {
            case GameState.StageDetection:

                // UI状態の更新
                gameUI.enabled = false;
                tableBoundingUI.enabled = true;
                resultUI.enabled = false;
                break;

            case GameState.StandardBattle:

                // UI状態の更新
                gameUI.enabled = true;
                tableBoundingUI.enabled = false;
                resultUI.enabled = false;

                // ゲーム進行
                UpdateStandardBattle();
                break;

            case GameState.BossBattle:

                // UI状態の更新
                gameUI.enabled = true;
                tableBoundingUI.enabled = false;
                resultUI.enabled = false;

                // ボスバトルの更新処理
                UpdateBossBattle();
                break;

            case GameState.Result:

                // UI状態の更新
                gameUI.enabled = false;
                tableBoundingUI.enabled = false;
                resultUI.enabled = true;
                break;

            default:
                return;
        }
    }

    void StartGame(Transform towerTransform)
    {
        // ゲーム用のタワーを生成
        tower = Instantiate(towerInGamePrefab, towerRoot, false);
        tower.transform.rotation = towerTransform.rotation;

        // タワー破壊時のイベント登録
        tower.OnTowerDestroyed += LoseGame;

        // ゲームの開始処理
        gameState = GameState.StandardBattle;
        CurrentTime = timeLimit;
        spawnTimer = 0;
    }

    void LoseGame()
    {
        gameState = GameState.Result;
    }

    void UpdateStandardBattle()
    {
        // リスト更新
        enemyList.RemoveAll(enemy => enemy == null);

        // 経過時間とスポーン間隔を計算
        float elapsedTime = Time.deltaTime;
        CurrentTime -= elapsedTime;
        spawnTimer -= elapsedTime;

        // タイムアップでボス戦へ遷移
        if (CurrentTime <= 0)
        {
            gameState = GameState.BossBattle;
            ResetEnemies();
            SpawnBossEnemies();
            return;
        }

        // スポーン処理
        if (enemyList.Count < maxEnemyCount && spawnTimer <= 0)
        {
            SpawnStandardEnemies();
            spawnTimer = spawnInterval;
        }
    }

    void UpdateBossBattle()
    {
        // リスト更新
        enemyList.RemoveAll(enemy => enemy == null);
        if (enemyList.Count <= 0)
        {
            HasWonGame = true;
            gameState = GameState.Result;
        }
    }

    void SpawnStandardEnemies()
    {
        int count = Mathf.Min(spawnCount, maxEnemyCount - enemyList.Count);
        if (count <= 0)
        {
            return;
        }
        var enemies = enemySpawner.SpawnEnemies(stageManager.FinalizedBoundaryPoints, EnemyType.Standard, count);
        enemyList.AddRange(enemies);
    }

    void SpawnBossEnemies()
    {
        var enemies = enemySpawner.SpawnEnemies(stageManager.FinalizedBoundaryPoints, EnemyType.Boss, 1);
        enemyList.AddRange(enemies);
    }

    void ResetEnemies()
    {
        foreach (var enemy in enemyList)
        {
            Destroy(enemy.gameObject);
        }
        enemyList.Clear();
    }
}
