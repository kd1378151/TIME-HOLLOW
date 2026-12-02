
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class SceneFadeController : MonoBehaviour
{
    public static SceneFadeController Instance;

    [Header("暗転設定")]
    [SerializeField] private Image fadePanel;
    [SerializeField] private float fadeDuration = 0.5f;

    private bool isLoading = false;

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

    // 暗転してシーンを切り替える
    public void ChangeSceneWithFade(string sceneName)
    {
        if (isLoading) return;

        StartCoroutine(FadeAndLoad(sceneName));
    }

    // 暗転せずにシーンを切り替える
    public void ChangeSceneWithoutFade(string sceneName)
    {
        if (isLoading) return;

        isLoading = true;
        SceneManager.LoadScene(sceneName);
    }

    private IEnumerator FadeAndLoad(string sceneName)
    {
        isLoading = true;

        if (fadePanel != null)
        {
            fadePanel.gameObject.SetActive(true);

            Color color = fadePanel.color;
            color.a = 0f;
            fadePanel.color = color;

            float elapsed = 0f;

            while (elapsed < fadeDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                color.a = Mathf.Clamp01(elapsed / fadeDuration);
                fadePanel.color = color;

                yield return null;
            }

            color.a = 1f;
            fadePanel.color = color;
        }

        SceneManager.LoadScene(sceneName);
    }

    // 新しいシーンで暗転を解除する
    public IEnumerator FadeIn()
    {
        if (fadePanel == null) yield break;

        fadePanel.gameObject.SetActive(true);

        Color color = fadePanel.color;
        color.a = 1f;
        fadePanel.color = color;

        float elapsed = 0f;

        while (elapsed < fadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            color.a = 1f - Mathf.Clamp01(elapsed / fadeDuration);
            fadePanel.color = color;

            yield return null;
        }

        color.a = 0f;
        fadePanel.color = color;

        fadePanel.gameObject.SetActive(false);
        isLoading = false;
    }
}
