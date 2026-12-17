using UnityEngine;
using UnityEngine.SceneManagement;
using TimeHollow.UI;

public class SettingSceneManager : MonoBehaviour
{
    // Settingへ遷移する前のシーンへ戻るボタン
    public void ReturnToMainMenu()
    {
        Scene stageSetting = SceneManager.GetSceneByName(PauseMenu.StageSettingSceneName);
        if (stageSetting.IsValid() && stageSetting.isLoaded)
        {
            SceneFlowManager.Instance?.LoadTitleScene();
            return;
        }

        SceneFlowManager.Instance?.LoadSceneBeforeSetting();
    }
}
