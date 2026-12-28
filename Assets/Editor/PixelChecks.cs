using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static GameConstants;

public static class PixelChecks
{
    static readonly string[] MenuPages = { "main", "settings", "controls", "levels", "lang", "pause", "confirm" };
    static readonly string[] OverviewPages = { "main", "settings", "levels", "score" };
    static readonly (int Width, int Height, int Cut)[] BattleSamples =
    {
        (1280, 720, 0), (960, 720, 0), (1600, 720, 64), (720, 1280, 0), (640, 360, 0)
    };
    static readonly Rect FullScreen = new Rect(0, 0, 1280, 720);
    const BindingFlags PrivateInstance = BindingFlags.NonPublic | BindingFlags.Instance;

    static void Check(bool ok, string detail)
    {
        if (!ok) throw new Exception(detail);
    }

    static void SetField(object target, string name, object value)
    {
        target.GetType().GetField(name, PrivateInstance).SetValue(target, value);
    }

    [MenuItem("Tools/Verify pixel interface")]
    public static void Run()
    {
        VerifyRules();
        VerifyLocalization();

        var ui = PixelCanvas.Create();
        var canvas = ui.GetComponent<Canvas>();
        Check(ui.Icons.cursorA && ui.Icons.cursorB && ui.Icons.player, "Missing player frames");
        foreach (EnemyTankType kind in Enum.GetValues(typeof(EnemyTankType)))
            Check(ui.Icons.Enemy(kind).texture.filterMode == FilterMode.Point, "Tank sprite filter");

        var camera = new GameObject("Capture", typeof(Camera)).GetComponent<Camera>();
        var target = new RenderTexture(1280, 720, 24);
        camera.targetTexture = target;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = Color.black;
        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        canvas.worldCamera = camera;
        canvas.planeDistance = 1;
        var shot = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        Directory.CreateDirectory("Logs/PixelCaps");
        var previousTarget = RenderTexture.active;

        void Resize(int w, int h)
        {
            RenderTexture.active = previousTarget;
            camera.targetTexture = null;
            UnityEngine.Object.DestroyImmediate(target);
            UnityEngine.Object.DestroyImmediate(shot);
            target = new RenderTexture(w, h, 24);
            camera.targetTexture = target;
            shot = new Texture2D(w, h, TextureFormat.RGB24, false);
        }

        void BeginView(string language, Rect area)
        {
            ui.Begin(language);
            ui.Fit(area);
        }

        void Capture(string language, string page)
        {
            ui.End();
            Canvas.ForceUpdateCanvases();
            camera.Render();
            RenderTexture.active = target;
            shot.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
            shot.Apply();
            File.WriteAllBytes("Logs/PixelCaps/" + language + "-" + page + ".png", shot.EncodeToPNG());
        }

        try
        {
            foreach (string lang in PixelLocalization.Languages)
            {
                var menu = new PixelMenu(ui);
                foreach (string page in MenuPages)
                {
                    BeginView(lang, FullScreen);
                    SetField(menu, "page", page);
                    if (page == "lang")
                    {
                        SetField(menu, "languagePage", PixelLocalization.CurrentPage);
                        SetField(menu, "selected", PixelLocalization.CurrentIndex % PixelLocalization.LanguagesPerPage);
                    }
                    menu.Draw();
                    Capture(lang, page);
                }

                var info = new GameInfo { PlayersCount = 1 };
                if (lang == "ru")
                {
                    BeginView(lang, FullScreen);
                    HUDController.DrawIntro(ui, 1);
                    Capture(lang, "intro");

                    var level = UnityEngine.Object.Instantiate(Resources.Load<GameObject>("Levels/1"), Vector3.zero, Quaternion.identity);
                    try
                    {
                        camera.orthographic = true;
                        foreach (var sample in BattleSamples)
                        {
                            var (w, h, cut) = sample;
                            Resize(w, h);
                            var area = new Rect(cut, 0, w - cut, h);
                            BeginView(lang, area);

                            int move = (int)BattleLayout.ButtonSize(area, .26f, 0);
                            int fire = (int)BattleLayout.ButtonSize(area, .235f, 0);
                            var layout = new BattleLayout(area, move);
                            Rect field = layout.field;
                            float scale = 28 * CELL_SIZE / field.height;
                            camera.orthographicSize = h * scale / 2;
                            camera.transform.position = new Vector3((w / 2 - field.center.x) * scale, (h / 2 - field.center.y) * scale, -30);

                            Rect pause = HUDController.DrawCounters(ui, layout, 3, 20, info, true);
                            Check(area.Contains(pause.center) && pause.xMax <= area.xMax && pause.yMax <= area.yMax &&
                                !pause.Overlaps(field) && !pause.Overlaps(layout.Zone(false)), "Pause position");

                            int tank = Mathf.RoundToInt(field.width / 18);
                            DrawPreviewSprite(ui, ui.Icons.player, field.center.x - field.width / 7, field.yMin + field.width * .106f, tank);
                            foreach (int n in new[] { -1, 0, 1 })
                                DrawPreviewSprite(ui, n == 0 ? ui.Icons.fast : ui.Icons.basic,
                                    field.center.x + n * field.width * 3 / 7, field.yMax - field.width / 14, tank);

                            Vector2 stick = ControlPosition(area, layout, true, move);
                            Vector2 shotButton = ControlPosition(area, layout, false, fire);
                            DrawPreviewSprite(ui, ControlSprite("StickRing"), stick.x, stick.y, move);
                            DrawPreviewSprite(ui, ControlSprite("StickKnob"), stick.x, stick.y, Mathf.RoundToInt(move * .4f));
                            DrawPreviewSprite(ui, ControlSprite("ShootButton"), shotButton.x, shotButton.y, fire);
                            Capture(lang, w == 1280 ? "hud" : "hud-" + w);
                        }
                    }
                    finally
                    {
                        UnityEngine.Object.DestroyImmediate(level);
                        Resize(1280, 720);
                    }
                }

                info.PlayerScores[0] = 20700;
                var stats = new PlayerKillsStatistic();
                stats.tanks[EnemyTankType.Power] = 7;
                stats.tanks[EnemyTankType.Armor] = 6;
                var score = new ScoreTally(info, new[] { stats }, 28300, 28300);
                SetField(score, "row", 4);
                BeginView(lang, FullScreen);
                score.Draw(ui);
                Capture(lang, "score");
                menu.Dispose();
            }

            foreach (var sample in BattleSamples)
            {
                var (w, h, cut) = sample;
                Resize(w, h);
                var sheet = new Texture2D(2 * w, 2 * h, TextureFormat.RGB24, false);
                var area = new Rect(cut, 0, w - cut, h);
                foreach (string lang in PixelLocalization.Languages)
                {
                    var menu = new PixelMenu(ui);
                    int cell = 0;
                    foreach (string page in OverviewPages)
                    {
                        ui.Begin(lang);
                        ui.Fit(area);
                        if (page == "score")
                        {
                            var game = new GameInfo { PlayersCount = 1 };
                            game.PlayerScores[0] = 20700;
                            var kills = new PlayerKillsStatistic();
                            kills.tanks[EnemyTankType.Power] = 7;
                            kills.tanks[EnemyTankType.Armor] = 6;
                            var tally = new ScoreTally(game, new[] { kills }, 28300, 28300);
                            SetField(tally, "row", 4);
                            tally.Draw(ui);
                        }
                        else
                        {
                            SetField(menu, "page", page);
                            menu.Draw();
                        }
                        ui.End();
                        Canvas.ForceUpdateCanvases();

                        foreach (RawImage image in ui.GetComponentsInChildren<RawImage>())
                        {
                            if (!image.enabled || !image.texture) continue;
                            Vector2 position = image.rectTransform.anchoredPosition;
                            Vector2 max = position + image.rectTransform.sizeDelta;
                            Check(position.x >= area.xMin && position.y >= area.yMin && max.x <= area.xMax && max.y <= area.yMax,
                                $"{lang} {page} {w} {position} {max}");
                        }

                        if (lang != "ru") continue;
                        camera.Render();
                        RenderTexture.active = target;
                        var source = new Rect(0, 0, w, h);
                        sheet.ReadPixels(source, cell % 2 * w, (1 - cell / 2) * h);
                        cell++;
                        if (w == 1280)
                        {
                            shot.ReadPixels(source, 0, 0);
                            shot.Apply();
                            File.WriteAllBytes("Logs/PixelCaps/ru-" + page + ".png", shot.EncodeToPNG());
                        }
                    }
                    menu.Dispose();
                }
                sheet.Apply();
                File.WriteAllBytes($"Logs/PixelCaps/screens-{w}.png", sheet.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(sheet);
            }
        }
        finally
        {
            RenderTexture.active = previousTarget;
            camera.targetTexture = null;
            UnityEngine.Object.DestroyImmediate(camera.gameObject);
            UnityEngine.Object.DestroyImmediate(target);
            UnityEngine.Object.DestroyImmediate(shot);
            UnityEngine.Object.DestroyImmediate(ui.gameObject);
        }
        Debug.Log("Pixel checks passed");
    }

    static void VerifyRules()
    {
        Check(7 * GameProgress.Points(EnemyTankType.Power) + 6 * GameProgress.Points(EnemyTankType.Armor) == 4500, "score");
        foreach (int width in new[] { 960, 1280, 1600 })
        foreach (float ratio in new[] { .16f, .26f, .4f })
        {
            var layout = new BattleLayout(new Rect(30, 8, width, 720), 720 * ratio);
            foreach (bool left in new[] { true, false })
                Check(!layout.Zone(left).Overlaps(layout.field) && layout.Zone(left).width >= 720 * ratio, "control bounds");
        }
    }

    static void VerifyLocalization()
    {
        const string headerPrefix = "# languages: ";
        string[] lines = File.ReadAllLines("Tools/Pixel/labels.txt");
        Check(lines.Length > 1 && lines[0].StartsWith(headerPrefix), "labels.txt language header is missing");
        string[] codes = lines[0].Substring(headerPrefix.Length).Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
        Check(codes.SequenceEqual(PixelLocalization.Languages), "PixelLocalization.Languages differs from labels.txt");
        int listed = 0;
        for (int page = 0; page < PixelLocalization.PageCount; page++)
            listed += PixelLocalization.CountOnPage(page);
        Check(listed == codes.Length, "Language pages do not match the language list");
        Check(PixelLocalization.CountOnPage(PixelLocalization.PageCount - 1) > 0, "Last language page is empty");

        var expectedKeys = new HashSet<string>();
        foreach (string line in lines.Skip(1))
        {
            string[] columns = line.Split('|');
            Check(columns.Length == codes.Length + 1, "Malformed labels.txt row: " + line);
            Check(expectedKeys.Add(columns[0]), "Duplicate or reserved label key: " + columns[0]);
        }

        HashSet<string> common = IndexKeys("common");
        foreach (string code in codes)
        {
            Check(PixelLocalization.IsSupported(code), "Unsupported language in labels.txt: " + code);
            Check(IndexKeys(code).SetEquals(expectedKeys), "Atlas labels differ from labels.txt for " + code);
            Check(common.Contains(PixelLocalization.LabelKey(code)), "Missing native language name for " + code);
        }
        Check(PixelLocalization.Resolve("xx") == PixelLocalization.DefaultLanguage, "Unknown language must fall back to the default");
        Check(PixelLocalization.Resolve(codes[0]) == codes[0], "Known language was rejected");
        Check(!PixelLocalization.SetLanguage("xx"), "Unknown language must be rejected");
        Check(!PixelLocalization.SetLanguage(null), "Null language must be rejected");
        Check(PixelLocalization.Languages.All(code => PixelLocalization.IsSupported(code)), "Supported language was rejected");
    }

    static HashSet<string> IndexKeys(string atlas)
    {
        TextAsset index = Resources.Load<TextAsset>("Pixel/" + atlas + "Index");
        Check(index != null, "Missing pixel atlas index: " + atlas);
        return new HashSet<string>(index.text
            .Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
            .Select(line => line.Split(' ')[0]));
    }

    static void DrawPreviewSprite(PixelCanvas ui, Sprite sprite, float x, float y, int size)
    {
        sprite.texture.filterMode = FilterMode.Point;
        ui.Tank(x, y, size, sprite);
    }

    static Sprite ControlSprite(string key)
    {
        return AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/UI/" + key + ".png");
    }

    static Vector2 ControlPosition(Rect area, BattleLayout layout, bool left, int size)
    {
        Rect zone = layout.Zone(left);
        float margin = size / 2f + 2;
        Vector2 point = Rect.NormalizedToPoint(area, new Vector2(left ? .1f : .9f, .2f));
        return new Vector2(
            Mathf.Clamp(point.x, zone.xMin + margin, zone.xMax - margin),
            Mathf.Clamp(point.y, zone.yMin + margin, zone.yMax - margin));
    }
}
