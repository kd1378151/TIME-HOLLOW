using System.Linq;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[InitializeOnLoad]
public static class SettingExitButtonSetup
{
    private const string ScenePath = "Assets/Scenes/Setting.unity";
    private const string ExitImagePath = "Assets/Textures/UI/Exit.png";
    private const string CompletedKey = "SettingExitButtonSetup.Completed.v1";

    static SettingExitButtonSetup()
    {
        EditorApplication.delayCall += SetupAutomaticallyOnce;
    }

    private static void SetupAutomaticallyOnce()
    {
        if (EditorPrefs.GetBool(CompletedKey, false))
            return;

        try
        {
            if (Setup())
                EditorPrefs.SetBool(CompletedKey, true);
        }
        catch (System.Exception exception)
        {
            Debug.LogException(exception);
        }
    }

    private static bool Setup()
    {
        Sprite[] exitSprites = AssetDatabase.LoadAllAssetsAtPath(ExitImagePath)
            .OfType<Sprite>()
            .ToArray();
        Sprite exitSprite = exitSprites.FirstOrDefault(sprite => sprite.name == "Exit_0")
            ?? exitSprites.FirstOrDefault();
        if (exitSprite == null)
        {
            Debug.LogError("Could not load Exit_0 from " + ExitImagePath);
            return false;
        }

        Scene scene = SceneManager.GetSceneByPath(ScenePath);
        bool openedHere = !scene.IsValid() || !scene.isLoaded;
        if (openedHere)
            scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);

        GameObject canvas = scene.GetRootGameObjects().FirstOrDefault(root => root.name == "Canvas");
        if (canvas == null)
        {
            if (openedHere)
                EditorSceneManager.CloseScene(scene, true);
            Debug.LogError("Canvas not found in " + ScenePath);
            return false;
        }

        Transform existing = canvas.transform.Find("Quit Game Button");
        GameObject buttonObject;
        if (existing != null)
        {
            buttonObject = existing.gameObject;
        }
        else
        {
            buttonObject = new GameObject("Quit Game Button", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            buttonObject.layer = canvas.layer;
            buttonObject.transform.SetParent(canvas.transform, false);
        }

        RectTransform rect = buttonObject.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.zero;
        rect.pivot = Vector2.zero;
        rect.anchoredPosition = new Vector2(36f, 36f);
        rect.sizeDelta = new Vector2(150f, 150f);
        rect.localScale = Vector3.one;

        Image image = buttonObject.GetComponent<Image>();
        image.sprite = exitSprite;
        image.type = Image.Type.Simple;
        image.preserveAspect = true;
        image.raycastTarget = true;

        Button button = buttonObject.GetComponent<Button>();
        button.targetGraphic = image;
        button.transition = Selectable.Transition.ColorTint;
        button.colors = new ColorBlock
        {
            normalColor = Color.white,
            highlightedColor = new Color(0.72f, 0.72f, 0.72f, 1f),
            pressedColor = new Color(0.55f, 0.55f, 0.55f, 1f),
            selectedColor = Color.white,
            disabledColor = new Color(1f, 1f, 1f, 0.5f),
            colorMultiplier = 1f,
            fadeDuration = 0.1f
        };

        QuitApplicationButton quit = buttonObject.GetComponent<QuitApplicationButton>();
        if (quit == null)
            quit = buttonObject.AddComponent<QuitApplicationButton>();
        button.onClick.RemoveAllListeners();
        UnityEventTools.AddPersistentListener(button.onClick, quit.QuitGame);

        buttonObject.transform.SetAsLastSibling();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        if (openedHere)
            EditorSceneManager.CloseScene(scene, true);

        Debug.Log("Exit button added to the lower-left of the Setting scene.");
        return true;
    }
}
