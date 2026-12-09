
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using UnityEngine.UIElements;

public class ObstacleDetector : MonoBehaviour
{
    [Header("Components")]
    [SerializeField] AROcclusionManager occlusionManager;
    [SerializeField] ARCameraManager cameraManager;
    [SerializeField] Camera arCamera;
    [SerializeField] Transform boardRoot;
    [SerializeField] DepthPointCloudAccumulator pointCloudAccumulator;

    [Header("Depth Sampling")]
    [SerializeField, Min(1)] int sampleInterval = 4;
    [SerializeField, Range(0, 255)] int minConfidence = 128;
    [SerializeField, Min(0.01f)] float captureInterval = 0.1f;

    [Header("Obstacle Filtering")]
    [SerializeField, Min(0f)] float minObstacleHeight = 0.03f;
    [SerializeField, Min(0.01f)] float maxObstacleHeight = 1f;

    [Header("Debug")]
    [SerializeField] UIDocument debugUI;
    [SerializeField] float logInterval = 2;

    float captureTimer;
    float logTimer;
    Label debugLabel;

    void Start()
    {
        if (occlusionManager == null ||
            cameraManager == null ||
            arCamera == null ||
            boardRoot == null ||
            pointCloudAccumulator == null)
        {
            Debug.LogError(
                "ObstacleDetector: Required references are missing.",
                this
            );

            enabled = false;
            return;
        }

        // 時間的平滑化を無効にしてRaw Depthを要求する
        occlusionManager.environmentDepthTemporalSmoothingRequested = false;

        if (debugUI != null)
        {
            debugLabel = debugUI.rootVisualElement.Q<Label>();
        }
    }

    void Update()
    {
        captureTimer -= Time.deltaTime;

        if (captureTimer > 0f)
            return;

        captureTimer = captureInterval;

        CaptureDepth();
    }

    /// <summary>
    /// DepthとConfidenceを取得する
    /// </summary>
    void CaptureDepth()
    {
        if (!cameraManager.TryGetIntrinsics(out var intrinsics))
        {
            SetDebugText("Could not get intrinsics");
            return;
        }

        if (intrinsics.resolution.x <= 0 ||
            intrinsics.resolution.y <= 0)
        {
            SetDebugText("Invalid intrinsics resolution");
            return;
        }

        if (!occlusionManager.TryAcquireEnvironmentDepthCpuImage(
                out var depthImage))
        {
            SetDebugText("Could not acquire depth image");
            return;
        }

        using (depthImage)
        {
            if (depthImage.format != XRCpuImage.Format.DepthUint16)
            {
                SetDebugText("Unsupported depth format");
                return;
            }

            if (!occlusionManager.TryAcquireEnvironmentDepthConfidenceCpuImage(
                    out var confidenceImage))
            {
                SetDebugText("Could not acquire confidence image");
                return;
            }

            using (confidenceImage)
            {
                if (confidenceImage.format != XRCpuImage.Format.OneComponent8)
                {
                    SetDebugText("Unsupported confidence format");
                    return;
                }

                if (depthImage.width != confidenceImage.width ||
                    depthImage.height != confidenceImage.height)
                {
                    SetDebugText("Depth / Confidence resolution mismatch");
                    return;
                }

                ReadDepthImage(
                    depthImage,
                    confidenceImage,
                    intrinsics
                );
            }
        }
    }

    /// <summary>
    /// 深度画像をワールド座標の点群に変換する
    /// </summary>
    void ReadDepthImage(
        XRCpuImage depthImage,
        XRCpuImage confidenceImage,
        XRCameraIntrinsics intrinsics)
    {
        XRCpuImage.Plane depthPlane = depthImage.GetPlane(0);
        XRCpuImage.Plane confidencePlane = confidenceImage.GetPlane(0);

        // 深度画像の解像度に合わせて内部パラメータを補正
        float scaleX =
            depthImage.width / (float)intrinsics.resolution.x;

        float scaleY =
            depthImage.height / (float)intrinsics.resolution.y;

        float fx = intrinsics.focalLength.x * scaleX;
        float fy = intrinsics.focalLength.y * scaleY;

        float cx = intrinsics.principalPoint.x * scaleX;
        float cy = intrinsics.principalPoint.y * scaleY;

        if (fx <= 0f || fy <= 0f)
        {
            SetDebugText("Invalid focal length");
            return;
        }

        int validDepthCount = 0;
        int confidencePassedCount = 0;
        int obstacleCandidateCount = 0;
        int accumulatedCount = 0;

        float minHeight = float.MaxValue;
        float maxHeight = float.MinValue;

        int interval = Mathf.Max(1, sampleInterval);

        for (int y = 0; y < depthImage.height; y += interval)
        {
            for (int x = 0; x < depthImage.width; x += interval)
            {
                // 深度取得
                if (!TryGetDepthMeters(
                        depthPlane,
                        x,
                        y,
                        out float depth))
                {
                    continue;
                }

                validDepthCount++;

                // Confidence取得
                if (!TryGetConfidence(
                        confidencePlane,
                        x,
                        y,
                        out byte confidence))
                {
                    continue;
                }

                if (confidence < minConfidence)
                {
                    continue;
                }

                confidencePassedCount++;

                // 深度画像のピクセルをカメラ座標へ変換
                float cameraX = (x - cx) * depth / fx;
                float cameraY = (cy - y) * depth / fy;

                Vector3 cameraPoint = new(
                    cameraX,
                    cameraY,
                    depth
                );

                // カメラ座標 → ワールド座標
                Vector3 worldPoint = arCamera.transform.TransformPoint(cameraPoint);

                // ワールド座標 → BoardRootローカル座標
                Vector3 boardPoint = boardRoot.InverseTransformPoint(worldPoint);

                // 机上の障害物候補だけを採用する
                if (boardPoint.y < minObstacleHeight ||
                    boardPoint.y > maxObstacleHeight)
                {
                    continue;
                }

                obstacleCandidateCount++;

                minHeight = Mathf.Min(minHeight, boardPoint.y);
                maxHeight = Mathf.Max(maxHeight, boardPoint.y);

                // ワールド座標で点群を蓄積
                if (pointCloudAccumulator.AddPoint(worldPoint))
                {
                    accumulatedCount++;
                }
            }
        }

        UpdateDebug(
            depthImage,
            intrinsics,
            validDepthCount,
            confidencePassedCount,
            obstacleCandidateCount,
            accumulatedCount,
            minHeight,
            maxHeight
        );
    }

    /// <summary>
    /// DepthUint16から深度[m]を取得する
    /// </summary>
    bool TryGetDepthMeters(XRCpuImage.Plane plane, int x, int y, out float depthMeters)
    {
        depthMeters = 0f;

        int byteIndex = y * plane.rowStride + x * plane.pixelStride;

        if (byteIndex < 0 ||
            byteIndex + 1 >= plane.data.Length)
        {
            return false;
        }

        // リトルエンディアンの16bit深度値
        ushort depthMillimeters = (ushort)(
            plane.data[byteIndex] |
            (plane.data[byteIndex + 1] << 8)
        );

        // 0は無効な深度値
        if (depthMillimeters == 0)
        {
            return false;
        }

        depthMeters = depthMillimeters * 0.001f;

        return true;
    }

    /// <summary>
    /// OneComponent8からConfidenceを取得する
    /// </summary>
    bool TryGetConfidence(XRCpuImage.Plane plane, int x, int y, out byte confidence)
    {
        confidence = 0;

        int byteIndex = y * plane.rowStride + x * plane.pixelStride;

        if (byteIndex < 0 ||
            byteIndex >= plane.data.Length)
        {
            return false;
        }

        confidence = plane.data[byteIndex];

        return true;
    }

    /// <summary>
    /// デバッグ情報を更新する
    /// </summary>
    void UpdateDebug(
        XRCpuImage depthImage,
        XRCameraIntrinsics intrinsics,
        int validDepthCount,
        int confidencePassedCount,
        int obstacleCandidateCount,
        int accumulatedCount,
        float minHeight,
        float maxHeight)
    {
        logTimer -= Time.deltaTime;

        if (logTimer <= 0)
        {
            string heightText = obstacleCandidateCount > 0 ?
            $"{minHeight:F3}m - {maxHeight:F3}m" :
            "No candidates";

            string message =
                $"Depth: {depthImage.width}x{depthImage.height}\n" +
                $"Intrinsics: {intrinsics.resolution}\n" +
                $"Valid Depth: {validDepthCount}\n" +
                $"Confidence Passed: {confidencePassedCount}\n" +
                $"Obstacle Candidates: {obstacleCandidateCount}\n" +
                $"Accumulated This Frame: {accumulatedCount}\n" +
                $"Total Points: {pointCloudAccumulator.PointCount}\n" +
                $"Height Range: {heightText}";

            SetDebugText(message);

            logTimer = logInterval;
        }
    }

    void SetDebugText(string message)
    {
        if (debugLabel != null)
        {
            debugLabel.text = message;
        }
    }

    void OnValidate()
    {
        sampleInterval = Mathf.Max(1, sampleInterval);
        captureInterval = Mathf.Max(0.01f, captureInterval);

        minObstacleHeight = Mathf.Max(0f, minObstacleHeight);
        maxObstacleHeight = Mathf.Max(
            minObstacleHeight + 0.01f,
            maxObstacleHeight
        );
    }
}
