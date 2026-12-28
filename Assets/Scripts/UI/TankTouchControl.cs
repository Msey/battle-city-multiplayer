using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using static InputPlayerManager;

public sealed class TankTouchControl : MonoBehaviour, IPointerDownHandler, IPointerUpHandler,
    IDragHandler, IInitializePotentialDragHandler
{
    static readonly ActionType[] Directions = { ActionType.Up, ActionType.Left, ActionType.Down, ActionType.Right };

    static TankTouchControl stick, fire;
    MobileControls layout;
    Image image, knob;
    Image[] arrows;
    ActionType? held;
    int pressedFrame = -1;
    bool fireQueued;
    int? pointer;
    Vector2 offset;
    bool pad;

    public RectTransform Rect => image.rectTransform;

    public static TankTouchControl Create(MobileControls owner, Sprite sprite, Sprite handle = null)
    {
        var face = MobileControls.Picture(handle ? "Movement" : "Fire", owner.transform, sprite);
        var control = face.gameObject.AddComponent<TankTouchControl>();
        control.layout = owner;
        control.image = face;
        if (handle)
        {
            stick = control;
            control.knob = MobileControls.Picture("Handle", face.transform, handle);
            control.knob.raycastTarget = false;
            control.arrows = new Image[4];
            for (int i = 0; i < 4; i++)
            {
                var arm = MobileControls.Picture("Direction", face.transform);
                arm.raycastTarget = false;
                arm.rectTransform.localRotation = Quaternion.Euler(0, 0, i * 90);
                arm.rectTransform.anchorMin = arm.rectTransform.anchorMax =
                    Vector2.one * .5f + (Vector2)arm.transform.up * .32f;
                var chevron = MobileControls.Picture("Arrow", arm.transform);
                chevron.raycastTarget = false;
                chevron.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
                control.arrows[i] = arm;
            }
        }
        else
        {
            fire = control;
        }
        return control;
    }

    public void Configure(float size, bool usePad)
    {
        Release();
        Rect.sizeDelta = Vector2.one * size;
        pad = usePad && knob;
        image.color = new Color(1, 1, 1, pad ? 0 : .8f);
        if (!knob) return;

        knob.rectTransform.sizeDelta = Vector2.one * size * .4f;
        knob.gameObject.SetActive(!pad);
        foreach (var arm in arrows)
        {
            arm.gameObject.SetActive(pad);
            arm.rectTransform.sizeDelta = Vector2.one * size * .34f;
            arm.transform.GetChild(0).GetComponent<RectTransform>().sizeDelta = Vector2.one * size * .105f;
        }
    }

    public static bool Read(ActionType action, bool edge)
    {
        if (action == ActionType.FireA)
        {
            // Touch fire shoots once per tap: consume the queued press instead of repeating while held.
            if (!fire || fire.held != action || !fire.fireQueued) return false;
            fire.fireQueued = false;
            return true;
        }
        return stick && stick.held == action && (!edge || stick.pressedFrame == Time.frameCount);
    }

    public void OnInitializePotentialDrag(PointerEventData e) => e.useDragThreshold = false;

    public void OnPointerDown(PointerEventData e)
    {
        if (pointer.HasValue) return;
        pointer = e.pointerId;
        offset = (Vector2)Rect.position - e.position;
        if (layout.Editing) return;
        if (knob)
        {
            OnDrag(e);
        }
        else
        {
            SetHeld(ActionType.FireA);
            image.color = Color.white;
        }
    }

    public void OnDrag(PointerEventData e)
    {
        if (pointer != e.pointerId) return;
        if (layout.Editing)
        {
            layout.Move(this, e.position + offset);
            return;
        }
        if (!knob) return;

        var axis = (e.position - (Vector2)Rect.position) / Rect.rect.width;
        knob.rectTransform.anchoredPosition = Vector2.ClampMagnitude(axis, .3f) * Rect.rect.width;
        if (axis.magnitude < (pad ? .15f : layout.DeadZone)) SetHeld(null);
        else if (Mathf.Abs(axis.x) > Mathf.Abs(axis.y)) SetHeld(axis.x > 0 ? ActionType.Right : ActionType.Left);
        else SetHeld(axis.y > 0 ? ActionType.Up : ActionType.Down);
    }

    void SetHeld(ActionType? value)
    {
        if (value.HasValue && held != value)
        {
            pressedFrame = Time.frameCount;
            if (value == ActionType.FireA) fireQueued = true;
        }
        if (value != ActionType.FireA) fireQueued = false;
        held = value;
        if (arrows == null) return;
        for (int i = 0; i < arrows.Length; i++)
            if (arrows[i])
                arrows[i].color = value == Directions[i] ? new Color32(21, 179, 164, 255) : new Color32(37, 76, 108, 235);
    }

    public void OnPointerUp(PointerEventData e)
    {
        if (pointer == e.pointerId) Release();
    }

    void OnDisable() => Release();

    void OnApplicationFocus(bool focus)
    {
        if (!focus) Release();
    }

    void OnApplicationPause(bool paused)
    {
        if (paused) Release();
    }

    void OnDestroy()
    {
        if (ReferenceEquals(stick, this)) stick = null;
        if (ReferenceEquals(fire, this)) fire = null;
    }

    void Release()
    {
        pointer = null;
        pressedFrame = -1;
        fireQueued = false;
        if (!image)
        {
            held = null;
            return;
        }
        SetHeld(null);
        if (knob) knob.rectTransform.anchoredPosition = Vector2.zero;
        else image.color = new Color(1, 1, 1, .8f);
    }
}
