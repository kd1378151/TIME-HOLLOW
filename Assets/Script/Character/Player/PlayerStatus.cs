
using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;
using UnityEngine.UI;
using TimeHollow.Audio;

public class PlayerStatus : MonoBehaviour
{
    [Header("体力")]
    public int maxHP = 100;
    public int currentHP = 100;

    [Header("攻撃力")]
    public int attackPower1 = 10;
    public int attackPower2 = 30;

    [Header("攻撃力スキル設定")]
    [SerializeField] private float skillDuration = 60f;
    [SerializeField] private float skillTimeCost = 30f;
    [SerializeField] private float skillAttackMultiplier = 1.5f;

    [Header("瞬間回避スキル")]
    [SerializeField] private ParticleSystem dashEffect;

    [Header("回避残像エフェクト")]
    [SerializeField] private SpriteRenderer playerSprite;
    [SerializeField] private float afterimageInterval = 0.04f;
    [SerializeField] private float afterimageDuration = 0.15f;
    [SerializeField] private float afterimageAlpha = 0.35f;

    [Header("防御力上昇スキル")]
    [SerializeField] private float defenseSkillTimeCost = 10f;
    [SerializeField] private ParticleSystem defenseEffect;

    public bool IsDefenseActive { get; private set; } = false;
    public bool IsDashActive { get; private set; } = false;

    private bool isSkillActive = false;
    private GameMaster gameMaster;

    [Header("探索時間")]
    public float maxExplorationTime = 100f;
    public float currentExplorationTime = 100f;

    [Header("ゲームオーバー設定")]
    public string gameOverSceneName = "GameOver";

    [Header("スキルエフェクト")]
    public ParticleSystem skillEffect;

    private Animator animator;
    private Rigidbody2D rb;
    private PlayerMovement playerMovement;
    private PlayerAttack playerAttack;

    private bool isTakingHit = false;
    private bool isDead = false;

    private DamageFlash damageFlash;

    [Header("ゲームオーバー暗転")]
    [SerializeField] private float gameOverFadeDuration = 2f;

    public bool CanControl
    {
        get { return !isTakingHit && !isDead; }
    }

    // =========================
    // 初期化
    // =========================

    void Start()
    {
        maxHP = PlayerUpgradeData.MaxHP;
        attackPower1 = PlayerUpgradeData.AttackPower1;
        attackPower2 = PlayerUpgradeData.AttackPower2;
        maxExplorationTime = PlayerUpgradeData.MaxExplorationTime;

        currentHP = maxHP;
        currentExplorationTime = maxExplorationTime;

        gameMaster = FindAnyObjectByType<GameMaster>();

        animator = GetComponent<Animator>();

        if (animator == null)
        {
            animator = GetComponentInChildren<Animator>();
        }

        rb = GetComponent<Rigidbody2D>();

        playerMovement = GetComponent<PlayerMovement>();
        playerAttack = GetComponent<PlayerAttack>();

        damageFlash = GetComponentInChildren<DamageFlash>();

        if (skillEffect != null)
        {
            skillEffect.Stop(
                true,
                ParticleSystemStopBehavior.StopEmittingAndClear
            );
        }

        if (dashEffect != null)
        {
            dashEffect.Stop(
                true,
                ParticleSystemStopBehavior.StopEmittingAndClear
            );
        }

        if (defenseEffect != null)
        {
            defenseEffect.Stop(
                true,
                ParticleSystemStopBehavior.StopEmittingAndClear
            );
        }
    }

    // =========================
    // キー入力
    // =========================

    void Update()
    {
        // Rキー：攻撃力アップ
        if (Input.GetKeyDown(KeyCode.R))
        {
            if (!IsDashActive)
            {
                ActivateSkill();
            }
        }

        // Tキー：瞬間回避
        if (Input.GetKeyDown(KeyCode.T))
        {
            ActivateDashSkill();
        }

        // Eキー：防御力アップ
        if (Input.GetKeyDown(KeyCode.E))
        {
            ActivateDefenseSkill();
        }
    }

    // =========================
    // ダメージ処理
    // =========================

    public void TakeDamage(int damage)
    {
        // 回避中はダメージを受けない
        if (IsDashActive)
            return;

        if (!CanControl)
            return;

        if (IsDefenseActive)
        {
            float reduction =
                PlayerUpgradeData.DefenseDamageReduction;

            damage = Mathf.CeilToInt(
                damage * (1f - reduction)
            );
        }

        currentHP -= damage;
        currentHP = Mathf.Max(0, currentHP);

        if (currentHP <= 0)
        {
            Die();
        }
        else
        {
            isTakingHit = true;
            StopPlayer();

            if (animator != null)
            {
                animator.SetTrigger("TakeHit");
            }

            if (damageFlash != null)
            {
                damageFlash.Flash();
            }
        }
    }

    // =========================
    // 死亡処理
    // =========================

    private void Die()
    {
        if (isDead)
            return;

        isDead = true;

        Time.timeScale = 0f;

        if (playerMovement != null)
        {
            playerMovement.enabled = false;
        }

        if (playerAttack != null)
        {
            playerAttack.enabled = false;
        }

        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
            rb.angularVelocity = 0f;
            rb.constraints = RigidbodyConstraints2D.FreezeAll;
        }

        if (animator != null)
        {
            animator.updateMode = AnimatorUpdateMode.UnscaledTime;

            animator.ResetTrigger("TakeHit");
            animator.Play("Death", 0, 0f);
        }
        GameAudio.Instance.TryPlaySoundEffect("Player/PlayerDeath");
    }

    // =========================
    // よろけ終了
    // =========================

    public void EndHitReaction()
    {
        if (isDead)
            return;

        isTakingHit = false;
    }

    // =========================
    // 死亡アニメーション終了
    // =========================

    public void OnDeathAnimationEnd()
    {
        if (!isDead)
            return;

        StartCoroutine(GameOverFade());
    }

    // =========================
    // プレイヤー停止
    // =========================

    private void StopPlayer()
    {
        if (rb != null)
        {
            rb.linearVelocity = new Vector2(
                0f,
                rb.linearVelocity.y
            );
        }
    }

    // =========================
    // ゲームオーバー演出
    // =========================

    private IEnumerator GameOverFade()
    {
        Image fadePanel = null;

        Canvas[] canvases = FindObjectsByType<Canvas>(
            FindObjectsInactive.Exclude
        );

        foreach (Canvas canvas in canvases)
        {
            Transform panel = canvas.transform.Find("FadePanel");

            if (panel != null)
            {
                fadePanel = panel.GetComponent<Image>();

                if (fadePanel != null)
                    break;
            }
        }

        if (fadePanel != null)
        {
            fadePanel.gameObject.SetActive(true);

            Color color = Color.black;
            color.a = 0f;
            fadePanel.color = color;

            float elapsed = 0f;

            while (elapsed < gameOverFadeDuration)
            {
                elapsed += Time.unscaledDeltaTime;

                color.a = Mathf.Clamp01(
                    elapsed / gameOverFadeDuration
                );

                fadePanel.color = color;

                yield return null;
            }

            color.a = 1f;
            fadePanel.color = color;
        }

        Time.timeScale = 1f;

        SceneManager.LoadScene(gameOverSceneName);
    }

    // =========================
    // 攻撃力アップスキル発動
    // =========================

    private void ActivateSkill()
    {
        if (!PlayerUpgradeData.IsSkillReleased(
            PlayerUpgradeData.SkillType.Attack))
        {
            Debug.Log("攻撃スキルが解放されていません");
            return;
        }

        if (!CanControl) return;
        if (isSkillActive) return;
        if (IsDashActive) return;
        if (gameMaster == null) return;

        if (!gameMaster.TryReduceSkillTime(
            PlayerUpgradeData.AttackSkillTimeCost))
        {
            Debug.Log("探索時間が足りません！");
            return;
        }

        StartCoroutine(SkillCoroutine());
    }

    // =========================
    // 攻撃力アップスキル本体
    // =========================

    private IEnumerator SkillCoroutine()
    {
        isSkillActive = true;

        Debug.Log(
            "攻撃スキル効果時間：" +
            PlayerUpgradeData.AttackSkillDuration
        );

        int originalAttackPower1 = attackPower1;
        int originalAttackPower2 = attackPower2;

        attackPower1 = Mathf.FloorToInt(
            originalAttackPower1 *
            PlayerUpgradeData.AttackSkillMultiplier
        );

        attackPower2 = Mathf.FloorToInt(
            originalAttackPower2 *
            PlayerUpgradeData.AttackSkillMultiplier
        );

        if (skillEffect != null)
        {
            Debug.Log("攻撃力アップのパーティクル再生！");
            Debug.Log("Particle Active: " + skillEffect.gameObject.activeInHierarchy);
            Debug.Log("Particle Playing: " + skillEffect.isPlaying);

            skillEffect.Play();
        }
        else
        {
            Debug.LogError("skillEffectが設定されていません！");
        }

        yield return new WaitForSeconds(
            PlayerUpgradeData.AttackSkillDuration
        );

        attackPower1 = originalAttackPower1;
        attackPower2 = originalAttackPower2;

        if (skillEffect != null)
        {
            skillEffect.Stop(
                true,
                ParticleSystemStopBehavior.StopEmitting
            );
        }

        isSkillActive = false;
    }

    // =========================
    // 瞬間回避スキル発動
    // =========================

    private void ActivateDashSkill()
    {
        // スキル解放チェックは現在無効

        if (!CanControl)
            return;

        if (IsDashActive)
            return;

        if (playerMovement == null)
            return;

        if (gameMaster == null)
            return;

        // =========================
        // クールタイム確認
        // =========================

        // ★重要：探索時間を消費する前に確認する
        if (!playerMovement.CanStartDodge)
        {
            Debug.Log(
                "回避クールタイム中！残り：" +
                playerMovement.DodgeCooldownRemaining.ToString("F1") +
                "秒"
            );

            return;
        }

        // 攻撃中は発動できない
        if (playerAttack != null &&
            playerAttack.IsAttackingNow())
        {
            Debug.Log("攻撃中は回避できません");
            return;
        }

        // 最新の強化値を取得
        float cost = PlayerUpgradeData.DashSkillTimeCost;
        float distance = PlayerUpgradeData.DashSkillDistance;
        float duration = PlayerUpgradeData.DashSkillMoveDuration;

        Debug.Log(
            "【回避発動前】" +
            "消費=" + cost +
            " 距離=" + distance +
            " 移動時間=" + duration
        );

        // =========================
        // 探索時間が足りるか確認
        // =========================

        // クールタイム確認を通過した場合だけ消費する
        if (!gameMaster.TryReduceSkillTime(cost))
        {
            Debug.Log("探索時間が足りません！");
            return;
        }

        Debug.Log(
            "【回避発動】" +
            "消費=" + cost +
            " 距離=" + distance +
            " 移動時間=" + duration
        );

        StartCoroutine(DashCoroutine());
    }

    // =========================
    // 瞬間回避スキル本体
    // =========================

    private IEnumerator DashCoroutine()
    {
        IsDashActive = true;

        Debug.Log("瞬間回避開始！");

        if (dashEffect != null)
        {
            dashEffect.Play();
        }

        float duration =
            PlayerUpgradeData.DashSkillMoveDuration;

        // 回避中だけ残像を生成
        StartCoroutine(CreateDashAfterimages(duration));

        yield return playerMovement.StartDodge(
            PlayerUpgradeData.DashSkillDistance,
            duration
        );

        // 回避終了
        playerMovement.EndDash();

        IsDashActive = false;

        if (dashEffect != null)
        {
            dashEffect.Stop(
                true,
                ParticleSystemStopBehavior.StopEmitting
            );
        }

        Debug.Log("瞬間回避終了！");
    }

    // =========================
    // 回避残像生成
    // =========================

    private IEnumerator CreateDashAfterimages(float duration)
    {
        float elapsed = 0f;

        while (elapsed < duration)
        {
            CreateAfterimage();

            yield return new WaitForSeconds(afterimageInterval);

            elapsed += afterimageInterval;
        }
    }

    // =========================
    // 残像を1つ生成
    // =========================

    private void CreateAfterimage()
    {
        if (playerSprite == null) return;
        if (playerSprite.sprite == null) return;

        GameObject ghost = new GameObject("DodgeAfterimage");

        ghost.transform.position = playerSprite.transform.position;
        ghost.transform.rotation = playerSprite.transform.rotation;
        ghost.transform.localScale = playerSprite.transform.lossyScale;

        SpriteRenderer sr = ghost.AddComponent<SpriteRenderer>();

        sr.sprite = playerSprite.sprite;
        sr.flipX = playerSprite.flipX;
        sr.flipY = playerSprite.flipY;

        sr.sortingLayerID = playerSprite.sortingLayerID;
        sr.sortingOrder = playerSprite.sortingOrder - 1;

        sr.color = new Color(1f, 1f, 1f, afterimageAlpha);

        StartCoroutine(FadeAfterimage(sr));
    }

    // =========================
    // 残像を徐々に消す
    // =========================

    private IEnumerator FadeAfterimage(SpriteRenderer sr)
    {
        float elapsed = 0f;

        while (elapsed < afterimageDuration)
        {
            if (sr == null) yield break;

            elapsed += Time.deltaTime;

            float alpha = Mathf.Lerp(
                afterimageAlpha,
                0f,
                elapsed / afterimageDuration
            );

            sr.color = new Color(1f, 1f, 1f, alpha);

            yield return null;
        }

        if (sr != null)
        {
            Destroy(sr.gameObject);
        }
    }

    // =========================
    // 防御スキル発動
    // =========================

    private void ActivateDefenseSkill()
    {
        if (!PlayerUpgradeData.IsSkillReleased(
            PlayerUpgradeData.SkillType.Defense))
        {
            Debug.Log("防御スキルが解放されていません");
            return;
        }

        if (!CanControl) return;
        if (IsDefenseActive) return;
        if (gameMaster == null) return;

        if (!gameMaster.TryReduceSkillTime(
            PlayerUpgradeData.DefenseSkillTimeCost))
        {
            Debug.Log("探索時間が足りません！");
            return;
        }

        StartCoroutine(DefenseSkillCoroutine());
    }

    // =========================
    // 防御スキル本体
    // =========================

    private IEnumerator DefenseSkillCoroutine()
    {
        IsDefenseActive = true;

        Debug.Log("防御力上昇スキル開始！");

        if (defenseEffect != null)
        {
            defenseEffect.Play();
        }

        yield return new WaitForSeconds(
            PlayerUpgradeData.DefenseSkillDuration
        );

        if (defenseEffect != null)
        {
            defenseEffect.Stop(
                true,
                ParticleSystemStopBehavior.StopEmitting
            );
        }

        IsDefenseActive = false;

        Debug.Log("防御力上昇スキル終了！");
    }
}
