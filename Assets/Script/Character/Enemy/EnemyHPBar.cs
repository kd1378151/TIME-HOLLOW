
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

    [Header("被ダメージ後の遅延ゲージ")]
    [SerializeField] private Color damageLagColor = new Color(0.65f, 0.03f, 0.03f, 1f);
    [SerializeField, Min(0f)] private float damageLagDelay = 0.7f;
    [SerializeField, Min(0.01f)] private float damageLagShrinkSpeed = 1.5f;
    [SerializeField, Min(0f)] private float damageLagCornerInset = 4f;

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
    private Canvas hpCanvas;
    private Image damageLagFill;
    private float delayedHP;
    private float previousHP;
    private float damageLagTimer;
    private bool hasPreviousHP;

    private void Awake()
    {
        hpCanvas = GetComponentInParent<Canvas>();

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

        if (pinToScreenBottomDuringBossFight)
        {
            CreateDamageLagFill();

            // ボス用ゲージは、戦闘開始の通知が来るまでCanvasごと隠す。
            if (hpCanvas != null)
                hpCanvas.enabled = false;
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

        if (hpCanvas == null)
            hpCanvas = GetComponentInParent<Canvas>();
        if (hpCanvas == null)
        {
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

        hpCanvas.enabled = true;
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

            if (damageLagFill != null)
                damageLagFill.gameObject.SetActive(false);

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

        UpdateDamageLagFill(enemyStatus.CurrentHP, enemyStatus.MaxHP);

        // HPに応じて色を変更
        if (hpFill != null)
        {
            hpFill.color = hpRatio <= lowHPThreshold
                ? lowHPColor
                : normalColor;
        }
    }

    private void CreateDamageLagFill()
    {
        if (hpFill == null || hpFill.transform.parent == null)
            return;

        GameObject lagObject = new GameObject(
            "BossHP_DamageLagFill",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image)
        );
        lagObject.transform.SetParent(hpFill.transform.parent, false);
        lagObject.transform.SetSiblingIndex(hpFill.transform.GetSiblingIndex());

        RectTransform lagRect = lagObject.GetComponent<RectTransform>();
        lagRect.anchorMin = Vector2.zero;
        lagRect.anchorMax = Vector2.one;
        lagRect.offsetMin = Vector2.zero;
        lagRect.offsetMax = Vector2.zero;
        lagRect.localScale = Vector3.one;

        damageLagFill = lagObject.GetComponent<Image>();
        damageLagFill.sprite = hpFill.sprite;
        damageLagFill.material = hpFill.material;
        damageLagFill.type = Image.Type.Sliced;
        damageLagFill.pixelsPerUnitMultiplier = hpFill.pixelsPerUnitMultiplier;
        damageLagFill.color = damageLagColor;
        damageLagFill.raycastTarget = false;
        damageLagFill.maskable = hpFill.maskable;
        lagObject.SetActive(false);
    }

    private void UpdateDamageLagFill(float current, float maximum)
    {
        if (damageLagFill == null || hpFill == null)
            return;

        if (!hasPreviousHP)
        {
            delayedHP = current;
            previousHP = current;
            hasPreviousHP = true;
        }
        else
        {
            if (current < previousHP)
            {
                damageLagTimer = damageLagDelay;
            }
            else if (current > previousHP)
            {
                delayedHP = current;
                damageLagTimer = 0f;
            }

            previousHP = current;
        }

        if (damageLagTimer > 0f)
        {
            damageLagTimer = Mathf.Max(0f, damageLagTimer - Time.deltaTime);
        }
        else
        {
            delayedHP = Mathf.MoveTowards(
                delayedHP,
                current,
                maximum * damageLagShrinkSpeed * Time.deltaTime
            );
        }

        delayedHP = Mathf.Clamp(delayedHP, current, maximum);

        RectTransform parentRect = damageLagFill.transform.parent as RectTransform;
        if (parentRect == null)
            return;

        float width = parentRect.rect.width;
        float insetRatio = width > 0f
            ? Mathf.Clamp01(damageLagCornerInset / width)
            : 0f;
        float currentRatio = Mathf.Clamp01(current / maximum);
        float delayedRatio = Mathf.Min(
            Mathf.Clamp01(delayedHP / maximum),
            1f - insetRatio
        );

        bool shouldShow = delayedRatio > currentRatio;
        damageLagFill.gameObject.SetActive(shouldShow);
        if (!shouldShow)
            return;

        RectTransform sourceRect = hpFill.rectTransform;
        RectTransform lagRect = damageLagFill.rectTransform;
        lagRect.anchorMin = new Vector2(0f, sourceRect.anchorMin.y);
        lagRect.anchorMax = new Vector2(delayedRatio, sourceRect.anchorMax.y);
        lagRect.offsetMin = new Vector2(0f, sourceRect.offsetMin.y);
        lagRect.offsetMax = new Vector2(0f, sourceRect.offsetMax.y);
    }
}
