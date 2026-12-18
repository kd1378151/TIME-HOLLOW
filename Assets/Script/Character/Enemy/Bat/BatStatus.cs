
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class BatStats : MonoBehaviour, IEnemyStatus
{
    [Header("コウモリのステータス")]
    public int maxHP = 20;
    public int currentHP;
    public int attackPower = 5;

    public int MaxHP => maxHP;
    public int CurrentHP => currentHP;

    [Header("死亡設定")]
    public string deathAnimationName = "BatDie";

    private bool isDead = false;

    private BatAI batAI;
    private Animator animator;
    private Rigidbody2D rb;
    private DamageFlash damageFlash;
    private Collider2D[] colliders;

    private bool hasDamagedPlayerThisCharge = false;

    // 経験値関連
    private EnemyExperience enemyExperience;
    private PlayerExperience playerExperience;

    void Start()
    {
        currentHP = maxHP;

        batAI = GetComponent<BatAI>();
        animator = GetComponent<Animator>();
        rb = GetComponent<Rigidbody2D>();

        damageFlash = GetComponentInChildren<DamageFlash>();
        colliders = GetComponentsInChildren<Collider2D>(true);

        // 経験値スクリプト取得
        enemyExperience = GetComponent<EnemyExperience>();

        // プレイヤーの経験値スクリプト取得
        playerExperience = FindAnyObjectByType<PlayerExperience>();
    }

    // =====================================
    // プレイヤーの攻撃を受けたとき
    // =====================================

    public void TakeDamage(int damage)
    {
        if (isDead)
            return;

        currentHP -= damage;
        currentHP = Mathf.Max(currentHP, 0);


        if (damageFlash != null)
            damageFlash.Flash();

        if (currentHP <= 0)
        {
            Die();
            return;
        }

        // 攻撃されたらプレイヤーを発見する
        if (batAI != null)
        {
            batAI.CancelStunFromAttack();
            batAI.WakeUpFromAttack();
        }

    }

    // =====================================
    // 突進開始時に攻撃済み記録をリセット
    // =====================================

    public void ResetChargeHit()
    {
        hasDamagedPlayerThisCharge = false;
    }

    // =====================================
    // 突進中にプレイヤーへダメージ
    // =====================================

    public void TryDamagePlayer(Collider2D other)
    {
        if (isDead)
            return;

        if (batAI == null || !batAI.IsCharging)
            return;

        if (hasDamagedPlayerThisCharge)
            return;

        PlayerStatus playerStatus = null;

        if (batAI.player != null)
        {
            playerStatus =
                batAI.player.GetComponent<PlayerStatus>();
        }

        if (playerStatus == null && other != null)
        {
            playerStatus =
                other.GetComponentInParent<PlayerStatus>();
        }

        if (playerStatus == null)
            return;

        hasDamagedPlayerThisCharge = true;

        playerStatus.TakeDamage(attackPower);

    }

    // =====================================
    // 死亡処理
    // =====================================

    private void Die()
    {
        if (isDead)
            return;

        isDead = true;


        // 経験値を獲得
        if (enemyExperience != null && playerExperience != null)
        {
            enemyExperience.DropExperienceSouls(playerExperience);

        }

        if (batAI != null)
            batAI.enabled = false;

        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
            rb.angularVelocity = 0f;
            rb.bodyType = RigidbodyType2D.Kinematic;
        }

        foreach (Collider2D col in colliders)
        {
            if (col != null)
                col.enabled = false;
        }

        if (animator != null)
        {
            animator.speed = 1f;
            animator.Play(deathAnimationName, 0, 0f);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    // =====================================
    // 死亡アニメーション終了イベント
    // =====================================

    public void OnDeathAnimationEnd()
    {
        if (!isDead)
            return;


        Destroy(gameObject);
    }
}
