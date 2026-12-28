using UnityEngine;

// Direct references to the original sprite sub-assets used by the tank animations.
public sealed class TankIcons : ScriptableObject
{
    public Sprite cursorA, cursorB, player;
    public Sprite basic, fast, power, armor;
    public Sprite Cursor => (int)(Time.unscaledTime * 7) % 2 == 0 ? cursorA : cursorB;
    public Sprite Enemy(GameConstants.EnemyTankType type) => type switch
    {
        GameConstants.EnemyTankType.Basic => basic,
        GameConstants.EnemyTankType.Fast => fast,
        GameConstants.EnemyTankType.Power => power,
        GameConstants.EnemyTankType.Armor => armor,
        _ => throw new System.ArgumentOutOfRangeException(nameof(type))
    };
}
