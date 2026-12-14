using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    [Header("追従する対象")]
    public Transform target;

    [Header("追従開始設定")]
    public float followStartX = 5f;

    [Header("追従設定")]
    [Min(0.1f)] public float smoothSpeed = 4f;
    [Min(0f)] public float lookAheadX = 0.5f;
    [Min(0.01f)] public float verticalSmoothTime = 0.05f;
    [Min(0f)] public float followDeadZone = 0.18f;

    [Header("反転後に進行方向を広く見せる")]
    [Min(0f)] public float reversalDistanceBeforeLookAhead = 3f;

    [Header("プレイヤーの画面内の位置")]
    [Range(0f, 1f)] public float playerScreenX = 0.38f;
    [Range(0f, 1f)] public float playerScreenY = 0.28f;

    [Header("通常時のカメラ移動範囲")]
    public float minX = 0f;
    public float maxX = 30f;
    public float minY = 0f;
    public float maxY = 10f;

    private BossArena bossArena;
    private bool isBossBattle;
    private PlayerMovement playerMovement;
    private Rigidbody2D targetRigidbody;
    private Camera cam;
    private bool followStarted;
    private float lookAheadOffset;
    private float lookAheadVelocity;
    private float horizontalSmoothingVelocity;
    private float verticalSmoothingVelocity;
    private float lastTargetX;
    private float distanceSinceDirectionReversal;
    private int lastMovementDirection;
    private int reversalDirection;
    private int framingDirection = 1;

    private void Start()
    {
        cam = GetComponent<Camera>();

        if (target != null)
        {
            playerMovement = target.GetComponent<PlayerMovement>();
            if (playerMovement == null)
                playerMovement = target.GetComponentInChildren<PlayerMovement>();

            targetRigidbody = target.GetComponent<Rigidbody2D>();
            if (targetRigidbody == null)
                targetRigidbody = target.GetComponentInChildren<Rigidbody2D>();
        }

        followStarted = target != null && target.position.x >= followStartX;
        if (target != null)
            lastTargetX = target.position.x;

        if (target == null)
            Debug.LogError("CameraFollow: 追従対象が設定されていません。");
        if (playerMovement == null)
            Debug.LogError("CameraFollow: PlayerMovementが見つかりません。");
        if (cam == null)
            Debug.LogError("CameraFollow: Cameraコンポーネントがありません。");
    }

    public void StartBossBattle(BossArena arena)
    {
        if (arena == null)
        {
            Debug.LogError("CameraFollow: BossArenaが設定されていません。");
            return;
        }

        bossArena = arena;
        isBossBattle = true;
        followStarted = true;
    }

    private void LateUpdate()
    {
        if (target == null || cam == null)
            return;

        if (!followStarted)
        {
            if (target.position.x < followStartX)
                return;

            followStarted = true;
        }

        float horizontalVelocity = targetRigidbody != null
            ? targetRigidbody.linearVelocity.x
            : 0f;

        float directionSource = playerMovement != null
            ? playerMovement.HorizontalInput
            : horizontalVelocity;
        int movementDirection = Mathf.Abs(directionSource) > 0.15f
            ? (int)Mathf.Sign(directionSource)
            : 0;

        UpdateReversalLookAhead(movementDirection);

        float desiredLookAhead = movementDirection * lookAheadX;

        lookAheadOffset = Mathf.SmoothDamp(
            lookAheadOffset,
            desiredLookAhead,
            ref lookAheadVelocity,
            0.22f
        );

        float directionalPlayerScreenX = framingDirection < 0
            ? 1f - playerScreenX
            : playerScreenX;
        float horizontalFramingOffset = (0.5f - directionalPlayerScreenX)
            * cam.orthographicSize * 2f * cam.aspect;
        float targetX = target.position.x
            + horizontalFramingOffset
            + lookAheadOffset;

        float framingOffsetY = (0.5f - playerScreenY) * cam.orthographicSize * 2f;
        float targetY = target.position.y + framingOffsetY;

        Vector3 targetPosition = new Vector3(targetX, targetY, transform.position.z);
        targetPosition = ClampCameraPosition(targetPosition);
        targetPosition.x = ApplyDeadZone(targetPosition.x, transform.position.x);
        targetPosition.y = ApplyDeadZone(targetPosition.y, transform.position.y);

        float smoothTime = 1f / Mathf.Max(0.1f, smoothSpeed);
        Vector3 newPosition = new Vector3(
            Mathf.SmoothDamp(
                transform.position.x,
                targetPosition.x,
                ref horizontalSmoothingVelocity,
                smoothTime,
                Mathf.Infinity,
                Time.deltaTime
            ),
            Mathf.SmoothDamp(
                transform.position.y,
                targetPosition.y,
                ref verticalSmoothingVelocity,
                verticalSmoothTime,
                Mathf.Infinity,
                Time.deltaTime
            ),
            transform.position.z
        );

        transform.position = ClampCameraPosition(newPosition);
    }

    private float ApplyDeadZone(float desired, float current)
    {
        float difference = desired - current;
        float distance = Mathf.Abs(difference);
        if (distance <= followDeadZone)
            return current;

        return current + Mathf.Sign(difference) * (distance - followDeadZone);
    }

    private void UpdateReversalLookAhead(int movementDirection)
    {
        if (movementDirection == 0)
        {
            lastTargetX = target.position.x;
            return;
        }

        // 最初に動き始めた方向は基準として記録し、反転扱いにはしない。
        if (lastMovementDirection == 0)
        {
            lastMovementDirection = movementDirection;
            lastTargetX = target.position.x;
            return;
        }

        if (movementDirection != lastMovementDirection)
        {
            lastMovementDirection = movementDirection;
            reversalDirection = movementDirection;
            distanceSinceDirectionReversal = 0f;
        }

        float traveledX = target.position.x - lastTargetX;
        if (Mathf.Sign(traveledX) == movementDirection)
        {
            distanceSinceDirectionReversal += Mathf.Abs(traveledX);
            if (reversalDirection == movementDirection
                && distanceSinceDirectionReversal >= reversalDistanceBeforeLookAhead)
            {
                framingDirection = reversalDirection;
            }
        }

        lastTargetX = target.position.x;
    }

    private Vector3 ClampCameraPosition(Vector3 position)
    {
        if (isBossBattle && bossArena != null)
        {
            float halfHeight = cam.orthographicSize;
            float halfWidth = halfHeight * cam.aspect;
            return bossArena.ClampCameraPosition(position, halfWidth, halfHeight);
        }

        position.x = Mathf.Clamp(position.x, minX, maxX);
        position.y = Mathf.Clamp(position.y, minY, maxY);
        return position;
    }
}
