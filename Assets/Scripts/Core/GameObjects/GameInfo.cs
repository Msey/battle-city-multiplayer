using static GameConstants;
using UnityEngine;

public class GameInfo
{
    public enum EGameMode {
        Classic,
    }
    public EGameMode GameMode { get; set; }

    private int currentStage;
    public int CurrentStage
    {
        get => currentStage;
        set
        {
            if (!GameProgress.IsUnlocked(value))
                return;
            currentStage = value;
        }
    }
    public readonly int[] PlayerScores = new int[MAX_PLAYERS];
    public int PlayersCount { get; set; }
    public bool IsFirstGame { get; set; }
    public bool IsGameOver { get; set; }

    public int LivesCount { get; set; }
    public bool[] PrevLevelPlayerTankLiving = new bool[MAX_PLAYERS] { true, true, true, true };
    public PlayerTankStaticCharacteristicSet[] PrevLevelPlayerTankCharacteristic = new PlayerTankStaticCharacteristicSet[MAX_PLAYERS];

}

public static class GameProgress
{
    private const string BestScoreKey = "Classic.BestPoints.v2";
    private const string CompletedKey = "Classic.CompletedStages";

    public static int BestScore => PlayerPrefs.GetInt(BestScoreKey, 0);
    public static int Completed => Mathf.Clamp(PlayerPrefs.GetInt(CompletedKey, 0), 0, LEVELS_COUNT);

    public static bool IsUnlocked(int stage) =>
        stage >= 0 && stage < LEVELS_COUNT && stage <= Completed;

    public static int Points(EnemyTankType type) => type switch {
        EnemyTankType.Basic => 100, EnemyTankType.Fast => 200,
        EnemyTankType.Power => 300, EnemyTankType.Armor => 400,
        _ => throw new System.ArgumentOutOfRangeException(nameof(type))
    };

    public static void RecordScore(int score)
    {
        if (score > BestScore)
            PlayerPrefs.SetInt(BestScoreKey, score);
    }

    public static void FinishStage(GameInfo game)
    {
        if (!game.IsGameOver && game.CurrentStage == Completed)
            PlayerPrefs.SetInt(CompletedKey, game.CurrentStage + 1);

        PlayerPrefs.Save();
    }
}

