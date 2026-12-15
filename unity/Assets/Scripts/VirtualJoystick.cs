using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>Touch joystick (right side of the HUD). Also feeds from WASD/arrows in PlayerController.</summary>
public class VirtualJoystick : MonoBehaviour, IDragHandler, IPointerDownHandler, IPointerUpHandler
{
    public RectTransform Knob;
    public float Radius = 70f;
    public Vector2 Value { get; private set; }

    private RectTransform _rect;

    private void Awake()
    {
        _rect = GetComponent<RectTransform>();
    }

    public void OnPointerDown(PointerEventData eventData) => OnDrag(eventData);

    public void OnDrag(PointerEventData eventData)
    {
        if (_rect == null) _rect = GetComponent<RectTransform>();
        Vector2 local;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_rect, eventData.position, eventData.pressEventCamera, out local))
            return;
        Vector2 clamped = Vector2.ClampMagnitude(local, Radius);
        Value = clamped / Radius;
        if (Knob != null) Knob.anchoredPosition = clamped;
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        Value = Vector2.zero;
        if (Knob != null) Knob.anchoredPosition = Vector2.zero;
    }
}
