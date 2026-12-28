using UnityEngine;
using UnityEngine.InputSystem;
using static GameConstants;
using static PixelCanvas;

public class HUDController : MonoBehaviour
{
    public GameObject notStartedCanvas, inGameCanvas, finishedCanvas, pausePanel;
    [SerializeField] Sprite stickRing, stickKnob, shootButton;
#if UNITY_EDITOR
    [SerializeField] bool previewTouchControls = true;
#endif

    MobileControls mobile;
    PixelCanvas ui;
    PixelMenu menu;
    Camera world;
    Rect safe;
    int oldBest;
    ScoreTally tally;

    ClassicGameManager Game => ClassicGameManager.s_Instance;
    GameInfo Info => LevelsManager.s_Instance.CurrentGameInfo;

    void Awake()
    {
        notStartedCanvas.SetActive(false);
        inGameCanvas.SetActive(false);
        finishedCanvas.SetActive(false);
        pausePanel.SetActive(false);
        oldBest = GameProgress.BestScore;
        ui = PixelCanvas.Create();
        world = Camera.main;

        bool touch = Application.isMobilePlatform || Touchscreen.current != null;
#if UNITY_EDITOR
        touch = previewTouchControls;
#endif
        if (touch)
        {
            mobile = MobileControls.Create(stickRing, stickKnob, shootButton);
            mobile.Show(false, false);
        }
    }

    void OnDestroy()
    {
        menu?.Dispose();
    }

    void OnApplicationFocus(bool focus)
    {
        if (!focus) Pause();
    }

    void OnApplicationPause(bool paused)
    {
        if (paused) Pause();
    }

    void Pause()
    {
        if (ClassicGameManager.s_InstanceExists && Game.GameState == GameState.Started && !Game.IsPaused) Game.PauseGame();
    }

    void LateUpdate()
    {
        ui.Begin();
        Draw();
        ui.End();
    }

    void Draw()
    {
        var state = Game.GameState;
        if (Game.IsPaused)
        {
            if (menu == null)
            {
                if (mobile != null) mobile.Show(true, true);
                menu = new PixelMenu(ui, true, mobile);
            }
            menu.Draw();
            return;
        }
        if (menu != null)
        {
            menu.Dispose();
            menu = null;
        }

        bool playing = state == GameState.Started;
        bool showControls = Game.CanControlTanks;
        if (mobile != null && (mobile.gameObject.activeSelf != showControls || safe != ui.safe))
            mobile.Show(showControls, false);
        safe = ui.safe;
        int s = ui.scale;

        if (state == GameState.Finished)
        {
            if (tally == null) tally = new ScoreTally(Info, Game.PlayersStatistic, oldBest, GameProgress.BestScore);
            tally.Draw(ui);
            return;
        }
        if (state == GameState.Loading || state == GameState.NotStarted)
        {
            DrawIntro(ui, Info.CurrentStage + 1);
            return;
        }

        var layout = mobile != null ? mobile.Layout : new BattleLayout(safe, 0);
        Rect field = layout.field;
        world.pixelRect = field;
        world.orthographicSize = 14 * CELL_SIZE;
        Rect pause = DrawCounters(ui, layout, Game.GetTotalLives(), Game.RemainingEnemies, Info, playing);
        if (playing)
        {
            if (Tap(pause) || Keyboard.current?.escapeKey.wasPressedThisFrame == true ||
                InputPlayerManager.s_Instance.AnyPlayerActionWasPressed(InputPlayerManager.ActionType.Start)) Pause();
        }
        else if (Game.IsEagleDestroyed || Game.ActivePlayerTanks.Count == 0)
        {
            ui.Label("lost", ui.cx, ui.cy, field.width, 54 * s, Red);
        }
    }

    public static void DrawIntro(PixelCanvas ui, int stage)
    {
        ui.Box(ui.cx, ui.cy, 2 * Mathf.Max(Screen.width, ui.safe.width), 2 * Mathf.Max(Screen.height, ui.safe.height), Ink);
        string number = stage.ToString("00");
        Vector2 label = ui.LabelSize("stage");
        int s = Mathf.Max(1, Mathf.Min(ui.scale, Mathf.FloorToInt(ui.safe.width * .72f / (label.x + 16 * number.Length + 16))));
        float separation = (16 + 16 * number.Length) * s;
        ui.Label("stage", ui.cx - separation / 2, ui.cy, label.x * s, label.y * s, Color.white);
        ui.Text(number, ui.cx + (label.x + 16) * s / 2, ui.cy, 16 * s * number.Length, 16 * s, Gold);
    }

    public static Rect DrawCounters(PixelCanvas ui, BattleLayout layout, int lives, int enemies, GameInfo info, bool playing)
    {
        Rect safe = ui.safe;
        Rect field = layout.field;
        float unit = Mathf.Min(safe.width, safe.height);
        float margin = Mathf.Round(unit * .018f);
        float side = Mathf.Min(layout.left.width, layout.right.width);
        float width = side - 2 * margin;
        int s = Mathf.Max(1, Mathf.FloorToInt(Mathf.Min(unit / 320, width / 112)));
        int icon = Mathf.Max(1, Mathf.RoundToInt(unit / 280));
        float size = Mathf.Round(unit * .12f);
        float inset = Mathf.Round(unit * .008f);
        var pause = new Rect(safe.xMax - inset - size, safe.yMax - inset - size, size, size);

        // Mask every area outside the camera, including cutouts and letterboxing.
        float screenW = Mathf.Max(Screen.width, safe.xMax);
        float screenH = Mathf.Max(Screen.height, safe.yMax);
        ui.Box(field.xMin / 2, screenH / 2, field.xMin, screenH, Ink);
        ui.Box((field.xMax + screenW) / 2, screenH / 2, screenW - field.xMax, screenH, Ink);
        ui.Box(field.center.x, field.yMin / 2, field.width, field.yMin, Ink);
        ui.Box(field.center.x, (screenH + field.yMax) / 2, field.width, screenH - field.yMax, Ink);

        void Counter(float center, float y, int count, bool enemy)
        {
            string digits = "X" + count;
            float offset = 8 * s * digits.Length + 4 * s;
            ui.CounterIcon(center - offset, y, icon, enemy);
            ui.Text(digits, center + 6 * icon + 4 * s, y, 16 * digits.Length * s, 16 * s, Color.white);
        }

        string score = info.PlayerScores[0].ToString("D6");
        string stage = (info.CurrentStage + 1).ToString("D2") + "/" + LEVELS_COUNT;
        float top = pause.center.y;
        if (layout.stacked)
        {
            float available = pause.xMin - safe.xMin;
            float x = safe.xMin + available * .25f;
            float y = safe.yMax - layout.left.height / 2;
            float gap = layout.left.height * .23f;
            Counter(x, y + gap, lives, false);
            Counter(x + available / 2, y + gap, enemies, true);
            ui.Text(score, x, y - gap, available * .48f, 16 * s, Gold);
            ui.Text(stage, x + available / 2, y - gap, available * .48f, 16 * s, Gold);
        }
        else
        {
            float left = layout.left.center.x;
            float right = layout.right.center.x;
            float gap = unit * .078f;
            Counter(left, top, lives, false);
            ui.Text(score, left, top - gap, width, 16 * s, Gold);
            ui.Text(stage, right, top - gap, width, 16 * s, Gold);
            Counter(right, top - 2 * gap, enemies, true);
        }

        if (!playing) return default;
        int pixel = Mathf.Max(1, Mathf.RoundToInt(unit / 240));
        for (int i = -1; i <= 1; i += 2)
        {
            float x = pause.center.x + i * 4 * pixel;
            ui.Box(x, pause.center.y - pixel, 4 * pixel, 12 * pixel, new Color32(165, 69, 18, 255));
            ui.Box(x, pause.center.y, 4 * pixel, 12 * pixel, Gold);
            ui.Box(x, pause.center.y + 5 * pixel, 4 * pixel, 2 * pixel, new Color32(255, 244, 170, 255));
        }
        return pause;
    }
}
