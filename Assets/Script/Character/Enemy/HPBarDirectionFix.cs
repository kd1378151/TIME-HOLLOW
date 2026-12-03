
using UnityEngine;

public class HPBarDirectionFix : MonoBehaviour
{
    [Header("HPバーを追従させる敵本体")]
    [SerializeField] private Transform enemyRoot;

    private Vector3 originalScale;

    private void Awake()
    {
        originalScale = transform.localScale;
    }

    private void LateUpdate()
    {
        if (enemyRoot == null) return;

        Vector3 scale = originalScale;

        // 敵本体が反転していたらHPバーの反転を打ち消す
        scale.x = Mathf.Abs(originalScale.x) *
                  (enemyRoot.lossyScale.x < 0 ? -1 : 1);

        transform.localScale = scale;
    }
}
