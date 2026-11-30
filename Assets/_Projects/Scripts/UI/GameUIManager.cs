using UnityEngine;
using UnityEngine.UIElements;

public class GameUIManager : MonoBehaviour
{
    [SerializeField] UIDocument gameUI;
    [SerializeField] CannonController cannonController;
    [SerializeField] GameManager gameManager;
    Button fireButton;
    Label timerLabel;

    void OnEnable()
    {
        gameUI.enabled = true;

        // rootから各UI要素を検索、取得
        var root = gameUI.rootVisualElement;
        fireButton = root.Q<Button>();
        timerLabel = root.Q<Label>();

        // イベント登録
        AddEvent();
    }

    void OnDisable()
    {
        // イベント解除
        RemoveEvent();

        gameUI.enabled = false;
    }

    void Update()
    {
        if (cannonController == null ||
            fireButton == null ||
            timerLabel == null)
        {
            return;
        }

        fireButton.SetEnabled(cannonController.CanFire);
        UpdateTimerText();
    }

    /// <summary>
    /// イベントの登録処理
    /// </summary>
    void AddEvent()
    {
        // 各VisualElementのnullチェック
        if (fireButton == null)
        {
            Debug.LogError("VisualElement is null");
            return;
        }

        // クリック時イベントの登録
        fireButton.clicked += OnClickedFireButton;
    }

    /// <summary>
    /// イベントの解除処理
    /// </summary>
    void RemoveEvent()
    {
        // 各VisualElementのnullチェック
        if (fireButton == null)
        {
            Debug.LogError("VisualElement is null");
            return;
        }

        // クリック時イベントの解除
        fireButton.clicked -= OnClickedFireButton;
    }

    /// <summary>
    /// 射撃ボタン押下時、弾を飛ばす処理
    /// </summary>
    void OnClickedFireButton()
    {
        if (cannonController == null)
        {
            Debug.LogError("CannonController is null");
            return;
        }

        cannonController.LaunchProjectile();
    }

    /// <summary>
    /// タイマー用Labelのテキスト更新処理
    /// </summary>
    void UpdateTimerText()
    {
        int displayTime = Mathf.CeilToInt(gameManager.CurrentTime);
        timerLabel.text = displayTime.ToString();
    }
}