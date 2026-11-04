using System;

public interface ICutscenePlayer
{
    bool IsPlaying { get; }
    void Play(string key, Action onFinished = null);
    void Stop();
}
