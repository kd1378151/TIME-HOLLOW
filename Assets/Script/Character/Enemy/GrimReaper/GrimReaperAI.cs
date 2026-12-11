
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

    [Header("参照設定")]
    [SerializeField] private Transform player;

    [Header("瞬間移動中の当たり判定")]
    [SerializeField] private Collider2D[] damageColliders;

    private Animator animator;
    private SpriteRenderer spriteRenderer;

    private float nextAttackTime;
    private float waitEndTime;
    private float teleportWaitEndTime;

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

        // 被弾用コライダーを自動取得
        if (damageColliders == null || damageColliders.Length == 0)
        {
            damageColliders = GetComponentsInChildren<Collider2D>(true);
        }

        if (animator == null)
        {
            Debug.LogError("GrimReaperAI：Animatorが見つかりません");
        }

        if (spriteRenderer == null)
        {
            Debug.LogError("GrimReaperAI：SpriteRendererが見つかりません");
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

        Vector3 newPosition = transform.position;

        newPosition.x += direction * moveSpeed * Time.deltaTime;

        newPosition = ClampBossPosition(newPosition);

        transform.position = newPosition;

        FacePlayer();
        SetAnimation(true, false, false);
    }

    // ボス戦エリアの位置制限
    private Vector3 ClampBossPosition(Vector3 position)
    {
        if (bossArena != null)
        {
            position.x = Mathf.Clamp(
                position.x,
                bossArena.minX,
                bossArena.maxX
            );
        }

        return position;
    }

    // ボス戦開始
    public void StartBossBattle(
        BossArena arena,
        Transform playerTransform)
    {
        if (arena == null)
        {
            Debug.LogError("GrimReaperAI：BossArenaが渡されていません");
            return;
        }

        if (playerTransform == null)
        {
            Debug.LogError("GrimReaperAI：プレイヤーが渡されていません");
            return;
        }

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

        Debug.Log(
            "死神：ボス戦開始。" + initialBattleWait + "秒待機します"
        );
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

        // 被弾用コライダーを無効化
        SetDamageColliders(false);

        Debug.Log("死神：瞬間移動開始・コライダー無効");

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
        if (player == null)
            return;

        float side = Random.value < 0.5f ? -1f : 1f;

        float distance = Random.Range(
            Mathf.Max(
                minTeleportDistance,
                teleportDistance - teleportDistanceRandom
            ),
            Mathf.Max(
                minTeleportDistance,
                teleportDistance + teleportDistanceRandom
            )
        );

        float targetX =
            player.position.x + side * distance;

        Vector3 newPosition = new Vector3(
            targetX,
            transform.position.y,
            transform.position.z
        );

        newPosition = ClampBossPosition(newPosition);

        transform.position = newPosition;

        FacePlayer();
    }

    // 瞬間移動アニメーション終了
    public void EndTeleportAnimation()
    {
        isTeleporting = false;

        // 被弾用コライダーを再び有効化
        SetDamageColliders(true);

        Debug.Log("死神：瞬間移動終了・コライダー有効");

        isWaitingAfterTeleport = true;

        teleportWaitEndTime = Time.time +
            Random.Range(
                Mathf.Max(0f, postTeleportWait - teleportWaitRandom),
                postTeleportWait + teleportWaitRandom
            );

        SetAnimation(false, false, false);
    }
}
