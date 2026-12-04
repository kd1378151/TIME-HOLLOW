
using UnityEngine;

public class EnemyCameraControl : MonoBehaviour
{
    [Header("カメラ設定")]
    public Camera mainCamera;

    [Header("カメラ外の判定範囲")]
    public float margin = 3f;

    [Header("敵の初期位置")]
    private Vector3 initialPosition;

    private SpriteRenderer[] spriteRenderers;
    private Collider2D[] colliders;

    private bool isVisible = true;

    private EnemyStats enemyStats;

    void Start()
    {
        if (mainCamera == null)
        {
            mainCamera = Camera.main;
        }

        initialPosition = transform.position;

        spriteRenderers =
            GetComponentsInChildren<SpriteRenderer>(true);

        colliders =
            GetComponentsInChildren<Collider2D>(true);

        enemyStats = GetComponent<EnemyStats>();
    }

    void Update()
    {
        if (mainCamera == null) return;

        Vector3 viewportPos =
            mainCamera.WorldToViewportPoint(transform.position);

        float width = margin /
            (mainCamera.orthographicSize *
            mainCamera.aspect * 2f);

        float height = margin /
            (mainCamera.orthographicSize * 2f);

        bool inside =
            viewportPos.x >= -width &&
            viewportPos.x <= 1f + width &&
            viewportPos.y >= -height &&
            viewportPos.y <= 1f + height &&
            viewportPos.z > 0;

        if (inside && !isVisible)
        {
            ShowEnemy();
        }
        else if (!inside && isVisible)
        {
            HideEnemy();
        }
    }

    void ShowEnemy()
    {
        isVisible = true;

        foreach (var sr in spriteRenderers)
        {
            sr.enabled = true;
        }

        foreach (var col in colliders)
        {
            col.enabled = true;
        }
    }

    void HideEnemy()
    {
        isVisible = false;

        foreach (var sr in spriteRenderers)
        {
            sr.enabled = false;
        }

        foreach (var col in colliders)
        {
            col.enabled = false;
        }

        ResetEnemy();
    }

    void ResetEnemy()
    {
        // 初期位置に戻す
        transform.position = initialPosition;

        // HPを初期値に戻す
        if (enemyStats != null)
        {
            enemyStats.currentHP = enemyStats.maxHP;
        }
    }
}
