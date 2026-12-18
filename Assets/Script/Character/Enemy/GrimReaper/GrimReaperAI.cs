
using UnityEngine;

public class GrimReaperAI : MonoBehaviour
{
    [Header("ボス戦開始時の待機設定")]
    [SerializeField] private float initialBattleWait = 0.5f;
    private float battleStartWaitEndTime;

    [Header("追跡設定")]
    [SerializeField] private float moveSpeed = 2f;
    [SerializeField] private float attackRange = 1.2f;

    [Header("接近後の行動設定")]
    [Range(0f, 1f)]
    [SerializeField] private float attackAfterApproachChance = 0.7f;

    [Header("攻撃設定")]
    [SerializeField] private float attackInterval = 2.5f;

    [Header("攻撃後の待機設定")]
    [SerializeField] private float postAttackWait = 1.5f;
    [SerializeField] private float attackWaitRandom = 0.5f;

    [Range(0f, 1f)]
    [SerializeField] private float repeatAttackChance = 0.4f;

    [Header("瞬間移動後の待機設定")]
    [SerializeField] private float postTeleportWait = 0.5f;
    [SerializeField] private float teleportWaitRandom = 0.3f;

    [Range(0f, 1f)]
    [SerializeField] private float repeatTeleportChance = 0.35f;

    [Header("瞬間移動設定")]
    [SerializeField] private float teleportDistance = 3f;
    [SerializeField] private float teleportDistanceRandom = 1f;
    [SerializeField] private float minTeleportDistance = 2.5f;

    [Header("ボス戦設定")]
    [SerializeField] private BossArena bossArena;

    [Header("移動と障害物")]
    [SerializeField] private CapsuleCollider2D bodyCollider;
    [SerializeField] private LayerMask obstacleLayers = (1 << 0) | (1 << 6);
    [SerializeField, Min(0f)] private float obstaclePadding = 0.03f;
    [SerializeField, Min(0f)] private float blockedChaseBeforeTeleport = 0.75f;

    [Header("参照設定")]
    [SerializeField] private Transform player;
    [SerializeField] private EnemyAttackHitbox attackHitbox;

    [Header("瞬間移動中の当たり判定")]
    [SerializeField] private Collider2D[] damageColliders;

    private Animator animator;
    private SpriteRenderer spriteRenderer;
    private readonly RaycastHit2D[] movementHits = new RaycastHit2D[8];
    private float bodyHalfWidth;
    private Vector2 bodySizeWorld;
    private Vector2 bodyCenterOffsetWorld;

    private float nextAttackTime;
    private float waitEndTime;
    private float teleportWaitEndTime;
    private float blockedChaseTime;

    private bool isAttacking;
    private bool isWaiting;
    private bool isTeleporting;
    private bool isWaitingAfterTeleport;

    private bool battleStarted = false;

    public bool IsInvincible
    {
        get { return isTeleporting; }
    }

    private void Awake()
    {
        animator = GetComponent<Animator>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        bodyCollider = bodyCollider != null ? bodyCollider : GetComponent<CapsuleCollider2D>();
        attackHitbox = attackHitbox != null
            ? attackHitbox
            : GetComponentInChildren<EnemyAttackHitbox>(true);

        if (bodyCollider != null)
        {
            Bounds bodyBounds = bodyCollider.bounds;
            bodyHalfWidth = bodyBounds.extents.x;
            bodySizeWorld = bodyBounds.size;
            bodyCenterOffsetWorld = bodyBounds.center - transform.position;
        }

        // 瞬間移動中に切るのは本体の接触コライダーだけ。攻撃判定は別管理する。
        if (damageColliders == null || damageColliders.Length == 0)
        {
            damageColliders = bodyCollider != null
                ? new Collider2D[] { bodyCollider }
                : new Collider2D[0];
        }

    }

    private void Update()
    {
        if (animator == null || spriteRenderer == null)
            return;

        if (!battleStarted)
        {
            SetAnimation(false, false, false);
            return;
        }

        if (player == null)
        {
            SetAnimation(false, false, false);
            return;
        }

        if (Time.time < battleStartWaitEndTime)
        {
            SetAnimation(false, false, false);
            return;
        }

        // 瞬間移動中
        if (isTeleporting)
        {
            return;
        }

        // 瞬間移動後の待機
        if (isWaitingAfterTeleport)
        {
            SetAnimation(false, false, false);

            if (Time.time < teleportWaitEndTime)
                return;

            isWaitingAfterTeleport = false;

            if (Random.value < repeatTeleportChance)
            {
                StartTeleport();
                return;
            }
        }

        // 攻撃中
        if (isAttacking)
        {
            SetAnimation(false, true, false);

            AnimatorStateInfo state =
                animator.GetCurrentAnimatorStateInfo(0);

            if (state.IsName("Attack") &&
                state.normalizedTime >= 1f)
            {
                isAttacking = false;
                isWaiting = true;

                waitEndTime = Time.time +
                    Random.Range(
                        Mathf.Max(0f, postAttackWait - attackWaitRandom),
                        postAttackWait + attackWaitRandom
                    );

                SetAnimation(false, false, false);
            }

            return;
        }

        // 攻撃後の待機
        if (isWaiting)
        {
            SetAnimation(false, false, false);

            if (Time.time < waitEndTime)
                return;

            isWaiting = false;

            if (Random.value < repeatAttackChance)
            {
                StartAttack();
            }
            else
            {
                StartTeleport();
            }

            return;
        }

        float distanceX = Mathf.Abs(
            player.position.x - transform.position.x
        );

        // 攻撃範囲内
        if (distanceX <= attackRange)
        {
            blockedChaseTime = 0f;
            FacePlayer();

            if (Time.time >= nextAttackTime)
            {
                if (Random.value < attackAfterApproachChance)
                {
                    StartAttack();
                }
                else
                {
                    StartTeleport();
                }
            }
            else
            {
                SetAnimation(false, false, false);
            }

            return;
        }

        // プレイヤーを追跡
        float direction = Mathf.Sign(
            player.position.x - transform.position.x
        );

        bool moved = MoveTowardsPlayer(direction);

        if (!moved)
        {
            blockedChaseTime += Time.deltaTime;
            FacePlayer();
            SetAnimation(false, false, false);

            if (blockedChaseTime >= blockedChaseBeforeTeleport)
            {
                blockedChaseTime = 0f;
                StartTeleport();
            }
            return;
        }

        blockedChaseTime = 0f;

        FacePlayer();
        SetAnimation(true, false, false);
    }

    // ボス戦エリアの位置制限
    private Vector3 ClampBossPosition(Vector3 position)
    {
        if (bossArena != null)
        {
            float minX = bossArena.minX + bodyHalfWidth;
            float maxX = bossArena.maxX - bodyHalfWidth;
            if (minX > maxX)
            {
                float center = (bossArena.minX + bossArena.maxX) * 0.5f;
                minX = center;
                maxX = center;
            }
            position.x = Mathf.Clamp(
                position.x,
                minX,
                maxX
            );
        }

        return position;
    }

    private bool MoveTowardsPlayer(float direction)
    {
        float previousX = transform.position.x;
        float distance = moveSpeed * Time.deltaTime;
        if (bodyCollider != null && obstacleLayers.value != 0)
        {
            var filter = new ContactFilter2D();
            filter.SetLayerMask(obstacleLayers);
            filter.useTriggers = false;
            int hitCount = bodyCollider.Cast(
                Vector2.right * direction,
                filter,
                movementHits,
                distance + obstaclePadding
            );

            for (int i = 0; i < hitCount; i++)
            {
                Collider2D hit = movementHits[i].collider;
                if (hit == null || hit.transform == transform || hit.transform.IsChildOf(transform))
                    continue;

                distance = Mathf.Min(distance, Mathf.Max(0f, movementHits[i].distance - obstaclePadding));
            }
        }

        Vector3 next = transform.position;
        next.x += direction * distance;
        transform.position = ClampBossPosition(next);
        return Mathf.Abs(transform.position.x - previousX) > 0.0001f;
    }

    // ボス戦開始
    public void StartBossBattle(
        BossArena arena,
        Transform playerTransform)
    {
        if (arena == null)
        {
            return;
        }

        if (playerTransform == null)
        {
            return;
        }

        if (battleStarted)
            return;

        bossArena = arena;
        player = playerTransform;

        EnemyHPBar bossHPBar = GetComponentInChildren<EnemyHPBar>(true);
        if (bossHPBar != null)
            bossHPBar.ShowAtBottomOfScreen();

        battleStarted = true;

        nextAttackTime = Time.time;

        battleStartWaitEndTime =
            Time.time + initialBattleWait;

        SetAnimation(false, false, false);

    }

    // 攻撃開始
    private void StartAttack()
    {
        isAttacking = true;
        nextAttackTime = Time.time + attackInterval;

        FacePlayer();
        SetAnimation(false, true, false);
    }

    // 瞬間移動開始
    private void StartTeleport()
    {
        isWaiting = false;
        isWaitingAfterTeleport = false;

        isTeleporting = true;

        if (attackHitbox != null)
            attackHitbox.DisableHitbox();

        // 被弾用コライダーを無効化
        SetDamageColliders(false);


        SetAnimation(false, false, true);
    }

    // コライダーの有効・無効切り替え
    private void SetDamageColliders(bool enabled)
    {
        if (damageColliders == null)
            return;

        foreach (Collider2D col in damageColliders)
        {
            if (col != null)
            {
                col.enabled = enabled;
            }
        }
    }

    // プレイヤーの方向を向く
    private void FacePlayer()
    {
        if (player == null)
            return;

        if (player.position.x > transform.position.x)
        {
            spriteRenderer.flipX = true;
        }
        else if (player.position.x < transform.position.x)
        {
            spriteRenderer.flipX = false;
        }
    }

    // アニメーション設定
    private void SetAnimation(
        bool walking,
        bool attacking,
        bool teleporting)
    {
        animator.SetBool("IsWalking", walking);
        animator.SetBool("IsAttacking", attacking);
        animator.SetBool("IsTeleporting", teleporting);
    }

    // 瞬間移動アニメーションイベント
    public void TeleportToPlayerDistance()
    {
        if (player == null || !isTeleporting)
            return;

        float minDistance = Mathf.Max(0f, minTeleportDistance);
        float maxDistance = Mathf.Max(minDistance, teleportDistance + teleportDistanceRandom);
        float preferredDistance = Random.Range(
            Mathf.Max(minDistance, teleportDistance - teleportDistanceRandom),
            maxDistance
        );
        int firstSide = Random.value < 0.5f ? -1 : 1;

        // まず希望位置を試し、壁やエリア端に当たる場合は距離を調整して反対側も試す。
        for (int sideAttempt = 0; sideAttempt < 2; sideAttempt++)
        {
            float side = sideAttempt == 0 ? firstSide : -firstSide;
            for (int step = 0; step < 6; step++)
            {
                float distance = Mathf.Lerp(preferredDistance, minDistance, step / 5f);
                Vector3 candidate = transform.position;
                candidate.x = player.position.x + side * distance;
                candidate = ClampBossPosition(candidate);

                if (Mathf.Abs(candidate.x - player.position.x) + 0.001f < minDistance)
                    continue;
                if (!CanOccupyAt(candidate))
                    continue;

                transform.position = candidate;
                FacePlayer();
                return;
            }
        }

        // 安全な場所が見つからなければ現在地に留まり、壁の中へは移動しない。
        FacePlayer();
    }

    private bool CanOccupyAt(Vector3 rootPosition)
    {
        if (bodyCollider == null || obstacleLayers.value == 0)
            return true;

        Vector2 size = bodySizeWorld;
        size.x = Mathf.Max(0.01f, size.x - obstaclePadding * 2f);
        size.y = Mathf.Max(0.01f, size.y - obstaclePadding * 2f);
        Vector2 center = (Vector2)rootPosition + bodyCenterOffsetWorld;

        Collider2D[] overlaps = Physics2D.OverlapCapsuleAll(
            center,
            size,
            CapsuleDirection2D.Vertical,
            0f,
            obstacleLayers
        );

        foreach (Collider2D overlap in overlaps)
        {
            if (overlap == null || overlap.isTrigger)
                continue;
            if (overlap.transform == transform || overlap.transform.IsChildOf(transform))
                continue;
            return false;
        }

        return true;
    }

    // 瞬間移動アニメーション終了
    public void EndTeleportAnimation()
    {
        if (!isTeleporting)
            return;

        isTeleporting = false;

        // 被弾用コライダーを再び有効化
        SetDamageColliders(true);


        isWaitingAfterTeleport = true;

        teleportWaitEndTime = Time.time +
            Random.Range(
                Mathf.Max(0f, postTeleportWait - teleportWaitRandom),
                postTeleportWait + teleportWaitRandom
            );

        SetAnimation(false, false, false);
    }
}
