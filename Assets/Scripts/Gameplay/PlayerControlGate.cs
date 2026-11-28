using System;
using System.Collections.Generic;
using UnityEngine;

[Flags]
public enum PlayerControlChannel
{
    None = 0,
    Move = 1 << 0,
    Look = 1 << 1,
    Interact = 1 << 2,
    UI = 1 << 3,
    Draw = 1 << 4,
    Teleport = 1 << 5,
    Gameplay = Move | Look | Interact | Draw | Teleport,
    All = Gameplay | UI
}

public enum PlayerControlSource
{
    GameFlow,
    GamePause,
    Dialogue,
    SceneLoading,
    Brush,
    Exhibit,
    TowerTeleport,
    XRUILayer = 8,
    XRLocomotion,
    XRMenu,
    Cutscene,
    Inventory,
    ItemReward,
    BossEncounter,
    Settings,
    Map
}

/// <summary>
/// 玩家控制权限的唯一入口。各系统按 Source 申请占用指定通道，
/// 最终是否阻塞由所有 Source 的并集决定。
/// </summary>
public static class PlayerControlGate
{
    private struct Entry
    {
        public int Count;
        public PlayerControlChannel Channels;
    }

    private static readonly Dictionary<PlayerControlSource, Entry> blockers =
        new Dictionary<PlayerControlSource, Entry>();

    public static bool IsHeld(PlayerControlSource source) => blockers.ContainsKey(source);

    public static bool IsBlocked(PlayerControlChannel channel, PlayerControlSource? exceptSource = null)
    {
        if (channel == PlayerControlChannel.None)
            return false;

        foreach (KeyValuePair<PlayerControlSource, Entry> pair in blockers)
        {
            if (pair.Key != exceptSource && (pair.Value.Channels & channel) != 0)
                return true;
        }

        return false;
    }

    public static void Acquire(PlayerControlSource source, PlayerControlChannel channels)
    {
        if (channels == PlayerControlChannel.None)
            return;

        blockers.TryGetValue(source, out Entry entry);
        entry.Count++;
        entry.Channels |= channels;
        blockers[source] = entry;
    }

    public static void Release(PlayerControlSource source)
    {
        if (!blockers.TryGetValue(source, out Entry entry))
            return;

        entry.Count--;
        if (entry.Count <= 0)
            blockers.Remove(source);
        else
            blockers[source] = entry;
    }

    public static string Describe()
    {
        List<string> parts = new List<string>();
        foreach (KeyValuePair<PlayerControlSource, Entry> pair in blockers)
            parts.Add($"{pair.Key}:{pair.Value.Channels}");
        return string.Join(", ", parts);
    }

    public static void Reset()
    {
        blockers.Clear();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetOnPlay() => Reset();
}
