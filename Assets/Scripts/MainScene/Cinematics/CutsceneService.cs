using System;
using UnityEngine;

/// <summary>
/// 过场播放的唯一入口。默认使用 VideoManager，后续可替换为对话或静态图实现。
/// </summary>
public static class CutsceneService
{
    private static ICutscenePlayer playerOverride;

    public static bool IsAvailable => ResolvePlayer() != null;

    public static bool IsPlaying
    {
        get
        {
            ICutscenePlayer player = ResolvePlayer();
            return player != null && player.IsPlaying;
        }
    }

    public static void Play(string key, Action onFinished = null)
    {
        ICutscenePlayer player = ResolvePlayer();
        if (player == null)
        {
            Debug.LogError($"[Cutscene] 没有可用的播放实现，跳过: {key}");
            return;
        }

        player.Play(key, onFinished);
    }

    public static void Stop()
    {
        ResolvePlayer()?.Stop();
    }

    public static void SetPlayer(ICutscenePlayer player)
    {
        playerOverride = player;
    }

    private static ICutscenePlayer ResolvePlayer()
    {
        if (playerOverride == null)
            return VideoManager.Instance;

        if (playerOverride is UnityEngine.Object unityObject && unityObject == null)
        {
            playerOverride = null;
            return VideoManager.Instance;
        }

        return playerOverride;
    }
}
