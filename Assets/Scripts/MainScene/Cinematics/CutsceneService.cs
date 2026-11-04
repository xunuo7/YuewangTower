using System;

/// <summary>
/// 过场播放的唯一入口。当前策略为直接跳过，仅负责按顺序回调。
/// </summary>
public static class CutsceneService
{
    public static void Skip(Action onFinished = null)
    {
        onFinished?.Invoke();
    }
}
