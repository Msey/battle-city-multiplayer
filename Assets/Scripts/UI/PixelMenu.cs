using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using static GameConstants;
using static PixelCanvas;

public sealed class PixelMenu
{
    const string PageMain = "main";
    const string PageLevels = "levels";
    const string PagePause = "pause";
    const string PageConfirm = "confirm";
    const string PageLanguage = "lang";
    const string PageSettings = "settings";
    const string PageControls = "controls";
    const string PageDrag = "drag";
    const string PageKeys = "keys";

    static readonly string[] KeyLabels = { "A", "B", "L", "R", "U", "D", "II" };

    readonly PixelCanvas ui;
    readonly MobileControls mobile;
    readonly bool battle;
    readonly Stack<(string Page, int Selected)> history = new Stack<(string Page, int Selected)>();

    string page;
    string displayPage;
    int selected;
    int displaySelected;
    int index;
    int count;
    int stage;
    int languagePage;
    bool accept;
    bool back;
    bool blocked;
    bool waiting;
    Action pending;
    MobileControls.Settings prefs;
    Texture2D preview;
    int previewStage = -1;

    public PixelMenu(PixelCanvas canvas, bool inBattle = false, MobileControls touch = null)
    {
        ui = canvas;
        battle = inBattle;
        mobile = touch;
        page = battle ? PagePause : PageMain;
        prefs = MobileControls.Settings.Load();
        stage = Math.Min(GameProgress.Completed, LEVELS_COUNT - 1);
        languagePage = PixelLocalization.CurrentPage;
    }

    public void Dispose()
    {
        if (preview != null)
        {
            PixelAtlas.DestroyTexture(preview);
            preview = null;
        }
        if (waiting && InputPlayerManager.s_Instance != null) InputPlayerManager.s_Instance.CancelBinding();
    }

    int Scale => ui.scale;

    void Label(string key, int x, int y, int width, int height, Color color)
    {
        ui.Label(key, ui.cx + x * Scale, ui.RowY(y), width * Scale, height * Scale, color);
    }

    void Value(string value, int x, int y, int width, Color color)
    {
        ui.Text(value, ui.cx + x * Scale, ui.RowY(y), width * Scale, 18 * Scale, color);
    }

    bool Row(string key, int y, string value = null, bool enabled = true, int x = 0, int width = 384, bool highlighted = false)
    {
        bool focus = index++ == displaySelected;
        bool valueRow = key.StartsWith("#");
        if (displayPage == PageMain || displayPage == PageSettings || displayPage == PageLevels)
            width = Mathf.Min(width, Mathf.FloorToInt(ui.safe.width / Scale) - 8);

        int px = ui.cx + x * Scale;
        int py = ui.RowY(y);
        float hitHeight = 34 * ui.RowPitch;
        var rect = new Rect(px - width * Scale / 2, py - hitHeight / 2, width * Scale, hitHeight);
        bool tap = enabled && Tap(rect);
        bool down = Mouse.current?.leftButton.isPressed == true && rect.Contains(Mouse.current.position.ReadValue());
        if (down)
        {
            py -= Scale;
            y--;
        }

        if (focus && !valueRow)
            ui.Tank(px - (displayPage == PageMain ? 130 : width / 2 - 16) * Scale, py, 24 * Scale, ui.Icons.Cursor);

        Color ink = !enabled ? Edge : down ? Gold : highlighted ? Mint : valueRow && focus ? Gold : Color.white;
        if (valueRow) Value(key.Substring(1), x, y, width - 48, ink);
        else Label(key, x + (value == null ? 0 : -20), y, width - (value == null ? 50 : 82), 29, ink);
        if (value != null)
            Value(value, x + width / 2 - (displayPage == PageSettings ? 20 : 42), y, 88, enabled ? Mint : Edge);

        return enabled && (tap || focus && accept);
    }

    public void Draw()
    {
        ReadInput();
        if (back)
        {
            count = 0;
            Return();
            return;
        }
        if (page == PageMain || page == PageLevels || page == PageSettings) ui.Fit(ui.safe, 352);

        // Layout and focus stay on one page for the whole frame even if an action changes the page.
        displayPage = page;
        displaySelected = selected;
        index = 0;

        ui.Box(ui.cx, ui.cy, 2 * Mathf.Max(Screen.width, ui.safe.width), 2 * Mathf.Max(Screen.height, ui.safe.height), Color.black);
        if (displayPage != PageMain && displayPage != PageLevels && displayPage != PageDrag)
            Label(displayPage == PageLanguage ? "language" : displayPage, 0, 151, Mathf.Min(430, Mathf.FloorToInt(ui.safe.width / Scale) - 24), 36, Red);

        switch (displayPage)
        {
            case PageMain:
                DrawMainPage();
                break;
            case PageLevels:
                DrawLevelsPage();
                break;
            case PagePause:
                DrawPausePage();
                break;
            case PageConfirm:
                DrawConfirmPage();
                break;
            case PageLanguage:
                DrawLanguagePage();
                break;
            case PageSettings:
                DrawSettingsPage();
                break;
            case PageControls:
                DrawControlsPage();
                break;
            case PageDrag:
                DrawDragPage();
                break;
            case PageKeys:
                DrawKeysPage();
                break;
        }

        count = displayPage == page ? index : 0;
    }

    void ReadInput()
    {
        var keyboard = Keyboard.current;
        var gamepad = Gamepad.current;
        blocked = waiting;
        if (waiting && !InputPlayerManager.s_Instance.Listening) waiting = false;

        accept = !blocked && (keyboard?.enterKey.wasPressedThisFrame == true || keyboard?.spaceKey.wasPressedThisFrame == true ||
            gamepad?.buttonSouth.wasPressedThisFrame == true || gamepad?.startButton.wasPressedThisFrame == true);
        back = !blocked && (keyboard?.escapeKey.wasPressedThisFrame == true || gamepad?.buttonEast.wasPressedThisFrame == true);

        int delta = keyboard?.downArrowKey.wasPressedThisFrame == true || gamepad?.dpad.down.wasPressedThisFrame == true ? 1 :
            keyboard?.upArrowKey.wasPressedThisFrame == true || gamepad?.dpad.up.wasPressedThisFrame == true ? -1 : 0;
        if (!blocked && count > 0) selected = (selected + count + delta) % count;
    }

    void DrawMainPage()
    {
        Label("best", -58, 144, 222, 27, Red);
        Value(GameProgress.BestScore.ToString("D6"), 110, 144, 116, Gold);

        int logoWidth = Mathf.Min(440, Mathf.FloorToInt(ui.safe.width / Scale) - 32);
        Label("logo", 0, 81, logoWidth, 34, Red);
        Label("logo", 0, 83, logoWidth, 34, Gold);

        int y = GameProgress.Completed > 0 && GameProgress.Completed < LEVELS_COUNT ? 12 : -6;
        if (GameProgress.Completed > 0 && GameProgress.Completed < LEVELS_COUNT)
        {
            if (Row("resume", y)) Start(1, GameProgress.Completed);
            y -= 43;
        }
        if (Row("new", y)) Start(1, 0);
        if (Row("levels", y - 43)) Open(PageLevels);
        if (Row("settings", y - 86)) Open(PageSettings);
    }

    void DrawLevelsPage()
    {
        Label("stage", -54, 152, 200, 30, Red);
        Value((stage + 1) + "/" + LEVELS_COUNT, 84, 152, 125, Gold);
        Preview();

        int arrow = Mathf.Min(160, Mathf.FloorToInt(ui.safe.width / (2 * Scale)) - 36);
        if (Row("#-", 44, null, stage > 0, -arrow, 68)) stage--;
        if (Row("#+", 44, null, stage < LEVELS_COUNT - 1, arrow, 68)) stage++;

        bool unlocked = GameProgress.IsUnlocked(stage);
        string marker = stage < GameProgress.Completed ? "+" : unlocked ? null : "/";
        if (Row("new", -78, marker, unlocked)) Start(1, stage);
        if (Row("back", -122)) Return();
    }

    void DrawPausePage()
    {
        if (Row("resume", 90)) Return();
        if (Row("settings", 42)) Open(PageSettings);
        if (Row("retry", -6))
        {
            pending = Restart;
            Open(PageConfirm);
        }
        if (Row("menu", -54))
        {
            pending = Exit;
            Open(PageConfirm);
        }
    }

    void DrawConfirmPage()
    {
        if (Row("back", 28)) Return();
        if (Row("yes", -24)) pending?.Invoke();
    }

    void DrawLanguagePage()
    {
        int first = languagePage * PixelLocalization.LanguagesPerPage;
        int countOnPage = PixelLocalization.CountOnPage(languagePage);
        string chosen = null;
        for (int i = 0; i < countOnPage; i++)
        {
            string code = PixelLocalization.Languages[first + i];
            bool current = code == PixelLocalization.CurrentLanguage;
            if (Row(PixelLocalization.LabelKey(code), 109 - i * 36, null, true, 0, 384, current)) chosen = code;
        }

        bool pageRow = false;
        if (PixelLocalization.PageCount > 1)
        {
            string pageCounter = "#" + (languagePage + 1) + "/" + PixelLocalization.PageCount;
            pageRow = Row(pageCounter, -145, null, true, -108, 140);
        }
        bool backRow = Row("back", -145, null, true, 84, 224);

        if (chosen != null)
        {
            PixelLocalization.SetLanguage(chosen);
            Return();
        }
        else if (pageRow)
        {
            languagePage = (languagePage + 1) % PixelLocalization.PageCount;
            selected = PixelLocalization.CountOnPage(languagePage);
        }
        else if (backRow)
        {
            Return();
        }
    }

    void DrawSettingsPage()
    {
        if (Row("language", 108)) Open(PageLanguage);
        if (Row("sound", 70, PixelSettings.Sound ? "+" : "-"))
            PixelSettings.Sound = !PixelSettings.Sound;
        if (Row(prefs.pad ? "pad" : "stick", 32))
        {
            prefs.pad = !prefs.pad;
            Apply();
        }
        if (Row("fast", -6, PixelSettings.FastTally ? "+" : "-"))
            PixelSettings.FastTally = !PixelSettings.FastTally;
        if (Row("controls", -44)) Open(PageControls);
        if (Row("keys", -82)) Open(PageKeys);
        if (Row("back", -120)) Return();
    }

    void DrawControlsPage()
    {
        if (Row("move", 108, Percent(prefs.movement)))
        {
            prefs.movement = Next(prefs.movement);
            Apply();
        }
        if (Row("fire", 70, Percent(prefs.fire)))
        {
            prefs.fire = Next(prefs.fire);
            Apply();
        }
        if (Row("dead", 32, Percent(prefs.deadZone), !prefs.pad))
        {
            prefs.deadZone = prefs.deadZone < .05f ? .06f : prefs.deadZone < .09f ? .12f : .03f;
            Apply();
        }
        if (Row("swap", -6))
        {
            (prefs.left, prefs.right) = (prefs.right, prefs.left);
            Apply();
        }
        if (Row("reset", -44))
        {
            prefs = new MobileControls.Settings();
            Apply();
        }
        if (mobile != null && Row("drag", -82)) Open(PageDrag);
        if (Row("back", -130)) Return();
    }

    void DrawDragPage()
    {
        Label("drag", 0, 142, 400, 36, Gold);
        if (Row("back", 92)) Return();
    }

    void DrawKeysPage()
    {
        Label("controls", 0, 112, 320, 28, Gold);
        var input = InputPlayerManager.s_Instance;
        for (int i = 0; i < KeyLabels.Length; i++)
        {
            var action = (InputPlayerManager.ActionType)i;
            string path = input.GetPlayerActionCode(0, action).Replace("pad/", "").Replace("button", "");
            string key = i < 2 ? "fire" : i == 6 ? "pause" : "move";
            if (Row(key, 78 - i * 34, null, true, -107, 214) && !blocked)
            {
                input.BindPlayerKeyCode(0, action);
                waiting = true;
                selected = i;
            }
            Value(KeyLabels[i], -15, 78 - i * 34, 30, Mint);
            Value(waiting && selected == i ? "..." : path, 111, 78 - i * 34, 202, Gold);
        }
        if (Row("back", -143)) Return();
    }

    void Open(string next)
    {
        history.Push((page, selected));
        page = next;
        selected = 0;
        if (page == PageLanguage)
        {
            languagePage = PixelLocalization.CurrentPage;
            selected = PixelLocalization.CurrentIndex % PixelLocalization.LanguagesPerPage;
        }
        if (page == PageDrag && mobile != null) mobile.Show(true, true, true);
    }

    void Return()
    {
        if (page == PageDrag)
        {
            mobile.Commit();
            mobile.Show(true, true);
            prefs = MobileControls.Settings.Load();
        }
        if (history.Count > 0)
        {
            (page, selected) = history.Pop();
        }
        else if (battle)
        {
            ClassicGameManager.s_Instance.PauseGame();
        }
        else
        {
            Application.Quit();
        }
    }

    static string Percent(float value)
    {
        return Mathf.RoundToInt(value * 100) + "%";
    }

    static float Next(float value)
    {
        return value >= .39f ? .16f : Mathf.Min(.4f, value + .04f);
    }

    void Apply()
    {
        prefs.Save();
        if (mobile != null) mobile.Refresh(prefs);
    }

    public static void Start(int players, int level)
    {
        Time.timeScale = 1;
        var manager = LevelsManager.s_Instance;
        manager.CurrentGameInfo = new GameInfo { PlayersCount = players, CurrentStage = level };
        manager.StartGame();
    }

    public static void Restart()
    {
        var info = LevelsManager.s_Instance.CurrentGameInfo;
        Start(info.PlayersCount, info.CurrentStage);
    }

    public static void Exit()
    {
        Time.timeScale = 1;
        LevelsManager.s_Instance.OpenMainMenu();
    }

    void Preview()
    {
        if (stage != previewStage)
        {
            if (preview != null) PixelAtlas.DestroyTexture(preview);
            previewStage = stage;
            var level = Resources.Load<GameObject>("Levels/" + (stage + 1));
            var map = level != null ? level.transform.Find("Tilemap") : null;
            preview = new Texture2D(28, 28, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            preview.SetPixels(new Color[784]);
            if (map != null)
            {
                foreach (Transform cell in map)
                {
                    var position = cell.localPosition;
                    int x = Mathf.FloorToInt(position.x + 14);
                    int y = Mathf.FloorToInt(position.y + 14);
                    if (x < 0 || x >= 28 || y < 0 || y >= 28) continue;
                    preview.SetPixel(x, y,
                        cell.name.Contains("Brick") ? Red : cell.name.Contains("Forest") ? Mint : Edge);
                }
            }
            preview.Apply();
        }

        int size = 28 * Mathf.FloorToInt(Mathf.Min(178 * ui.RowPitch, ui.safe.width - 156 * Scale) / 28);
        ui.Box(ui.cx, ui.RowY(44), size + 6 * Scale, size + 6 * Scale, Panel);
        ui.Box(ui.cx, ui.RowY(44), size, size, Color.white, preview, new Rect(0, 0, 1, 1));
    }
}
