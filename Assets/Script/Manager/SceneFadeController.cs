using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class SceneFadeController : MonoBehaviour
{
    public static SceneFadeController Instance { get; private set; }

    [Header("暗転設定")]
    [SerializeField] private Image fadePanel;
    [SerializeField, Min(0f)] private float fadeDuration = 0.5f;

    private bool isLoading;
    public bool IsLoading => isLoading;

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

    public void ChangeSceneWithFade(string sceneName)
    {
        ChangeScene(sceneName, true);
    }

    public void ChangeSceneWithoutFade(string sceneName)
    {
        ChangeScene(sceneName, false);
    }

    internal void ChangeScene(string sceneName, bool useFade, float? fadeOutDuration = null)
    {
        if (isLoading) return;

        if (string.IsNullOrWhiteSpace(sceneName) || !Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Debug.LogError($"Scene '{sceneName}' is not enabled in the build.", this);
            return;
        }

        if (useFade && fadePanel == null)
        {
            Debug.LogError("SceneFadeController needs a fade panel.", this);
            return;
        }

        isLoading = true;
        StartCoroutine(LoadScene(sceneName, useFade, fadeOutDuration ?? fadeDuration));
    }

    private IEnumerator LoadScene(string sceneName, bool useFade, float fadeOutDuration)
    {
        try
        {
            if (useFade)
            {
                SetAlpha(0f);
                fadePanel.gameObject.SetActive(true);
                yield return FadeTo(1f, fadeOutDuration);
            }

            Time.timeScale = 1f;
            yield return SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Single);

            if (useFade)
            {
                yield return FadeTo(0f, fadeDuration);
            }
        }
        finally
        {
            if (useFade && fadePanel != null)
            {
                fadePanel.gameObject.SetActive(false);
            }

            isLoading = false;
        }
    }

    private IEnumerator FadeTo(float targetAlpha, float duration)
    {
        float startAlpha = fadePanel.color.a;
        for (float elapsed = 0f; elapsed < duration; elapsed += Time.unscaledDeltaTime)
        {
            SetAlpha(Mathf.Lerp(startAlpha, targetAlpha, elapsed / duration));
            yield return null;
        }

        SetAlpha(targetAlpha);
    }

    private void SetAlpha(float alpha)
    {
        Color color = fadePanel.color;
        color.a = alpha;
        fadePanel.color = color;
    }
}
