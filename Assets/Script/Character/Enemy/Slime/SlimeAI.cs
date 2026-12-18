
using UnityEngine;

public class EnemyAI : MonoBehaviour
{
    [Header("追跡ターゲット")]
    public Transform player;

    [Header("移動設定")]
    public float moveSpeed = 2f;
    public float chaseRange = 6f;
    public float attackRange = 1.2f;

    [Header("索敵の見通し")]
    [Min(0f)] public float verticalDetectionRange = 1.5f;
    public LayerMask visionBlockerLayers = (1 << 0) | (1 << 6);

    [Header("徘徊設定")]
    public float patrolDistance = 2f;
    public float patrolSpeed = 1f;
    public float patrolMoveTime = 2f;
    public float patrolWaitTime = 1.5f;

    [Header("攻撃・待機設定")]
    public float attackInterval = 2.5f;

    private EnemyStats enemyStats;

    private Rigidbody2D rb;
    private Animator animator;
    private SpriteRenderer spriteRenderer;

    public EnemyAttack enemyAttack;

    private bool isAttacking = false;
    private bool isWaiting = false;
    private float waitEndTime;

    private float startX;
    private int patrolDirection = 1;
    private bool isPatrolWaiting = false;
    private float patrolTimer;

    private EnemyAlert alertSystem;
    private bool wasChasing = false;

    private bool isChasingPlayer = false;
    private bool isDead = false;

    // 帰還管理
    private EnemyReturnController returnController;
    private Collider2D bodyCollider;
    private Transform cachedPlayerTransform;
    private Collider2D playerBodyCollider;
    private readonly RaycastHit2D[] visionHits = new RaycastHit2D[8];

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        animator = GetComponent<Animator>();
        spriteRenderer = GetComponent<SpriteRenderer>();

        startX = transform.position.x;
        patrolTimer = patrolMoveTime;

        alertSystem = GetComponent<EnemyAlert>();
        enemyStats = GetComponent<EnemyStats>();

        returnController = GetComponent<EnemyReturnController>();
        bodyCollider = GetComponent<Collider2D>();
    }

    void Update()
    {
        // 死亡中
        if (isDead)
            return;

        // よろけ中
        if (enemyStats != null && enemyStats.IsTakingHit)
        {
            StopMoving();
            return;
        }

        // 攻撃中
        if (isAttacking)
        {
            StopMoving();

            if (animator != null)
            {
                AnimatorStateInfo state =
                    animator.GetCurrentAnimatorStateInfo(0);

                if (state.IsName("Attack") &&
                    state.normalizedTime >= 1f)
                {
                    isAttacking = false;
                    isWaiting = true;
                    waitEndTime = Time.time + attackInterval;
                }
            }

            return;
        }

        // 攻撃後の待機
        if (isWaiting)
        {
            if (Time.time >= waitEndTime)
            {
                isWaiting = false;
            }
            else
            {
                StopMoving();
                return;
            }
        }

        // 帰還処理
        if (returnController != null)
        {
            // 帰還中
            if (returnController.IsReturning)
            {
                if (animator != null)
                    animator.SetFloat("Speed", 1f);

                return;
            }

            // 追尾中に帰還範囲外へ出た場合
            if (isChasingPlayer &&
                returnController.CheckReturn(player))
            {
                return;
            }

            // 帰還完了
            if (returnController.ConsumeReturnCompleted())
            {
                isChasingPlayer = false;
                wasChasing = false;

                startX = transform.position.x;

                patrolDirection = 1;
                isPatrolWaiting = false;
                patrolTimer = patrolMoveTime;

                FaceDirection(patrolDirection);

                return;
            }
        }

        // プレイヤーの感知・追尾
        if (player != null)
        {
            bool canDetect =
                returnController == null ||
                returnController.CanDetectPlayer(player);

            // 新しくプレイヤーを発見
            if (!isChasingPlayer &&
                canDetect &&
                CanSeePlayer())
            {
                ShowAlertOnce();
                isChasingPlayer = true;
            }

            // 追尾中
            if (isChasingPlayer)
            {
                float distance = Vector2.Distance(transform.position, player.position);
                float direction =
                    player.position.x - transform.position.x;

                // プレイヤーの左右に合わせて向きを変更
                if (direction > 0.01f)
                {
                    FaceDirection(1f);
                }
                else if (direction < -0.01f)
                {
                    FaceDirection(-1f);
                }

                // 攻撃範囲内
                if (distance <= attackRange)
                {
                    StopMoving();

                    if (animator != null)
                    {
                        isAttacking = true;
                        animator.SetTrigger("Attack");
                    }

                    return;
                }

                // プレイヤーを追尾
                if (rb != null)
                {
                    rb.linearVelocity = new Vector2(
                        Mathf.Sign(direction) * moveSpeed,
                        rb.linearVelocity.y
                    );
                }

                if (animator != null)
                    animator.SetFloat("Speed", 1f);

                return;
            }
        }

        // 条件に合わなければ徘徊
        Patrol();
    }

    // プレイヤー発見時
    void ShowAlertOnce()
    {
        if (wasChasing)
            return;

        wasChasing = true;

        if (alertSystem != null)
            alertSystem.ShowAlert();
    }

    // 左右に徘徊
    void Patrol()
    {
        // 待機中
        if (isPatrolWaiting)
        {
            StopMoving();

            patrolTimer -= Time.deltaTime;

            if (patrolTimer <= 0f)
            {
                isPatrolWaiting = false;
                patrolDirection *= -1;
                patrolTimer = patrolMoveTime;
            }

            return;
        }

        // 初期位置からの距離
        float distanceFromStart =
            transform.position.x - startX;

        // 右端に到達
        if (patrolDirection > 0 &&
            distanceFromStart >= patrolDistance)
        {
            StartPatrolWait();
            return;
        }

        // 左端に到達
        if (patrolDirection < 0 &&
            distanceFromStart <= -patrolDistance)
        {
            StartPatrolWait();
            return;
        }

        FaceDirection(patrolDirection);

        // 徘徊移動
        if (rb != null)
        {
            rb.linearVelocity = new Vector2(
                patrolDirection * patrolSpeed,
                rb.linearVelocity.y
            );
        }

        if (animator != null)
            animator.SetFloat("Speed", 1f);
    }

    // 徘徊中の停止
    void StartPatrolWait()
    {
        isPatrolWaiting = true;
        patrolTimer = patrolWaitTime;

        StopMoving();
    }

    // 向き変更
    void FaceDirection(float direction)
    {
        if (spriteRenderer == null || direction == 0f)
            return;

        // 右向き
        if (direction > 0f)
            spriteRenderer.flipX = true;
        // 左向き
        else
            spriteRenderer.flipX = false;
    }

    private bool CanSeePlayer()
    {
        if (player == null)
            return false;

        Vector2 from = GetBodyCenter(transform, bodyCollider);
        Collider2D playerCollider = GetPlayerBodyCollider();
        Vector2 to = GetBodyCenter(player, playerCollider);
        Vector2 offset = to - from;
        if (Mathf.Abs(offset.x) > chaseRange ||
            Mathf.Abs(offset.y) > verticalDetectionRange)
            return false;

        if (Mathf.Abs(offset.x) > 0.01f && spriteRenderer != null)
        {
            bool facingRight = spriteRenderer.flipX;
            if ((offset.x > 0f) != facingRight)
                return false;
        }

        if (visionBlockerLayers.value == 0)
            return true;

        Vector2 sightLine = to - from;
        float sightDistance = sightLine.magnitude;

        if (sightDistance <= 0.01f)
            return true;

        var filter = new ContactFilter2D();
        filter.SetLayerMask(visionBlockerLayers);
        filter.useTriggers = false;
        int hitCount = Physics2D.Raycast(
            from,
            sightLine / sightDistance,
            filter,
            visionHits,
            sightDistance
        );

        return hitCount == 0;
    }

    private Collider2D GetPlayerBodyCollider()
    {
        if (player == null)
            return null;

        if (cachedPlayerTransform != player || playerBodyCollider == null)
        {
            cachedPlayerTransform = player;
            playerBodyCollider = player.GetComponent<Collider2D>();
            if (playerBodyCollider != null && playerBodyCollider.isTrigger)
                playerBodyCollider = null;

            if (playerBodyCollider == null)
            {
                Collider2D[] colliders = player.GetComponentsInChildren<Collider2D>();
                foreach (Collider2D candidate in colliders)
                {
                    if (candidate != null && candidate.enabled && !candidate.isTrigger)
                    {
                        playerBodyCollider = candidate;
                        break;
                    }
                }
            }
        }

        return playerBodyCollider;
    }

    private static Vector2 GetBodyCenter(Transform actor, Collider2D collider)
    {
        return collider != null ? (Vector2)collider.bounds.center : (Vector2)actor.position;
    }

    // 停止
    void StopMoving()
    {
        if (rb != null)
        {
            rb.linearVelocity = new Vector2(
                0f,
                rb.linearVelocity.y
            );
        }

        if (animator != null)
            animator.SetFloat("Speed", 0f);
    }

    // Animation Event：攻撃判定開始
    public void StartAttackHit()
    {
        if (enemyAttack != null)
            enemyAttack.StartAttack();
    }

    // Animation Event：攻撃判定終了
    public void EndAttackHit()
    {
        if (enemyAttack != null)
            enemyAttack.EndAttack();
    }

    // 攻撃されたときにプレイヤーを発見
    public void DetectPlayerWhenAttacked()
    {
        if (player == null)
            return;

        ShowAlertOnce();
        isChasingPlayer = true;
    }

    // 敵死亡時
    public void Die()
    {
        isDead = true;
        isChasingPlayer = false;

        if (rb != null)
            rb.linearVelocity = Vector2.zero;

        if (animator != null)
            animator.SetFloat("Speed", 0f);
    }
}
