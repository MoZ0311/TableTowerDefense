using System.Collections.Generic;
using UnityEngine;
using DG.Tweening;
using Unity.AI.Navigation;

public class LadderVisual : MonoBehaviour
{
    [Header("梯子設定")]
    [SerializeField] private float ladderWidth = 0.2f;
    [SerializeField] private float railThickness = 0.02f;
    [SerializeField] private float rungThickness = 0.02f;
    [SerializeField] private float rungDepth = 0.02f;
    [SerializeField] private float rungSpacing = 0.2f;
    [SerializeField] private Material ladderMaterial;

    private Transform leftRail;
    private Transform rightRail;
    private float nextRungHeight;

    private NavMeshLink navMeshLink;
    private readonly List<GameObject> rungs = new();

    private void Awake()
    {
        navMeshLink = GetComponent<NavMeshLink>();

        if (navMeshLink != null)
            navMeshLink.enabled = false;

        CreateRails();
        nextRungHeight = rungSpacing;
    }

    // 左右の柱を生成
    private void CreateRails()
    {
        leftRail = CreateCube("LeftRail").transform;
        rightRail = CreateCube("RightRail").transform;

        leftRail.localPosition = Vector3.left * ladderWidth * 0.5f;
        rightRail.localPosition = Vector3.right * ladderWidth * 0.5f;

        leftRail.localScale = new Vector3(railThickness, 0f, railThickness);
        rightRail.localScale = new Vector3(railThickness, 0f, railThickness);
    }

    // 梯子の高さを更新
    public void SetHeight(float height)
    {
        // 左右の柱を伸ばす
        leftRail.localScale = new Vector3(railThickness, height, railThickness);
        rightRail.localScale = new Vector3(railThickness, height, railThickness);

        leftRail.localPosition = new Vector3(-ladderWidth * 0.5f, height * 0.5f, 0f);
        rightRail.localPosition = new Vector3(ladderWidth * 0.5f, height * 0.5f, 0f);

        // NavMeshLinkの終点の高さを更新
        if (navMeshLink != null)
        {
            Vector3 endPoint = navMeshLink.endPoint;
            endPoint.y = height;
            navMeshLink.endPoint = endPoint;
        }

        // 高さに応じて横棒を追加
        while (height >= nextRungHeight + rungThickness * 0.5f)
        {
            CreateRung(nextRungHeight);
            nextRungHeight += rungSpacing;
        }
    }

    // 横棒を生成
    private void CreateRung(float height)
    {
        GameObject rung = CreateCube("Rung");

        rung.transform.localPosition = new Vector3(0f, height, 0f);
        rung.transform.localScale = new Vector3(ladderWidth, rungThickness, rungDepth);

        rungs.Add(rung);
    }

    // Cubeを生成
    private GameObject CreateCube(string objectName)
    {
        GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cube.name = objectName;
        cube.transform.SetParent(transform, false);

        Destroy(cube.GetComponent<Collider>());

        if (ladderMaterial != null)
            cube.GetComponent<Renderer>().material = ladderMaterial;

        return cube;
    }

    // 梯子完成
    public void CompleteLadder()
    {
        if (navMeshLink != null)
            navMeshLink.enabled = true;
    }
}
