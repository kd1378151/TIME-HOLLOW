
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class EnemyReturnController : MonoBehaviour
{
    [Header("帰還範囲（長方形）")]
    [SerializeField] private float returnWidth = 16f;
    [SerializeField] private float returnHeight = 8f;

    [Header("帰還中心座標（初期位置からの相対座標）")]
    [SerializeField] private Vector2 returnCenterOffset = Vector2.zero;

    [Header("帰還設定")]
    [SerializeField] private float returnSpeed = 3f;
    [SerializeField] private float arrivalDistance = 0.01f;

    [Header("移動設定")]
    [SerializeField] private bool moveOnY = false;

    private Rigidbody2D rb;
    private SpriteRenderer spriteRenderer;

    // 感知範囲の中心
    private Vector2 returnCenter;

    // コウモリ専用の帰還先
    private Vector2 customReturnTarget;

    private bool useCustomReturnTarget;

    public bool IsReturning { get; private set; }

    private bool returnCompleted;
    private bool waitingForPlayer;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();

        spriteRenderer = GetComponent<SpriteRenderer>();

        if (spriteRenderer == null)
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();

        returnCenter = rb.position + returnCenterOffset;
    }

    // =====================================
    // プレイヤーが帰還範囲内にいるか確認
    // =====================================

    public bool IsPlayerWithinReturnRange(Transform player)
    {
        if (player == null)
            return false;

        Vector2 playerPosition = player.position;

        float halfWidth = returnWidth / 2f;
        float halfHeight = returnHeight / 2f;

        return
            Mathf.Abs(playerPosition.x - returnCenter.x) <= halfWidth &&
            Mathf.Abs(playerPosition.y - returnCenter.y) <= halfHeight;
    }

    // =====================================
    // プレイヤーを感知してよいか確認
    // =====================================

    public bool CanDetectPlayer(Transform player)
    {
        if (player == null || IsReturning)
            return false;

        bool inside = IsPlayerWithinReturnRange(player);

        if (waitingForPlayer)
        {
            if (!inside)
                return false;

            waitingForPlayer = false;
        }

        return inside;
    }

    // =====================================
    // 通常の敵用帰還処理
    // =====================================

    public bool CheckReturn(Transform player)
    {
        if (IsReturning)
            return true;

        if (player == null)
            return false;

        bool inside = IsPlayerWithinReturnRange(player);

        if (waitingForPlayer)
        {
            if (!inside)
                return false;

            waitingForPlayer = false;
        }

        if (!inside)
        {
            useCustomReturnTarget = false;

            IsReturning = true;
            waitingForPlayer = true;

            rb.linearVelocity = Vector2.zero;

            Debug.Log(name + " が帰還を開始しました");

            return true;
        }

        return false;
    }

    // =====================================
    // コウモリ専用帰還処理
    // =====================================

    public bool CheckBatReturn(
        Transform player,
        Vector2 sleepingPosition)
    {
        if (IsReturning)
            return true;

        if (player == null)
            return false;

        bool inside = IsPlayerWithinReturnRange(player);

        if (waitingForPlayer)
        {
            if (!inside)
                return false;

            waitingForPlayer = false;
        }

        if (!inside)
        {
            // 眠っていた位置を帰還先にする
            customReturnTarget = sleepingPosition;

            useCustomReturnTarget = true;

            IsReturning = true;
            waitingForPlayer = true;

            rb.linearVelocity = Vector2.zero;

            Debug.Log(
                name + " が眠っていた位置への帰還を開始！ 目標：" +
                customReturnTarget
            );

            return true;
        }

        return false;
    }

    // =====================================
    // 帰還移動
    // =====================================

    void FixedUpdate()
    {
        if (!IsReturning || rb == null)
            return;

        Vector2 currentPosition = rb.position;

        Vector2 targetPosition;

        if (useCustomReturnTarget)
        {
            // コウモリは必ずX・Y両方を戻す
            targetPosition = customReturnTarget;
        }
        else if (moveOnY)
        {
            targetPosition = returnCenter;
        }
        else
        {
            targetPosition = new Vector2(
                returnCenter.x,
                currentPosition.y
            );
        }

        Vector2 difference = targetPosition - currentPosition;

        bool arrivedX =
            Mathf.Abs(difference.x) <= arrivalDistance;

        bool arrivedY =
            Mathf.Abs(difference.y) <= arrivalDistance;

        bool arrived = useCustomReturnTarget || moveOnY
            ? arrivedX && arrivedY
            : arrivedX;

        if (arrived)
        {
            FinishReturn();
            return;
        }

        FaceDirection(difference.x);

        Vector2 nextPosition = Vector2.MoveTowards(
            currentPosition,
            targetPosition,
            returnSpeed * Time.fixedDeltaTime
        );

        rb.position = nextPosition;
        rb.linearVelocity = Vector2.zero;

        // 移動後の到着確認
        Vector2 remaining = targetPosition - rb.position;

        bool finishedX =
            Mathf.Abs(remaining.x) <= arrivalDistance;

        bool finishedY =
            Mathf.Abs(remaining.y) <= arrivalDistance;

        if (useCustomReturnTarget || moveOnY)
        {
            if (finishedX && finishedY)
                FinishReturn();
        }
        else
        {
            if (finishedX)
                FinishReturn();
        }
    }

    // =====================================
    // 向き変更
    // =====================================

    void FaceDirection(float direction)
    {
        if (spriteRenderer == null ||
            Mathf.Abs(direction) < 0.01f)
            return;

        spriteRenderer.flipX = direction > 0f;
    }

    // =====================================
    // 帰還完了
    // =====================================

    void FinishReturn()
    {
        Vector2 finalPosition;

        if (useCustomReturnTarget)
        {
            finalPosition = customReturnTarget;
        }
        else if (moveOnY)
        {
            finalPosition = returnCenter;
        }
        else
        {
            finalPosition = new Vector2(
                returnCenter.x,
                rb.position.y
            );
        }

        rb.position = finalPosition;
        rb.linearVelocity = Vector2.zero;

        IsReturning = false;
        returnCompleted = true;

        Debug.Log(name + " が帰還完了！ 最終位置：" + finalPosition);

        useCustomReturnTarget = false;
    }

    // =====================================
    // 帰還完了をAIに知らせる
    // =====================================

    public bool ConsumeReturnCompleted()
    {
        if (!returnCompleted)
            return false;

        returnCompleted = false;
        return true;
    }

    // =====================================
    // Sceneビューに帰還範囲を表示
    // =====================================

    void OnDrawGizmosSelected()
    {
        Vector3 center;

        if (Application.isPlaying)
            center = returnCenter;
        else
            center = transform.position + (Vector3)returnCenterOffset;

        Gizmos.color = Color.cyan;

        Gizmos.DrawWireCube(
            center,
            new Vector3(returnWidth, returnHeight, 0.1f)
        );

        Gizmos.DrawSphere(center, 0.12f);
    }

    // =====================================
    // 攻撃されたときに帰還を中断
    // =====================================
    public void CancelReturn()
    {
        IsReturning = false;
        returnCompleted = false;
        waitingForPlayer = false;
        useCustomReturnTarget = false;

        if (rb != null)
            rb.linearVelocity = Vector2.zero;

        Debug.Log(name + " の帰還が中断されました");
    }
}
