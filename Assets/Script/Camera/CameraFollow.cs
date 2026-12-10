
using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    [Header("追従する対象")]
    public Transform target;

    [Header("追従開始設定")]
    public float followStartX = 5f;

    [Header("追従設定")]
    public float smoothSpeed = 5f;
    public float lookAheadX = 2f;
    public float heightOffset = 5f;

    [Header("振り向き後のカメラ切り替え")]
    public float lookAheadSwitchDistance = 2f;

    private float cameraDirection = 1f;
    private float pendingDirection = 1f;
    private float turnStartX;
    private bool pendingTurn = false;

    [Header("ジャンプ中のカメラ設定")]
    public bool keepYWhileJumping = true;
    public float verticalLimit = 6f;

    [Header("着地後のプレイヤー画面位置")]
    [Range(0f, 1f)]
    public float playerScreenY = 0.22f;

    [Header("通常時のカメラ移動範囲")]
    public float minX = 0f;
    public float maxX = 30f;
    public float minY = 0f;
    public float maxY = 10f;

    [Header("ボス戦カメラ")]
    private BossArena bossArena;
    private bool isBossBattle = false;

    private SpriteRenderer targetSprite;
    private PlayerMovement playerMovement;
    private Camera cam;

    private bool followStarted = false;
    private bool wasGrounded = true;

    private float fixedCameraY;

    private void Start()
    {
        cam = GetComponent<Camera>();

        if (target != null)
        {
            targetSprite =
                target.GetComponentInChildren<SpriteRenderer>();

            playerMovement =
                target.GetComponent<PlayerMovement>();

            if (playerMovement == null)
            {
                playerMovement =
                    target.GetComponentInChildren<PlayerMovement>();
            }

            // 初期のプレイヤーの向きを取得
            if (targetSprite != null && targetSprite.flipX)
            {
                cameraDirection = -1f;
            }
            else
            {
                cameraDirection = 1f;
            }
        }

        fixedCameraY = transform.position.y;

        if (playerMovement != null)
        {
            wasGrounded = playerMovement.IsGrounded;
        }
        else
        {
            Debug.LogError(
                "CameraFollow：PlayerMovementが見つかりません"
            );
        }

        if (cam == null)
        {
            Debug.LogError(
                "CameraFollow：Cameraコンポーネントがありません"
            );
        }
    }

    // ボス戦開始
    public void StartBossBattle(BossArena arena)
    {
        if (arena == null)
        {
            Debug.LogError(
                "CameraFollow：BossArenaが設定されていません"
            );
            return;
        }

        bossArena = arena;
        isBossBattle = true;

        followStarted = true;

        fixedCameraY = transform.position.y;

        Debug.Log("ボス戦カメラ開始");
    }

    private void LateUpdate()
    {
        if (target == null) return;
        if (playerMovement == null) return;
        if (cam == null) return;

        // 通常時の追従開始
        if (!followStarted)
        {
            if (target.position.x < followStartX)
                return;

            followStarted = true;
            fixedCameraY = transform.position.y;
        }

        // プレイヤーの現在の向きを取得
        float facingDirection = 1f;

        if (targetSprite != null && targetSprite.flipX)
        {
            facingDirection = -1f;
        }

        // 振り向いたときの処理
        if (facingDirection != cameraDirection)
        {
            // 新しく振り向いたとき
            if (!pendingTurn ||
                pendingDirection != facingDirection)
            {
                pendingDirection = facingDirection;
                turnStartX = target.position.x;
                pendingTurn = true;
            }

            // 振り向いた方向へ進んだ距離
            float movedDistance =
                (target.position.x - turnStartX) *
                pendingDirection;

            // 一定距離進んだらカメラの向きを変更
            if (movedDistance >= lookAheadSwitchDistance)
            {
                cameraDirection = pendingDirection;
                pendingTurn = false;
            }
        }
        else
        {
            // 元の向きに戻った場合は待機を解除
            pendingTurn = false;
        }

        // カメラの先読み方向
        float direction = cameraDirection;

        float targetX =
            target.position.x + direction * lookAheadX;

        bool isGrounded = playerMovement.IsGrounded;

        // ジャンプ・落下開始時
        if (wasGrounded && !isGrounded)
        {
            fixedCameraY = transform.position.y;
        }

        float targetY;

        if (!isGrounded && keepYWhileJumping)
        {
            targetY = fixedCameraY;

            float distance =
                target.position.y - transform.position.y;

            if (distance > verticalLimit)
            {
                targetY =
                    target.position.y - verticalLimit;
            }
            else if (distance < -verticalLimit)
            {
                targetY =
                    target.position.y + verticalLimit;
            }
        }
        else
        {
            float cameraOffset =
                (0.5f - playerScreenY) *
                cam.orthographicSize * 2f;

            targetY = target.position.y + cameraOffset;
        }

        Vector3 targetPosition = new Vector3(
            targetX,
            targetY,
            transform.position.z
        );

        // カメラの移動範囲
        if (isBossBattle && bossArena != null)
        {
            float halfHeight = cam.orthographicSize;
            float halfWidth = halfHeight * cam.aspect;

            targetPosition = bossArena.ClampCameraPosition(
                targetPosition,
                halfWidth,
                halfHeight
            );
        }
        else
        {
            targetPosition.x =
                Mathf.Clamp(targetPosition.x, minX, maxX);

            targetPosition.y =
                Mathf.Clamp(targetPosition.y, minY, maxY);
        }

        // 滑らかに追従
        Vector3 newPosition = Vector3.Lerp(
            transform.position,
            targetPosition,
            smoothSpeed * Time.deltaTime
        );

        // 補間後の位置も範囲内に制限
        if (isBossBattle && bossArena != null)
        {
            float halfHeight = cam.orthographicSize;
            float halfWidth = halfHeight * cam.aspect;

            newPosition = bossArena.ClampCameraPosition(
                newPosition,
                halfWidth,
                halfHeight
            );
        }

        transform.position = newPosition;

        wasGrounded = isGrounded;
    }
}
