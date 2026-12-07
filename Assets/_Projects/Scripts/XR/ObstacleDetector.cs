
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

    [Header("Detection")]
    [SerializeField] int sampleInterval = 4;
    [SerializeField, Range(0, 255)] int minConfidence = 128;
    [SerializeField] float minObstacleHeight = 0.03f;
    [SerializeField] float maxObstacleHeight = 1;

    [Header("Settings")]
    [SerializeField] float logInterval = 2;

    [Header("Debug")]
    [SerializeField] UIDocument debugUI;

    float logTimer;
    Label debugLabel;

    void Start()
    {
        // nullチェック
        if (occlusionManager == null ||
            cameraManager == null ||
            arCamera == null ||
            boardRoot == null)
        {
            enabled = false;
            return;
        }

        if (debugUI != null)
        {
            debugLabel = debugUI.rootVisualElement.Q<Label>();
        }
    }

    void Update()
    {
        // カメラの内部パラメータ取得
        if (!cameraManager.TryGetIntrinsics(out var intrinsics))
        {
            SetDebugText("could not get intrinsics");
            return;
        }

        // 内部パラメータの解像度チェック
        if (intrinsics.resolution.x <= 0 ||
            intrinsics.resolution.y <= 0)
        {
            SetDebugText("Invalid intrinsics resolution");
            return;
        }

        // Depth画像を取得
        if (!occlusionManager.TryAcquireEnvironmentDepthCpuImage(out var depthImage))
        {
            SetDebugText("no depth image");
            return;
        }

        // depthImageのDisposeを呼び出すステートメント
        using (depthImage)
        {
            // Depth画像のフォーマット確認
            if (depthImage.format != XRCpuImage.Format.DepthUint16)
            {
                SetDebugText($"unsupported depth format: {depthImage.format}");
                return;
            }

            // Confidence画像の取得
            if (!occlusionManager.TryAcquireEnvironmentDepthConfidenceCpuImage(out var confidenceImage))
            {
                SetDebugText("no confidence image");
                return;
            }

            // confidenceImageのDisposeを呼び出すステートメント
            using (confidenceImage)
            {
                // confidence画像のフォーマット確認
                if (confidenceImage.format != XRCpuImage.Format.OneComponent8)
                {
                    SetDebugText($"unsupported confidence format: {confidenceImage.format}");
                    return;
                }

                // 解像度チェック
                if (depthImage.width != confidenceImage.width ||
                depthImage.height != confidenceImage.height)
                {
                    SetDebugText("resolution mismatch");
                    return;
                }
                ReadDepthImage(depthImage, confidenceImage, intrinsics);
            }
        }
    }

    void ReadDepthImage(XRCpuImage depthImage, XRCpuImage confidenceImage, XRCameraIntrinsics intrinsics)
    {
        XRCpuImage.Plane depthPlane = depthImage.GetPlane(0);
        XRCpuImage.Plane confidencePlane = confidenceImage.GetPlane(0);

        // 深度画像の解像度に合わせて内部パラメータを補正
        float scaleX = depthImage.width / (float)intrinsics.resolution.x;
        float scaleY = depthImage.height / (float)intrinsics.resolution.y;

        float fx = intrinsics.focalLength.x * scaleX;
        float fy = intrinsics.focalLength.y * scaleY;

        float cx = intrinsics.principalPoint.x * scaleX;
        float cy = intrinsics.principalPoint.y * scaleY;

        if (fx <= 0f || fy <= 0f)
        {
            SetDebugText("invalid intrinsics");
            return;
        }

        int validDepthCount = 0;
        int confidencePassedCount = 0;
        int obstacleCandidateCount = 0;

        float minHeight = float.MaxValue;
        float maxHeight = float.MinValue;

        int interval = Mathf.Max(1, sampleInterval);

        for (int y = 0; y < depthImage.height; y += interval)
        {
            for (int x = 0; x < depthImage.width; x += interval)
            {
                if (!TryGetDepthMeters(depthPlane, x, y, out float depth))
                {
                    continue;
                }

                validDepthCount++;

                if (!TryGetConfidence(confidencePlane, x, y, out byte confidence))
                {
                    continue;
                }

                // confidenceに応じてフィルタリング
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

                // 机の上にある点だけを候補として数える
                if (boardPoint.y < minObstacleHeight ||
                    boardPoint.y > maxObstacleHeight)
                {
                    continue;
                }

                obstacleCandidateCount++;

                minHeight = Mathf.Min(minHeight, boardPoint.y);
                maxHeight = Mathf.Max(maxHeight, boardPoint.y);
            }
        }

        logTimer -= Time.deltaTime;
        if (logTimer <= 0)
        {
            string heightText = obstacleCandidateCount > 0
                ? $"{minHeight:F3}m - {maxHeight:F3}m"
                : "No candidates";

            debugLabel.text =
                $"Depth: {depthImage.width}x{depthImage.height}\n" +
                $"Intrinsics: {intrinsics.resolution}\n" +
                $"Valid Depth: {validDepthCount}\n" +
                $"Confidence Passed: {confidencePassedCount}\n" +
                $"Above Table: {obstacleCandidateCount}\n" +
                $"Height Range: " + heightText;
            logTimer = logInterval;
        }
    }

    bool TryGetDepthMeters(XRCpuImage.Plane plane, int x, int y, out float depthMeters)
    {
        depthMeters = 0f;
        int byteIndex = y * plane.rowStride + x * plane.pixelStride;

        // 16bitなので2バイト必要
        if (byteIndex < 0 ||
            byteIndex + 1 >= plane.data.Length)
        {
            return false;
        }

        // DepthUint16を読み取る
        ushort depthMillimeters = (ushort)(
            plane.data[byteIndex] |
            (plane.data[byteIndex + 1] << 8));

        // 0は無効な深度値
        if (depthMillimeters == 0)
        {
            return false;
        }

        // mmからmに変換
        depthMeters = depthMillimeters * 0.001f;

        return true;
    }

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

    void SetDebugText(string message)
    {
        if (debugLabel != null)
        {
            debugLabel.text = message;
        }
    }
}
