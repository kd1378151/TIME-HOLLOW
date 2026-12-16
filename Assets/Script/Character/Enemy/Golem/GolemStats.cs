
using UnityEngine;

public class GolemStats : MonoBehaviour, IEnemyStatus
{
    [Header("ゴーレムのパラメータ")]
    public int maxHP = 100;
    public int currentHP;
    public int attackPower = 10;

    private DamageFlash damageFlash;
    private Animator animator;
    private GolemAttackHitbox attackHitbox;
    private GolemChase golemChase;
    private Collider2D[] colliders;

    // 経験値関連
    private EnemyExperience enemyExperience;
    private PlayerExperience playerExperience;

    private bool isDead = false;

    public bool IsDead => isDead;

    // 共通HPバー用
    public int MaxHP => maxHP;
    public int CurrentHP => currentHP;

    private void Awake()
    {
        animator = GetComponent<Animator>();
        attackHitbox = GetComponentInChildren<GolemAttackHitbox>(true);
        golemChase = GetComponent<GolemChase>();
        damageFlash = GetComponentInChildren<DamageFlash>();
        colliders = GetComponentsInChildren<Collider2D>(true);

        // ゴーレムの獲得経験値を取得
        enemyExperience = GetComponent<EnemyExperience>();

        // プレイヤーの経験値管理スクリプトを取得
        playerExperience = FindAnyObjectByType<PlayerExperience>();
    }

    private void Start()
    {
        currentHP = maxHP;
    }

    // ダメージを受ける
    public void TakeDamage(int damage)
    {
        if (isDead) return;

        currentHP -= damage;
        currentHP = Mathf.Max(currentHP, 0);

        Debug.Log("ゴーレムHP：" + currentHP);

        if (damageFlash != null && currentHP > 0)
        {
            damageFlash.Flash();
        }

        // HPが0になったら死亡
        if (currentHP <= 0)
        {
            Die();
        }
    }

    // 死亡処理
    private void Die()
    {
        if (isDead) return;

        isDead = true;

        DisableDeathColliders();

        Debug.Log("ゴーレム死亡");

        // =========================
        // 経験値を獲得
        // =========================

        if (enemyExperience != null && playerExperience != null)
        {
            int reward = enemyExperience.experienceReward;

            enemyExperience.DropExperienceSouls(playerExperience);

            Debug.Log("ゴーレム討伐！獲得経験値：" + reward);
        }
        else
        {
            if (enemyExperience == null)
            {
                Debug.LogWarning(
                    "EnemyExperienceがゴーレムに設定されていません！");
            }

            if (playerExperience == null)
            {
                Debug.LogWarning(
                    "PlayerExperienceが見つかりません！");
            }
        }

        // 移動・追跡AIを停止
        if (golemChase != null)
        {
            golemChase.enabled = false;
        }

        // 攻撃判定を停止
        EndAttackHit();

        // 死亡アニメーション再生
        if (animator != null)
        {
            animator.ResetTrigger("Attack");
            animator.ResetTrigger("Die");
            animator.SetTrigger("Die");
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void DisableDeathColliders()
    {
        if (colliders == null)
        {
            colliders = GetComponentsInChildren<Collider2D>(true);
        }

        foreach (Collider2D enemyCollider in colliders)
        {
            if (enemyCollider != null)
            {
                enemyCollider.enabled = false;
            }
        }

        Rigidbody2D body = GetComponent<Rigidbody2D>();
        if (body != null)
        {
            body.linearVelocity = Vector2.zero;
            body.angularVelocity = 0f;
            body.bodyType = RigidbodyType2D.Kinematic;
        }
    }

    // 攻撃判定ON
    public void StartAttackHit()
    {
        if (isDead) return;

        if (attackHitbox != null)
        {
            attackHitbox.StartAttackHit();
        }
    }

    // 攻撃判定OFF
    public void EndAttackHit()
    {
        if (attackHitbox != null)
        {
            attackHitbox.EndAttackHit();
        }
    }

    // 死亡アニメーション終了時のAnimation Event
    public void FinishDeath()
    {
        Destroy(gameObject);
    }
}
