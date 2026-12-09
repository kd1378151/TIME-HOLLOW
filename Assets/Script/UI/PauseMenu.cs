using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace TimeHollow.UI
{
    [DefaultExecutionOrder(-900)]
    public sealed class PauseMenu : MonoBehaviour
    {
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

        private static PauseMenu stagePause;
        public static bool IsStagePaused => stagePause != null;

        private void Awake()
        {
            titleButton.gameObject.SetActive(stage != null);

            if (stage != null)
            {
                hint.GetComponentInChildren<TMP_Text>().text = "TAB  Pause";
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
                stagePause = this;
                Time.timeScale = 0f;
            }

            hint.SetActive(false);
            mainPanel.SetActive(true);
            overlay.interactable = true;
            overlay.gameObject.SetActive(true);
            closeButton.Select();
        }

        private void Close()
        {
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
            Close();
        }
    }
}
