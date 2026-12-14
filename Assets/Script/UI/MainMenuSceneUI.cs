
using UnityEngine;

public class MainMenuSceneUI : MonoBehaviour
{
    public void OnStartButtonClicked()
    {
        // ステージ開始時に所持経験値を0にする
        PlayerExperience.ResetExperience();
        SceneFlowManager.Instance?.LoadStageScene();
    }

    public void OnSettingButtonClicked()
    {
        SceneFlowManager.Instance?.LoadSettingScene();
    }

    public void OnExitButtonClicked()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
