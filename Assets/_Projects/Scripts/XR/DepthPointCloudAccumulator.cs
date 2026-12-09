using UnityEngine;
using System;
using System.Collections.Generic;

public class DepthPointCloudAccumulator : MonoBehaviour
{
    [Header("Voxel Settings")]
    [SerializeField, Min(0.005f)] float voxelSize = 0.02f;

    [SerializeField, Min(1)] int maxVoxelCount = 10000;

    [Header("Averaging")]
    [SerializeField, Min(1)] int maxSamplesPerVoxel = 30;

    readonly Dictionary<VoxelKey, VoxelData> voxels = new();

    public int PointCount => voxels.Count;
    public int Revision { get; private set; }

    /// <summary>
    /// ワールド座標の点をボクセルに登録する
    /// </summary>
    public bool AddPoint(Vector3 worldPoint)
    {
        VoxelKey key = new(
        Mathf.FloorToInt(worldPoint.x / voxelSize),
        Mathf.FloorToInt(worldPoint.y / voxelSize),
        Mathf.FloorToInt(worldPoint.z / voxelSize)
        );

        if (voxels.TryGetValue(key, out VoxelData data))
        {
            data.Add(worldPoint, maxSamplesPerVoxel);
            voxels[key] = data;

            Revision++;
            return true;
        }

        if (voxels.Count >= maxVoxelCount)
            return false;

        voxels.Add(key, new VoxelData(worldPoint));

        Revision++;
        return true;
    }

    /// <summary>
    /// 蓄積した点群をワールド座標で取得する
    /// </summary>
    public void CopyWorldPointsTo(List<Vector3> destination)
    {
        if (destination == null)
            throw new ArgumentNullException(nameof(destination));

        destination.Clear();

        foreach (VoxelData data in voxels.Values)
        {
            destination.Add(data.Average);
        }
    }

    /// <summary>
    /// 蓄積した点群を消去する
    /// </summary>
    public void Clear()
    {
        voxels.Clear();
        Revision++;
    }

    readonly struct VoxelKey : IEquatable<VoxelKey>
    {
        readonly int x;
        readonly int y;
        readonly int z;

        public VoxelKey(int x, int y, int z)
        {
            this.x = x;
            this.y = y;
            this.z = z;
        }

        public bool Equals(VoxelKey other)
        {
            return x == other.x &&
                   y == other.y &&
                   z == other.z;
        }

        public override bool Equals(object obj)
        {
            return obj is VoxelKey other && Equals(other);
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(x, y, z);
        }
    }

    struct VoxelData
    {
        Vector3 sum;
        int sampleCount;

        public readonly Vector3 Average =>
            sampleCount > 0
                ? sum / sampleCount
                : Vector3.zero;

        public VoxelData(Vector3 initialPoint)
        {
            sum = initialPoint;
            sampleCount = 1;
        }

        public void Add(Vector3 point, int maxSamples)
        {
            if (sampleCount < maxSamples)
            {
                sum += point;
                sampleCount++;
                return;
            }

            // サンプル上限以降は移動平均で更新する
            Vector3 average = Average;

            average = Vector3.Lerp(
                average,
                point,
                1f / maxSamples
            );

            sum = average * maxSamples;
        }
    }

    void OnValidate()
    {
        voxelSize = Mathf.Max(0.005f, voxelSize);
        maxVoxelCount = Mathf.Max(1, maxVoxelCount);
        maxSamplesPerVoxel = Mathf.Max(1, maxSamplesPerVoxel);
    }
}
