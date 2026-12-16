
using System.Collections;
using UnityEngine;

public class GrimReaperStats : MonoBehaviour, IEnemyStatus
{
    [Header("HP設定")]
    [SerializeField] private int maxHP = 300;
    [SerializeField] private int currentHP;

    [Header("攻撃力設定")]
    [SerializeField] private int attackPower = 20;

    [Header("死亡設定")]
    [SerializeField] private Animator animator;

    [SerializeField] private string deathAnimationName = "Death";


    // 死亡済みかどうか
    private bool isDead = false;

    // 死神AI
    private GrimReaperAI grimReaperAI;
    private Collider2D[] colliders;

    // 最大HPを取得
    public int MaxHP => maxHP;

    // 現在HPを取得
    public int CurrentHP => currentHP;

    // 攻撃力を取得
    public int AttackPower => attackPower;

    private void Start()
    {
        // ゲーム開始時にHPを最大まで回復
        currentHP = maxHP;

        // Animatorを取得
        if (animator == null)
        {
            animator = GetComponentInChildren<Animator>();
        }

        // GrimReaperAIを取得
        grimReaperAI = GetComponent<GrimReaperAI>();
        colliders = GetComponentsInChildren<Collider2D>(true);

        if (grimReaperAI == null)
        {
            Debug.LogError(
                "GrimReaperStats：GrimReaperAIが見つかりません！"
            );
        }
    }

    // ダメージを受けたときに呼び出す
    public void TakeDamage(int damage)
    {
        // 死亡後はダメージを受けない
        if (isDead)
        {
            return;
        }

        // 瞬間移動中は無敵
        if (grimReaperAI != null &&
            grimReaperAI.IsInvincible)
        {
            Debug.Log("死神は瞬間移動中！ダメージ無効！");
            return;
        }

        // ダメージ処理
        currentHP -= damage;
        currentHP = Mathf.Max(currentHP, 0);

        Debug.Log("死神のHP：" + currentHP + " / " + maxHP);

        // HPが0になったら死亡
        if (currentHP <= 0)
        {
            Die();
        }
    }

    // 死亡処理
    private void Die()
    {
        if (isDead)
        {
            return;
        }

        isDead = true;

        DisableDeathColliders();

        Debug.Log("死神のHPが0になりました！");

        // Animatorが存在するか確認
        if (animator == null)
        {
            Debug.LogError("死神のAnimatorが見つかりません！");
            return;
        }

        // 死亡アニメーションを再生
        animator.SetBool("IsDead", true);

        // 死亡アニメーション終了後にクリアシーンへ移動
        StartCoroutine(WaitForDeathAnimation());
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

    // 死亡アニメーション終了待ち
    private IEnumerator WaitForDeathAnimation()
    {
        // Deathステートに入るまで待つ
        while (!animator.GetCurrentAnimatorStateInfo(0)
            .IsName(deathAnimationName))
        {
            yield return null;
        }

        // アニメーションが最後まで再生されるまで待つ
        while (animator.GetCurrentAnimatorStateInfo(0).normalizedTime < 1f)
        {
            yield return null;
        }

        Debug.Log("死神の死亡アニメーションが終了しました！");

        // クリアシーンへ遷移
        SceneFlowManager.Instance?.LoadClearScene();
    }

    // HPを回復するときに呼び出す
    public void Heal(int amount)
    {
        if (isDead)
        {
            return;
        }

        currentHP += amount;
        currentHP = Mathf.Min(currentHP, maxHP);
    }

    // 最大HPを変更する
    public void SetMaxHP(int value)
    {
        maxHP = Mathf.Max(1, value);
        currentHP = Mathf.Min(currentHP, maxHP);
    }

    // 攻撃力を変更する
    public void SetAttackPower(int value)
    {
        attackPower = Mathf.Max(0, value);
    }
}
