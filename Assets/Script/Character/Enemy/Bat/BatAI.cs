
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

    [Header("攻撃判定")]
    public Collider2D attackCollider;

    [Header("衝突設定")]
    public LayerMask obstacleLayers;

    [Header("向き設定")]
    public bool spriteFacesRight = true;

    [Header("気絶エフェクト")]
    public GameObject stunEffect;

    private Animator animator;
    private Rigidbody2D rb;
    private SpriteRenderer spriteRenderer;

    private bool isAwake = false;
    private bool isWakeUpPlaying = false;

    private EnemyAlert enemyAlert;
    private EnemyHPBar enemyHPBar;
    private BatStats batStats;

    private BatState currentState = BatState.Chase;

    // 帰還管理
    private EnemyReturnController returnController;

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

    void Start()
    {
        animator = GetComponent<Animator>();
        rb = GetComponent<Rigidbody2D>();
        spriteRenderer = GetComponentInChildren<SpriteRenderer>();

        returnController = GetComponent<EnemyReturnController>();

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
    }

    void Update()
    {
        // 起床前
        if (!isAwake)
        {
            if (player != null)
                CheckPlayerDetection();

            return;
        }

        // 起床アニメーション中
        if (isWakeUpPlaying)
            return;

        // 帰還処理
        if (returnController != null)
        {
            if (returnController.IsReturning)
                return;

            if (returnController.ConsumeReturnCompleted())
            {
                currentState = BatState.Chase;
            }

            // 通常追尾中だけ帰還判定
            if (currentState == BatState.Chase &&
                player != null &&
                returnController.CheckReturn(player))
            {
                return;
            }
        }

        // 突進クールタイム
        if (cooldownTimer > 0f)
            cooldownTimer -= Time.deltaTime;

        switch (currentState)
        {
            // -------------------------
            // 追尾
            // -------------------------

            case BatState.Chase:

                if (player == null)
                    break;

                // 帰還完了後、プレイヤーが範囲内に戻るまで待機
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

            // -------------------------
            // 突進前の待機
            // -------------------------

            case BatState.Waiting:

                stateTimer -= Time.deltaTime;

                if (stateTimer <= 0f)
                    StartRetreat();

                break;

            // -------------------------
            // 後退・助走
            // -------------------------

            case BatState.Retreating:

                retreatTimer -= Time.deltaTime;

                if (retreatTimer <= 0f)
                    StartCharge();

                break;

            // -------------------------
            // 突進
            // -------------------------

            case BatState.Charging:

                stateTimer -= Time.deltaTime;

                if (stateTimer <= 0f)
                    EndCharge();

                break;

            // -------------------------
            // 突進後の待機・気絶
            // -------------------------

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

    void FixedUpdate()
    {
        if (!isAwake || isWakeUpPlaying)
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }

        // 帰還中は共通スクリプトに移動を任せる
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

    Vector2 GetPlayerCenter()
    {
        if (player == null)
            return Vector2.zero;

        return (Vector2)player.position + playerTargetOffset;
    }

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

    void CheckPlayerDetection()
    {
        Vector2 batPosition = transform.position;
        Vector2 playerPosition = player.position;

        // 帰還範囲外なら起床しない
        if (returnController != null &&
            !returnController.IsPlayerWithinReturnRange(player))
            return;

        float xDistance =
            Mathf.Abs(playerPosition.x - batPosition.x);

        float yDistance =
            batPosition.y - playerPosition.y;

        if (yDistance <= 0f)
            return;

        if (xDistance <= detectionWidth / 2f &&
            yDistance <= detectionHeight)
        {
            WakeUp();
        }
    }

    void WakeUp()
    {
        isAwake = true;
        isWakeUpPlaying = true;

        rb.linearVelocity = Vector2.zero;

        animator.SetBool("IsMoving", false);
        animator.SetBool("IsAwake", true);
        animator.SetTrigger("WakeUp");
    }

    public void EndWakeUp()
    {
        isWakeUpPlaying = false;

        if (enemyAlert != null)
            enemyAlert.ShowAlert();

        if (enemyHPBar != null)
            enemyHPBar.gameObject.SetActive(true);
    }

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
}
