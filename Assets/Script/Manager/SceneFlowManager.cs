
using UnityEngine;
using UnityEngine.SceneManagement;

public class SceneFlowManager : MonoBehaviour
{
    public static SceneFlowManager Instance { get; private set; }

    [Header("通常シーン名")]
    [SerializeField] private string m_titleSceneName = "Title";
    [SerializeField] private string m_mainMenuSceneName = "MainMenu";
    [SerializeField] private string m_settingSceneName = "Setting";
    [SerializeField] private string m_stageSceneName = "Stage";
    [SerializeField] private string m_resultSceneName = "Result";

    [Header("終了シーン名")]
    [SerializeField] private string m_gameOverSceneName = "GameOver";
    [SerializeField] private string m_expeditionEndSceneName = "ExpeditionEnd";
    [SerializeField] private string m_clearSceneName = "ClearScene";

    [Header("通常シーンの暗転設定")]
    [SerializeField] private bool m_titleUseFade = true;
    [SerializeField] private bool m_mainMenuUseFade = true;
    [SerializeField] private bool m_settingUseFade = true;
    [SerializeField] private bool m_stageUseFade = true;
    [SerializeField] private bool m_resultUseFade = true;

    [Header("終了シーンの暗転設定")]
    [SerializeField] private bool m_gameOverUseFade = true;
    [SerializeField] private bool m_expeditionEndUseFade = true;
    [SerializeField] private bool m_clearUseFade = true;

    private bool m_isLoadingScene = false;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            Instance = null;
        }
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        m_isLoadingScene = false;
    }

    // 共通シーン切り替え処理
    private void LoadScene(string sceneName, bool useFade)
    {
        if (m_isLoadingScene) return;

        m_isLoadingScene = true;

        if (useFade)
        {
            if (SceneFadeController.Instance != null)
            {
                // 完全に暗くなってからシーンを切り替える
                SceneFadeController.Instance.ChangeSceneWithFade(sceneName);
            }
            else
            {
                Debug.LogWarning("SceneFadeControllerが見つかりません。");

                SceneManager.LoadScene(sceneName);
            }
        }
        else
        {
            // 暗転なし
            SceneManager.LoadScene(sceneName);
        }
    }

    // 通常シーン
    public void LoadTitleScene()
    {
        LoadScene(m_titleSceneName, m_titleUseFade);
    }

    public void LoadMainMenuScene()
    {
        LoadScene(m_mainMenuSceneName, m_mainMenuUseFade);
    }

    public void LoadSettingScene()
    {
        LoadScene(m_settingSceneName, m_settingUseFade);
    }

    public void LoadStageScene()
    {
        LoadScene(m_stageSceneName, m_stageUseFade);
    }

    public void LoadResultScene()
    {
        LoadScene(m_resultSceneName, m_resultUseFade);
    }

    // ゲームオーバー
    public void LoadGameOverScene()
    {
        LoadScene(m_gameOverSceneName, m_gameOverUseFade);
    }

    // 探索終了
    public void LoadExpeditionEndScene()
    {
        LoadScene(m_expeditionEndSceneName, m_expeditionEndUseFade);
    }

    // クリア
    public void LoadClearScene()
    {
        LoadScene(m_clearSceneName, m_clearUseFade);
    }
}
