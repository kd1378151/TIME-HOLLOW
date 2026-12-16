using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[DisallowMultipleComponent]
[RequireComponent(typeof(Button))]
public sealed class ButtonHoverDarken : MonoBehaviour,
    IPointerEnterHandler,
    IPointerExitHandler,
    IPointerDownHandler,
    IPointerUpHandler
{
    [SerializeField] private Color hoverColor = new Color(0.62f, 0.62f, 0.62f, 1f);
    [SerializeField] private Color pressedColor = new Color(0.45f, 0.45f, 0.45f, 1f);
    [SerializeField, Min(0f)] private float transitionDuration = 0.08f;

    private Button button;
    private Graphic targetGraphic;
    private Color normalColor;
    private bool isPointerInside;
    private bool isPressed;
    private bool wasInteractable;

    private void Awake()
    {
        button = GetComponent<Button>();
        if (GetComponent<UpgradeNode>() != null)
        {
            // スキルパネルはUpgradeNode側で背景だけを暗くする。
            enabled = false;
            return;
        }

        targetGraphic = button != null ? button.targetGraphic : null;
        if (targetGraphic == null)
            return;

        normalColor = targetGraphic.color;
        wasInteractable = button.interactable;

        // Button標準のTintと競合しないようにし、同じ見た目の状態をこの部品で表示する。
        button.transition = Selectable.Transition.None;
    }

    private void Update()
    {
        if (button == null || targetGraphic == null || button.interactable == wasInteractable)
            return;

        wasInteractable = button.interactable;
        if (!wasInteractable)
        {
            isPressed = false;
            SetColor(button.colors.disabledColor);
        }
        else
        {
            ApplyPointerState();
        }
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        isPointerInside = true;
        ApplyPointerState();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        isPointerInside = false;
        isPressed = false;
        ApplyPointerState();
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (!button.interactable)
            return;

        isPressed = true;
        SetColor(pressedColor);
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        isPressed = false;
        ApplyPointerState();
    }

    private void OnDisable()
    {
        isPointerInside = false;
        isPressed = false;
        if (button != null && targetGraphic != null)
            targetGraphic.color = button.interactable ? normalColor : button.colors.disabledColor;
    }

    private void ApplyPointerState()
    {
        if (button == null || targetGraphic == null)
            return;

        if (!button.interactable)
            SetColor(button.colors.disabledColor);
        else if (isPressed)
            SetColor(pressedColor);
        else if (isPointerInside)
            SetColor(hoverColor);
        else
            SetColor(normalColor);
    }

    private void SetColor(Color color)
    {
        if (targetGraphic != null)
            targetGraphic.CrossFadeColor(color, transitionDuration, true, true);
    }
}
