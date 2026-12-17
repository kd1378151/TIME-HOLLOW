using UnityEngine;
using TMPro;

public class TitleSceneUI : MonoBehaviour
{
    [SerializeField] private TMP_Text startPromptText;
    private bool transitionStarted;

    // タイトル画面が表示されたとき
    private void Start()
    {
        // 強化データをリセット
        PlayerUpgradeData.ResetAll();

        // 経験値をリセット
        PlayerExperience.ResetExperience();

        if (startPromptText == null)
        {
            startPromptText = GetComponentInChildren<TMP_Text>(true);
        }

    }

    private void Update()
    {
        UpdateStartPromptFade();

        if (transitionStarted)
        {
            return;
        }

        if (Input.GetMouseButtonDown(0) || Input.GetMouseButtonDown(1))
        {
            ToMainMenuButton();
        }
    }

    private void UpdateStartPromptFade()
    {
        if (startPromptText == null)
        {
            return;
        }

        Color color = startPromptText.color;
        color.a = Mathf.Lerp(0.2f, 1f, (Mathf.Sin(Time.unscaledTime * 2.513274f) + 1f) * 0.5f);
        startPromptText.color = color;
    }

    // ゲーム開始ボタン
    public void StartGameButton()
    {
        SceneFlowManager.Instance?.LoadMainMenuScene();
    }

    // 設定画面ボタン
    public void SettingsButton()
    {
        SceneFlowManager.Instance?.LoadSettingScene();
    }

    public void ToMainMenuButton()
    {
        if (transitionStarted)
        {
            return;
        }

        transitionStarted = true;
        SceneFlowManager.Instance?.LoadMainMenuScene();
    }
}
