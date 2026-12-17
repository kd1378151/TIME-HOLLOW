using System.Linq;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[InitializeOnLoad]
public static class ExpeditionEndSettingsButtonSetup
{
    private const string ScenePath = "Assets/Scenes/ExpeditionEnd.unity";
    private const string OptionImagePath = "Assets/Textures/UI/Option.png";
    private const string CompletedKey = "ExpeditionEndSettingsButtonSetup.Completed.v1";

    static ExpeditionEndSettingsButtonSetup()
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
        Sprite optionSprite = AssetDatabase.LoadAllAssetsAtPath(OptionImagePath)
            .OfType<Sprite>()
            .FirstOrDefault();
        if (optionSprite == null)
        {
            Debug.LogError("Could not load the Option sprite from " + OptionImagePath);
            return false;
        }

        Scene scene = SceneManager.GetSceneByPath(ScenePath);
        bool openedHere = !scene.IsValid() || !scene.isLoaded;
        if (openedHere)
            scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);

        GameObject canvas = scene.GetRootGameObjects().FirstOrDefault(root => root.name == "Canvas");
        ExpeditionEndController controller = scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<ExpeditionEndController>(true))
            .FirstOrDefault();
        if (canvas == null || controller == null)
        {
            if (openedHere)
                EditorSceneManager.CloseScene(scene, true);
            Debug.LogError("Canvas or ExpeditionEndController not found in " + ScenePath);
            return false;
        }

        Transform existing = canvas.transform.Find("Settings Button");
        GameObject buttonObject;
        if (existing != null)
        {
            buttonObject = existing.gameObject;
        }
        else
        {
            buttonObject = new GameObject(
                "Settings Button",
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image),
                typeof(Button));
            buttonObject.layer = canvas.layer;
            buttonObject.transform.SetParent(canvas.transform, false);
        }

        RectTransform rect = buttonObject.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(1f, 0f);
        rect.anchorMax = new Vector2(1f, 0f);
        rect.pivot = new Vector2(1f, 0f);
        rect.anchoredPosition = new Vector2(-32f, 32f);
        rect.sizeDelta = new Vector2(100f, 100f);
        rect.localScale = Vector3.one;

        Image image = buttonObject.GetComponent<Image>();
        image.sprite = optionSprite;
        image.type = Image.Type.Simple;
        image.preserveAspect = true;
        image.raycastTarget = true;

        Button button = buttonObject.GetComponent<Button>();
        button.targetGraphic = image;
        button.onClick.RemoveAllListeners();
        UnityEventTools.AddPersistentListener(button.onClick, controller.OpenSettings);

        ButtonHoverDarken hover = buttonObject.GetComponent<ButtonHoverDarken>();
        if (hover == null)
            buttonObject.AddComponent<ButtonHoverDarken>();

        buttonObject.transform.SetAsLastSibling();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        if (openedHere)
            EditorSceneManager.CloseScene(scene, true);

        Debug.Log("Settings button added to the lower-right of ExpeditionEnd.");
        return true;
    }
}
