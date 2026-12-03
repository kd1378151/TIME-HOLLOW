
using UnityEngine;

public class MainMenuSceneUI : MonoBehaviour
{
    public void OnStartButtonClicked()
    {
        // ステージ開始時に所持経験値を0にする
        PlayerExperience.ResetExperience();

        // ステージシーンへ移動
        SceneFlowManager.Instance.LoadStageScene();
    }

    public void OnSettingButtonClicked()
    {
        SceneFlowManager.Instance.LoadSettingScene();
    }
}
