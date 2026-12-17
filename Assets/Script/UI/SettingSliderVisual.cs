using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Keeps a settings slider's filled section cyan and switches its thumb sprite
/// while the pointer is held. The Slider component itself sizes the fill from
/// left to right; the gray track remains visible behind the unfilled section.
/// </summary>
public sealed class SettingSliderVisual : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
{
    [SerializeField] private Slider slider;
    [SerializeField] private Image fillImage;
    [SerializeField] private Image handleImage;
    [SerializeField] private Sprite normalHandleSprite;
    [SerializeField] private Sprite pressedHandleSprite;
    [SerializeField] private Color filledColor = new Color(0.35f, 1f, 1f, 1f);

    private int activePointerId = int.MinValue;

    private void Awake()
    {
        if (slider == null)
            slider = GetComponent<Slider>();

        if (slider != null)
        {
            if (fillImage == null && slider.fillRect != null)
                fillImage = slider.fillRect.GetComponent<Image>();

            if (handleImage == null && slider.handleRect != null)
                handleImage = slider.handleRect.GetComponent<Image>();
        }
    }

    private void OnEnable()
    {
        if (slider != null)
            slider.onValueChanged.AddListener(OnSliderValueChanged);

        UpdateVisuals();
    }

    private void OnDisable()
    {
        if (slider != null)
            slider.onValueChanged.RemoveListener(OnSliderValueChanged);

        activePointerId = int.MinValue;
        UpdateHandleSprite();
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        activePointerId = eventData.pointerId;
        UpdateHandleSprite();
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (activePointerId == eventData.pointerId)
        {
            activePointerId = int.MinValue;
            UpdateHandleSprite();
        }
    }

    private void OnSliderValueChanged(float value)
    {
        UpdateVisuals();
    }

    private void UpdateVisuals()
    {
        if (fillImage != null)
            fillImage.color = filledColor;

        UpdateHandleSprite();
    }

    private void UpdateHandleSprite()
    {
        if (handleImage == null)
            return;

        Sprite sprite = activePointerId != int.MinValue && pressedHandleSprite != null
            ? pressedHandleSprite
            : normalHandleSprite;

        if (sprite != null)
            handleImage.sprite = sprite;
    }
}
