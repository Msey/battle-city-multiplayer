using UnityEngine;
using UnityEngine.InputSystem;
using static GameConstants;
using static PixelCanvas;

public sealed class ScoreTally
{
    static readonly EnemyTankType[] Types =
    {
        EnemyTankType.Basic, EnemyTankType.Fast, EnemyTankType.Power, EnemyTankType.Armor
    };

    readonly int[,] counts = new int[MAX_PLAYERS, 4];
    readonly int[] scores;
    readonly GameInfo info;
    readonly bool record;
    readonly int best;
    int row;
    int step;
    int page;
    float next;

    bool Complete => row == 4;

    public ScoreTally(GameInfo game, PlayerKillsStatistic[] stats, int oldBest, int bestScore)
    {
        info = game;
        scores = (int[])game.PlayerScores.Clone();
        best = bestScore;
        record = best > oldBest;
        for (int p = 0; p < info.PlayersCount; p++)
            for (int i = 0; i < 4; i++)
                stats[p].tanks.TryGetValue(Types[i], out counts[p, i]);
        next = Time.unscaledTime + .25f;
    }

    void Tick()
    {
        if (Complete || Time.unscaledTime < next) return;
        next = Time.unscaledTime + (PixelSettings.FastTally ? .055f : .25f);
        for (int p = 0; p < info.PlayersCount; p++)
        {
            if (counts[p, row] > step)
            {
                step++;
                AudioManager.s_Instance.PlayFxClip(AudioManager.AudioClipType.ScoreUp);
                return;
            }
        }
        row++;
        step = 0;
    }

    public void Draw(PixelCanvas ui)
    {
        ui.Fit(ui.safe, 360);
        int s = ui.scale;
        int x = ui.cx;
        int y = ui.cy;

        void L(string key, int dx, int dy, int width, Color color) => ui.Label(key, x + dx * s, ui.RowY(dy), width * s, 29 * s, color);
        void N(int n, int dx, int dy, Color color) => ui.Text(n.ToString(), x + dx * s, ui.RowY(dy), 110 * s, 18 * s, color);

        bool Button(string key, int dx, int width)
        {
            var rect = new Rect(x + (dx - width / 2) * s, ui.RowY(-174), width * s, 36 * ui.RowPitch);
            L(key, dx, -156, width - 6, Gold);
            return Tap(rect);
        }

        var keyboard = Keyboard.current;
        var gamepad = Gamepad.current;
        bool action = keyboard?.enterKey.wasPressedThisFrame == true ||
            keyboard?.spaceKey.wasPressedThisFrame == true || gamepad?.buttonSouth.wasPressedThisFrame == true ||
            gamepad?.startButton.wasPressedThisFrame == true;

        ui.Box(x, y, 2 * Mathf.Max(Screen.width, ui.safe.width), 2 * Mathf.Max(Screen.height, ui.safe.height), Color.black);
        L(record ? "record" : "best", -58, 157, 224, Red);
        N(best, 110, 157, Gold);

        bool final = info.CurrentStage == LEVELS_COUNT - 1;
        if (info.IsGameOver || final) L(info.IsGameOver ? "lost" : "won", 0, 126, 310, Color.white);
        else
        {
            L("stage", -36, 126, 110, Color.white);
            N(info.CurrentStage + 1, 52, 126, Color.white);
        }

        int perPage = ui.safe.width / s >= 680 ? 2 : 1;
        int pages = (info.PlayersCount + perPage - 1) / perPage;
        page = Mathf.Min(page, pages - 1);
        int first = page * perPage;
        int end = Mathf.Min(first + perPage, info.PlayersCount);
        for (int p = first; p < end; p++)
        {
            int dx = end - first == 1 ? 0 : p == first ? -168 : 168;
            ui.Text((p + 1) + "P", x + (dx - 85) * s, ui.RowY(96), 56 * s, 26 * s, Red);
            N(scores[p], dx + 54, 96, Gold);
            int total = 0;
            int points = 0;
            for (int i = 0; i < 4; i++)
            {
                int dy = 61 - i * 36;
                ui.Tank(x + (dx + 119) * s, ui.RowY(dy), 32 * s, ui.Icons.Enemy(Types[i]));
                for (int line = 0; line < 5; line++)
                    ui.Box(x + (dx + 87 + line) * s, ui.RowY(dy), s, (1 + line * 2) * s, i == row ? Gold : Color.white);
                ui.Box(x + (dx + 95) * s, ui.RowY(dy), 7 * s, 3 * s, i == row ? Gold : Color.white);
                if (i > row) continue;

                int n = i == row ? Mathf.Min(counts[p, i], step) : counts[p, i];
                int value = n * GameProgress.Points(Types[i]);
                total += n;
                points += value;
                N(value, dx - 108, dy, Color.white);
                L("points", dx - 18, dy, 86, Color.white);
                N(n, dx + 65, dy, Color.white);
            }
            if (Complete)
            {
                ui.Box(x + dx * s, ui.RowY(-69), 286 * s, 2 * s, Color.white);
                L("total", dx - 65, -89, 157, Color.white);
                N(total, dx + 65, -89, Color.white);
                L("points", dx - 65, -119, 154, Gold);
                N(points, dx + 65, -119, Gold);
            }
        }

        if (!Complete)
        {
            if (Button("skip", 0, 216) || action) row = 4;
            else Tick();
            return;
        }
        if (pages > 1 && page + 1 < pages)
        {
            if (Button("resume", 0, 216) || action) page++;
            return;
        }
        if (info.IsGameOver)
        {
            int half = Mathf.Min(116, Mathf.FloorToInt(ui.safe.width / (4 * s)));
            if (Button("retry", -half, half * 2) || action) PixelMenu.Restart();
            else if (Button("menu", half, half * 2)) PixelMenu.Exit();
        }
        else if (Button(final ? "menu" : "resume", 0, 250) || action)
        {
            if (final) PixelMenu.Exit();
            else
            {
                info.IsFirstGame = false;
                info.CurrentStage++;
                LevelsManager.s_Instance.OpenClassicGame();
            }
        }
    }
}
