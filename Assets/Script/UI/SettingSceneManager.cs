using UnityEngine;

public class SettingSceneManager : MonoBehaviour
{
    // メインメニューへ戻るボタン
    public void ReturnToMainMenu()
    {
        SceneFlowManager.Instance?.LoadMainMenuScene();
    }
}