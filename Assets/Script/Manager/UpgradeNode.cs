
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.Serialization;
using TMPro;

public class UpgradeNode : MonoBehaviour,
    IPointerEnterHandler,
    IPointerExitHandler
{
    public enum UpgradeType
    {
        HP,
        Attack,
        ExplorationTime,
        AttackSkillAll,
        DashSkillAll,
        DefenseSkillAll
    }

    [Header("基本設定")]
    public string nodeId;

    [TextArea(2, 5)]
    public string description;

    public int experienceCost = 10;

    [Header("解放設定")]
    public bool startUnlocked = false;
    public UpgradeNode prerequisiteNode;

    [Header("スキル解放設定")]
    public bool isReleaseNode = false;
    public PlayerUpgradeData.SkillType skillToRelease;

    [Header("強化種類")]
    public UpgradeType upgradeType;

    [Header("基本ステータス強化")]
    public int hpAmount = 20;
    public int attackAmount1 = 2;
    public int attackAmount2 = 4;
    public float timeAmount = 30f;

    [Header("攻撃スキル強化")]
    public float attackSkillCostReduction = 5f;
    public float attackSkillMultiplierAmount = 0.3f;

    [Header("瞬間回避スキル強化")]
    public float dashSkillCostReduction = 2f;

    [Header("防御スキル強化")]
    public float defenseSkillCostReduction = 2f;
    public float defenseReductionAmount = 0.05f;

    [Header("パネル")]
    public Button panelButton;
    public Image panelImage;

    [Header("次のパネルとルートバー")]
    public UpgradeNode[] nextNodes;
    public Image[] routeImages;

    [Header("パネルの色")]
    public Color lockedColor = Color.gray;
    public Color availableColor = Color.white;
    public Color purchasedColor = Color.green;

    [Header("ホバー設定")]
    [Range(0f, 1f)]
    public float hoverDarkenAmount = 0.15f;

    [Header("選択中のアウトライン")]
    public Color selectedOutlineColor = new Color(0.72f, 0.45f, 1f, 1f);
    [FormerlySerializedAs("selectedOutlineDistance")]
    public Vector2 selectedFramePadding = new Vector2(3f, 3f);

    [Header("ルートバーの色")]
    public Color lockedRouteColor = Color.gray;
    public Color availableRouteColor = Color.white;

    private UpgradeManager manager;
    private bool isHovered;
    private bool isSelected;
    private Color basePanelColor;
    private GameObject selectionFrame;
    private TMP_Text[] panelTexts;
    private Color[] basePanelTextColors;
    private Image hoverOverlay;

    public bool IsPurchased
    {
        get
        {
            return PlayerUpgradeData.IsPurchased(nodeId);
        }
    }

    public bool IsUnlocked
    {
        get
        {
            if (startUnlocked)
                return true;

            if (prerequisiteNode == null)
                return false;

            return prerequisiteNode.IsPurchased;
        }
    }

    public bool IsAvailable
    {
        get
        {
            return IsUnlocked && !IsPurchased;
        }
    }

    public void Initialize(UpgradeManager upgradeManager)
    {
        manager = upgradeManager;

        if (panelButton == null)
            panelButton = GetComponent<Button>();

        if (panelImage == null)
            panelImage = GetComponent<Image>();

        CachePanelTextColors();
        CreateHoverOverlay();

        CreateSelectionFrame();

        if (panelButton != null)
        {
            panelButton.onClick.RemoveListener(OnClick);
            panelButton.onClick.AddListener(OnClick);

            panelButton.transition = Selectable.Transition.None;
            panelButton.interactable = true;
        }

        UpdateVisual();
    }

    private void OnClick()
    {
        if (manager != null)
            manager.SelectNode(this);
    }

    public void SetSelected(bool selected)
    {
        isSelected = selected;

        if (selectionFrame == null)
            CreateSelectionFrame();

        if (selectionFrame != null)
            selectionFrame.SetActive(selected);
    }

    private void CreateSelectionFrame()
    {
        if (panelImage == null)
            return;

        if (selectionFrame == null)
        {
            Transform existing = panelImage.transform.Find("SelectionFrame");
            if (existing != null)
            {
                selectionFrame = existing.gameObject;
            }
            else
            {
                selectionFrame = new GameObject("SelectionFrame", typeof(RectTransform));
                selectionFrame.layer = panelImage.gameObject.layer;
                selectionFrame.transform.SetParent(panelImage.transform, false);

                RectTransform frameRect = selectionFrame.GetComponent<RectTransform>();
                frameRect.anchorMin = Vector2.zero;
                frameRect.anchorMax = Vector2.one;
                frameRect.offsetMin = Vector2.zero;
                frameRect.offsetMax = Vector2.zero;

                CreateSelectionLine("Top");
                CreateSelectionLine("Bottom");
                CreateSelectionLine("Left");
                CreateSelectionLine("Right");
            }
        }

        UpdateSelectionFrameSize();
        selectionFrame.SetActive(isSelected);
    }

    private void CreateSelectionLine(string lineName)
    {
        GameObject lineObject = new GameObject(
            lineName,
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image)
        );
        lineObject.layer = panelImage.gameObject.layer;
        lineObject.transform.SetParent(selectionFrame.transform, false);

        Image lineImage = lineObject.GetComponent<Image>();
        lineImage.color = selectedOutlineColor;
        lineImage.raycastTarget = false;
        lineImage.maskable = false;

        RectTransform lineRect = lineObject.GetComponent<RectTransform>();
        lineRect.anchorMin = new Vector2(0.5f, 0.5f);
        lineRect.anchorMax = new Vector2(0.5f, 0.5f);
        lineRect.pivot = new Vector2(0.5f, 0.5f);
    }

    private void UpdateSelectionFrameSize()
    {
        if (selectionFrame == null || panelImage == null)
            return;

        Rect panelRect = panelImage.rectTransform.rect;
        float width = panelRect.width;
        float height = panelRect.height;
        const float thickness = 2f;

        SetSelectionLine("Top", new Vector2(0f, height * 0.5f + selectedFramePadding.y),
            new Vector2(width + selectedFramePadding.x * 2f, thickness));
        SetSelectionLine("Bottom", new Vector2(0f, -height * 0.5f - selectedFramePadding.y),
            new Vector2(width + selectedFramePadding.x * 2f, thickness));
        SetSelectionLine("Left", new Vector2(-width * 0.5f - selectedFramePadding.x, 0f),
            new Vector2(thickness, height + selectedFramePadding.y * 2f));
        SetSelectionLine("Right", new Vector2(width * 0.5f + selectedFramePadding.x, 0f),
            new Vector2(thickness, height + selectedFramePadding.y * 2f));
    }

    private void SetSelectionLine(string lineName, Vector2 anchoredPosition, Vector2 sizeDelta)
    {
        Transform line = selectionFrame.transform.Find(lineName);
        if (line == null)
            return;

        RectTransform lineRect = line.GetComponent<RectTransform>();
        lineRect.anchoredPosition = anchoredPosition;
        lineRect.sizeDelta = sizeDelta;
        line.GetComponent<Image>().color = selectedOutlineColor;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        isHovered = true;
        ApplyPanelColor();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        isHovered = false;
        ApplyPanelColor();
    }

    private void ApplyPanelColor()
    {
        if (panelImage == null)
            return;

        panelImage.color = basePanelColor;
        if (hoverOverlay != null)
            hoverOverlay.gameObject.SetActive(isHovered);

        RestorePanelTextColors();
    }

    private void CreateHoverOverlay()
    {
        if (panelImage == null)
            return;

        Transform existing = panelImage.transform.Find("HoverDarkenOverlay");
        if (existing != null)
        {
            hoverOverlay = existing.GetComponent<Image>();
        }
        else
        {
            GameObject overlayObject = new GameObject(
                "HoverDarkenOverlay",
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image)
            );
            overlayObject.layer = panelImage.gameObject.layer;
            overlayObject.transform.SetParent(panelImage.transform, false);
            hoverOverlay = overlayObject.GetComponent<Image>();
        }

        if (hoverOverlay == null)
            return;

        RectTransform overlayRect = hoverOverlay.rectTransform;
        overlayRect.anchorMin = Vector2.zero;
        overlayRect.anchorMax = Vector2.one;
        overlayRect.offsetMin = Vector2.zero;
        overlayRect.offsetMax = Vector2.zero;

        hoverOverlay.sprite = panelImage.sprite;
        hoverOverlay.type = panelImage.type;
        hoverOverlay.fillMethod = panelImage.fillMethod;
        hoverOverlay.fillOrigin = panelImage.fillOrigin;
        hoverOverlay.fillClockwise = panelImage.fillClockwise;
        hoverOverlay.fillAmount = panelImage.fillAmount;
        hoverOverlay.pixelsPerUnitMultiplier = panelImage.pixelsPerUnitMultiplier;
        hoverOverlay.color = new Color(0f, 0f, 0f, hoverDarkenAmount);
        hoverOverlay.raycastTarget = false;
        hoverOverlay.maskable = panelImage.maskable;
        hoverOverlay.transform.SetAsFirstSibling();
        hoverOverlay.gameObject.SetActive(isHovered);
    }

    private void CachePanelTextColors()
    {
        panelTexts = GetComponentsInChildren<TMP_Text>(true);
        basePanelTextColors = new Color[panelTexts.Length];

        for (int i = 0; i < panelTexts.Length; i++)
        {
            if (panelTexts[i] != null)
                basePanelTextColors[i] = panelTexts[i].color;
        }
    }

    private void RestorePanelTextColors()
    {
        if (panelTexts == null || basePanelTextColors == null)
            return;

        int count = Mathf.Min(panelTexts.Length, basePanelTextColors.Length);
        for (int i = 0; i < count; i++)
        {
            if (panelTexts[i] != null)
            {
                panelTexts[i].color = basePanelTextColors[i];
                panelTexts[i].transform.SetAsLastSibling();
            }
        }
    }

    public void UpdateVisual()
    {
        if (panelImage != null)
        {
            if (IsPurchased)
                basePanelColor = purchasedColor;
            else if (IsUnlocked)
                basePanelColor = availableColor;
            else
                basePanelColor = lockedColor;

            ApplyPanelColor();
        }

        if (panelButton != null)
            panelButton.interactable = true;

        UpdateRoutes();
    }

    private void UpdateRoutes()
    {
        if (routeImages == null)
            return;

        for (int i = 0; i < routeImages.Length; i++)
        {
            if (routeImages[i] == null)
                continue;

            bool nextUnlocked =
                nextNodes != null &&
                i < nextNodes.Length &&
                nextNodes[i] != null &&
                nextNodes[i].IsUnlocked;

            routeImages[i].color = nextUnlocked
                ? availableRouteColor
                : lockedRouteColor;
        }
    }
}
