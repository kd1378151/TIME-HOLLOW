
using UnityEngine;
using UnityEngine.UI;

public class UITransparencyController : MonoBehaviour
{
    [Header("プレイヤー")]
    [SerializeField] private Transform player;
    [SerializeField] private Graphic stageIntroFade;

    [Header("プレイヤーの判定範囲")]
    [SerializeField] private Vector2 playerSize = new Vector2(80f, 120f);

    [Header("透明度")]
    [Range(0f, 1f)]
    [SerializeField] private float normalAlpha = 1f;

    [Range(0f, 1f)]
    [SerializeField] private float transparentAlpha = 0.3f;

    [Header("変化速度")]
    [SerializeField] private float fadeSpeed = 5f;

    private Camera mainCamera;

    private Graphic[] uiGraphics;
    private CanvasGroup[] canvasGroups;

    private void Start()
    {
        mainCamera = Camera.main;

        var stageScene = gameObject.scene;
        // The persistent scene transition overlay has its own opacity.
        uiGraphics = System.Array.FindAll(
            FindObjectsByType<Graphic>(FindObjectsInactive.Include),
            graphic => graphic.gameObject.scene == stageScene && graphic != stageIntroFade
        );

        canvasGroups = new CanvasGroup[uiGraphics.Length];

        for (int i = 0; i < uiGraphics.Length; i++)
        {
            canvasGroups[i] =
                uiGraphics[i].GetComponent<CanvasGroup>();

            if (canvasGroups[i] == null)
            {
                canvasGroups[i] =
                    uiGraphics[i].gameObject.AddComponent<CanvasGroup>();
            }
        }
    }

    private void Update()
    {
        if (player == null || mainCamera == null)
            return;

        Vector3 screenPos =
            mainCamera.WorldToScreenPoint(player.position);

        bool playerVisible = screenPos.z > 0;

        Rect playerRect = new Rect(
            screenPos.x - playerSize.x / 2f,
            screenPos.y - playerSize.y / 2f,
            playerSize.x,
            playerSize.y
        );

        for (int i = 0; i < uiGraphics.Length; i++)
        {
            Graphic graphic = uiGraphics[i];

            if (graphic == null || !graphic.isActiveAndEnabled)
                continue;

            RectTransform rect =
                graphic.rectTransform;

            Vector3[] corners = new Vector3[4];
            rect.GetWorldCorners(corners);

            Vector2 min = RectTransformUtility.WorldToScreenPoint(
                graphic.canvas.worldCamera, corners[0]);

            Vector2 max = RectTransformUtility.WorldToScreenPoint(
                graphic.canvas.worldCamera, corners[2]);

            Rect uiRect = Rect.MinMaxRect(
                min.x, min.y, max.x, max.y
            );

            bool overlapping =
                playerVisible && playerRect.Overlaps(uiRect);

            float targetAlpha = overlapping
                ? transparentAlpha
                : normalAlpha;

            canvasGroups[i].alpha = Mathf.Lerp(
                canvasGroups[i].alpha,
                targetAlpha,
                Time.deltaTime * fadeSpeed
            );
        }
    }
}
