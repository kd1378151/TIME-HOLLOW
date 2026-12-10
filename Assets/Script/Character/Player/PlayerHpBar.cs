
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
    [SerializeField, Range(0f, 1f)] private float minimumOxygenWidthRatio = 0.14285715f;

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

    private void Awake()
    {
        CacheInitialWidths();
    }

    void Update()
    {
        UpdateStatusBars();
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

        UpdateBarWidth(
            oxygenBarRect,
            playerStatus.maxExplorationTime,
            maxWidthAtFullOxygen,
            maxOxygenAtFullWidth,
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

        float hpRatio = playerStatus.maxHP > 0
            ? (float)playerStatus.currentHP / playerStatus.maxHP
            : 0f;

        if (hpFill != null)
        {
            hpFill.color = hpRatio <= lowHPThreshold
                ? lowHPColor
                : normalColor;
        }

        if (hpText != null)
        {
            hpText.text = playerStatus.currentHP
                + "/" + playerStatus.maxHP;
        }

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
}
