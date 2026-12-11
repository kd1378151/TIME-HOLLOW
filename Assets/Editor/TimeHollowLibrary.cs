using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

public class TimeHollowLibrary : EditorWindow
{
    private const string EditorFolder = "Assets/Editor/";
    private const string EnemyFolder = "Assets/Prefabs/Enemys";
    private const string TreasureSpotPath = "Assets/Prefabs/TreasureSpot.prefab";

    [SerializeField] private VisualTreeAsset m_VisualTreeAsset;
    [SerializeField] private string m_Search = "";
    [SerializeField] private Transform m_ScenePlayer;

    private ScrollView m_EnemyList;
    private ScrollView m_OtherList;
    private Label m_Count;

    [MenuItem("Window/UI Toolkit/TimeHollowLibrary")]
    public static void ShowExample()
    {
        TimeHollowLibrary wnd = GetWindow<TimeHollowLibrary>();
        wnd.titleContent = new GUIContent("TimeHollowLibrary");
        wnd.minSize = new Vector2(360, 400);
    }

    private void OnEnable() => EditorApplication.playModeStateChanged += OnPlayModeChanged;
    private void OnDisable() => EditorApplication.playModeStateChanged -= OnPlayModeChanged;
    private void OnPlayModeChanged(PlayModeStateChange state) => RefreshPrefabs();
    private void OnProjectChange() => RefreshPrefabs();

    public void CreateGUI()
    {
        VisualElement root = rootVisualElement;
        root.Clear();
        minSize = new Vector2(360, 400);

        if (m_VisualTreeAsset == null)
            m_VisualTreeAsset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(EditorFolder + "TimeHollowLibrary.uxml");

        if (m_VisualTreeAsset == null)
        {
            root.Add(new HelpBox("TimeHollowLibrary.uxml could not be found in Assets/Editor.", HelpBoxMessageType.Error));
            return;
        }

        m_VisualTreeAsset.CloneTree(root);
        var styleSheet = AssetDatabase.LoadAssetAtPath<StyleSheet>(EditorFolder + "TimeHollowLibrary.uss");
        if (styleSheet != null && !root.styleSheets.Contains(styleSheet))
            root.styleSheets.Add(styleSheet);

        m_EnemyList = root.Q<ScrollView>("enemies-list");
        m_OtherList = root.Q<ScrollView>("other-list");
        m_Count = root.Q<Label>("enemy-count");
        var search = root.Q<ToolbarSearchField>("enemy-search");
        search.SetValueWithoutNotify(m_Search);
        search.RegisterValueChangedCallback(evt =>
        {
            m_Search = evt.newValue;
            RefreshEnemies();
        });
        root.Q<Button>("refresh-enemies").clicked += RefreshEnemies;

        var source = root.Q<ObjectField>("enemy-source");
        source.objectType = typeof(GameObject);
        source.allowSceneObjects = true;
        var add = root.Q<Button>("add-enemy");
        add.SetEnabled(source.value != null);
        source.RegisterValueChangedCallback(evt => add.SetEnabled(evt.newValue != null));
        add.clicked += () =>
        {
            if (!TryAddEnemy(source.value as GameObject))
                return;

            source.value = null;
            m_Search = "";
            search.SetValueWithoutNotify(m_Search);
            RefreshEnemies();
        };

        if (m_ScenePlayer == null)
            m_ScenePlayer = GameObject.FindGameObjectsWithTag("Player")
                .FirstOrDefault(player => player.scene == SceneManager.GetActiveScene())?.transform;

        var playerField = root.Q<ObjectField>("scene-player");
        playerField.objectType = typeof(Transform);
        playerField.allowSceneObjects = true;
        playerField.SetValueWithoutNotify(m_ScenePlayer);
        playerField.RegisterValueChangedCallback(evt => m_ScenePlayer = evt.newValue as Transform);
        RefreshPrefabs();
    }

    private void RefreshPrefabs()
    {
        RefreshEnemies();
        RefreshOtherPrefabs();
    }

    private void RefreshOtherPrefabs()
    {
        if (m_OtherList == null)
            return;

        m_OtherList.Clear();
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(TreasureSpotPath);
        if (prefab != null)
            m_OtherList.Add(CreatePrefabCard(prefab, "宝箱の出現位置"));
        else
            m_OtherList.Add(new HelpBox("Missing prefab: " + TreasureSpotPath, HelpBoxMessageType.Info));
    }

    private void RefreshEnemies()
    {
        if (m_EnemyList == null || m_Count == null)
            return;

        rootVisualElement.Q<VisualElement>("enemy-add-row")
            .SetEnabled(!EditorApplication.isPlayingOrWillChangePlaymode);
        m_EnemyList.Clear();
        if (!AssetDatabase.IsValidFolder(EnemyFolder))
        {
            m_Count.text = "No enemy folder";
            m_EnemyList.Add(new HelpBox("Create or restore " + EnemyFolder + " to populate this list.", HelpBoxMessageType.Info));
            return;
        }

        // Discover real assets on refresh; there are no temporary catalog entries to save.
        var prefabs = AssetDatabase.FindAssets("t:Prefab", new[] { EnemyFolder })
            .Select(guid => AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid)))
            .Where(prefab => prefab != null)
            .OrderBy(prefab => prefab.name, StringComparer.OrdinalIgnoreCase)
            .ToArray();
        var matches = prefabs.Where(prefab => string.IsNullOrWhiteSpace(m_Search)
            || prefab.name.IndexOf(m_Search.Trim(), StringComparison.OrdinalIgnoreCase) >= 0).ToArray();

        m_Count.text = matches.Length == prefabs.Length
            ? $"{prefabs.Length} enemy prefabs"
            : $"{matches.Length} of {prefabs.Length} enemy prefabs";

        foreach (var prefab in matches)
            m_EnemyList.Add(CreatePrefabCard(prefab, ReadStats(prefab), AssignScenePlayer));

        if (matches.Length == 0)
            m_EnemyList.Add(new Label(prefabs.Length == 0
                ? "No prefabs found in " + EnemyFolder + "."
                : "No enemies match your search.") { name = "empty-state" });
    }

    private VisualElement CreatePrefabCard(GameObject prefab, string description, Action<GameObject> configureInstance = null)
    {
        var card = new VisualElement();
        card.AddToClassList("enemy-card");
        var row = new VisualElement();
        row.AddToClassList("enemy-summary");
        card.Add(row);

        var preview = new Image { scaleMode = ScaleMode.ScaleToFit };
        preview.AddToClassList("enemy-preview");
        var renderer = prefab.GetComponentInChildren<SpriteRenderer>(true);
        if (renderer != null && renderer.sprite != null)
        {
            preview.sprite = renderer.sprite;
            preview.tintColor = renderer.color;
        }
        else
            preview.image = AssetPreview.GetMiniThumbnail(prefab);
        row.Add(preview);

        var details = new VisualElement();
        details.AddToClassList("enemy-details");
        row.Add(details);
        var title = new Label(ObjectNames.NicifyVariableName(prefab.name));
        title.AddToClassList("enemy-name");
        details.Add(title);
        var stats = new Label(description);
        stats.AddToClassList("enemy-stats");
        details.Add(stats);
        var path = new Label(AssetDatabase.GetAssetPath(prefab));
        path.AddToClassList("asset-path");
        details.Add(path);

        var actions = new VisualElement();
        actions.AddToClassList("enemy-actions");
        card.Add(actions);
        actions.Add(new Button(() =>
        {
            Selection.activeObject = prefab;
            EditorGUIUtility.PingObject(prefab);
        }) { text = "選択", tooltip = "プロジェクトウィンドウでソースプレハブを選択します。" });
        actions.Add(new Button(() => AssetDatabase.OpenAsset(prefab))
            { text = "プレハブを開く", tooltip = "プレハブモードでソースアセットを開きます。" });
        var place = new Button(() => PlacePrefab(prefab, configureInstance))
            { text = "シーン内の配置", tooltip = "Z=0のシーンビューセンターに配置し、地面に移動します。Un d oがサポートされました。" };
        place.AddToClassList("place-button");
        place.SetEnabled(!EditorApplication.isPlayingOrWillChangePlaymode);
        actions.Add(place);
        return card;
    }

    private static string ReadStats(GameObject prefab)
    {
        foreach (var component in prefab.GetComponents<MonoBehaviour>())
        {
            if (component == null)
                continue;
            using (var serialized = new SerializedObject(component))
            {
                var hp = serialized.FindProperty("maxHP");
                var attack = serialized.FindProperty("attackPower");
                if (hp != null && attack != null
                    && hp.propertyType == SerializedPropertyType.Integer
                    && attack.propertyType == SerializedPropertyType.Integer)
                    return $"HP {hp.intValue}   /   Attack {attack.intValue}";
            }
        }
        return "Enemy prefab";
    }

    private bool TryAddEnemy(GameObject source)
    {
        if (source == null || EditorApplication.isPlayingOrWillChangePlaymode)
            return false;
        if (!AssetDatabase.IsValidFolder(EnemyFolder))
        {
            ShowNotification(new GUIContent("Missing folder: " + EnemyFolder));
            return false;
        }

        var sourcePath = AssetDatabase.GetAssetPath(source);
        bool isAsset = EditorUtility.IsPersistent(source);
        string fileName;
        if (isAsset)
        {
            if (!AssetDatabase.IsMainAsset(source)
                || !string.Equals(Path.GetExtension(sourcePath), ".prefab", StringComparison.OrdinalIgnoreCase))
            {
                ShowNotification(new GUIContent("Choose a .prefab asset from the Project window."));
                return false;
            }

            if (sourcePath.StartsWith(EnemyFolder + "/", StringComparison.OrdinalIgnoreCase))
            {
                ShowNotification(new GUIContent(source.name + " is already in the library."));
                return true;
            }

            fileName = Path.GetFileName(sourcePath);
        }
        else
        {
            if (!source.scene.IsValid() || !source.scene.isLoaded
                || EditorSceneManager.IsPreviewScene(source.scene))
            {
                ShowNotification(new GUIContent("Choose a GameObject from a regular scene."));
                return false;
            }

            var prefabRoot = PrefabUtility.GetOutermostPrefabInstanceRoot(source);
            if (prefabRoot != null && prefabRoot != source)
            {
                ShowNotification(new GUIContent("Choose the root of the prefab instance."));
                return false;
            }

            var name = string.Join("_", source.name.Split(Path.GetInvalidFileNameChars())).Trim().TrimEnd('.');
            fileName = (name.Length == 0 ? "Enemy" : name) + ".prefab";
        }

        var destination = AssetDatabase.GenerateUniqueAssetPath(EnemyFolder + "/" + fileName);
        bool saved;
        if (isAsset)
            saved = AssetDatabase.CopyAsset(sourcePath, destination);
        else
            PrefabUtility.SaveAsPrefabAsset(source, destination, out saved);

        ShowNotification(new GUIContent(saved
            ? "Added " + Path.GetFileNameWithoutExtension(destination) + " to the library."
            : "Could not add " + source.name + ". See the Console for details."));
        return saved;
    }

    private void PlacePrefab(GameObject prefab, Action<GameObject> configureInstance)
    {
        var scene = SceneManager.GetActiveScene();
        if (prefab == null || EditorApplication.isPlayingOrWillChangePlaymode)
            return;
        if (!scene.IsValid() || !scene.isLoaded || EditorSceneManager.IsPreviewScene(scene)
            || PrefabStageUtility.GetCurrentPrefabStage() != null)
        {
            ShowNotification(new GUIContent("Open a regular scene before placing " + prefab.name + "."));
            return;
        }

        Undo.IncrementCurrentGroup();
        int undoGroup = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Place " + prefab.name);
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
        Undo.RegisterCreatedObjectUndo(instance, "Place " + prefab.name);
        var view = SceneView.lastActiveSceneView;
        var position = view != null ? view.pivot : Vector3.zero;
        instance.transform.position = new Vector3(position.x, position.y, 0);
        PrefabUtility.RecordPrefabInstancePropertyModifications(instance.transform);

        configureInstance?.Invoke(instance);

        Selection.activeGameObject = instance;
        EditorSceneManager.MarkSceneDirty(scene);
        Undo.CollapseUndoOperations(undoGroup);
        SceneView.RepaintAll();
        ShowNotification(new GUIContent("Placed " + prefab.name + ". Move it onto the ground; Ctrl+Z to undo."));
    }

    private void AssignScenePlayer(GameObject instance)
    {
        // Scene references belong to this placed instance.
        if (m_ScenePlayer == null || m_ScenePlayer.gameObject.scene != instance.scene)
            return;

        foreach (var component in instance.GetComponentsInChildren<MonoBehaviour>(true))
        {
            if (component == null)
                continue;
            using (var serialized = new SerializedObject(component))
            {
                var player = serialized.FindProperty("player");
                if (player == null || player.propertyType != SerializedPropertyType.ObjectReference
                    || !player.type.EndsWith("Transform>", StringComparison.Ordinal))
                    continue;
                player.objectReferenceValue = m_ScenePlayer;
                serialized.ApplyModifiedProperties();
            }
        }
    }
}
