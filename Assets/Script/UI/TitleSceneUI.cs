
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
        SceneFlowManager manager =
            FindAnyObjectByType<SceneFlowManager>();

        if (manager != null)
        {
            manager.LoadMainMenuScene();
        }
    }

    // 設定画面ボタン
    public void SettingsButton()
    {
        SceneFlowManager manager =
            FindAnyObjectByType<SceneFlowManager>();

        if (manager != null)
        {
            manager.LoadSettingScene();
        }
    }

    public void ToMainMenuButton()
    {
        SceneFlowManager manager =
            FindAnyObjectByType<SceneFlowManager>();

        if (manager != null)
        {
            manager.LoadMainMenuScene();
        }
    }
}
