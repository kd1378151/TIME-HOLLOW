
using UnityEngine;

[DefaultExecutionOrder(100)]
public class GolemChase : MonoBehaviour
{
    [Header("追いかける設定")]
    public float detectionRange = 5f;
    public float moveSpeed = 2f;

    [Header("攻撃設定")]
    public float attackRange = 1.5f;
    public float cooldownDuration = 2f;

    [Header("徘徊設定")]
    public float patrolDistance = 3f;
    public float patrolSpeed = 1f;
    public float patrolWaitTime = 2f;

    [Header("発見マーク")]
    public EnemyAlert enemyAlert;

    [Header("対象")]
    public Transform player;

    [Header("攻撃判定")]
    public GameObject attackHitbox;

    private enum GolemState
    {
        Idle,
        Patrol,
        Chase,
        Attack,
        Cooldown
    }

    private GolemState currentState = GolemState.Idle;

    private Rigidbody2D rb;
    private Animator animator;
    private SpriteRenderer spriteRenderer;

    private Vector3 originalScale;
    private bool originalFlipX;

    private Vector2 patrolStartPosition;
    private int patrolDirection = 1;

    private float patrolWaitTimer;
    private float cooldownTimer;

    private bool wasPlayerDetected = false;

    private EnemyReturnController returnController;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        animator = GetComponent<Animator>();

        returnController = GetComponent<EnemyReturnController>();

        spriteRenderer = GetComponent<SpriteRenderer>();

        if (spriteRenderer == null)
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();

        originalScale = transform.localScale;

        if (spriteRenderer != null)
            originalFlipX = spriteRenderer.flipX;

        patrolStartPosition = transform.position;

        patrolWaitTimer = patrolWaitTime;

        if (attackHitbox != null)
        {
            GolemAttackHitbox hitbox =
                attackHitbox.GetComponent<GolemAttackHitbox>();

            if (hitbox != null)
                hitbox.EndAttackHit();
            else
                attackHitbox.SetActive(false);
        }

        UpdateMovementAnimation(false);
    }

    void Update()
    {
        if (player == null || rb == null)
            return;

        float distanceX =
            player.position.x - transform.position.x;

        float distance = Mathf.Abs(distanceX);

        // 帰還中
        if (returnController != null)
        {
            if (returnController.IsReturning)
                return;

            // 帰還完了
            if (returnController.ConsumeReturnCompleted())
            {
                currentState = GolemState.Patrol;

                patrolStartPosition = transform.position;

                patrolDirection = 1;

                patrolWaitTimer = patrolWaitTime;

                FaceDirection(patrolDirection);

                return;
            }
        }

        // 攻撃中
        if (currentState == GolemState.Attack)
        {
            StopHorizontalMovement();
            UpdateMovementAnimation(false);
            return;
        }

        // クールダウン中
        if (currentState == GolemState.Cooldown)
        {
            cooldownTimer -= Time.deltaTime;

            StopHorizontalMovement();
            UpdateMovementAnimation(false);

            if (cooldownTimer <= 0f)
            {
                if (returnController != null &&
                    returnController.CheckReturn(player))
                    return;

                bool canDetect =
                    returnController == null ||
                    returnController.CanDetectPlayer(player);

                if (distance <= detectionRange && canDetect)
                {
                    currentState = GolemState.Chase;
                }
                else
                {
                    currentState = GolemState.Idle;
                    patrolWaitTimer = patrolWaitTime;
                }
            }

            return;
        }

        // 追尾中に帰還範囲を出たら帰還開始
        if (currentState == GolemState.Chase &&
            returnController != null &&
            returnController.CheckReturn(player))
        {
            return;
        }

        bool insideReturnRange =
            returnController == null ||
            returnController.CanDetectPlayer(player);

        float facingDirection =
            Mathf.Sign(transform.localScale.x);

        bool isInFront =
            distanceX * facingDirection > 0f;

        bool playerDetected =
            isInFront &&
            distance <= detectionRange &&
            insideReturnRange;

        // 発見マーク
        if (playerDetected && !wasPlayerDetected)
        {
            Debug.Log("ゴーレムがプレイヤーを発見しました");

            if (enemyAlert != null)
                enemyAlert.ShowAlert();
        }

        wasPlayerDetected = playerDetected;

        // プレイヤーを発見
        if (playerDetected)
        {
            FaceDirection(Mathf.Sign(distanceX));

            if (distance <= attackRange)
            {
                StartAttack();
                return;
            }

            currentState = GolemState.Chase;
        }

        switch (currentState)
        {
            case GolemState.Idle:

                patrolWaitTimer -= Time.deltaTime;

                if (patrolWaitTimer <= 0f)
                {
                    patrolDirection *= -1;

                    FaceDirection(patrolDirection);

                    patrolStartPosition = transform.position;

                    currentState = GolemState.Patrol;
                }

                break;

            case GolemState.Patrol:

                FaceDirection(patrolDirection);

                float patrolLimit =
                    patrolStartPosition.x +
                    patrolDirection * patrolDistance;

                bool reachedEdge =
                    patrolDirection > 0
                    ? transform.position.x >= patrolLimit
                    : transform.position.x <= patrolLimit;

                if (reachedEdge)
                {
                    StopHorizontalMovement();
                    UpdateMovementAnimation(false);

                    patrolWaitTimer = patrolWaitTime;
                    currentState = GolemState.Idle;
                }

                break;

            case GolemState.Chase:

                if (distance <= attackRange)
                    StartAttack();

                break;
        }
    }

    void FixedUpdate()
    {
        if (rb == null)
            return;

        // 帰還中はEnemyReturnControllerに移動を任せる
        if (returnController != null &&
            returnController.IsReturning)
        {
            UpdateMovementAnimation(true);
            return;
        }

        switch (currentState)
        {
            case GolemState.Idle:
            case GolemState.Attack:
            case GolemState.Cooldown:

                StopHorizontalMovement();
                UpdateMovementAnimation(false);

                break;

            case GolemState.Patrol:

                FaceDirection(patrolDirection);

                rb.linearVelocity = new Vector2(
                    patrolDirection * patrolSpeed,
                    rb.linearVelocity.y
                );

                UpdateMovementAnimation(patrolSpeed > 0f);

                break;

            case GolemState.Chase:

                if (player == null)
                {
                    StopHorizontalMovement();
                    UpdateMovementAnimation(false);
                    break;
                }

                float distanceX =
                    player.position.x - rb.position.x;

                if (Mathf.Abs(distanceX) > 0.01f)
                {
                    float direction = Mathf.Sign(distanceX);

                    FaceDirection(direction);

                    rb.linearVelocity = new Vector2(
                        direction * moveSpeed,
                        rb.linearVelocity.y
                    );

                    UpdateMovementAnimation(moveSpeed > 0f);
                }
                else
                {
                    StopHorizontalMovement();
                    UpdateMovementAnimation(false);
                }

                break;
        }
    }

    // 帰還中も実際の移動方向に合わせて向きを変更
    void LateUpdate()
    {
        if (spriteRenderer != null)
        {
            // EnemyReturnControllerによるflipX変更を戻す
            spriteRenderer.flipX = originalFlipX;
        }

        if (rb == null || returnController == null)
            return;

        if (returnController.IsReturning)
        {
            float direction = rb.linearVelocity.x;

            if (Mathf.Abs(direction) > 0.01f)
            {
                FaceDirection(Mathf.Sign(direction));
            }
        }
    }

    // 向き変更
    void FaceDirection(float direction)
    {
        if (Mathf.Abs(direction) < 0.01f)
            return;

        Vector3 scale = originalScale;

        scale.x =
            Mathf.Abs(originalScale.x) * direction;

        transform.localScale = scale;
    }

    void StartAttack()
    {
        currentState = GolemState.Attack;

        StopHorizontalMovement();
        UpdateMovementAnimation(false);

        if (animator != null)
        {
            animator.ResetTrigger("Attack");
            animator.SetTrigger("Attack");
        }
    }

    void UpdateMovementAnimation(bool isMoving)
    {
        if (animator != null)
        {
            animator.SetFloat("Speed", isMoving ? 1f : 0f);
        }
    }

    void StopHorizontalMovement()
    {
        if (rb != null)
        {
            rb.linearVelocity = new Vector2(
                0f,
                rb.linearVelocity.y
            );
        }
    }

    public void FinishAttack()
    {
        if (currentState != GolemState.Attack)
            return;

        DisableAttackHitbox();

        currentState = GolemState.Cooldown;

        cooldownTimer = cooldownDuration;

        StopHorizontalMovement();
        UpdateMovementAnimation(false);
    }

    public void EnableAttackHitbox()
    {
        if (attackHitbox == null)
            return;

        GolemAttackHitbox hitbox =
            attackHitbox.GetComponent<GolemAttackHitbox>();

        if (hitbox != null)
            hitbox.StartAttackHit();
        else
            attackHitbox.SetActive(true);
    }

    public void DisableAttackHitbox()
    {
        if (attackHitbox == null)
            return;

        GolemAttackHitbox hitbox =
            attackHitbox.GetComponent<GolemAttackHitbox>();

        if (hitbox != null)
            hitbox.EndAttackHit();
        else
            attackHitbox.SetActive(false);
    }
}
