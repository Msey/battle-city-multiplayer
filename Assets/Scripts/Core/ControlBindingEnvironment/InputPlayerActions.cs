using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using static InputPlayerManager;

public sealed class InputPlayerActions
{
    // Indexed by ActionType. Keep each gamepad assigned to its own player.
    static readonly string[][] Keys = {
        new[] {"leftCtrl", "space", "a", "d", "w", "s", "enter"},
        new[] {"rightCtrl", "rightShift", "leftArrow", "rightArrow", "upArrow", "downArrow", "numpadEnter"}
    };
    static readonly string[] Pad = {"buttonSouth", "buttonEast", "dpad/left", "dpad/right", "dpad/up", "dpad/down", "start"};
    static readonly string[] Stick = {"leftStick/left", "leftStick/right", "leftStick/up", "leftStick/down"};
    readonly int index;
    readonly string[] overrides = new string[Pad.Length];

    public InputPlayerActions(int index)
    {
        this.index = index;
        for (int i = 0; i < Pad.Length; i++)
            overrides[i] = PlayerPrefs.GetString(Pref((ActionType)i));
    }

    string Pref(ActionType action) => $"controls.v2.{index}.{action}";
    public void Bind(ActionType action, string path)
    {
        overrides[(int)action] = path;
        PlayerPrefs.SetString(Pref(action), path);
        PlayerPrefs.Save();
    }

    string KeyPath(int i) => index < Keys.Length ? Keys[index][i] : "";
    public string Label(ActionType action)
    {
        int i = (int)action;
        if (overrides[i].Length > 0) return overrides[i];
        return index < Keys.Length ? KeyPath(i) : Pad[i];
    }

    public Gamepad Device => index < Gamepad.all.Count ? Gamepad.all[index] : null;

    public bool Pressed(ActionType action, bool edge = false)
    {
        bool Read(InputDevice device, string path)
        {
            if (device == null || path.Length == 0 || !(device.TryGetChildControl(path) is ButtonControl button))
                return false;
            return edge ? button.wasPressedThisFrame : button.isPressed;
        }

        if (index == 0 && TankTouchControl.Read(action, edge)) return true;
        int i = (int)action;
        string custom = overrides[i];
        if (custom.Length > 0)
            return custom.StartsWith("pad/") ? Read(Device, custom.Substring(4)) : Read(Keyboard.current, custom);
        if (Read(Keyboard.current, KeyPath(i)) || Read(Device, Pad[i])) return true;
        return action >= ActionType.Left && action <= ActionType.Down &&
            Read(Device, Stick[i - (int)ActionType.Left]);
    }
}
