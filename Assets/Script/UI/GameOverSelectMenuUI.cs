using UnityEngine;

public class GameOverSelectMenuUI : MonoBehaviour
{
    public void OnClickBackToTitle()
    {
        SceneFlowManager.Instance?.LoadTitleScene();
    }
}
