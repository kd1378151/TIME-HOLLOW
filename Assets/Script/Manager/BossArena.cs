
using UnityEngine;

public class BossArena : MonoBehaviour
{
    [Header("ボス戦エリアの範囲（ワールド座標）")]
    public float minX = -10f;
    public float maxX = 10f;
    public float minY = -5f;
    public float maxY = 5f;

    [Header("ボス戦開始設定")]
    [SerializeField] private GrimReaperAI grimReaper;

    private bool battleStarted = false;

    // =========================
    // プレイヤー侵入判定
    // =========================

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (battleStarted)
            return;

        PlayerMovement playerMovement =
            other.GetComponentInParent<PlayerMovement>();

        if (playerMovement == null)
            return;

        if (grimReaper == null)
        {
            Debug.LogError(
                "BossArena：GrimReaperAIが設定されていません"
            );
            return;
        }

        battleStarted = true;

        Transform playerTransform = playerMovement.transform;

        // 死神のAIを開始
        grimReaper.StartBossBattle(
            this,
            playerTransform
        );

        // プレイヤーの移動範囲を制限
        playerMovement.StartBossBattle(this);

        Debug.Log("ボス戦エリアに侵入！死神との戦闘開始！");
    }

    // =========================
    // キャラクターの位置制限
    // =========================

    public Vector3 ClampPosition(Vector3 position)
    {
        position.x = Mathf.Clamp(position.x, minX, maxX);
        position.y = Mathf.Clamp(position.y, minY, maxY);

        return position;
    }

    // =========================
    // カメラの位置制限
    // =========================

    public Vector3 ClampCameraPosition(
        Vector3 position,
        float halfWidth,
        float halfHeight)
    {
        float cameraMinX = minX + halfWidth;
        float cameraMaxX = maxX - halfWidth;

        float cameraMinY = minY + halfHeight;
        float cameraMaxY = maxY - halfHeight;

        if (cameraMinX > cameraMaxX)
        {
            float centerX = (minX + maxX) * 0.5f;
            cameraMinX = centerX;
            cameraMaxX = centerX;
        }

        if (cameraMinY > cameraMaxY)
        {
            float centerY = (minY + maxY) * 0.5f;
            cameraMinY = centerY;
            cameraMaxY = centerY;
        }

        position.x = Mathf.Clamp(position.x, cameraMinX, cameraMaxX);
        position.y = Mathf.Clamp(position.y, cameraMinY, cameraMaxY);

        return position;
    }

    // =========================
    // エリア範囲の表示
    // =========================

    private void OnDrawGizmos()
    {
        Gizmos.color = Color.red;

        Vector3 center = new Vector3(
            (minX + maxX) * 0.5f,
            (minY + maxY) * 0.5f,
            0f
        );

        Vector3 size = new Vector3(
            maxX - minX,
            maxY - minY,
            0f
        );

        Gizmos.DrawWireCube(center, size);
    }
}
