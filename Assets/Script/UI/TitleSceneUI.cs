using UnityEngine;

public class TitleSceneUI : MonoBehaviour
{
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
}