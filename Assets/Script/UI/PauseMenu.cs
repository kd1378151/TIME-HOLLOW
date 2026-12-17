using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace TimeHollow.UI
{
    [DefaultExecutionOrder(-900)]
    public sealed class PauseMenu : MonoBehaviour
    {
        public const string StageSettingSceneName = "StageSetting";
        [SerializeField] private GameMaster stage;
        [SerializeField] private CanvasGroup overlay;
        [SerializeField] private GameObject mainPanel;
        [SerializeField] private GameObject soundPanel;
        [SerializeField] private GameObject hint;
        [SerializeField] private TMP_Text heading;
        [SerializeField] private TMP_Text closeLabel;
        [SerializeField] private Button closeButton;
        [SerializeField] private Button soundButton;
        [SerializeField] private Button titleButton;
        [SerializeField] private Slider masterSlider;
        [SerializeField] private Button soundBackButton;

        private EventSystem eventSystem;
        private InputSystemUIInputModule inputModule;
        private GameObject previousSelection;
        private bool previousDeselectOnBackgroundClick;
        private float previousTimeScale;
        private Scene pausedScene;
        private bool stageSettingsOpen;
        private bool stageSettingsLoading;
        private bool stageSettingsUnloading;

        private static PauseMenu stagePause;
        public static bool IsStagePaused => stagePause != null;

        public static void CloseStageSettingsOverlay()
        {
            if (stagePause != null)
                stagePause.CloseStageSettings();
        }

        private void Awake()
        {
            titleButton.gameObject.SetActive(stage != null);

            if (stage != null)
            {
                hint.GetComponentInChildren<TMP_Text>().text = "TAB";
                heading.text = "PAUSED";
                closeLabel.text = "Resume";
            }
        }

        private void OnEnable()
        {
            closeButton.onClick.AddListener(Close);
            soundButton.onClick.AddListener(OpenSound);
            soundBackButton.onClick.AddListener(BackFromSound);
            titleButton.onClick.AddListener(ReturnToTitle);
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null || !keyboard.tabKey.wasPressedThisFrame ||
                SceneFadeController.Instance?.IsLoading == true)
                return;

            if (stage != null)
            {
                if (stageSettingsOpen)
                    CloseStageSettings();
                else if (!stageSettingsLoading && !stageSettingsUnloading)
                    Open();
                return;
            }

            if (overlay.gameObject.activeSelf)
                Close();
            else
                Open();
        }

        private void Open()
        {
            if (stage != null && (!stage.CanPause || Time.timeScale <= 0f))
                return;

            eventSystem = EventSystem.current;
            if (eventSystem == null)
                return;

            previousSelection = eventSystem.currentSelectedGameObject;
            inputModule = eventSystem.currentInputModule as InputSystemUIInputModule;
            if (inputModule != null)
            {
                previousDeselectOnBackgroundClick = inputModule.deselectOnBackgroundClick;
                inputModule.deselectOnBackgroundClick = false;
            }

            if (stage != null)
            {
                previousTimeScale = Time.timeScale;
                pausedScene = SceneManager.GetActiveScene();
                stagePause = this;
                Time.timeScale = 0f;
                stageSettingsOpen = true;
                hint.SetActive(false);
                StartCoroutine(LoadStageSettingsOverlay());
                return;
            }

            hint.SetActive(false);
            mainPanel.SetActive(true);
            overlay.interactable = true;
            overlay.gameObject.SetActive(true);
            closeButton.Select();
        }

        private void Close()
        {
            if (stage != null && (stageSettingsOpen || stageSettingsLoading || stageSettingsUnloading))
            {
                CloseStageSettings();
                return;
            }

            if (!overlay.gameObject.activeSelf)
                return;

            soundPanel.SetActive(false);
            overlay.gameObject.SetActive(false);
            hint.SetActive(true);

            if (inputModule != null)
                inputModule.deselectOnBackgroundClick = previousDeselectOnBackgroundClick;
            if (eventSystem != null)
                eventSystem.SetSelectedGameObject(previousSelection != null && previousSelection.activeInHierarchy
                    ? previousSelection : null);
            previousSelection = null;

            if (stagePause == this)
            {
                stagePause = null;
                if (Time.timeScale == 0f)
                    Time.timeScale = previousTimeScale;
            }
        }

        private void OpenSound()
        {
            mainPanel.SetActive(false);
            soundPanel.SetActive(true);
            masterSlider.Select();
        }

        private void BackFromSound()
        {
            soundPanel.SetActive(false);
            mainPanel.SetActive(true);
            soundButton.Select();
        }

        private IEnumerator LoadStageSettingsOverlay()
        {
            stageSettingsLoading = true;
            AsyncOperation loadOperation = SceneManager.LoadSceneAsync(
                StageSettingSceneName, LoadSceneMode.Additive);
            if (loadOperation == null)
            {
                stageSettingsLoading = false;
                stageSettingsOpen = false;
                FinishStageSettings();
                yield break;
            }

            yield return loadOperation;
            stageSettingsLoading = false;

            Scene overlayScene = SceneManager.GetSceneByName(StageSettingSceneName);
            if (!stageSettingsOpen)
            {
                if (overlayScene.IsValid() && overlayScene.isLoaded)
                {
                    stageSettingsUnloading = true;
                    yield return SceneManager.UnloadSceneAsync(overlayScene);
                    stageSettingsUnloading = false;
                }

                FinishStageSettings();
                yield break;
            }

            if (pausedScene.IsValid() && pausedScene.isLoaded)
                SceneManager.SetActiveScene(pausedScene);
        }

        private void CloseStageSettings()
        {
            stageSettingsOpen = false;
            if (stageSettingsLoading || stageSettingsUnloading)
                return;

            Scene overlayScene = SceneManager.GetSceneByName(StageSettingSceneName);
            if (!overlayScene.IsValid() || !overlayScene.isLoaded)
            {
                FinishStageSettings();
                return;
            }

            StartCoroutine(UnloadStageSettingsOverlay(overlayScene));
        }

        private IEnumerator UnloadStageSettingsOverlay(Scene overlayScene)
        {
            stageSettingsUnloading = true;
            yield return SceneManager.UnloadSceneAsync(overlayScene);
            stageSettingsUnloading = false;
            FinishStageSettings();
        }

        private void FinishStageSettings()
        {
            stageSettingsOpen = false;
            stageSettingsLoading = false;
            stageSettingsUnloading = false;
            hint.SetActive(true);

            if (inputModule != null)
                inputModule.deselectOnBackgroundClick = previousDeselectOnBackgroundClick;
            if (eventSystem != null)
                eventSystem.SetSelectedGameObject(previousSelection != null && previousSelection.activeInHierarchy
                    ? previousSelection : null);
            previousSelection = null;

            if (stagePause == this)
            {
                stagePause = null;
                if (Time.timeScale == 0f)
                    Time.timeScale = previousTimeScale;
            }
        }

        private void ReturnToTitle()
        {
            if (SceneFadeController.Instance?.IsLoading == true)
                return;

            SceneFlowManager.Instance?.LoadTitleScene();
            if (SceneFadeController.Instance?.IsLoading == true)
                overlay.interactable = false;
        }

        private void OnDisable()
        {
            closeButton.onClick.RemoveListener(Close);
            soundButton.onClick.RemoveListener(OpenSound);
            soundBackButton.onClick.RemoveListener(BackFromSound);
            titleButton.onClick.RemoveListener(ReturnToTitle);
            if (stage != null && (stageSettingsOpen || stageSettingsLoading || stageSettingsUnloading))
            {
                Scene overlayScene = SceneManager.GetSceneByName(StageSettingSceneName);
                if (overlayScene.IsValid() && overlayScene.isLoaded)
                    SceneManager.UnloadSceneAsync(overlayScene);
                FinishStageSettings();
                return;
            }
            Close();
        }
    }
}
