using UnityEngine;
using System.Collections.Generic;

public class EnemySpawner : MonoBehaviour
{
    public enum EnemyType
    {
        Standard,
        Boss
    }

    [Header("Prefabs")]
    [SerializeField] Enemy standardEnemyPrefab;
    [SerializeField] Enemy bossEnemyPrefab;

    [Header("Settings")]
    [SerializeField] Transform enemyRoot;
    [SerializeField] float spawnHeight;
    [SerializeField] float spawnInsetRatio;
    [SerializeField] int maxAttempts;

    /// <summary>
    /// ステージ内に指定数の敵を生成する
    /// boundaryPointsはBoardRootローカル座標
    /// </summary>
    public Enemy[] SpawnEnemies(IReadOnlyList<Vector3> boundaryPoints, EnemyType enemyType, int spawnCount)
    {
        if (boundaryPoints == null || boundaryPoints.Count < 3)
        {
            return null;
        }

        if (!TryGetBounds(
            boundaryPoints,
            out float minX,
            out float maxX,
            out float minZ,
            out float maxZ))
        {
            return null;
        }

        Enemy[] enemies = new Enemy[spawnCount];
        for (int i = 0; i < spawnCount; ++i)
        {
            if (!TryGetSpawnPosition(
                boundaryPoints,
                minX, maxX,
                minZ, maxZ,
                out Vector3 spawnPosition))
            {
                Debug.LogWarning("Failed to find spawn position.");
                break;
            }

            Enemy spawnEnemy;
            switch (enemyType)
            {
                case EnemyType.Standard:
                    spawnEnemy = standardEnemyPrefab;
                    break;

                case EnemyType.Boss:
                    spawnEnemy = bossEnemyPrefab;
                    break;

                default:
                    return null;
            }
            var enemy = Instantiate(spawnEnemy, enemyRoot, false);
            enemy.transform.localPosition = spawnPosition;
            enemies[i] = enemy;
        }

        return enemies;
    }

    bool TryGetBounds(
        IReadOnlyList<Vector3> points,
        out float minX,
        out float maxX,
        out float minZ,
        out float maxZ)
    {
        minX = float.MaxValue;
        maxX = float.MinValue;
        minZ = float.MaxValue;
        maxZ = float.MinValue;

        foreach (Vector3 point in points)
        {
            minX = Mathf.Min(minX, point.x);
            maxX = Mathf.Max(maxX, point.x);
            minZ = Mathf.Min(minZ, point.z);
            maxZ = Mathf.Max(maxZ, point.z);
        }

        return maxX > minX && maxZ > minZ;
    }

    bool TryGetSpawnPosition(
        IReadOnlyList<Vector3> boundaryPoints,
        float minX,
        float maxX,
        float minZ,
        float maxZ,
        out Vector3 spawnPosition)
    {
        spawnPosition = Vector3.zero;

        // ステージの短辺を基準に内側への距離を決める
        float stageSize = Mathf.Min(maxX - minX, maxZ - minZ);
        float insetDistance = stageSize * spawnInsetRatio;

        // ポリゴンの頂点順から内側の方向を判定する
        float signedArea = 0f;

        for (int i = 0; i < boundaryPoints.Count; i++)
        {
            Vector3 a = boundaryPoints[i];
            Vector3 b = boundaryPoints[(i + 1) % boundaryPoints.Count];

            signedArea += a.x * b.z - b.x * a.z;
        }

        if (Mathf.Approximately(signedArea, 0f))
        {
            return false;
        }

        // ポリゴンの周長を取得
        float perimeter = 0f;
        for (int i = 0; i < boundaryPoints.Count; i++)
        {
            Vector3 a = boundaryPoints[i];
            Vector3 b = boundaryPoints[(i + 1) % boundaryPoints.Count];
            perimeter += Vector3.Distance(a, b);
        }

        if (perimeter <= 0f)
        {
            return false;
        }

        for (int attempt = 0; attempt < maxAttempts; attempt++)
        {
            // 辺の長さに比例してランダムな辺を選択
            float randomDistance = Random.Range(0f, perimeter);
            int selectedEdge = -1;

            for (int i = 0; i < boundaryPoints.Count; i++)
            {
                Vector3 a = boundaryPoints[i];
                Vector3 b = boundaryPoints[(i + 1) % boundaryPoints.Count];

                float edgeLength = Vector3.Distance(a, b);
                randomDistance -= edgeLength;

                if (randomDistance <= 0f)
                {
                    selectedEdge = i;
                    break;
                }
            }

            if (selectedEdge < 0)
            {
                continue;
            }

            Vector3 start = boundaryPoints[selectedEdge];
            Vector3 end = boundaryPoints[(selectedEdge + 1) % boundaryPoints.Count];
            Vector3 edge = end - start;

            if (edge.sqrMagnitude <= Mathf.Epsilon)
            {
                continue;
            }

            // 選択した辺上のランダムな位置
            Vector3 candidate = Vector3.Lerp(start, end, Random.value);

            // 辺の内側を向く法線を取得
            Vector3 inwardNormal;

            if (signedArea > 0f)
            {
                // 反時計回り
                inwardNormal = new Vector3(-edge.z, 0f, edge.x).normalized;
            }
            else
            {
                // 時計回り
                inwardNormal = new Vector3(edge.z, 0f, -edge.x).normalized;
            }

            // 境界から内側へ移動
            candidate += inwardNormal * insetDistance;

            // 凹形状などで外側に出ていないか確認
            if (!IsInsidePolygon(candidate, boundaryPoints))
            {
                continue;
            }

            spawnPosition = candidate + Vector3.up * spawnHeight;
            return true;
        }

        return false;
    }

    bool IsInsidePolygon(
        Vector3 point,
        IReadOnlyList<Vector3> polygon)
    {
        bool inside = false;

        for (int i = 0, j = polygon.Count - 1;
             i < polygon.Count;
             j = i++)
        {
            Vector3 a = polygon[i];
            Vector3 b = polygon[j];

            bool intersects =
                (a.z > point.z) != (b.z > point.z) &&
                point.x <
                (b.x - a.x) * (point.z - a.z) /
                (b.z - a.z) + a.x;

            if (intersects)
                inside = !inside;
        }

        return inside;
    }
}
