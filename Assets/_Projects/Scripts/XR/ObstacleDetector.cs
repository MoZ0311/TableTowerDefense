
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
        if (occlusionManager == null ||
            cameraManager == null ||
            arCamera == null ||
            boardRoot == null)
        {
            enabled = false;
            return;
        }

        if (LoaderUtility.GetActiveLoader().GetLoadedSubsystem<XROcclusionSubsystem>() == null)
        {
            enabled = false;
            return;
        }

        var root = debugUI.rootVisualElement;
        debugLabel = root.Q<Label>();
    }

    void Update()
    {
        if (!cameraManager.TryGetIntrinsics(out var intrinsics))
        {
            debugLabel.text = "could not get intrinsics";
            return;
        }

        // 解像度チェック
        if (intrinsics.resolution.x <= 0 ||
            intrinsics.resolution.y <= 0)
        {
            debugLabel.text = "invalid resolution";
            return;
        }

        if (!occlusionManager.TryAcquireEnvironmentDepthCpuImage(out var image))
        {
            debugLabel.text = "no image";
            return;
        }

        // imageのDisposeを呼び出すステートメント
        using (image)
        {
            if (image.format != XRCpuImage.Format.DepthUint16)
            {
                debugLabel.text = "unsupported image format";
                return;
            }

            ReadDepthImage(image, intrinsics);
        }
    }

    void ReadDepthImage(XRCpuImage image, XRCameraIntrinsics intrinsics)
    {
        XRCpuImage.Plane plane = image.GetPlane(0);

        // 深度画像の解像度に合わせて内部パラメータを補正
        float scaleX = image.width / (float)intrinsics.resolution.x;
        float scaleY = image.height / (float)intrinsics.resolution.y;

        float fx = intrinsics.focalLength.x * scaleX;
        float fy = intrinsics.focalLength.y * scaleY;

        float cx = intrinsics.principalPoint.x * scaleX;
        float cy = intrinsics.principalPoint.y * scaleY;

        if (fx <= 0f || fy <= 0f)
        {
            debugLabel.text = "invalid intrinsics";
            return;
        }

        int validCount = 0;
        int obstacleCandidateCount = 0;

        float minHeight = float.MaxValue;
        float maxHeight = float.MinValue;

        int interval = Mathf.Max(1, sampleInterval);

        for (int y = 0; y < image.height; y += interval)
        {
            for (int x = 0; x < image.width; x += interval)
            {
                if (!TryGetDepthMeters(plane, x, y, out float depth))
                {
                    continue;
                }

                validCount++;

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
                $"Depth: {image.width}x{image.height}\n" +
                $"Intrinsics: {intrinsics.resolution}\n" +
                $"Valid: {validCount}\n" +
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
            return false;

        // mmからmに変換
        depthMeters = depthMillimeters * 0.001f;

        return true;
    }
}
