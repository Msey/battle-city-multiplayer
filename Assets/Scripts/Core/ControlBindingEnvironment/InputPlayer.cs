using static InputPlayerManager;
using static GameConstants;

public class InputPlayer
{
    public InputPlayerActions PlayerActionSet { get; set; }
    public PlayerTank Tank;

    private Direction lastDirection;

    public void Update(bool canUserControlsTanks)
    {
        if (!canUserControlsTanks)
        {
            Tank.TankMovement.SetPlayerInput(false, false);
            return;
        }

        if (PlayerActionSet.Pressed(ActionType.Fire, true) || PlayerActionSet.Pressed(ActionType.FireA))
            Tank.Shoot();

        bool stopTank;

        Tank.Direction =
            lastDirection =
            GetStandartDirection(out stopTank);

        Tank.TankMovement.SetPlayerInput(!stopTank, Tank.CanMove);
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
