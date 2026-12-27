using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using static InputPlayerManager;

public sealed class TankTouchControl : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IDragHandler
{
    static TankTouchControl stick, fire;
    RectTransform knob;
    ActionType? held;
    int pressedFrame = -1;
    int? pointer;

    public static void Create(Transform parent, Sprite ring, Sprite handle, Sprite shot)
    {
        if (!Application.isMobilePlatform && UnityEngine.InputSystem.Touchscreen.current == null) return;
        Image Make(string name, Transform root, Sprite sprite, Vector2 anchor, float size)
        {
            var image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(root, false);
            var rect = image.rectTransform;
            rect.anchorMin = rect.anchorMax = anchor;
            rect.sizeDelta = Vector2.one * size;
            image.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            image.sprite = sprite;
            image.color = new Color(1,1,1,0.7f);
            return image;
        }
        var canvas = parent.GetComponentInParent<Canvas>(true);
        float size = Mathf.Min(Screen.width, Screen.height) * 0.26f / canvas.scaleFactor;
        var left = Make("Movement", parent, ring, Vector2.zero, size);
        var right = Make("Fire", parent, shot, Vector2.right, size * 0.9f);
        left.rectTransform.anchoredPosition = new Vector2(size * .75f, size * .75f);
        right.rectTransform.anchoredPosition = new Vector2(-size * .75f, size * .75f);
        stick = left.gameObject.AddComponent<TankTouchControl>();
        fire = right.gameObject.AddComponent<TankTouchControl>();
        stick.knob = Make("Handle", left.transform, handle, Vector2.one * .5f, size * .4f).rectTransform;
    }

    public static bool Read(ActionType action, bool edge)
    {
        var control = action == ActionType.FireA ? fire : stick;
        return control && control.held == action && (!edge || control.pressedFrame == Time.frameCount);
    }

    public void OnPointerDown(PointerEventData e)
    {
        if (pointer.HasValue) return;
        pointer = e.pointerId;
        pressedFrame = Time.frameCount;
        if (knob) OnDrag(e);
        else held = ActionType.FireA;
    }

    public void OnDrag(PointerEventData e)
    {
        if (!knob || pointer != e.pointerId) return;
        var rect = (RectTransform)transform;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, e.position, e.pressEventCamera, out var delta);
        var axis = Vector2.ClampMagnitude(delta / (rect.rect.width * .3f), 1);
        knob.anchoredPosition = axis * (rect.rect.width * .3f);
        if (axis.sqrMagnitude < .04f) held = null;
        else if (Mathf.Abs(axis.x) > Mathf.Abs(axis.y)) held = axis.x > 0 ? ActionType.Right : ActionType.Left;
        else held = axis.y > 0 ? ActionType.Up : ActionType.Down;
    }

    public void OnPointerUp(PointerEventData e) { if (pointer == e.pointerId) Release(); }
    void OnDisable() => Release();
    void OnApplicationFocus(bool focus) { if (!focus) Release(); }
    void Release()
    {
        held = null;
        pointer = null;
        if (knob) knob.anchoredPosition = Vector2.zero;
    }
}
