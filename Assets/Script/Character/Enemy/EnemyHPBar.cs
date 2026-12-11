
using UnityEngine;
using UnityEngine.UI;

public class EnemyHPBar : MonoBehaviour
{
    [Header("敵のステータス")]
    [SerializeField] private MonoBehaviour enemyStatusComponent;

    private IEnemyStatus enemyStatus;

    [Header("HPゲージ")]
    [SerializeField] private Slider hpSlider;
    [SerializeField] private Image hpFill;

    [Header("HPの色")]
    [SerializeField] private Color normalColor = Color.green;
    [SerializeField] private Color lowHPColor = Color.red;

    [Header("赤色に変わるHP割合")]
    [SerializeField, Range(0f, 1f)]
    private float lowHPThreshold = 0.25f;

    [Header("頭上の位置")]
    [SerializeField]
    private Vector3 offset = new Vector3(0f, 2f, 0f);

    [Header("ボス戦中の画面下部固定")]
    [SerializeField] private bool pinToScreenBottomDuringBossFight;
    [SerializeField, Range(0.1f, 0.9f)] private float screenBarWidthRatio = 0.7f;
    [SerializeField] private float maxScreenBarWidth = 1300f;
    [SerializeField] private float screenBarHeight = 46f;
    [SerializeField] private float screenBottomMargin = 64f;

    private bool isPinnedToScreen;

    private void Awake()
    {
        // ① Inspectorからステータスを取得
        if (enemyStatusComponent != null)
        {
            enemyStatus = enemyStatusComponent as IEnemyStatus;
        }

        // ② 取得できなければ親オブジェクトから検索
        if (enemyStatus == null)
        {
            MonoBehaviour[] components =
                GetComponentsInParent<MonoBehaviour>(true);

            foreach (MonoBehaviour component in components)
            {
                if (component is IEnemyStatus status)
                {
                    enemyStatus = status;

                    enemyStatusComponent = component;

                    break;
                }
            }
        }

        // ③ 取得結果を確認
        if (enemyStatus != null)
        {
            Debug.Log(
                "敵ステータス取得成功！ 最大HP：" +
                enemyStatus.MaxHP,
                this
            );
        }
        else
        {
            Debug.LogError(
                "敵ステータスの取得に失敗しました。GolemStatsとIEnemyStatusを確認してください。",
                this
            );
        }
    }

    private void Start()
    {
        // Canvasを敵の頭上に配置
        if (!isPinnedToScreen)
            transform.localPosition = offset;

        // 初期HPバーを更新
        UpdateHPBar();
    }

    public void ShowAtBottomOfScreen()
    {
        if (!pinToScreenBottomDuringBossFight || isPinnedToScreen)
            return;

        Canvas hpCanvas = GetComponentInParent<Canvas>();
        if (hpCanvas == null)
        {
            Debug.LogWarning("ボスHPバーのCanvasが見つかりません。", this);
            return;
        }

        hpCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        hpCanvas.worldCamera = null;
        hpCanvas.overrideSorting = true;
        hpCanvas.sortingOrder = 5;
        hpCanvas.transform.SetParent(null, false);
        hpCanvas.transform.localPosition = Vector3.zero;
        hpCanvas.transform.localRotation = Quaternion.identity;
        hpCanvas.transform.localScale = Vector3.one;

        RectTransform canvasRect = hpCanvas.GetComponent<RectTransform>();
        if (canvasRect != null)
        {
            canvasRect.anchorMin = Vector2.zero;
            canvasRect.anchorMax = Vector2.one;
            canvasRect.offsetMin = Vector2.zero;
            canvasRect.offsetMax = Vector2.zero;
        }

        if (hpSlider != null)
        {
            hpSlider.interactable = false;

            RectTransform barRect = hpSlider.GetComponent<RectTransform>();
            if (barRect != null)
            {
                barRect.anchorMin = new Vector2(0.5f, 0f);
                barRect.anchorMax = new Vector2(0.5f, 0f);
                barRect.pivot = new Vector2(0.5f, 0f);
                barRect.anchoredPosition = new Vector2(0f, screenBottomMargin);
                barRect.sizeDelta = new Vector2(
                    Mathf.Min(Screen.width * screenBarWidthRatio, maxScreenBarWidth),
                    screenBarHeight
                );
                barRect.localScale = Vector3.one;
            }
        }

        GraphicRaycaster raycaster = hpCanvas.GetComponent<GraphicRaycaster>();
        if (raycaster != null)
            raycaster.enabled = false;

        isPinnedToScreen = true;
    }

    private void Update()
    {
        UpdateHPBar();
    }

    private void UpdateHPBar()
    {
        if (enemyStatus == null)
            return;

        if (enemyStatus.MaxHP <= 0)
        {
            if (hpSlider != null)
                hpSlider.value = 0;

            if (hpFill != null)
                hpFill.color = lowHPColor;

            return;
        }

        // HP割合を計算
        float hpRatio = Mathf.Clamp01(
            (float)enemyStatus.CurrentHP / enemyStatus.MaxHP
        );

        // HPゲージを更新
        if (hpSlider != null)
        {
            hpSlider.maxValue = enemyStatus.MaxHP;
            hpSlider.value = enemyStatus.CurrentHP;
        }

        // HPに応じて色を変更
        if (hpFill != null)
        {
            hpFill.color = hpRatio <= lowHPThreshold
                ? lowHPColor
                : normalColor;
        }
    }
}
