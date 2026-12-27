using static InputPlayerManager;
using static GameConstants;

public class InputPlayer
{
    public InputPlayerActions PlayerActionSet { get; set; }
    public ITank Tank;

    private Direction lastDirection;

    public void Update(bool canUserControlsTanks)
    {
        if (!canUserControlsTanks)
        {
            Tank.Stopped = true;
            return;
        }

        if (PlayerActionSet.Pressed(ActionType.Fire, true) || PlayerActionSet.Pressed(ActionType.FireA))
            Tank.Shoot();

        bool stopTank;

        Tank.Direction =
            lastDirection =
            GetStandartDirection(out stopTank);

        Tank.Stopped = stopTank;
    }

    public Direction GetStandartDirection(out bool stopTank)
    {
        stopTank = false;

        if (PlayerActionSet.Pressed(ActionType.Left))
            return Direction.Left;
        if (PlayerActionSet.Pressed(ActionType.Right))
            return Direction.Right;
        if (PlayerActionSet.Pressed(ActionType.Up))
            return Direction.Up;
        if (PlayerActionSet.Pressed(ActionType.Down))
            return Direction.Down;

        stopTank = true;

        return lastDirection;
    }
}
