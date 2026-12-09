using UnityEngine;

public class TitleSceneUI : MonoBehaviour
{
    // タイトル画面が表示されたとき
    private void Start()
    {
        // 強化データをリセット
        PlayerUpgradeData.ResetAll();

        // 経験値をリセット
        PlayerExperience.ResetExperience();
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
        SceneFlowManager.Instance?.LoadMainMenuScene();
    }
}
