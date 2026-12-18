using TimeHollow.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

public class CursorController : MonoBehaviour
{
    [Header("探索シーンの名前")]
    public string explorationSceneName = "Stage";

    [Header("カスタムカーソル")]
    [SerializeField] private Texture2D customCursor;
    [SerializeField] private Vector2 cursorHotspot = Vector2.zero;

    private void Awake()
    {
        if (customCursor == null)
            customCursor = Resources.Load<Texture2D>("MouseCursor");

        if (customCursor != null)
            Cursor.SetCursor(customCursor, cursorHotspot, CursorMode.Auto);
    }

    private void Start()
    {
        UpdateCursor();
    }

    private void Update()
    {
        UpdateCursor();
    }

    private void UpdateCursor()
    {
        string currentScene = SceneManager.GetActiveScene().name;

        if (currentScene == explorationSceneName && !PauseMenu.IsStagePaused)
        {
            // 探索中は最初からカーソルを消す
            Cursor.visible = false;
            Cursor.lockState = CursorLockMode.Locked;
        }
        else
        {
            // それ以外の画面では表示する
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;
        }
    }
}
