using UnityEngine;
using UnityEngine.UI;

public struct BattleLayout
{
    public readonly Rect field, left, right;
    public readonly bool stacked;
    readonly Rect bottom;

    public BattleLayout(Rect safe, float button)
    {
        float unit = Mathf.Min(safe.width, safe.height);
        float rail = Mathf.Ceil(Mathf.Max(116, unit * .17f, button + 6));
        float header = Mathf.Ceil(unit * .15f);
        float footer = button > 0 ? Mathf.Ceil(button + 12) : 0;
        float across = Mathf.Min(safe.width - 2 * rail, safe.height);
        float vertical = Mathf.Min(safe.width, safe.height - header - footer);
        stacked = vertical > across;
        float size = Mathf.Max(1, Mathf.Floor(stacked ? vertical : across));
        float y = stacked ? safe.center.y + (footer - header) / 2 : safe.center.y;
        field = new Rect(Mathf.Round(safe.center.x - size / 2), Mathf.Round(y - size / 2), size, size);
        bottom = Rect.MinMaxRect(safe.xMin, safe.yMin, safe.xMax, field.yMin);
        if (stacked)
        {
            left = new Rect(safe.xMin, safe.yMax - header, safe.width / 2, header);
            right = new Rect(safe.center.x, left.y, left.width, header);
        }
        else
        {
            left = Rect.MinMaxRect(safe.xMin, safe.yMin, field.xMin, safe.yMax);
            right = Rect.MinMaxRect(field.xMax, safe.yMin, safe.xMax, safe.yMax);
        }
    }

    public Rect Zone(bool lhs)
    {
        if (stacked) return new Rect(lhs ? bottom.xMin : bottom.center.x, bottom.yMin, bottom.width / 2, bottom.height);
        Rect rect = lhs ? left : right;
        rect.height *= .58f;
        return rect;
    }

    public static float ButtonSize(Rect safe, float ratio, float dpi)
    {
        float unit = Mathf.Min(safe.width, safe.height);
        float fit = Mathf.Clamp((safe.width / safe.height - .95f) / .8f, .72f, 1);
        float min = Mathf.Clamp(dpi * 9 / 25.4f, .14f * unit, .24f * unit);
        return Mathf.Round(Mathf.Clamp(unit * ratio * fit, min, .4f * unit));
    }
}

public sealed class MobileControls : MonoBehaviour
{
    const string Key = "touch.layout.v1";

    [System.Serializable]
    public class Settings
    {
        public bool pad;
        public float movement = .26f, fire = .235f, deadZone = .06f;
        public Vector2 left = new Vector2(.1f, .2f), right = new Vector2(.9f, .2f);

        public void Save()
        {
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(this));
            PlayerPrefs.Save();
        }

        public static Settings Load() => PlayerPrefs.HasKey(Key)
            ? JsonUtility.FromJson<Settings>(PlayerPrefs.GetString(Key)) ?? new Settings()
            : new Settings();
    }

    Settings settings;
    TankTouchControl stick, shot;
    Rect safe;

    public BattleLayout Layout { get; private set; }
    public bool Editing { get; private set; }
    public float DeadZone => settings.deadZone;

    public static Image Picture(string label, Transform parent, Sprite sprite = null)
    {
        var image = new GameObject(label, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        image.transform.SetParent(parent, false);
        image.sprite = sprite;
        if (sprite) sprite.texture.filterMode = FilterMode.Point;
        return image;
    }

    public static MobileControls Create(Sprite ring, Sprite handle, Sprite fire)
    {
        var root = new GameObject("Mobile controls", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
        var canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.pixelPerfect = true;
        canvas.sortingOrder = 100;
        var ui = root.AddComponent<MobileControls>();
        ui.stick = TankTouchControl.Create(ui, ring, handle);
        ui.shot = TankTouchControl.Create(ui, fire);
        ui.Refresh(Settings.Load());
        return ui;
    }

    public void Show(bool playing, bool paused, bool edit = false)
    {
        Editing = edit;
        gameObject.SetActive(playing && (!paused || edit));
        Refresh(Settings.Load());
    }

    public void Refresh(Settings config)
    {
        settings = config;
        safe = Screen.safeArea;
        float Size(float ratio) => BattleLayout.ButtonSize(safe, ratio, Screen.dpi);
        float a = Size(settings.movement);
        float b = Size(settings.fire);
        Layout = new BattleLayout(safe, Mathf.Max(a, b));
        stick.Configure(a, settings.pad);
        shot.Configure(b, false);
        stick.Rect.position = Clamp(stick, Rect.NormalizedToPoint(safe, settings.left));
        shot.Rect.position = Clamp(shot, Rect.NormalizedToPoint(safe, settings.right));
    }

    Vector2 Clamp(TankTouchControl control, Vector2 p)
    {
        Rect r = Layout.Zone((control == stick) == (settings.left.x <= settings.right.x));
        float m = control.Rect.sizeDelta.x / 2 + 2;
        return new Vector2(
            Mathf.Round(Mathf.Clamp(p.x, r.xMin + m, r.xMax - m)),
            Mathf.Round(Mathf.Clamp(p.y, r.yMin + m, r.yMax - m)));
    }

    public void Move(TankTouchControl control, Vector2 position)
    {
        control.Rect.position = Clamp(control, position);
        settings.left = Rect.PointToNormalized(safe, stick.Rect.position);
        settings.right = Rect.PointToNormalized(safe, shot.Rect.position);
    }

    public void Commit() => settings.Save();
}
