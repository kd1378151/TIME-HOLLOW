using UnityEngine;

public class TitleButtonController : MonoBehaviour
{
    // タイトル画面に戻る
    public void ReturnToTitle()
    {
        SceneFlowManager.Instance?.LoadTitleScene();
    }
}
