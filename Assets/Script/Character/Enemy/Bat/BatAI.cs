
using UnityEngine;
using System.Collections.Generic;

[RequireComponent(typeof(Rigidbody2D))]
public class BatAI : MonoBehaviour
{
    private enum BatState
    {
        Chase,
        Waiting,
        Retreating,
        Charging,
        Recovery
    }

    [Header("プレイヤー設定")]
    public Transform player;

    [Header("追尾・突進の目標位置")]
    public Vector2 playerTargetOffset = new Vector2(0f, 1f);

    [Header("感知範囲設定")]
    public float detectionWidth = 6f;
    public float detectionHeight = 5f;

    [Header("追尾設定")]
    public float chaseSpeed = 3f;
    public float stopDistance = 0.1f;

    [Header("突進設定")]
    public float chargeRange = 2.5f;
    public float waitDuration = 1f;
    public float retreatDistance = 1.5f;
    public float retreatSpeed = 3f;
    public float chargeSpeed = 10f;
    public float chargeDuration = 1f;
    public float chargeCooldown = 2f;

    [Header("突進後の待機設定")]
    public float normalRecoveryDuration = 1.5f;
    public float playerHitRecoveryDuration = 3f;
    public float obstacleHitRecoveryDuration = 5f;
    [Header("気絶解除後の待機設定")]
    public float stunCancelWaitDuration = 2f;

    [Header("攻撃判定")]
    public Collider2D attackCollider;

    [Header("衝突設定")]
    public LayerMask obstacleLayers;

    [Header("向き設定")]
    public bool spriteFacesRight = true;

    [Header("気絶エフェクト")]
    public GameObject stunEffect;

    [Header("アニメーション設定")]
    public string sleepAnimationName = "BatSleep";
    public string fallAsleepAnimationName = "BatFallAsleep";

    private Animator animator;
    private Rigidbody2D rb;
    private SpriteRenderer spriteRenderer;

    private bool isAwake = false;
    private bool isWakeUpPlaying = false;
    private bool isFallAsleepPlaying = false;

    private EnemyAlert enemyAlert;
    private EnemyHPBar enemyHPBar;
    private BatStats batStats;

    private BatState currentState = BatState.Chase;

    private EnemyReturnController returnController;

    // 最初に眠っていた位置
    private Vector2 sleepingPosition;

    public bool IsCharging
    {
        get { return currentState == BatState.Charging; }
    }

    private float stateTimer = 0f;
    private float cooldownTimer = 0f;
    private float retreatTimer = 0f;
    private float retreatDuration = 0f;

    private Vector2 chargeDirection;

    private HashSet<EntityId> hitTargets =
        new HashSet<EntityId>();

    private bool hasHitPlayer = false;
    private bool hasHitObstacle = false;

    // =====================================
    // 初期設定
    // =====================================

    void Start()
    {
        animator = GetComponent<Animator>();
        rb = GetComponent<Rigidbody2D>();
        spriteRenderer = GetComponentInChildren<SpriteRenderer>();

        returnController = GetComponent<EnemyReturnController>();

        // 最初に眠っていた座標を保存
        sleepingPosition = rb.position;

        rb.gravityScale = 0f;
        rb.freezeRotation = true;

        if (attackCollider != null)
            attackCollider.enabled = false;

        batStats = GetComponent<BatStats>();
        enemyAlert = GetComponent<EnemyAlert>();

        enemyHPBar = GetComponentInChildren<EnemyHPBar>(true);

        if (enemyHPBar != null)
            enemyHPBar.gameObject.SetActive(false);

        if (stunEffect != null)
            stunEffect.SetActive(false);

        if (animator != null)
            animator.SetBool("IsAwake", false);
    }

    // =====================================
    // Update
    // =====================================

    void Update()
    {
        // 睡眠アニメーション中
        if (isFallAsleepPlaying)
            return;

        // 起床前は感知だけ行う
        if (!isAwake)
        {
            if (player != null)
                CheckPlayerDetection();

            return;
        }

        // 起床アニメーション中
        if (isWakeUpPlaying)
            return;

        // 帰還中
        if (returnController != null)
        {
            if (returnController.IsReturning)
                return;

            // 帰還完了
            if (returnController.ConsumeReturnCompleted())
            {
                BeginFallAsleep();
                return;
            }

            // 通常追尾中だけ帰還判定
            if (currentState == BatState.Chase &&
                player != null &&
                returnController.CheckBatReturn(
                    player,
                    sleepingPosition
                ))
            {
                return;
            }
        }

        // 突進クールタイム
        if (cooldownTimer > 0f)
            cooldownTimer -= Time.deltaTime;

        switch (currentState)
        {
            case BatState.Chase:

                if (player == null)
                    break;

                // プレイヤーが帰還範囲内にいるか確認
                if (returnController != null &&
                    !returnController.IsPlayerWithinReturnRange(player))
                {
                    rb.linearVelocity = Vector2.zero;
                    animator.SetBool("IsMoving", false);
                    break;
                }

                float distance = Vector2.Distance(
                    transform.position,
                    player.position
                );

                if (distance <= chargeRange &&
                    cooldownTimer <= 0f)
                {
                    StartWaiting();
                }

                break;

            case BatState.Waiting:

                stateTimer -= Time.deltaTime;

                if (stateTimer <= 0f)
                    StartRetreat();

                break;

            case BatState.Retreating:

                retreatTimer -= Time.deltaTime;

                if (retreatTimer <= 0f)
                    StartCharge();

                break;

            case BatState.Charging:

                stateTimer -= Time.deltaTime;

                if (stateTimer <= 0f)
                    EndCharge();

                break;

            case BatState.Recovery:

                stateTimer -= Time.deltaTime;

                if (stateTimer <= 0f)
                {
                    StopStunEffect();

                    currentState = BatState.Chase;

                    Debug.Log("コウモリが追尾を再開！");
                }

                break;
        }
    }

    // =====================================
    // FixedUpdate
    // =====================================

    void FixedUpdate()
    {
        if (!isAwake || isWakeUpPlaying || isFallAsleepPlaying)
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }

        // 帰還中は帰還コントローラーに任せる
        if (returnController != null &&
            returnController.IsReturning)
        {
            animator.SetBool("IsMoving", true);
            return;
        }

        switch (currentState)
        {
            case BatState.Chase:

                if (player != null)
                    ChasePlayer();
                else
                {
                    rb.linearVelocity = Vector2.zero;
                    animator.SetBool("IsMoving", false);
                }

                break;

            case BatState.Waiting:

                rb.linearVelocity = Vector2.zero;
                animator.SetBool("IsMoving", false);

                break;

            case BatState.Retreating:

                rb.linearVelocity =
                    -chargeDirection * retreatSpeed;

                animator.SetBool("IsMoving", true);

                break;

            case BatState.Charging:

                rb.linearVelocity =
                    chargeDirection * chargeSpeed;

                animator.SetBool("IsMoving", true);

                break;

            case BatState.Recovery:

                rb.linearVelocity = Vector2.zero;
                animator.SetBool("IsMoving", false);

                break;
        }
    }

    // =====================================
    // プレイヤーの中心位置
    // =====================================

    Vector2 GetPlayerCenter()
    {
        if (player == null)
            return Vector2.zero;

        return (Vector2)player.position + playerTargetOffset;
    }

    // =====================================
    // 追尾
    // =====================================

    void ChasePlayer()
    {
        if (returnController != null &&
            !returnController.IsPlayerWithinReturnRange(player))
        {
            rb.linearVelocity = Vector2.zero;
            animator.SetBool("IsMoving", false);
            return;
        }

        Vector2 targetPosition = GetPlayerCenter();

        Vector2 direction =
            targetPosition - rb.position;

        float distance = direction.magnitude;

        if (distance <= stopDistance)
        {
            rb.linearVelocity = Vector2.zero;
            animator.SetBool("IsMoving", false);
            return;
        }

        direction.Normalize();

        rb.linearVelocity = direction * chaseSpeed;

        animator.SetBool("IsMoving", true);

        UpdateFacing(direction);
    }

    // =====================================
    // 突進前の待機
    // =====================================

    void StartWaiting()
    {
        currentState = BatState.Waiting;

        stateTimer = waitDuration;

        rb.linearVelocity = Vector2.zero;

        animator.SetBool("IsMoving", false);

        chargeDirection =
            ((Vector2)player.position - rb.position).normalized;

        UpdateFacing(chargeDirection);

        Debug.Log("コウモリが突進準備！");
    }

    // =====================================
    // 後退・助走
    // =====================================

    void StartRetreat()
    {
        currentState = BatState.Retreating;

        if (player != null)
        {
            chargeDirection =
                (GetPlayerCenter() - rb.position).normalized;
        }

        if (retreatSpeed <= 0f)
        {
            StartCharge();
            return;
        }

        retreatDuration =
            retreatDistance / retreatSpeed;

        retreatTimer = retreatDuration;

        Debug.Log("コウモリが後退して助走！");
    }

    // =====================================
    // 突進開始
    // =====================================

    void StartCharge()
    {
        currentState = BatState.Charging;

        stateTimer = chargeDuration;

        hasHitPlayer = false;
        hasHitObstacle = false;

        hitTargets.Clear();

        if (batStats != null)
            batStats.ResetChargeHit();

        if (attackCollider != null)
            attackCollider.enabled = true;

        UpdateFacing(chargeDirection);

        animator.SetBool("IsMoving", true);

        Debug.Log("コウモリが突進！");
    }

    // =====================================
    // 突進終了
    // =====================================

    void EndCharge()
    {
        FinishCharge(normalRecoveryDuration);
    }

    void FinishCharge(float recoveryTime)
    {
        if (currentState != BatState.Charging)
            return;

        if (attackCollider != null)
            attackCollider.enabled = false;

        rb.linearVelocity = Vector2.zero;

        cooldownTimer = chargeCooldown;

        Debug.Log(
            "突進終了！ プレイヤー命中：" +
            hasHitPlayer +
            " / 障害物衝突：" +
            hasHitObstacle
        );

        StartRecovery(recoveryTime);
    }

    // =====================================
    // 突進後の待機
    // =====================================

    void StartRecovery(float duration)
    {
        currentState = BatState.Recovery;

        stateTimer = duration;

        rb.linearVelocity = Vector2.zero;

        if (attackCollider != null)
            attackCollider.enabled = false;

        animator.SetBool("IsMoving", false);

        Debug.Log("コウモリが待機！ 時間：" + duration);
    }

    // =====================================
    // プレイヤーの感知
    // =====================================
    void CheckPlayerDetection()
    {
        if (player == null)
            return;

        if (isAwake || isFallAsleepPlaying || isWakeUpPlaying)
            return;

        // 帰還範囲外のプレイヤーには反応しない
        if (returnController != null &&
            !returnController.CanDetectPlayer(player))
            return;

        Vector2 batPosition = rb.position;
        Vector2 playerPosition = player.position;

        float xDistance =
            Mathf.Abs(playerPosition.x - batPosition.x);

        float yDistance =
            batPosition.y - playerPosition.y;

        // コウモリより下にいるプレイヤーを感知
        if (yDistance <= 0f)
            return;

        if (xDistance <= detectionWidth / 2f &&
            yDistance <= detectionHeight)
        {
            WakeUp();
        }
    }

    // =====================================
    // 起床
    // =====================================

    void WakeUp()
    {
        if (isAwake)
            return;

        isAwake = true;
        isWakeUpPlaying = true;
        isFallAsleepPlaying = false;

        currentState = BatState.Chase;

        rb.linearVelocity = Vector2.zero;

        animator.SetBool("IsMoving", false);
        animator.SetBool("IsAwake", true);
        animator.SetTrigger("WakeUp");

        Debug.Log("コウモリが起床！");
    }

    // =====================================
    // 攻撃されたときの起床
    // =====================================

    public void WakeUpFromAttack()
    {
        if (isAwake)
            return;

        // 帰還中なら中断
        if (returnController != null &&
            returnController.IsReturning)
        {
            returnController.CancelReturn();
        }

        Debug.Log("コウモリが攻撃されてプレイヤーを発見！");

        WakeUp();
    }

    // =====================================
    // 起床アニメーション終了イベント
    // =====================================

    public void EndWakeUp()
    {
        isWakeUpPlaying = false;

        if (enemyAlert != null)
            enemyAlert.ShowAlert();

        if (enemyHPBar != null)
            enemyHPBar.gameObject.SetActive(true);

        Debug.Log("コウモリが追尾を開始！");
    }

    // =====================================
    // 帰還完了後に眠りにつく
    // =====================================

    void BeginFallAsleep()
    {
        isAwake = false;
        isWakeUpPlaying = false;
        isFallAsleepPlaying = true;

        currentState = BatState.Chase;

        rb.linearVelocity = Vector2.zero;

        if (attackCollider != null)
            attackCollider.enabled = false;

        StopStunEffect();

        animator.SetBool("IsMoving", false);
        animator.SetBool("IsAwake", false);

        // 眠りにつくアニメーションを最初から再生
        animator.Play(fallAsleepAnimationName, 0, 0f);

        if (enemyHPBar != null)
            enemyHPBar.gameObject.SetActive(false);

        Debug.Log("コウモリが眠りにつきます");
    }

    // =====================================
    // BatFallAsleep終了時のアニメーションイベント
    // =====================================
    public void EndFallAsleep()
    {
        EndSleep();
    }

    // =====================================
    // 向き変更
    // =====================================

    void UpdateFacing(Vector2 direction)
    {
        if (spriteRenderer == null ||
            Mathf.Abs(direction.x) < 0.001f)
            return;

        spriteRenderer.flipX =
            spriteFacesRight
            ? direction.x < 0f
            : direction.x > 0f;
    }

    // =====================================
    // プレイヤーとの衝突
    // =====================================

    void OnTriggerEnter2D(Collider2D other)
    {
        if (currentState != BatState.Charging)
            return;

        if (player == null)
            return;

        if (other.transform != player &&
            !other.transform.IsChildOf(player))
            return;

        EntityId targetID =
            player.gameObject.GetEntityId();

        if (hitTargets.Contains(targetID))
            return;

        hitTargets.Add(targetID);

        hasHitPlayer = true;

        PlayStunEffect();

        if (batStats != null)
            batStats.TryDamagePlayer(other);

        FinishCharge(playerHitRecoveryDuration);
    }

    // =====================================
    // 障害物との衝突
    // =====================================

    void OnCollisionEnter2D(Collision2D collision)
    {
        if (currentState != BatState.Charging)
            return;

        if (player != null &&
            (collision.transform == player ||
             collision.transform.IsChildOf(player)))
            return;

        if (((1 << collision.gameObject.layer) &
             obstacleLayers.value) == 0)
            return;

        hasHitObstacle = true;

        Debug.Log("コウモリが壁・床に衝突！");

        PlayStunEffect();

        FinishCharge(obstacleHitRecoveryDuration);
    }

    // =====================================
    // 気絶エフェクト
    // =====================================

    void PlayStunEffect()
    {
        if (stunEffect != null)
            stunEffect.SetActive(true);
    }

    void StopStunEffect()
    {
        if (stunEffect != null)
            stunEffect.SetActive(false);
    }

    // =====================================
    // 眠りにつくアニメーション終了イベント
    // =====================================
    public void EndSleep()
    {
        if (!isFallAsleepPlaying)
            return;

        // 睡眠アニメーション終了
        isFallAsleepPlaying = false;

        // 完全に眠っている状態にする
        isAwake = false;
        isWakeUpPlaying = false;

        currentState = BatState.Chase;

        rb.linearVelocity = Vector2.zero;

        if (attackCollider != null)
            attackCollider.enabled = false;

        animator.SetBool("IsMoving", false);
        animator.SetBool("IsAwake", false);

        animator.Play(sleepAnimationName, 0, 0f);

        Debug.Log("コウモリが眠りました。再びプレイヤーを感知できます！");
    }

    // =====================================
    // 気絶中に攻撃されたときの強制復帰
    // =====================================
    public void CancelStunFromAttack()
    {
        // 気絶中以外は何もしない
        if (currentState != BatState.Recovery)
            return;

        Debug.Log("コウモリが攻撃されて気絶から復帰！");

        // 気絶エフェクトを解除
        StopStunEffect();

        // 一定時間待機する
        currentState = BatState.Recovery;
        stateTimer = stunCancelWaitDuration;

        // その場で停止
        rb.linearVelocity = Vector2.zero;

        animator.SetBool("IsMoving", false);

        Debug.Log(
            "気絶解除後の待機開始！ 時間：" +
            stunCancelWaitDuration
        );
    }
}
