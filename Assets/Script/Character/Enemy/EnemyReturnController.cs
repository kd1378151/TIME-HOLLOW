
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
    [SerializeField] private float arrivalDistance = 0.15f;

    [Header("移動設定")]
    [SerializeField] private bool moveOnY = false;

    private Rigidbody2D rb;
    private SpriteRenderer spriteRenderer;
    private Vector2 returnCenter;

    public bool IsReturning { get; private set; }

    private bool returnCompleted;
    private bool waitingForPlayer;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();

        spriteRenderer = GetComponent<SpriteRenderer>();

        if (spriteRenderer == null)
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();

        returnCenter =
            (Vector2)transform.position + returnCenterOffset;
    }

    // プレイヤーが帰還範囲内にいるか確認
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

    // プレイヤーを追尾してよいか確認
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

    // 追尾中に帰還範囲を出たか確認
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
            IsReturning = true;
            waitingForPlayer = true;

            Debug.Log(name + " が帰還を開始しました");

            return true;
        }

        return false;
    }

    void FixedUpdate()
    {
        if (!IsReturning || rb == null)
            return;

        Vector2 direction = returnCenter - rb.position;

        // 横方向だけで帰還
        if (!moveOnY)
        {
            if (Mathf.Abs(direction.x) <= arrivalDistance)
            {
                FinishReturn();
                return;
            }

            // 帰還方向に向きを変更
            FaceDirection(direction.x);

            rb.linearVelocity = new Vector2(
                Mathf.Sign(direction.x) * returnSpeed,
                rb.linearVelocity.y
            );
        }
        else
        {
            if (direction.magnitude <= arrivalDistance)
            {
                FinishReturn();
                return;
            }

            // 横方向の移動に合わせて向きを変更
            FaceDirection(direction.x);

            rb.linearVelocity =
                direction.normalized * returnSpeed;
        }
    }

    // 向き変更
    void FaceDirection(float direction)
    {
        if (spriteRenderer == null || Mathf.Abs(direction) < 0.01f)
            return;

        // 右向き
        if (direction > 0f)
            spriteRenderer.flipX = true;
        // 左向き
        else
            spriteRenderer.flipX = false;
    }

    void FinishReturn()
    {
        rb.linearVelocity = Vector2.zero;

        IsReturning = false;
        returnCompleted = true;

        Debug.Log(name + " が帰還しました");
    }

    // 帰還完了をAIに知らせる
    public bool ConsumeReturnCompleted()
    {
        if (!returnCompleted)
            return false;

        returnCompleted = false;
        return true;
    }

    // 範囲をSceneビューに表示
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
}
