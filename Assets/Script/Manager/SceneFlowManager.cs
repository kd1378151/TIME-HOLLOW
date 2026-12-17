
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.SceneManagement;

public class SceneFlowManager : MonoBehaviour
{
    public static SceneFlowManager Instance { get; private set; }

    [Header("通常シーン名")]
    [SerializeField] private string m_titleSceneName = "Title";
    [SerializeField] private string m_mainMenuSceneName = "MainMenu";
    [SerializeField] private string m_settingSceneName = "Setting";
    [SerializeField] private string m_stageSceneName = "Stage";
    [SerializeField] private string m_resultSceneName = "ExpeditionEnd";
    [FormerlySerializedAs("m_upradeSceneName")]
    [SerializeField] private string m_upgradeSceneName = "Upgrade";
    [Header("終了シーン名")]
    [SerializeField] private string m_gameOverSceneName = "GameOver";
    [SerializeField] private string m_expeditionEndSceneName = "ExpeditionEnd";
    [SerializeField] private string m_clearSceneName = "Clear";

    [Header("通常シーンの暗転設定")]
    [SerializeField] private bool m_titleUseFade = true;
    [SerializeField] private bool m_mainMenuUseFade = true;
    [SerializeField] private bool m_settingUseFade = true;
    [SerializeField] private bool m_stageUseFade = true;
    [SerializeField] private bool m_resultUseFade = true;
    [FormerlySerializedAs("m_upradeUseFade")]
    [SerializeField] private bool m_upgradeUseFade = true;

    private string m_sceneBeforeSetting = string.Empty;

    [Header("終了シーンの暗転設定")]
    [SerializeField] private bool m_gameOverUseFade = true;
    [SerializeField] private bool m_expeditionEndUseFade = true;
    [SerializeField] private bool m_clearUseFade = true;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    // 共通シーン切り替え処理
    private void LoadScene(string sceneName, bool useFade, float? fadeOutDuration = null)
    {
        SceneFadeController fadeController = SceneFadeController.Instance;
        if (fadeController == null)
        {
            Debug.LogError("SceneFadeController is missing from AppRoot.", this);
            return;
        }

        fadeController.ChangeScene(sceneName, useFade, fadeOutDuration);
    }

    // 通常シーン
    public void LoadTitleScene()
    {
        // タイトル画面は起動フローから外し、タイトルへ戻る操作はメインメニューへ戻す。
        LoadScene(m_mainMenuSceneName, m_mainMenuUseFade);
    }

    public void LoadMainMenuScene()
    {
        LoadScene(m_mainMenuSceneName, m_mainMenuUseFade);
    }

    public void LoadSettingScene()
    {
        string activeSceneName = SceneManager.GetActiveScene().name;
        if (!string.IsNullOrEmpty(activeSceneName) && activeSceneName != m_settingSceneName)
            m_sceneBeforeSetting = activeSceneName;

        LoadScene(m_settingSceneName, m_settingUseFade);
    }

    public void LoadSceneBeforeSetting()
    {
        string sceneName = string.IsNullOrEmpty(m_sceneBeforeSetting)
            ? m_mainMenuSceneName
            : m_sceneBeforeSetting;

        // Title is excluded from the build; legacy paths that pointed there return to MainMenu.
        if (sceneName == m_titleSceneName)
            sceneName = m_mainMenuSceneName;

        bool useFade = sceneName == m_expeditionEndSceneName || sceneName == m_upgradeSceneName ? false
            : sceneName == m_stageSceneName ? m_stageUseFade
            : sceneName == m_gameOverSceneName ? m_gameOverUseFade
            : sceneName == m_clearSceneName ? m_clearUseFade
            : m_mainMenuUseFade;

        LoadScene(sceneName, useFade);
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

    public void LoadGameOverScene(float fadeOutDuration)
    {
        LoadScene(m_gameOverSceneName, m_gameOverUseFade, fadeOutDuration);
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

    public void LoadUpgradeScene()
    {
        LoadScene(m_upgradeSceneName, m_upgradeUseFade);
    }
}
