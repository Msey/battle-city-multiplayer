using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Pooled immediate-mode canvas built from pre-rendered pixel atlases.
// Coordinates are native screen pixels; atlas rectangles use top-left coordinates.
public sealed class PixelCanvas : MonoBehaviour
{
    const int GlyphSize = 16;
    const int GlyphAdvance = 16;

    public static readonly Color Gold = new Color32(255, 208, 64, 255);
    public static readonly Color Red = new Color32(245, 35, 32, 255);
    public static readonly Color Ink = new Color32(0, 0, 0, 255);
    public static readonly Color Panel = new Color32(31, 40, 61, 255);
    public static readonly Color Edge = new Color32(84, 106, 135, 255);
    public static readonly Color Mint = new Color32(92, 233, 193, 255);

    readonly List<RawImage> pool = new List<RawImage>();
    readonly HashSet<string> reportedMissingLabels = new HashSet<string>();

    PixelAtlas common;
    PixelAtlas local;
    string code;
    int used;
    Texture2D counterIcons;

    public int scale;
    public int cx;
    public int cy;
    public Rect safe;
    public TankIcons Icons { get; private set; }

    public static PixelCanvas Create()
    {
        var gameObject = new GameObject("Pixel UI", typeof(RectTransform), typeof(Canvas));
        var canvas = gameObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.pixelPerfect = true;
        canvas.sortingOrder = 90;

        var ui = gameObject.AddComponent<PixelCanvas>();
        ui.common = new PixelAtlas("common");
        ui.Icons = Resources.Load<TankIcons>("Pixel/TankIcons");
        return ui;
    }

    void OnDestroy()
    {
        PixelAtlas.DestroyTexture(counterIcons);
        if (common != null) PixelAtlas.DestroyTexture(common.Texture);
        if (local != null) PixelAtlas.DestroyTexture(local.Texture);
    }

    // Scale artwork in whole pixels and fit the reference layout into the safe area.
    public void Fit(Rect area, int referenceWidth = 470)
    {
        safe = area;
        cx = Mathf.RoundToInt(area.center.x);
        cy = Mathf.RoundToInt(area.center.y);
        scale = Mathf.Max(1, Mathf.FloorToInt(Mathf.Min(area.width / referenceWidth, area.height / 360f)));
    }

    // Distribute spare height between rows instead of leaving a gap.
    public float RowPitch => Mathf.Min(safe.height / 360f, scale * (safe.height > safe.width ? 1.65f : 1.18f));

    public int RowY(float y)
    {
        return cy + Mathf.RoundToInt(y * RowPitch);
    }

    public void Begin(string language = null)
    {
        used = 0;
        Fit(Screen.safeArea);

        string resolved = PixelLocalization.Resolve(language ?? PixelLocalization.CurrentLanguage);
        if (resolved == code) return;
        if (local != null) PixelAtlas.DestroyTexture(local.Texture);
        local = new PixelAtlas(resolved);
        code = resolved;
    }

    public void End()
    {
        for (int i = used; i < pool.Count; i++) pool[i].enabled = false;
    }

    public void Box(float x, float y, float width, float height, Color color, Texture texture = null, Rect uv = default)
    {
        RawImage image = AcquireImage();
        image.texture = texture;
        image.uvRect = texture != null ? uv : new Rect(0, 0, 1, 1);
        image.color = color;
        image.rectTransform.sizeDelta = new Vector2(Mathf.Round(width), Mathf.Round(height));
        image.rectTransform.anchoredPosition = new Vector2(Mathf.Round(x - width / 2), Mathf.Round(y - height / 2));
    }

    RawImage AcquireImage()
    {
        if (used < pool.Count)
        {
            RawImage existing = pool[used++];
            existing.enabled = true;
            return existing;
        }

        var gameObject = new GameObject("Pixel", typeof(RectTransform), typeof(RawImage));
        gameObject.transform.SetParent(transform, false);
        var image = gameObject.GetComponent<RawImage>();
        image.raycastTarget = false;
        image.rectTransform.anchorMin = Vector2.zero;
        image.rectTransform.anchorMax = Vector2.zero;
        image.rectTransform.pivot = Vector2.zero;
        pool.Add(image);
        used++;
        return image;
    }

    public Vector2 LabelSize(string key)
    {
        return TryResolveLabel(key, out _, out Rect rect) ? rect.size : Vector2.zero;
    }

    public void Label(string key, float x, float y, float width, float height, Color color)
    {
        if (!TryResolveLabel(key, out PixelAtlas atlas, out Rect rect)) return;

        int size = Mathf.Max(1, Mathf.FloorToInt(Mathf.Min(width / rect.width, height / rect.height)));
        if (height <= 30 * scale) size = Mathf.Min(scale, size);
        DrawSprite(atlas.Texture, rect, x, y, rect.width * size, rect.height * size, color);
    }

    public void Text(string value, float x, float y, float width, float height, Color color)
    {
        if (string.IsNullOrEmpty(value)) return;

        int size = Mathf.Max(1, Mathf.FloorToInt(Mathf.Min(width / (GlyphAdvance * value.Length), height / GlyphSize)));
        x -= GlyphAdvance * size * (value.Length - 1) * 0.5f;
        foreach (char character in value.ToUpperInvariant())
        {
            if (character != ' ')
            {
                if (!common.TryGetGlyph(character, out Rect rect) && !common.TryGetGlyph('?', out rect)) continue;
                DrawSprite(common.Texture, rect, x, y, rect.width * size, rect.height * size, color);
            }
            x += GlyphAdvance * size;
        }
    }

    bool TryResolveLabel(string key, out PixelAtlas atlas, out Rect rect)
    {
        if (local != null && local.TryGet(key, out rect))
        {
            atlas = local;
            return true;
        }
        if (common.TryGet(key, out rect))
        {
            atlas = common;
            return true;
        }

        atlas = null;
        rect = default;
        if (reportedMissingLabels.Add(key))
            Debug.LogWarning("Missing pixel label: " + key);
        return false;
    }

    void DrawSprite(Texture2D texture, Rect source, float x, float y, float width, float height, Color color)
    {
        var uv = new Rect(
            source.x / texture.width,
            1f - source.yMax / texture.height,
            source.width / texture.width,
            source.height / texture.height);
        Box(x, y, width, height, color, texture, uv);
    }

    static Texture2D CreateCounterIcons()
    {
        // Two 12 x 12 masks: player heart and enemy skull. Rows run from top to bottom.
        string[] rows =
        {
            "...............ssssss...",
            "..rrr..rrr....swwwwwws..",
            ".rhhhrrhhhr..swwwwwwwws.",
            "rhwwhrrhhrhr.swwwwwwwws.",
            "rhwhrrrrrrrd.swwwwwwwws.",
            "rhhrrrrrrrdd.s...ww...s.",
            ".rrrrrrrrdd..s...ww...s.",
            "..rrrrrrdd...swww..wwws.",
            "...rrrrdd.....swwwwwws..",
            "....rrdd......sw.ww.ws..",
            ".....dd.......sw.ww.ws..",
            "........................"
        };
        var texture = new Texture2D(24, 12, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp
        };
        for (int y = 0; y < 12; y++)
        {
            for (int x = 0; x < 24; x++)
            {
                texture.SetPixel(x, 11 - y, rows[y][x] switch
                {
                    'r' => new Color32(246, 39, 52, 255),
                    'h' => new Color32(255, 111, 100, 255),
                    'd' => new Color32(165, 20, 45, 255),
                    's' => new Color32(118, 159, 199, 255),
                    'w' => new Color32(235, 247, 255, 255),
                    _ => Color.clear
                });
            }
        }
        texture.Apply(false, true);
        return texture;
    }

    public void CounterIcon(float x, float y, int pixelSize, bool enemy)
    {
        if (counterIcons == null) counterIcons = CreateCounterIcons();
        Box(x, y, 12 * pixelSize, 12 * pixelSize, Color.white, counterIcons, new Rect(enemy ? .5f : 0, 0, .5f, 1));
    }

    public void Tank(float x, float y, int size, Sprite sprite)
    {
        Texture2D texture = sprite.texture;
        Rect rect = sprite.rect;
        Box(x, y, size, size, Color.white, texture,
            new Rect(rect.x / texture.width, rect.y / texture.height, rect.width / texture.width, rect.height / texture.height));
    }

    public static bool Tap(Rect rect)
    {
        var mouse = Mouse.current;
        if (mouse != null && mouse.leftButton.wasReleasedThisFrame && rect.Contains(mouse.position.ReadValue())) return true;

        var touchscreen = Touchscreen.current;
        if (touchscreen == null) return false;
        foreach (var touch in touchscreen.touches)
            if (touch.press.wasReleasedThisFrame && rect.Contains(touch.position.ReadValue())) return true;
        return false;
    }
}
