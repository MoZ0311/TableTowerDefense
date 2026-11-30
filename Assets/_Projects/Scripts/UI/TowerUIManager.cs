using UnityEngine;
using UnityEngine.UIElements;

public class TowerUIManager : MonoBehaviour
{
    [SerializeField] UIDocument towerUI;
    [SerializeField] Tower tower;
    Camera mainCamera;
    VisualElement fill;

    void OnEnable()
    {
        towerUI.enabled = true;

        // rootから各UI要素を検索、取得
        var root = towerUI.rootVisualElement;
        fill = root.Q<VisualElement>("Fill");

        if (fill == null)
        {
            Debug.LogError("VisualElement is null");
        }
    }

    void OnDisable()
    {
        towerUI.enabled = false;
    }

    void Start()
    {
        mainCamera = Camera.main;
    }

    void Update()
    {
        fill.style.flexGrow = tower.HealthRatio;
    }

    void LateUpdate()
    {
        transform.rotation = mainCamera.transform.rotation;
    }
}
