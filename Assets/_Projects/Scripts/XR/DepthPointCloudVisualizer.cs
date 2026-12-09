
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class DepthPointCloudVisualizer : MonoBehaviour
{
    [Header("Components")]
    [SerializeField]
    DepthPointCloudAccumulator pointCloudAccumulator;

    [Header("Visualization")]
    [SerializeField, Min(0.001f)]
    float pointRadius = 0.006f;

    [SerializeField, Min(0.01f)]
    float refreshInterval = 0.25f;

    MeshFilter meshFilter;
    MeshRenderer meshRenderer;
    Mesh pointCloudMesh;

    readonly List<Vector3> worldPoints = new(10000);
    readonly List<Vector3> vertices = new(60000);
    readonly List<int> triangles = new(240000);

    int lastRevision = -1;
    float refreshTimer;

    // 八面体の頂点
    static readonly Vector3[] OctahedronVertices =
    {
        Vector3.up,
        Vector3.right,
        Vector3.forward,
        Vector3.left,
        Vector3.back,
        Vector3.down
    };

    // 八面体の三角形インデックス
    static readonly int[] OctahedronTriangles =
    {
        0, 2, 1,
        0, 3, 2,
        0, 4, 3,
        0, 1, 4,

        5, 1, 2,
        5, 2, 3,
        5, 3, 4,
        5, 4, 1
    };

    void Awake()
    {
        meshFilter = GetComponent<MeshFilter>();
        meshRenderer = GetComponent<MeshRenderer>();

        pointCloudMesh = new Mesh
        {
            name = "Depth Point Cloud Mesh",
            indexFormat = IndexFormat.UInt32
        };

        pointCloudMesh.MarkDynamic();

        meshFilter.sharedMesh = pointCloudMesh;

        meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
        meshRenderer.receiveShadows = false;
    }

    void LateUpdate()
    {
        if (pointCloudAccumulator == null)
            return;

        // 点群に変更がなければ再描画しない
        if (lastRevision == pointCloudAccumulator.Revision)
            return;

        refreshTimer -= Time.unscaledDeltaTime;

        if (refreshTimer > 0f)
            return;

        refreshTimer = refreshInterval;

        RebuildMesh();
    }

    /// <summary>
    /// 蓄積された点群からMeshを再構築する
    /// </summary>
    void RebuildMesh()
    {
        pointCloudAccumulator.CopyWorldPointsTo(worldPoints);

        vertices.Clear();
        triangles.Clear();

        for (int i = 0; i < worldPoints.Count; i++)
        {
            AddOctahedron(worldPoints[i]);
        }

        pointCloudMesh.Clear();

        if (vertices.Count > 0)
        {
            pointCloudMesh.SetVertices(vertices);
            pointCloudMesh.SetTriangles(triangles, 0);

            pointCloudMesh.RecalculateNormals();
            pointCloudMesh.RecalculateBounds();
        }

        lastRevision = pointCloudAccumulator.Revision;
    }

    /// <summary>
    /// 指定位置に八面体を追加する
    /// </summary>
    void AddOctahedron(Vector3 worldPosition)
    {
        // ワールド座標からVisualizerのローカル座標へ変換
        Vector3 localPosition =
            transform.InverseTransformPoint(worldPosition);

        int vertexOffset = vertices.Count;

        // 頂点を追加
        for (int i = 0; i < OctahedronVertices.Length; i++)
        {
            Vector3 vertex =
                OctahedronVertices[i] * pointRadius;

            vertices.Add(localPosition + vertex);
        }

        // 三角形を追加
        for (int i = 0; i < OctahedronTriangles.Length; i++)
        {
            triangles.Add(
                vertexOffset + OctahedronTriangles[i]
            );
        }
    }

    /// <summary>
    /// 描画を更新する
    /// </summary>
    public void Refresh()
    {
        if (pointCloudAccumulator == null)
            return;

        RebuildMesh();
        refreshTimer = refreshInterval;
    }

    void OnDestroy()
    {
        if (pointCloudMesh != null)
        {
            Destroy(pointCloudMesh);
        }
    }

    void OnValidate()
    {
        pointRadius = Mathf.Max(0.001f, pointRadius);
        refreshInterval = Mathf.Max(0.01f, refreshInterval);
    }
}
