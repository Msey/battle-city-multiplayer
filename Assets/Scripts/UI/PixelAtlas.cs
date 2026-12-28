using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

// Pre-rendered label atlas produced by Tools/Pixel/build.cjs.
// Index rectangles use pixel coordinates with the origin at the top-left corner.
internal sealed class PixelAtlas
{
    const string ResourceFolder = "Pixel/";
    const string LanguageKeyPrefix = "lang.";

    readonly Dictionary<string, Rect> rects = new Dictionary<string, Rect>();
    readonly Dictionary<char, Rect> glyphs = new Dictionary<char, Rect>();

    public Texture2D Texture { get; private set; }

    public PixelAtlas(string name)
    {
        string path = ResourceFolder + name;
        TextAsset index = Resources.Load<TextAsset>(path + "Index");
        TextAsset image = Resources.Load<TextAsset>(path);
        if (index == null || image == null)
            throw new InvalidOperationException("Missing pixel atlas resources at Resources/" + path + ".");

        ParseIndex(index.text);

        Texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        if (!Texture.LoadImage(image.bytes, true))
        {
            DestroyTexture(Texture);
            Texture = null;
            throw new InvalidOperationException("Could not decode pixel atlas image at Resources/" + path + ".");
        }
        Texture.filterMode = FilterMode.Point;
        Texture.wrapMode = TextureWrapMode.Clamp;
    }

    public static string LanguageKey(string code)
    {
        return LanguageKeyPrefix + code;
    }

    public static void DestroyTexture(Texture2D texture)
    {
        if (texture == null) return;
        if (Application.isPlaying) UnityEngine.Object.Destroy(texture);
        else UnityEngine.Object.DestroyImmediate(texture);
    }

    public bool TryGet(string key, out Rect rect)
    {
        return rects.TryGetValue(key, out rect);
    }

    public bool TryGetGlyph(char glyph, out Rect rect)
    {
        return glyphs.TryGetValue(glyph, out rect);
    }

    void ParseIndex(string text)
    {
        string[] lines = text.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
        foreach (string line in lines)
        {
            string[] parts = line.Split(' ');
            if (parts.Length != 5)
                throw new InvalidOperationException("Malformed pixel atlas index line: \"" + line + "\".");

            var rect = new Rect(
                int.Parse(parts[1], CultureInfo.InvariantCulture),
                int.Parse(parts[2], CultureInfo.InvariantCulture),
                int.Parse(parts[3], CultureInfo.InvariantCulture),
                int.Parse(parts[4], CultureInfo.InvariantCulture));
            rects.Add(parts[0], rect);
            if (parts[0].Length == 1) glyphs.Add(parts[0][0], rect);
        }
    }
}
