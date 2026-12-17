using TMPro;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public sealed class QuitApplicationButton : MonoBehaviour
{
    [SerializeField] private TMP_FontAsset confirmationFont;

    private GameObject confirmationDialog;

    public void QuitGame()
    {
        if (confirmationDialog != null)
            return;

        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas == null)
        {
            Debug.LogError("Quit confirmation could not find a parent Canvas.", this);
            return;
        }

        confirmationDialog = CreateObject("Quit Confirmation", canvas.transform, typeof(Image));
        Image dimmer = confirmationDialog.GetComponent<Image>();
        dimmer.color = new Color(0f, 0f, 0f, 0.72f);
        dimmer.raycastTarget = true;
        StretchToParent(confirmationDialog.GetComponent<RectTransform>());

        GameObject panel = CreateObject("Confirmation Panel", confirmationDialog.transform, typeof(Image), typeof(Outline));
        RectTransform panelRect = panel.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0.5f, 0.5f);
        panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.anchoredPosition = Vector2.zero;
        panelRect.sizeDelta = new Vector2(700f, 320f);

        Image panelImage = panel.GetComponent<Image>();
        panelImage.color = new Color(0.035f, 0.07f, 0.15f, 1f);
        Outline outline = panel.GetComponent<Outline>();
        outline.effectColor = new Color(0.42f, 0.72f, 1f, 1f);
        outline.effectDistance = new Vector2(3f, 3f);

        CreateText("Question", panel.transform, "ゲームを終了しますか？", 46,
            new Vector2(0f, 62f), new Vector2(620f, 90f));
        CreateButton(panel.transform, "はい", new Vector2(-125f, -88f), ConfirmQuit);
        CreateButton(panel.transform, "いいえ", new Vector2(125f, -88f), CancelQuit);
    }

    private void ConfirmQuit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void CancelQuit()
    {
        if (confirmationDialog != null)
            Destroy(confirmationDialog);

        confirmationDialog = null;
    }

    private TextMeshProUGUI CreateText(string objectName, Transform parent, string value, float size,
        Vector2 position, Vector2 dimensions)
    {
        GameObject textObject = CreateObject(objectName, parent, typeof(TextMeshProUGUI));
        RectTransform rect = textObject.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = dimensions;

        TextMeshProUGUI text = textObject.GetComponent<TextMeshProUGUI>();
        text.font = confirmationFont != null ? confirmationFont : TMP_Settings.defaultFontAsset;
        text.text = value;
        text.fontSize = size;
        text.color = Color.white;
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;
        return text;
    }

    private void CreateButton(Transform parent, string label, Vector2 position, UnityEngine.Events.UnityAction action)
    {
        GameObject buttonObject = CreateObject(label + " Button", parent, typeof(Image), typeof(Button));
        RectTransform rect = buttonObject.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = new Vector2(185f, 60f);

        Image image = buttonObject.GetComponent<Image>();
        image.color = new Color(0.12f, 0.32f, 0.62f, 1f);

        Button button = buttonObject.GetComponent<Button>();
        button.targetGraphic = image;
        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(0.58f, 0.58f, 0.68f, 1f);
        colors.pressedColor = new Color(0.42f, 0.42f, 0.52f, 1f);
        colors.selectedColor = new Color(0.72f, 0.72f, 0.82f, 1f);
        colors.fadeDuration = 0.12f;
        button.colors = colors;
        button.onClick.AddListener(action);

        CreateText(label, buttonObject.transform, label, 32,
            Vector2.zero, new Vector2(170f, 54f));
    }

    private static GameObject CreateObject(string objectName, Transform parent, params System.Type[] components)
    {
        GameObject instance = new GameObject(objectName, components);
        instance.transform.SetParent(parent, false);
        return instance;
    }

    private static void StretchToParent(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }
}
