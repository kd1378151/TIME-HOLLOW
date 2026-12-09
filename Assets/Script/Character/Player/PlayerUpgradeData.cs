
using System.Collections.Generic;
using UnityEngine;

public static class PlayerUpgradeData
{
    public enum SkillType
    {
        Attack,
        Dash,
        Defense
    }

    // =========================
    // 基本ステータス
    // =========================

    public static int MaxHP = 100;
    public static int AttackPower1 = 10;
    public static int AttackPower2 = 30;
    public static float MaxExplorationTime = 100f;

    // =========================
    // 攻撃スキル
    // =========================

    public static float AttackSkillTimeCost = 30f;
    public static float AttackSkillDuration = 30f;
    public static float AttackSkillMultiplier = 1.5f;

    // =========================
    // 瞬間回避スキル
    // =========================

    public static float DashSkillTimeCost = 5f;
    public static float DashSkillDistance = 2f;
    public static float DashSkillMoveDuration = 0.15f;

    // =========================
    // 防御スキル
    // =========================

    public static float DefenseSkillTimeCost = 30f;
    public static float DefenseSkillDuration = 30f;
    public static float DefenseDamageReduction = 0.25f;

    // =========================
    // 初期化フラグ
    // =========================

    private static bool skillDefaultsInitialized = false;

    // =========================
    // 購入済みパネル
    // =========================

    private static HashSet<string> purchasedNodes =
        new HashSet<string>();

    // =========================
    // 解放済みスキル
    // =========================

    private static HashSet<SkillType> releasedSkills =
        new HashSet<SkillType>();

    // =========================
    // 初期値設定
    // =========================

    public static void InitializeSkillDefaults(
        float attackCost,
        float attackDuration,
        float attackMultiplier,
        float dashCost,
        float dashDistance,
        float dashMoveDuration,
        float defenseCost,
        float defenseDuration,
        float defenseReduction)
    {
        if (skillDefaultsInitialized)
            return;

        AttackSkillTimeCost = attackCost;
        AttackSkillDuration = attackDuration;
        AttackSkillMultiplier = attackMultiplier;

        DashSkillTimeCost = Mathf.Max(0f, dashCost);
        DashSkillDistance = Mathf.Max(0f, dashDistance);
        DashSkillMoveDuration = Mathf.Max(0.01f, dashMoveDuration);

        DefenseSkillTimeCost = defenseCost;
        DefenseSkillDuration = defenseDuration;
        DefenseDamageReduction = defenseReduction;

        skillDefaultsInitialized = true;
    }

    // =========================
    // 購入状態
    // =========================

    public static bool IsPurchased(string nodeId)
    {
        return purchasedNodes.Contains(nodeId);
    }

    public static void MarkPurchased(string nodeId)
    {
        if (!string.IsNullOrEmpty(nodeId))
        {
            purchasedNodes.Add(nodeId);
        }
    }

    // =========================
    // スキル解放
    // =========================

    public static void MarkSkillReleased(SkillType skill)
    {
        releasedSkills.Add(skill);
    }

    public static bool IsSkillReleased(SkillType skill)
    {
        return releasedSkills.Contains(skill);
    }

    // =========================
    // 攻撃スキル強化
    // =========================

    public static void UpgradeAttackSkillCost(float amount)
    {
        AttackSkillTimeCost =
            Mathf.Max(0f, AttackSkillTimeCost - amount);
    }

    public static void UpgradeAttackSkillPower(float amount)
    {
        AttackSkillMultiplier += amount;
    }

    public static void UpgradeAttackSkill(
        float costReduction,
        float powerAmount)
    {
        UpgradeAttackSkillCost(costReduction);
        UpgradeAttackSkillPower(powerAmount);
    }

    // =========================
    // 瞬間回避スキル強化
    // 消費時間のみ減少
    // =========================

    public static void UpgradeDashSkillCost(float amount)
    {
        DashSkillTimeCost =
            Mathf.Max(0f, DashSkillTimeCost - amount);
    }

    // =========================
    // 防御スキル強化
    // =========================

    public static void UpgradeDefenseSkillCost(float amount)
    {
        DefenseSkillTimeCost =
            Mathf.Max(0f, DefenseSkillTimeCost - amount);
    }

    public static void UpgradeDefenseSkillReduction(float amount)
    {
        DefenseDamageReduction =
            Mathf.Clamp(
                DefenseDamageReduction + amount,
                0f,
                0.9f
            );
    }

    public static void UpgradeDefenseSkillAll(
        float costReduction,
        float reductionAmount)
    {
        UpgradeDefenseSkillCost(costReduction);
        UpgradeDefenseSkillReduction(reductionAmount);
    }

    // =========================
    // 初期化
    // =========================

    [RuntimeInitializeOnLoadMethod(
        RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetData()
    {
        MaxHP = 100;
        AttackPower1 = 10;
        AttackPower2 = 30;
        MaxExplorationTime = 100f;

        AttackSkillTimeCost = 30f;
        AttackSkillDuration = 30f;
        AttackSkillMultiplier = 1.5f;

        DashSkillTimeCost = 5f;
        DashSkillDistance = 2f;
        DashSkillMoveDuration = 0.15f;

        DefenseSkillTimeCost = 30f;
        DefenseSkillDuration = 30f;
        DefenseDamageReduction = 0.25f;

        skillDefaultsInitialized = false;

        purchasedNodes = new HashSet<string>();
        releasedSkills = new HashSet<SkillType>();
    }

    // =========================
    // ゲームデータの完全リセット
    // =========================
    public static void ResetAll()
    {
        ResetData();
    }
}