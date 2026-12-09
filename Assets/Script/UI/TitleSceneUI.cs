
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
<<<<<<< HEAD
        SceneFlowManager manager =
            FindAnyObjectByType<SceneFlowManager>();

        if (manager != null)
        {
            manager.LoadMainMenuScene();
        }
=======
        SceneFlowManager.Instance?.LoadMainMenuScene();
>>>>>>> 3a5d364e7becc27a4e05e28aa7472d01d6983f08
    }

    // 設定画面ボタン
    public void SettingsButton()
    {
<<<<<<< HEAD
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
=======
        SceneFlowManager.Instance?.LoadSettingScene();
>>>>>>> 3a5d364e7becc27a4e05e28aa7472d01d6983f08
    }
}
