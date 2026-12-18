
using UnityEngine;

[DefaultExecutionOrder(100)]
public class GolemChase : MonoBehaviour
{
    [Header("追いかける設定")]
    public float detectionRange = 5f;
    public float moveSpeed = 2f;

    [Header("索敵の見通し")]
    [Min(0f)] public float verticalDetectionRange = 1.5f;
    public LayerMask visionBlockerLayers = (1 << 0) | (1 << 6);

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
    private Collider2D bodyCollider;
    private Transform cachedPlayerTransform;
    private Collider2D playerBodyCollider;
    private readonly RaycastHit2D[] visionHits = new RaycastHit2D[8];

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        animator = GetComponent<Animator>();

        returnController = GetComponent<EnemyReturnController>();
        bodyCollider = GetComponent<Collider2D>();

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
                    (returnController == null ||
                     returnController.CanDetectPlayer(player)) &&
                    CanSeePlayer();

                if (canDetect)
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

        bool playerDetected =
            insideReturnRange &&
            CanSeePlayer();

        // 発見マーク
        if (playerDetected && !wasPlayerDetected)
        {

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

    private bool CanSeePlayer()
    {
        if (player == null)
            return false;

        Vector2 from = GetBodyCenter(transform, bodyCollider);
        Collider2D playerCollider = GetPlayerBodyCollider();
        Vector2 to = GetBodyCenter(player, playerCollider);
        Vector2 sightLine = to - from;

        if (Mathf.Abs(sightLine.x) > detectionRange)
            return false;

        float facingDirection = Mathf.Sign(transform.localScale.x);
        if (Mathf.Abs(sightLine.x) > 0.01f && sightLine.x * facingDirection <= 0f)
            return false;

        if (Mathf.Abs(sightLine.y) > verticalDetectionRange)
            return false;

        if (visionBlockerLayers.value == 0)
            return true;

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
