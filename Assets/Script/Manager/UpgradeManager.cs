using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.EventSystems;

public class UpgradeManager : MonoBehaviour
{
    [Header("スキルツリー")]
    public UpgradeNode[] allNodes;

    [Header("所持経験値")]
    public TextMeshProUGUI expNumText;

    [Header("説明表示")]
    public GameObject descriptionArea;
    public TextMeshProUGUI descriptionText;

    [Header("共通ボタン")]
    public Button upgradeButton;
    public TextMeshProUGUI actionButtonText;
    public TextMeshProUGUI costText;

    [Header("RELEASE専用ボタン")]
    public GameObject releaseButtonArea;

    [Header("ステータス表示")]
    public TextMeshProUGUI hpText;
    public TextMeshProUGUI attackText;
    public TextMeshProUGUI timeText;

    [Header("カウント時間")]
    public float countDuration = 0.5f;

    // =========================
    // スキル初期値
    // =========================

    [Header("攻撃スキル")]
    public float initialAttackSkillCost = 30f;
    public float initialAttackSkillDuration = 60f;
    public float initialAttackSkillMultiplier = 1.5f;

    [Header("瞬間回避スキル")]
    public float initialDashSkillCost = 5f;
    public float initialDashSkillDistance = 2f;
    public float initialDashSkillMoveDuration = 0.15f;

    [Header("防御スキル")]
    public float initialDefenseSkillCost = 30f;
    public float initialDefenseSkillDuration = 30f;

    [Range(0f, 0.9f)]
    public float initialDefenseDamageReduction = 0.25f;

    private UpgradeNode selectedNode;

    private int displayedExperience;

    private Coroutine expCoroutine;
    private Coroutine hpCoroutine;
    private Coroutine attackCoroutine;
    private Coroutine timeCoroutine;

    private Image upgradeButtonFrameVisual;
    private Color upgradeButtonFrameBaseColor;
    private GameObject insufficientExperiencePopup;
    private Coroutine insufficientExperienceCoroutine;

    // =========================
    // 初期化
    // =========================

    private void Start()
    {
        displayedExperience =
            PlayerExperience.SavedExperience;

        PlayerUpgradeData.InitializeSkillDefaults(
            initialAttackSkillCost,
            initialAttackSkillDuration,
            initialAttackSkillMultiplier,

            initialDashSkillCost,
            initialDashSkillDistance,
            initialDashSkillMoveDuration,

            initialDefenseSkillCost,
            initialDefenseSkillDuration,
            initialDefenseDamageReduction
        );

        foreach (UpgradeNode node in allNodes)
        {
            if (node != null)
                node.Initialize(this);
        }

        if (upgradeButton != null)
        {
            upgradeButton.onClick.RemoveListener(
                ExecuteSelectedAction
            );

            upgradeButton.onClick.AddListener(
                ExecuteSelectedAction
            );

            ConfigureUpgradeButtonHover();
            CreateInsufficientExperiencePopup();
        }

        UpdateExperienceText();
        UpdateStatusText();

        ClearSelection();
        UpdateAllNodes();

        Debug.Log(
            "【スキル初期設定】" +
            "回避消費時間=" +
            PlayerUpgradeData.DashSkillTimeCost +
            " 距離=" +
            PlayerUpgradeData.DashSkillDistance +
            " 移動時間=" +
            PlayerUpgradeData.DashSkillMoveDuration
        );
    }

    public void OpenSettings()
    {
        SceneFlowManager.Instance?.LoadSettingScene();
    }

    // =========================
    // パネル選択
    // =========================

    public void SelectNode(UpgradeNode node)
    {
        if (node == null)
            return;

        HideInsufficientExperienceMessage();

        if (selectedNode != null && selectedNode != node)
            selectedNode.SetSelected(false);

        selectedNode = node;
        selectedNode.SetSelected(true);

        if (descriptionArea != null)
            descriptionArea.SetActive(true);

        if (descriptionText != null)
            descriptionText.text = node.description;

        RefreshSelectedUI();
    }

    // =========================
    // 選択解除
    // =========================

    public void ClearSelection()
    {
        HideInsufficientExperienceMessage();

        if (selectedNode != null)
            selectedNode.SetSelected(false);

        selectedNode = null;

        if (descriptionArea != null)
            descriptionArea.SetActive(false);

        if (upgradeButton != null)
        {
            SetUpgradeButtonHovered(false);
            upgradeButton.gameObject.SetActive(false);
            upgradeButton.interactable = false;
        }

        if (costText != null)
            costText.gameObject.SetActive(false);

        if (releaseButtonArea != null)
            releaseButtonArea.SetActive(false);
    }

    private void ConfigureUpgradeButtonHover()
    {
        Transform frameTransform = upgradeButton.transform.Find(
            "UpgradeButton_FrameVisual"
        );

        if (frameTransform == null)
            return;

        upgradeButtonFrameVisual = frameTransform.GetComponent<Image>();
        if (upgradeButtonFrameVisual == null)
            return;

        upgradeButtonFrameBaseColor = upgradeButtonFrameVisual.color;

        EventTrigger trigger = upgradeButton.GetComponent<EventTrigger>();
        if (trigger == null)
            trigger = upgradeButton.gameObject.AddComponent<EventTrigger>();

        if (trigger.triggers == null)
            trigger.triggers = new List<EventTrigger.Entry>();

        EventTrigger.Entry pointerEnter = new EventTrigger.Entry
        {
            eventID = EventTriggerType.PointerEnter
        };
        pointerEnter.callback.AddListener(_ => SetUpgradeButtonHovered(true));
        trigger.triggers.Add(pointerEnter);

        EventTrigger.Entry pointerExit = new EventTrigger.Entry
        {
            eventID = EventTriggerType.PointerExit
        };
        pointerExit.callback.AddListener(_ => SetUpgradeButtonHovered(false));
        trigger.triggers.Add(pointerExit);
    }

    private void SetUpgradeButtonHovered(bool hovered)
    {
        if (upgradeButtonFrameVisual == null)
            return;

        upgradeButtonFrameVisual.color = hovered
            ? Color.Lerp(upgradeButtonFrameBaseColor, Color.black, 0.35f)
            : upgradeButtonFrameBaseColor;
    }

    private void CreateInsufficientExperiencePopup()
    {
        if (upgradeButton == null || insufficientExperiencePopup != null)
            return;

        Transform expIconSource = upgradeButton.transform.Find("Exp");
        Image sourceImage = expIconSource != null
            ? expIconSource.GetComponent<Image>()
            : null;

        insufficientExperiencePopup = new GameObject(
            "InsufficientExperiencePopup",
            typeof(RectTransform)
        );
        insufficientExperiencePopup.layer = upgradeButton.gameObject.layer;
        insufficientExperiencePopup.transform.SetParent(upgradeButton.transform, false);

        RectTransform popupRect = insufficientExperiencePopup.GetComponent<RectTransform>();
        popupRect.anchorMin = new Vector2(0.5f, 0.5f);
        popupRect.anchorMax = new Vector2(0.5f, 0.5f);
        popupRect.pivot = new Vector2(0.5f, 0.5f);
        popupRect.anchoredPosition = new Vector2(0f, 88f);
        popupRect.sizeDelta = new Vector2(240f, 44f);

        GameObject iconObject = new GameObject(
            "ExperienceIcon",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image)
        );
        iconObject.layer = upgradeButton.gameObject.layer;
        iconObject.transform.SetParent(insufficientExperiencePopup.transform, false);

        RectTransform iconRect = iconObject.GetComponent<RectTransform>();
        iconRect.anchorMin = new Vector2(0.5f, 0.5f);
        iconRect.anchorMax = new Vector2(0.5f, 0.5f);
        iconRect.pivot = new Vector2(0.5f, 0.5f);
        iconRect.anchoredPosition = new Vector2(-78f, 0f);
        iconRect.sizeDelta = new Vector2(32f, 32f);

        Image iconImage = iconObject.GetComponent<Image>();
        iconImage.raycastTarget = false;
        iconImage.preserveAspect = true;
        if (sourceImage != null)
            iconImage.sprite = sourceImage.sprite;
        Animator popupAnimator = iconObject.AddComponent<Animator>();
        popupAnimator.runtimeAnimatorController = Resources.Load<RuntimeAnimatorController>(
            "Animation/ExperienceSoulLoop"
        );

        GameObject textObject = new GameObject(
            "Message",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(TextMeshProUGUI)
        );
        textObject.layer = upgradeButton.gameObject.layer;
        textObject.transform.SetParent(insufficientExperiencePopup.transform, false);

        RectTransform textRect = textObject.GetComponent<RectTransform>();
        textRect.anchorMin = new Vector2(0.5f, 0.5f);
        textRect.anchorMax = new Vector2(0.5f, 0.5f);
        textRect.pivot = new Vector2(0.5f, 0.5f);
        textRect.anchoredPosition = new Vector2(27f, 0f);
        textRect.sizeDelta = new Vector2(170f, 40f);

        TextMeshProUGUI messageText = textObject.GetComponent<TextMeshProUGUI>();
        messageText.text = "が足りません";
        messageText.font = actionButtonText != null ? actionButtonText.font : null;
        messageText.fontSize = 22f;
        messageText.fontStyle = FontStyles.Bold;
        messageText.color = new Color(1f, 0.55f, 0.5f, 1f);
        messageText.alignment = TextAlignmentOptions.Midline;
        messageText.textWrappingMode = TextWrappingModes.NoWrap;
        messageText.raycastTarget = false;

        insufficientExperiencePopup.SetActive(false);
    }

    private void ShowInsufficientExperienceMessage()
    {
        if (insufficientExperiencePopup == null)
            CreateInsufficientExperiencePopup();

        if (insufficientExperiencePopup == null)
            return;

        if (insufficientExperienceCoroutine != null)
            StopCoroutine(insufficientExperienceCoroutine);

        insufficientExperiencePopup.SetActive(true);
        insufficientExperienceCoroutine = StartCoroutine(
            HideInsufficientExperienceMessageAfterDelay()
        );
    }

    private IEnumerator HideInsufficientExperienceMessageAfterDelay()
    {
        yield return new WaitForSeconds(1.8f);

        if (insufficientExperiencePopup != null)
            insufficientExperiencePopup.SetActive(false);

        insufficientExperienceCoroutine = null;
    }

    private void HideInsufficientExperienceMessage()
    {
        if (insufficientExperienceCoroutine != null)
        {
            StopCoroutine(insufficientExperienceCoroutine);
            insufficientExperienceCoroutine = null;
        }

        if (insufficientExperiencePopup != null)
            insufficientExperiencePopup.SetActive(false);
    }

    // =========================
    // 選択中パネル表示
    // =========================

    private void RefreshSelectedUI()
    {
        if (selectedNode == null)
        {
            ClearSelection();
            return;
        }

        bool unlocked = selectedNode.IsUnlocked;
        bool purchased = selectedNode.IsPurchased;
        bool available = selectedNode.IsAvailable;

        if (releaseButtonArea != null)
            releaseButtonArea.SetActive(false);

        bool showUpgradeButton =
            unlocked && !purchased;

        if (upgradeButton != null)
        {
            upgradeButton.gameObject.SetActive(
                showUpgradeButton
            );

            if (!showUpgradeButton)
                SetUpgradeButtonHovered(false);

            upgradeButton.interactable =
                showUpgradeButton &&
                available;
        }

        if (actionButtonText != null)
        {
            actionButtonText.text =
                selectedNode.isReleaseNode
                ? "RELEASE"
                : "UPGRADE";
        }

        bool showCost =
            unlocked &&
            !purchased &&
            available;

        if (costText != null)
        {
            costText.gameObject.SetActive(showCost);

            if (showCost)
            {
                int cost = selectedNode.experienceCost;

                costText.text = cost.ToString();

                costText.color = PlayerExperience.SavedExperience >= cost
                    ? Color.white
                    : Color.red;
            }
        }
    }

    // =========================
    // 強化・スキル解放
    // =========================

    private void ExecuteSelectedAction()
    {
        if (selectedNode == null)
            return;

        if (!selectedNode.IsUnlocked)
            return;

        if (selectedNode.IsPurchased)
            return;

        if (!selectedNode.IsAvailable)
            return;

        int cost = selectedNode.experienceCost;

        if (!PlayerExperience.TrySpendExperience(cost))
        {
            ShowInsufficientExperienceMessage();
            RefreshSelectedUI();
            return;
        }

        if (selectedNode.isReleaseNode)
        {
            PlayerUpgradeData.MarkSkillReleased(
                selectedNode.skillToRelease
            );

            Debug.Log(
                "スキル解放：" +
                selectedNode.skillToRelease
            );
        }
        else
        {
            int oldHP = PlayerUpgradeData.MaxHP;
            int oldAttack = PlayerUpgradeData.AttackPower1;

            float oldTime =
                PlayerUpgradeData.MaxExplorationTime;

            switch (selectedNode.upgradeType)
            {
                case UpgradeNode.UpgradeType.HP:

                    PlayerUpgradeData.MaxHP +=
                        selectedNode.hpAmount;

                    break;

                case UpgradeNode.UpgradeType.Attack:

                    PlayerUpgradeData.AttackPower1 +=
                        selectedNode.attackAmount1;

                    PlayerUpgradeData.AttackPower2 +=
                        selectedNode.attackAmount2;

                    break;

                case UpgradeNode.UpgradeType.ExplorationTime:

                    PlayerUpgradeData.MaxExplorationTime +=
                        selectedNode.timeAmount;

                    break;

                case UpgradeNode.UpgradeType.AttackSkillAll:

                    PlayerUpgradeData.UpgradeAttackSkill(
                        selectedNode.attackSkillCostReduction,
                        selectedNode.attackSkillMultiplierAmount
                    );

                    break;

                // 瞬間回避強化：消費時間のみ減少
                case UpgradeNode.UpgradeType.DashSkillAll:

                    PlayerUpgradeData.UpgradeDashSkillCost(
                        selectedNode.dashSkillCostReduction
                    );

                    Debug.Log(
                        "【瞬間回避強化完了】" +
                        "消費時間=" +
                        PlayerUpgradeData.DashSkillTimeCost
                    );

                    break;

                case UpgradeNode.UpgradeType.DefenseSkillAll:

                    PlayerUpgradeData.UpgradeDefenseSkillAll(
                        selectedNode.defenseSkillCostReduction,
                        selectedNode.defenseReductionAmount
                    );

                    break;
            }

            StartStatusCount(
                oldHP,
                oldAttack,
                oldTime
            );

            Debug.Log(
                "強化完了：" + selectedNode.nodeId
            );
        }

        PlayerUpgradeData.MarkPurchased(
            selectedNode.nodeId
        );

        StartExperienceCount();

        UpdateAllNodes();
        RefreshSelectedUI();
    }

    // =========================
    // 全パネル更新
    // =========================

    private void UpdateAllNodes()
    {
        foreach (UpgradeNode node in allNodes)
        {
            if (node != null)
                node.UpdateVisual();
        }
    }

    // =========================
    // 経験値表示
    // =========================

    private void UpdateExperienceText()
    {
        if (expNumText != null)
        {
            expNumText.text =
                displayedExperience.ToString();
        }
    }

    private void StartExperienceCount()
    {
        if (expCoroutine != null)
            StopCoroutine(expCoroutine);

        expCoroutine = StartCoroutine(
            CountExperience()
        );
    }

    private IEnumerator CountExperience()
    {
        int start = displayedExperience;
        int target = PlayerExperience.SavedExperience;

        float elapsed = 0f;

        if (countDuration <= 0f)
        {
            displayedExperience = target;
            UpdateExperienceText();
            expCoroutine = null;
            yield break;
        }

        while (elapsed < countDuration)
        {
            elapsed += Time.deltaTime;

            float progress = Mathf.Clamp01(
                elapsed / countDuration
            );

            displayedExperience = Mathf.RoundToInt(
                Mathf.Lerp(start, target, progress)
            );

            UpdateExperienceText();

            yield return null;
        }

        displayedExperience = target;
        UpdateExperienceText();

        expCoroutine = null;
    }

    // =========================
    // ステータス表示
    // =========================

    private void UpdateStatusText()
    {
        if (hpText != null)
            hpText.text = PlayerUpgradeData.MaxHP.ToString();

        if (attackText != null)
            attackText.text = PlayerUpgradeData.AttackPower1.ToString();

        if (timeText != null)
        {
            timeText.text =
                PlayerUpgradeData.MaxExplorationTime.ToString("0")
                + "秒";
        }
    }

    // =========================
    // ステータスカウント開始
    // =========================

    private void StartStatusCount(
        int oldHP,
        int oldAttack,
        float oldTime)
    {
        if (hpCoroutine != null)
            StopCoroutine(hpCoroutine);

        if (attackCoroutine != null)
            StopCoroutine(attackCoroutine);

        if (timeCoroutine != null)
            StopCoroutine(timeCoroutine);

        hpCoroutine = StartCoroutine(
            CountInt(
                hpText,
                oldHP,
                PlayerUpgradeData.MaxHP
            )
        );

        attackCoroutine = StartCoroutine(
            CountInt(
                attackText,
                oldAttack,
                PlayerUpgradeData.AttackPower1
            )
        );

        timeCoroutine = StartCoroutine(
            CountFloat(
                timeText,
                oldTime,
                PlayerUpgradeData.MaxExplorationTime
            )
        );
    }

    // =========================
    // 整数カウント
    // =========================

    private IEnumerator CountInt(
        TextMeshProUGUI target,
        int start,
        int end)
    {
        if (target == null)
            yield break;

        float elapsed = 0f;

        if (countDuration <= 0f)
        {
            target.text = end.ToString();
            yield break;
        }

        while (elapsed < countDuration)
        {
            elapsed += Time.deltaTime;

            float progress = Mathf.Clamp01(
                elapsed / countDuration
            );

            int value = Mathf.RoundToInt(
                Mathf.Lerp(start, end, progress)
            );

            target.text = value.ToString();

            yield return null;
        }

        target.text = end.ToString();
    }

    // =========================
    // 小数カウント
    // =========================

    private IEnumerator CountFloat(
        TextMeshProUGUI target,
        float start,
        float end)
    {
        if (target == null)
            yield break;

        float elapsed = 0f;

        if (countDuration <= 0f)
        {
            target.text = end.ToString("0") + "秒";
            yield break;
        }

        while (elapsed < countDuration)
        {
            elapsed += Time.deltaTime;

            float progress = Mathf.Clamp01(
                elapsed / countDuration
            );

            float value = Mathf.Lerp(
                start,
                end,
                progress
            );

            target.text =
                value.ToString("0") + "秒";

            yield return null;
        }

        target.text = end.ToString("0") + "秒";
    }

    // =========================
    // リザルト画面へ戻る
    // =========================

    public void BackToResult()
    {
        SceneFlowManager.Instance?.LoadResultScene();
    }
}
