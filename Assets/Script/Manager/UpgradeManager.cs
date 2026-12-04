
using UnityEngine.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;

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

    // =========================
    // パネル選択
    // =========================

    public void SelectNode(UpgradeNode node)
    {
        if (node == null)
            return;

        selectedNode = node;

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
        selectedNode = null;

        if (descriptionArea != null)
            descriptionArea.SetActive(false);

        if (upgradeButton != null)
        {
            upgradeButton.gameObject.SetActive(false);
            upgradeButton.interactable = false;
        }

        if (costText != null)
            costText.gameObject.SetActive(false);

        if (releaseButtonArea != null)
            releaseButtonArea.SetActive(false);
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

            upgradeButton.interactable =
                showUpgradeButton &&
                available &&
                PlayerExperience.SavedExperience >=
                selectedNode.experienceCost;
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

                costText.color =
                    PlayerExperience.SavedExperience >= cost
                    ? Color.black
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
        SceneManager.LoadScene("ExpeditionEnd");
    }
}