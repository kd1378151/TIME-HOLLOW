<<<<<<< HEAD

=======
using TimeHollow.Audio;
>>>>>>> origin/backup-20261015
using UnityEngine;
using System.Collections;

public class PlayerMovement : MonoBehaviour
{
    // =========================
    // 移動設定
    // =========================

    [Header("移動設定")]
    public float moveSpeed = 5f;
    public float jumpForce = 10f;

    [Header("加速・減速設定")]
    public float groundAcceleration = 20f;
    public float groundDeceleration = 25f;

    [Header("空中加速・減速設定")]
    public float airAcceleration = 10f;
    public float airDeceleration = 5f;

    // =========================
    // 地面判定設定
    // =========================

    [Header("地面判定設定")]
    public Transform groundCheck;
    public float groundCheckRadius = 0.15f;
    public LayerMask groundLayer;

    // =========================
    // ボス戦移動制限
    // =========================

    [Header("ボス戦移動制限")]
    [SerializeField] private BossArena bossArena;

    [SerializeField] private Collider2D playerCollider;

    private bool isBossBattle = false;

    // =========================
    // コンポーネント
    // =========================

    private Rigidbody2D rb;
    private Animator animator;
    private SpriteRenderer spriteRenderer;

    // =========================
    // プレイヤーの状態
    // =========================

    private float moveInput;
    private bool jumpRequested;
    private bool isGrounded;

    public bool IsGrounded => isGrounded;

    private bool isDashing = false;

    // =========================
    // Layer保存
    // =========================

    private Transform[] layerObjects;
    private int[] originalLayers;

    // =========================
    // 回避設定
    // =========================

    [Header("回避設定")]
    public LayerMask dodgeObstacleLayer;

    [Header("回避クールタイム")]
    [SerializeField] private float dodgeCooldown = 0.5f;

    private float nextDodgeTime = 0f;

    public bool CanStartDodge =>
        !isDashing && Time.time >= nextDodgeTime;

    public float DodgeCooldownRemaining =>
        Mathf.Max(0f, nextDodgeTime - Time.time);

    private PlayerStatus playerStatus;

    // =========================
    // 初期設定
    // =========================

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();

        animator = GetComponentInChildren<Animator>();

        spriteRenderer = GetComponentInChildren<SpriteRenderer>();

        playerStatus = GetComponent<PlayerStatus>();

        if (playerCollider == null)
        {
            playerCollider = GetComponent<Collider2D>();
        }

        if (rb == null)
        {
            Debug.LogError(
                "PlayerMovement：Rigidbody2Dが見つかりません"
            );
        }
    }

    // =========================
    // ボス戦開始
    // =========================

    public void StartBossBattle(BossArena arena)
    {
        if (arena == null)
        {
            Debug.LogError(
                "PlayerMovement：BossArenaが設定されていません"
            );

            return;
        }

        bossArena = arena;
        isBossBattle = true;

        ClampPlayerToArena();

        Debug.Log("プレイヤーのボス戦移動制限を開始しました");
    }

    // =========================
    // ボス戦終了
    // =========================

    public void EndBossBattle()
    {
        isBossBattle = false;

        Debug.Log("プレイヤーのボス戦移動制限を解除しました");
    }

    // =========================
    // エリア内にプレイヤーを制限
    // =========================

    private void ClampPlayerToArena()
    {
        if (!isBossBattle || bossArena == null || rb == null)
            return;

        float colliderHalfWidth = 0f;

        if (playerCollider != null)
        {
            colliderHalfWidth = playerCollider.bounds.extents.x;
        }

        float minX = bossArena.minX + colliderHalfWidth;
        float maxX = bossArena.maxX - colliderHalfWidth;

        if (minX > maxX)
        {
            float centerX = (bossArena.minX + bossArena.maxX) * 0.5f;
            minX = centerX;
            maxX = centerX;
        }

        Vector2 position = rb.position;
        Vector2 velocity = rb.linearVelocity;

        if (position.x < minX)
        {
            position.x = minX;

            if (velocity.x < 0f)
                velocity.x = 0f;
        }
        else if (position.x > maxX)
        {
            position.x = maxX;

            if (velocity.x > 0f)
                velocity.x = 0f;
        }

        rb.position = position;
        rb.linearVelocity = velocity;
    }

    // =========================
    // 回避移動先のX座標を制限
    // =========================

    private float ClampDodgeX(float targetX)
    {
        if (!isBossBattle || bossArena == null)
            return targetX;

        float colliderHalfWidth = 0f;

        if (playerCollider != null)
        {
            colliderHalfWidth = playerCollider.bounds.extents.x;
        }

        float minX = bossArena.minX + colliderHalfWidth;
        float maxX = bossArena.maxX - colliderHalfWidth;

        if (minX > maxX)
        {
            float centerX = (bossArena.minX + bossArena.maxX) * 0.5f;
            minX = centerX;
            maxX = centerX;
        }

        return Mathf.Clamp(targetX, minX, maxX);
    }

    // =========================
    // キーボード入力
    // =========================

    void Update()
    {
        if (playerStatus != null &&
            !playerStatus.CanControl)
        {
            return;
        }

        // 回避中
        if (isDashing)
        {
            jumpRequested = false;

            if (animator != null)
            {
                animator.SetFloat("Speed", 1f);

                animator.SetFloat(
                    "VerticalSpeed",
                    rb.linearVelocity.y
                );

<<<<<<< HEAD
                animator.SetBool(
                    "IsGrounded",
                    isGrounded
                );
=======
                if (spriteRenderer != null)
                {
                    spriteRenderer.flipX = dashDirection < 0f;
                }
            }

            // ジャンプ
            if (Input.GetKeyDown(KeyCode.Space))
            {
                jumpRequested = true;
<<<<<<< HEAD
=======
                GameAudio.Instance.TryPlaySoundEffect("Player/PlayerJump");
>>>>>>> origin/backup-20261015
>>>>>>> origin/save-main-project
            }

            return;
        }

        // 攻撃中は操作できない
        if (IsAttacking())
        {
            moveInput = 0f;
            jumpRequested = false;
            return;
        }

        moveInput = 0f;

        if (Input.GetKey(KeyCode.A))
        {
            moveInput = -1f;
        }
        else if (Input.GetKey(KeyCode.D))
        {
            moveInput = 1f;
        }

        // 向き変更
        if (spriteRenderer != null && isGrounded)
        {
            if (moveInput < 0f)
            {
                spriteRenderer.flipX = true;
            }
            else if (moveInput > 0f)
            {
                spriteRenderer.flipX = false;
            }
        }

        // ジャンプ入力
        if (Input.GetKeyDown(KeyCode.Space))
        {
            jumpRequested = true;
            
        }
    }

    // =========================
    // 移動・地面判定
    // =========================

    void FixedUpdate()
    {
        if (rb == null)
            return;

        // 地面判定
        if (groundCheck != null)
        {
            isGrounded = Physics2D.OverlapCircle(
                groundCheck.position,
                groundCheckRadius,
                groundLayer
            ) != null;
        }
        else
        {
            isGrounded = false;
        }

        // 回避中
        if (isDashing)
        {
            jumpRequested = false;

<<<<<<< HEAD
            // ジャンプ
            if (jumpRequested)
            {
                if (isGrounded)
                {
                    rb.linearVelocity = new Vector2(
                        rb.linearVelocity.x,
                        jumpForce
                    );
                    GameAudio.Instance.TryPlaySoundEffect("Player/PlayerJump");
                    isGrounded = false;
                }

                jumpRequested = false;
            }

            // アニメーション設定
=======
            // 横方向の速度は回避処理に任せる
            // Y方向は重力による物理演算を維持
            ClampPlayerToArena();

>>>>>>> origin/save-main-project
            if (animator != null)
            {
                animator.SetFloat("Speed", 1f);

                animator.SetFloat(
                    "VerticalSpeed",
                    rb.linearVelocity.y
                );

                animator.SetBool(
                    "IsGrounded",
                    isGrounded
                );
            }

            return;
        }

        bool isAttacking = IsAttacking();

        if (isAttacking)
        {
            rb.linearVelocity = new Vector2(
                0f,
                rb.linearVelocity.y
            );

            jumpRequested = false;

            ClampPlayerToArena();

            return;
        }

        // =========================
        // 加速・減速付き左右移動
        // =========================

        float targetSpeed = moveInput * moveSpeed;

        float acceleration;

        if (isGrounded)
        {
            acceleration = moveInput == 0f
                ? groundDeceleration
                : groundAcceleration;
        }
        else
        {
            acceleration = moveInput == 0f
                ? airDeceleration
                : airAcceleration;
        }

        // ボス戦エリア端の制限
        if (isBossBattle && bossArena != null)
        {
            float colliderHalfWidth = 0f;

            if (playerCollider != null)
            {
                colliderHalfWidth = playerCollider.bounds.extents.x;
            }

            float minX = bossArena.minX + colliderHalfWidth;
            float maxX = bossArena.maxX - colliderHalfWidth;

            if (minX > maxX)
            {
                float centerX = (bossArena.minX + bossArena.maxX) * 0.5f;
                minX = centerX;
                maxX = centerX;
            }

            if (rb.position.x <= minX && moveInput < 0f)
            {
                targetSpeed = 0f;
            }
            else if (rb.position.x >= maxX && moveInput > 0f)
            {
                targetSpeed = 0f;
            }
        }

        float newSpeed = Mathf.MoveTowards(
            rb.linearVelocity.x,
            targetSpeed,
            acceleration * Time.fixedDeltaTime
        );

        rb.linearVelocity = new Vector2(
            newSpeed,
            rb.linearVelocity.y
        );

        // ジャンプ
        if (jumpRequested)
        {
            if (isGrounded)
            {
                rb.linearVelocity = new Vector2(
                    rb.linearVelocity.x,
                    jumpForce
                );
<<<<<<< HEAD
                GameAudio.Instance.TryPlaySoundEffect("Player/PlayerJump");
                // ジャンプ直後は空中扱い
=======

>>>>>>> origin/save-main-project
                isGrounded = false;
            }

            jumpRequested = false;
        }

        ClampPlayerToArena();

        // アニメーション
        if (animator != null)
        {
            animator.SetFloat(
                "Speed",
                Mathf.Abs(moveInput)
            );

            animator.SetFloat(
                "VerticalSpeed",
                rb.linearVelocity.y
            );

            animator.SetBool(
                "IsGrounded",
                isGrounded
            );
        }
    }

    // =========================
    // Sceneビュー判定表示
    // =========================

    void OnDrawGizmosSelected()
    {
        if (groundCheck != null)
        {
            Gizmos.color = Color.yellow;

            Gizmos.DrawWireSphere(
                groundCheck.position,
                groundCheckRadius
            );
        }
    }

    // =========================
    // 攻撃中か確認
    // =========================

    private bool IsAttacking()
    {
        if (animator == null)
            return false;

        AnimatorStateInfo current =
            animator.GetCurrentAnimatorStateInfo(0);

        if (current.IsName("Attack") ||
            current.IsName("Attack2"))
        {
            return true;
        }

        if (animator.IsInTransition(0))
        {
            AnimatorStateInfo next =
                animator.GetNextAnimatorStateInfo(0);

            if (next.IsName("Attack") ||
                next.IsName("Attack2"))
            {
                return true;
            }
        }

        return false;
    }

    // =========================
    // 時間をかけて回避移動
    // =========================

    public IEnumerator StartDodge(
        float distance,
        float duration)
    {
        if (!CanStartDodge)
            yield break;

        int dodgeLayer =
            LayerMask.NameToLayer("PlayerDodge");

        if (dodgeLayer == -1)
        {
            Debug.LogError(
                "PlayerDodgeレイヤーがありません！"
            );

            yield break;
        }

        if (rb == null)
        {
            Debug.LogError(
                "回避失敗：Rigidbody2Dがありません"
            );

            yield break;
        }

        distance = Mathf.Max(0f, distance);
        duration = Mathf.Max(0.01f, duration);

        isDashing = true;

        // 元のLayerを保存
        layerObjects =
            GetComponentsInChildren<Transform>(true);

        originalLayers =
            new int[layerObjects.Length];

        for (int i = 0; i < layerObjects.Length; i++)
        {
            originalLayers[i] =
                layerObjects[i].gameObject.layer;

            layerObjects[i].gameObject.layer =
                dodgeLayer;
        }

        // 回避方向
        float direction = 1f;

        if (spriteRenderer != null)
        {
            direction =
                spriteRenderer.flipX ? -1f : 1f;
        }

        // 横方向だけリセット
        // 縦方向の速度は維持する
        rb.linearVelocity = new Vector2(
            0f,
            rb.linearVelocity.y
        );

        jumpRequested = false;

        // 壁判定
        ContactFilter2D filter =
            new ContactFilter2D();

        filter.SetLayerMask(dodgeObstacleLayer);
        filter.useTriggers = false;

        RaycastHit2D[] hits =
            new RaycastHit2D[10];

        int hitCount = rb.Cast(
            new Vector2(direction, 0f),
            filter,
            hits,
            distance
        );

        float actualDistance = distance;

        for (int i = 0; i < hitCount; i++)
        {
            if (hits[i].collider != null)
            {
                actualDistance = Mathf.Min(
                    actualDistance,
                    Mathf.Max(
                        0f,
                        hits[i].distance - 0.02f
                    )
                );
            }
        }

        Debug.Log(
            "【回避移動開始】" +
            "設定距離=" + distance +
            " 移動時間=" + duration +
            " 実際の移動距離=" + actualDistance
        );

        // 回避速度
        float dodgeSpeed = actualDistance / duration;

        // 横方向に速度を設定
        // Y方向は重力に任せる
        rb.linearVelocity = new Vector2(
            direction * dodgeSpeed,
            rb.linearVelocity.y
        );

        if (animator != null)
        {
            animator.SetFloat("Speed", 1f);
        }

        // 回避時間
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.fixedDeltaTime;

            yield return new WaitForFixedUpdate();
        }

        // 回避終了時に横方向の速度を停止
        rb.linearVelocity = new Vector2(
            0f,
            rb.linearVelocity.y
        );
    }

    // =========================
    // 瞬間回避終了
    // =========================

    public void EndDash()
    {
        if (!isDashing)
            return;

        isDashing = false;

        // クールタイム開始
        nextDodgeTime = Time.time + dodgeCooldown;

        Debug.Log(
            "回避クールタイム開始：" +
            dodgeCooldown + "秒"
        );

        // 元のLayerに戻す
        if (layerObjects != null &&
            originalLayers != null)
        {
            for (int i = 0; i < layerObjects.Length; i++)
            {
                if (layerObjects[i] != null)
                {
                    layerObjects[i].gameObject.layer =
                        originalLayers[i];
                }
            }
        }

        layerObjects = null;
        originalLayers = null;

        if (rb != null)
        {
            rb.linearVelocity = new Vector2(
                0f,
                rb.linearVelocity.y
            );
        }

        moveInput = 0f;
        jumpRequested = false;

        if (animator != null)
        {
            animator.SetFloat("Speed", 0f);
        }

        ClampPlayerToArena();
    }
}
