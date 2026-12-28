using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.UI;
using static GameConstants;

public class InputPlayerManager : PersistentSingleton<InputPlayerManager>
{
    public enum ActionType { FireA, Fire, Left, Right, Up, Down, Start }
    public static event EventHandler OnKeyBindingAdded;
    readonly InputPlayer[] inputPlayers = new InputPlayer[MAX_PLAYERS];
    Dictionary<string, Text>[] labels;
    int listening = -1;
    ActionType pending;

    protected override void Awake()
    {
        base.Awake();
        if (s_Instance != this) return;
        for (int i = 0; i < inputPlayers.Length; i++)
            inputPlayers[i] = new InputPlayer { PlayerActionSet = new InputPlayerActions(i) };
        PlayerTank.TankCreated += OnPlayerTankCreated;
        PlayerTank.TankDestroyed += OnPlayerTankDestroyed;
    }

    protected override void OnDestroy()
    {
        PlayerTank.TankCreated -= OnPlayerTankCreated;
        PlayerTank.TankDestroyed -= OnPlayerTankDestroyed;
        base.OnDestroy();
    }

    public void AssignButtonTextComponents(Dictionary<string, Text>[] components) => labels = components;
    public string GetPlayerActionCode(int i, ActionType action) => inputPlayers[i].PlayerActionSet.Label(action);
    public void BindPlayerKeyCode(int i, ActionType action)
    {
        listening = i;
        pending = action;
    }
    public void CancelBinding() => listening = -1;

    public bool Listening => listening >= 0;
    void Listen()
    {
        var actions = inputPlayers[listening].PlayerActionSet;
        string path = null;
        if (Keyboard.current != null)
            foreach (var key in Keyboard.current.allKeys)
                if (key.wasPressedThisFrame) { path = key.name; break; }
        var pad = actions.Device;
        if (pad != null)
            foreach (var control in pad.allControls)
                if (control is ButtonControl button && button.wasPressedThisFrame)
                {
                    path = "pad/" + button.path.Substring(pad.path.Length + 1);
                    break;
                }
        if (path == null) return;
        int i = listening;
        listening = -1;
        actions.Bind(pending, path);
        if (labels != null && labels[i].TryGetValue(pending.ToString(), out var label) && label) label.text = $"{pending}: {actions.Label(pending)}";
        OnKeyBindingAdded?.Invoke(i, EventArgs.Empty);
    }

    void Update()
    {
        if (listening >= 0) { Listen(); return; }
        var game = ClassicGameManager.s_Instance;
        if (!game || !LevelsManager.s_Instance) return;
        for (int i = 0; i < LevelsManager.s_Instance.CurrentGameInfo.PlayersCount; i++)
        {
            var player = inputPlayers[i];
            if (player.Tank != null) player.Update(game.CanUserControlsTanks);
            else if (game.GameState == GameState.Started && !game.IsPaused &&
                (player.PlayerActionSet.Pressed(ActionType.Fire, true) || player.PlayerActionSet.Pressed(ActionType.FireA, true)))
                game.RespawnPlayer(i);
        }
    }

    public bool AnyPlayerActionWasPressed(ActionType action)
    {
        foreach (var player in inputPlayers)
            if (player.PlayerActionSet.Pressed(action, true)) return true;
        return false;
    }

    void OnPlayerTankCreated(object sender, EventArgs e)
    {
        var tank = (PlayerTank)sender;
        inputPlayers[tank.PlayerIndex].Tank = tank;
    }

    void OnPlayerTankDestroyed(object sender, EventArgs e)
    {
        var tank = (PlayerTank)sender;
        if (ReferenceEquals(inputPlayers[tank.PlayerIndex].Tank, tank))
            inputPlayers[tank.PlayerIndex].Tank = null;
    }
}

