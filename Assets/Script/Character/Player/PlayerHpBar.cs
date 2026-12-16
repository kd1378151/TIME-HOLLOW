
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class PlayerHPBar : MonoBehaviour
{
    [Header("プレイヤーのステータス")]
    [SerializeField] private PlayerStatus playerStatus;

    [Header("HPゲージ")]
    [SerializeField] private Slider hpSlider;
    [SerializeField] private Image hpFill;
    [SerializeField] private Slider oxygenSlider;
    [SerializeField] private Image oxygenFill;

    [Header("被ダメージ後の遅延ゲージ")]
    [SerializeField] private Color damageLagColor = new Color(0.65f, 0.03f, 0.03f, 1f);
    [SerializeField, Min(0f)] private float damageLagDelay = 0.7f;
    [SerializeField, Min(0.01f)] private float damageLagShrinkSpeed = 1.5f;
    [SerializeField, Min(0f)] private float damageLagCornerInset = 4f;

    [Header("低HP時の色変化")]
    [SerializeField, Min(1f)] private float lowHPPulseDuration = 3f;
    [SerializeField, Min(0.1f)] private float lowHPColorTransitionSpeed = 1.5f;

    [Header("最大HPに応じたゲージ幅")]
    [SerializeField] private RectTransform hpBarRect;
    [SerializeField] private RectTransform hpBackgroundRect;
    [SerializeField] private float maxWidthAtFullHP = 1800f;
    [SerializeField] private float maxHPAtFullWidth = 500f;
    [SerializeField, Range(0f, 1f)] private float minimumWidthRatio = 0.2f;

    [Header("最大酸素値に応じたゲージ幅")]
    [SerializeField] private RectTransform oxygenBarRect;
    [SerializeField] private RectTransform oxygenBackgroundRect;
    [SerializeField] private float maxWidthAtFullOxygen = 1800f;
    [SerializeField] private float maxOxygenAtFullWidth = 700f;
    [SerializeField] private float minimumOxygenAtMinimumWidth = 100f;
    [SerializeField, Range(0f, 1f)] private float minimumOxygenWidthRatio = 0.2f;

    [Header("HP数値表示")]
    [SerializeField] private TextMeshProUGUI hpText;

    [Header("HPの色")]
    [SerializeField] private Color normalColor = Color.green;
    [SerializeField] private Color lowHPColor = Color.red;

    [Header("赤色に変わるHP割合")]
    [SerializeField, Range(0f, 1f)]
    private float lowHPThreshold = 0.25f;

    private float initialHPBarWidth;
    private float initialHPBackgroundWidth;
    private float initialOxygenBarWidth;
    private float initialOxygenBackgroundWidth;
    private bool hasInitialHPWidths;
    private bool hasInitialOxygenWidths;
    private Image damageLagFill;
    private float delayedHP;
    private float previousHP;
    private float damageLagTimer;
    private bool hasPreviousHP;
    private Image spendLagFill;
    private float delayedSP;
    private float previousSP;
    private float spendLagTimer;
    private bool hasPreviousSP;
    private bool hasSpendLag;
    private float lowHPPulseTime;
    private float lowHPColorBlend;
    private bool wasLowHP;

    private void Awake()
    {
        CacheInitialWidths();
        ResolveOxygenFill();
        CreateDamageLagFill();
        CreateSpendLagFill();
    }

    private void OnEnable()
    {
        if (playerStatus != null)
            playerStatus.ExplorationTimeSpent += HandleExplorationTimeSpent;
    }

    private void OnDisable()
    {
        if (playerStatus != null)
            playerStatus.ExplorationTimeSpent -= HandleExplorationTimeSpent;
    }

    void Update()
    {
        UpdateStatusBars();
    }

    private void LateUpdate()
    {
        MatchDamageLagFillHeight();
    }

    void UpdateStatusBars()
    {
        if (playerStatus == null)
            return;

        CacheInitialWidths();

        UpdateBarWidth(
            hpBarRect,
            playerStatus.maxHP,
            maxWidthAtFullHP,
            maxHPAtFullWidth,
            minimumWidthRatio
        );

        UpdateBackgroundWidth(
            hpBarRect,
            hpBackgroundRect,
            initialHPBarWidth,
            initialHPBackgroundWidth,
            hasInitialHPWidths
        );

        UpdateOxygenBarWidth(
            oxygenBarRect,
            playerStatus.maxExplorationTime,
            maxWidthAtFullOxygen,
            maxOxygenAtFullWidth,
            minimumOxygenAtMinimumWidth,
            minimumOxygenWidthRatio
        );

        UpdateBackgroundWidth(
            oxygenBarRect,
            oxygenBackgroundRect,
            initialOxygenBarWidth,
            initialOxygenBackgroundWidth,
            hasInitialOxygenWidths
        );

        if (hpSlider != null)
        {
            hpSlider.maxValue = playerStatus.maxHP;
            hpSlider.value = playerStatus.currentHP;
        }

        UpdateDamageLagFill(playerStatus.currentHP, playerStatus.maxHP);
        UpdateSpendLagFill(
            playerStatus.currentExplorationTime,
            playerStatus.maxExplorationTime
        );

        float hpRatio = playerStatus.maxHP > 0
            ? (float)playerStatus.currentHP / playerStatus.maxHP
            : 0f;

        if (hpFill != null)
        {
            UpdateHPFillColor(hpRatio);
        }

        if (hpText != null)
        {
            hpText.text = playerStatus.currentHP
                + "/" + playerStatus.maxHP;
        }

    }

    private void UpdateHPFillColor(float hpRatio)
    {
        float targetBlend = 0f;
        bool isLowHP = hpRatio <= lowHPThreshold;
        if (isLowHP)
        {
            if (!wasLowHP)
                lowHPPulseTime = 0f;

            lowHPPulseTime += Time.deltaTime;
            float cycle = (1f - Mathf.Cos(
                lowHPPulseTime * Mathf.PI * 2f / lowHPPulseDuration
            )) * 0.5f;
            targetBlend = cycle * cycle * (3f - 2f * cycle);
        }
        else
        {
            lowHPPulseTime = 0f;
        }

        wasLowHP = isLowHP;

        lowHPColorBlend = Mathf.MoveTowards(
            lowHPColorBlend,
            targetBlend,
            lowHPColorTransitionSpeed * Time.deltaTime
        );
        hpFill.color = Color.Lerp(normalColor, lowHPColor, lowHPColorBlend);
    }

    private void CreateDamageLagFill()
    {
        damageLagFill = CreateLagFill(hpFill, "HP_DamageLagFill");
    }

    private void CreateSpendLagFill()
    {
        spendLagFill = CreateLagFill(oxygenFill, "SP_SpendLagFill");
    }

    private void ResolveOxygenFill()
    {
        if (oxygenBarRect == null)
            return;

        if (oxygenSlider == null)
            oxygenSlider = oxygenBarRect.GetComponent<Slider>();

        if (oxygenFill == null && oxygenSlider != null && oxygenSlider.fillRect != null)
            oxygenFill = oxygenSlider.fillRect.GetComponent<Image>();
    }

    private Image CreateLagFill(Image sourceFill, string objectName)
    {
        if (sourceFill == null || sourceFill.transform.parent == null)
            return null;

        var lagObject = new GameObject(
            objectName,
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image)
        );
        lagObject.transform.SetParent(sourceFill.transform.parent, false);
        // Current HP/SP fill draws after this image, keeping the lag bar underneath it.
        lagObject.transform.SetSiblingIndex(sourceFill.transform.GetSiblingIndex());

        var rect = (RectTransform)lagObject.transform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        rect.localScale = Vector3.one;

        Image lagFill = lagObject.GetComponent<Image>();
        lagFill.sprite = sourceFill.sprite;
        lagFill.material = sourceFill.material;
        lagFill.type = Image.Type.Sliced;
        lagFill.pixelsPerUnitMultiplier = sourceFill.pixelsPerUnitMultiplier;
        lagFill.color = damageLagColor;
        lagFill.raycastTarget = false;
        lagFill.maskable = sourceFill.maskable;
        lagObject.SetActive(false);
        return lagFill;
    }

    private void UpdateDamageLagFill(float current, float maximum)
    {
        if (damageLagFill == null)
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
                // 回復時は遅延ゲージを残さず、現在HPに合わせる。
                delayedHP = current;
                damageLagTimer = 0f;
            }

            previousHP = current;
        }

        if (maximum <= 0f)
        {
            damageLagFill.gameObject.SetActive(false);
            return;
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

        delayedHP = Mathf.Max(current, delayedHP);
        UpdateLagSegment(
            damageLagFill,
            hpFill,
            0f,
            delayedHP,
            maximum,
            true,
            current
        );
    }

    private void HandleExplorationTimeSpent(float amount)
    {
        if (playerStatus == null || spendLagFill == null || amount <= 0f)
            return;

        float current = playerStatus.currentExplorationTime;
        delayedSP = Mathf.Min(
            current + amount,
            playerStatus.maxExplorationTime
        );
        previousSP = current;
        hasPreviousSP = true;
        spendLagTimer = damageLagDelay;
        hasSpendLag = true;
    }

    private void UpdateSpendLagFill(float current, float maximum)
    {
        if (spendLagFill == null)
            return;

        if (!hasPreviousSP)
        {
            delayedSP = current;
            previousSP = current;
            hasPreviousSP = true;
        }
        else
        {
            // 時間経過による減少だけでは赤ゲージを作らない。
            // 回復時は、HPバーと同様に遅延値を現在値へ戻す。
            if (current > previousSP)
            {
                delayedSP = current;
                spendLagTimer = 0f;
                hasSpendLag = false;
            }

            previousSP = current;
        }

        if (maximum <= 0f)
        {
            spendLagFill.gameObject.SetActive(false);
            return;
        }

        if (!hasSpendLag)
        {
            delayedSP = current;
            spendLagFill.gameObject.SetActive(false);
            return;
        }

        if (spendLagTimer > 0f)
        {
            spendLagTimer = Mathf.Max(0f, spendLagTimer - Time.deltaTime);
        }
        else
        {
            delayedSP = Mathf.MoveTowards(
                delayedSP,
                current,
                maximum * damageLagShrinkSpeed * Time.deltaTime
            );

            if (delayedSP <= current)
                hasSpendLag = false;
        }

        if (!hasSpendLag)
        {
            spendLagFill.gameObject.SetActive(false);
            return;
        }

        delayedSP = Mathf.Min(delayedSP, maximum);
        UpdateLagSegment(
            spendLagFill,
            oxygenFill,
            0f,
            delayedSP,
            maximum,
            true,
            current
        );
    }

    private void UpdateLagSegment(
        Image lagFill,
        Image sourceFill,
        float segmentStart,
        float segmentEnd,
        float maximum,
        bool fillFromLeft,
        float current)
    {
        if (lagFill == null || sourceFill == null || maximum <= 0f)
            return;

        RectTransform parentRect = lagFill.transform.parent as RectTransform;
        if (parentRect == null)
            return;

        float width = parentRect.rect.width;
        float insetRatio = width > 0f
            ? Mathf.Clamp01(damageLagCornerInset / width)
            : 0f;
        // 赤ゲージは左端から敷き、現在の塗りの後ろに重ねる。
        float currentRatio = Mathf.Clamp01(current / maximum);
        float startRatio = fillFromLeft
            ? 0f
            : Mathf.Clamp01(segmentStart / maximum);
        float endRatio = Mathf.Min(
            Mathf.Clamp01(segmentEnd / maximum),
            1f - insetRatio
        );

        bool shouldShow = fillFromLeft
            ? endRatio > currentRatio
            : endRatio > startRatio;
        lagFill.gameObject.SetActive(shouldShow);
        if (!shouldShow)
            return;

        RectTransform sourceRect = sourceFill.rectTransform;
        RectTransform lagRect = lagFill.rectTransform;
        lagRect.anchorMin = new Vector2(startRatio, sourceRect.anchorMin.y);
        lagRect.anchorMax = new Vector2(endRatio, sourceRect.anchorMax.y);
        lagRect.offsetMin = new Vector2(0f, sourceRect.offsetMin.y);
        lagRect.offsetMax = new Vector2(0f, sourceRect.offsetMax.y);
    }

    private void MatchDamageLagFillHeight()
    {
        MatchLagFillHeight(damageLagFill, hpFill);
        MatchLagFillHeight(spendLagFill, oxygenFill);
    }

    private static void MatchLagFillHeight(Image lagFill, Image sourceFill)
    {
        if (sourceFill == null || lagFill == null)
            return;

        RectTransform sourceRect = sourceFill.rectTransform;
        RectTransform lagRect = lagFill.rectTransform;
        Vector2 min = lagRect.anchorMin;
        Vector2 max = lagRect.anchorMax;
        min.y = sourceRect.anchorMin.y;
        max.y = sourceRect.anchorMax.y;
        lagRect.anchorMin = min;
        lagRect.anchorMax = max;

        Vector2 offsetMin = lagRect.offsetMin;
        Vector2 offsetMax = lagRect.offsetMax;
        offsetMin.y = sourceRect.offsetMin.y;
        offsetMax.y = sourceRect.offsetMax.y;
        lagRect.offsetMin = offsetMin;
        lagRect.offsetMax = offsetMax;
    }

    private void CacheInitialWidths()
    {
        if (!hasInitialHPWidths && hpBarRect != null && hpBackgroundRect != null
            && hpBarRect.rect.width > 0f && hpBackgroundRect.sizeDelta.x > 0f)
        {
            initialHPBarWidth = hpBarRect.rect.width;
            initialHPBackgroundWidth = hpBackgroundRect.sizeDelta.x;
            hasInitialHPWidths = true;
        }

        if (!hasInitialOxygenWidths && oxygenBarRect != null && oxygenBackgroundRect != null
            && oxygenBarRect.rect.width > 0f && oxygenBackgroundRect.sizeDelta.x > 0f)
        {
            initialOxygenBarWidth = oxygenBarRect.rect.width;
            initialOxygenBackgroundWidth = oxygenBackgroundRect.sizeDelta.x;
            hasInitialOxygenWidths = true;
        }
    }

    private static void UpdateBackgroundWidth(
        RectTransform barRect,
        RectTransform backgroundRect,
        float initialBarWidth,
        float initialBackgroundWidth,
        bool hasInitialWidths)
    {
        if (barRect == null || backgroundRect == null || !hasInitialWidths)
            return;

        float scaleX = Mathf.Abs(backgroundRect.localScale.x);
        if (scaleX <= 0f)
            return;

        Vector2 size = backgroundRect.sizeDelta;
        size.x = Mathf.Max(
            0f,
            initialBackgroundWidth + (barRect.rect.width - initialBarWidth) / scaleX
        );
        backgroundRect.sizeDelta = size;
    }

    private static void UpdateBarWidth(
        RectTransform barRect,
        float currentMaximum,
        float fullWidth,
        float valueAtFullWidth,
        float minimumWidthRatio)
    {
        if (barRect == null || fullWidth <= 0f)
            return;

        float widthRatio = Mathf.Clamp(
            currentMaximum / Mathf.Max(1f, valueAtFullWidth),
            minimumWidthRatio,
            1f
        );

        Vector2 size = barRect.sizeDelta;
        size.x = fullWidth * widthRatio;
        barRect.sizeDelta = size;
    }

    private static void UpdateOxygenBarWidth(
        RectTransform barRect,
        float currentMaximum,
        float fullWidth,
        float valueAtFullWidth,
        float valueAtMinimumWidth,
        float minimumWidthRatio)
    {
        if (barRect == null || fullWidth <= 0f)
            return;

        float progress = Mathf.InverseLerp(
            valueAtMinimumWidth,
            Mathf.Max(valueAtMinimumWidth + 1f, valueAtFullWidth),
            currentMaximum
        );
        float widthRatio = Mathf.Lerp(minimumWidthRatio, 1f, progress);

        Vector2 size = barRect.sizeDelta;
        size.x = fullWidth * widthRatio;
        barRect.sizeDelta = size;
    }
}
