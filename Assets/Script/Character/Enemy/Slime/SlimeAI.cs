
using UnityEngine;

public class EnemyAI : MonoBehaviour
{
    [Header("追跡ターゲット")]
    public Transform player;

    [Header("移動設定")]
    public float moveSpeed = 2f;
    public float chaseRange = 6f;
    public float attackRange = 1.2f;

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
            float distance =
                Vector2.Distance(transform.position, player.position);

            bool canDetect =
                returnController == null ||
                returnController.CanDetectPlayer(player);

            // 新しくプレイヤーを発見
            if (!isChasingPlayer &&
                canDetect &&
                distance <= chaseRange)
            {
                ShowAlertOnce();
                isChasingPlayer = true;
            }

            // 追尾中
            if (isChasingPlayer)
            {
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
