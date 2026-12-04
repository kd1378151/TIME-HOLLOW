
using UnityEngine;
using UnityEngine.SceneManagement;

public class TitleButtonController : MonoBehaviour
{
    [Header("タイトルシーン名")]
    [SerializeField] private string titleSceneName = "TitleScene";

    // タイトル画面に戻る
    public void ReturnToTitle()
    {
        SceneManager.LoadScene(titleSceneName);
    }
}
