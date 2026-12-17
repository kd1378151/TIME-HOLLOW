using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[InitializeOnLoad]
public static class TitleMenuArtSetup
{
    private const string MagePath = "Assets/Resources/TitleArt/TitleMage.png";
    private const string FlameFolder = "Assets/Resources/TitleArt/Flames";
    private const string SetupCompletedKey = "TitleMenuArtSetup.Completed.v1";

    static TitleMenuArtSetup()
    {
        EditorApplication.delayCall += SetupAutomaticallyOnce;
    }

    [MenuItem("Tools/Setup Title And Main Menu Art")]
    public static void SetupScenes()
    {
        ApplySetup(showDialog: true);
    }

    private static void SetupAutomaticallyOnce()
    {
        if (EditorPrefs.GetBool(SetupCompletedKey, false))
            return;

        try
        {
            if (ApplySetup(showDialog: false))
                EditorPrefs.SetBool(SetupCompletedKey, true);
        }
        catch (System.Exception exception)
        {
            Debug.LogException(exception);
        }
    }

    private static bool ApplySetup(bool showDialog)
    {
        AssetDatabase.Refresh();
        Sprite mage = LoadSprite(MagePath);
        Sprite[] flames = Directory.GetFiles(FlameFolder, "flame_*.png")
            .OrderBy(path => Path.GetFileName(path), System.StringComparer.Ordinal)
            .Select(LoadSprite)
            .Where(sprite => sprite != null)
            .ToArray();

        if (mage == null || flames.Length != 10)
        {
            if (showDialog)
            {
                EditorUtility.DisplayDialog(
                    "Title art setup",
                    "人物画像または炎10枚を読み込めませんでした。素材を確認してください。",
                    "OK");
            }
            Debug.LogError("Title art setup could not load the mage image or all 10 flame frames.");
            return false;
        }

        Scene previousActiveScene = SceneManager.GetActiveScene();
        SetupScene("Assets/Scenes/Title.unity", "Title Mage", "Title Purple Flame", mage, flames);
        SetupScene("Assets/Scenes/MainMenu.unity", "Main Menu Mage", "Main Menu Purple Flame", mage, flames);

        if (previousActiveScene.IsValid() && previousActiveScene.isLoaded)
            SceneManager.SetActiveScene(previousActiveScene);

        AssetDatabase.SaveAssets();
        if (showDialog)
        {
            EditorUtility.DisplayDialog(
                "Title art setup",
                "人物画像とループする炎を、タイトルとメインメニューのCanvasに配置しました。",
                "OK");
        }
        Debug.Log("Title and Main Menu art setup completed.");
        return true;
    }

    private static void SetupScene(
        string scenePath,
        string mageObjectName,
        string flameObjectName,
        Sprite mageSprite,
        Sprite[] flameFrames)
    {
        Scene scene = SceneManager.GetSceneByPath(scenePath);
        bool openedHere = !scene.IsValid() || !scene.isLoaded;
        if (openedHere)
            scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Additive);

        GameObject canvas = scene.GetRootGameObjects().FirstOrDefault(root => root.name == "Canvas");
        if (canvas == null)
        {
            if (openedHere)
                EditorSceneManager.CloseScene(scene, true);
            throw new System.InvalidOperationException($"Canvas not found in {scenePath}");
        }

        Image flameImage = GetOrCreateImage(canvas.transform, flameObjectName);
        RectTransform flameRect = flameImage.rectTransform;
        SetRect(flameRect, Vector2.zero, new Vector2(354f, 443f));
        flameImage.sprite = flameFrames[0];
        flameImage.preserveAspect = true;
        flameImage.raycastTarget = false;

        TitleFlameAnimator animator = flameImage.GetComponent<TitleFlameAnimator>();
        if (animator == null)
            animator = flameImage.gameObject.AddComponent<TitleFlameAnimator>();
        animator.Configure(flameImage, flameFrames, 10f);

        Image mageImage = GetOrCreateImage(canvas.transform, mageObjectName);
        SetRect(mageImage.rectTransform, Vector2.zero, new Vector2(393f, 425f));
        mageImage.sprite = mageSprite;
        mageImage.preserveAspect = true;
        mageImage.raycastTarget = false;

        // 初期位置はCanvasの中央。後からInspectorで自由に動かせる。
        flameImage.transform.SetAsLastSibling();
        mageImage.transform.SetAsLastSibling();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        if (openedHere)
            EditorSceneManager.CloseScene(scene, true);
    }

    private static Image GetOrCreateImage(Transform parent, string objectName)
    {
        Transform existing = parent.Find(objectName);
        if (existing != null)
        {
            Image existingImage = existing.GetComponent<Image>();
            if (existingImage != null)
                return existingImage;
            Object.DestroyImmediate(existing.gameObject);
        }

        var imageObject = new GameObject(objectName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        imageObject.transform.SetParent(parent, false);
        return imageObject.GetComponent<Image>();
    }

    private static void SetRect(RectTransform rect, Vector2 position, Vector2 size)
    {
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        rect.localScale = Vector3.one;
    }

    private static Sprite LoadSprite(string path)
    {
        return AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().FirstOrDefault();
    }
}
