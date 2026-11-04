using System;
using System.IO;
using UnityEngine;
using UnityEngine.Video;

/// <summary>
/// 视频管理器 - 统一管理所有视频播放
/// 使用 StreamingAssets 路径加载视频
/// </summary>
public class VideoManager : MonoBehaviour, ICutscenePlayer
{
    public static VideoManager Instance { get; private set; }

    [Header("组件引用")]
    [SerializeField] private VideoPlayer videoPlayer;
    [SerializeField] private UnityEngine.UI.RawImage videoRawImage;

    [Header("设置")]
    [SerializeField] private bool logVideoEvents = true;

    private bool isPlaying = false;
    private Action onFinishedCallback;

    public event Action OnVideoStarted;
    public event Action OnVideoFinished;

    public bool IsPlaying => isPlaying;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(transform.root.gameObject);
        }
        else
        {
            Destroy(gameObject);
            return;
        }

        InitializeComponents();
    }

    private void InitializeComponents()
    {
        if (videoPlayer == null)
        {
            videoPlayer = gameObject.AddComponent<VideoPlayer>();
        }

        if (videoRawImage == null)
        {
            videoRawImage = GetComponent<UnityEngine.UI.RawImage>();
        }

        videoPlayer.playOnAwake = false;
        videoPlayer.waitForFirstFrame = true;
        videoPlayer.isLooping = false;

        videoPlayer.started += OnVideoStartedCallback;
        videoPlayer.loopPointReached += OnVideoLoopPointReached;
        videoPlayer.errorReceived += OnVideoErrorReceived;
        videoPlayer.prepareCompleted += OnPrepareCompleted;
    }

    private void OnPrepareCompleted(VideoPlayer vp)
    {
        Log("视频准备完成，开始播放");

        if (videoRawImage != null)
        {
            videoRawImage.texture = vp.texture;
            videoRawImage.gameObject.SetActive(true);
        }

        videoPlayer.Play();
    }

    private void OnDestroy()
    {
        if (videoPlayer != null)
        {
            videoPlayer.started -= OnVideoStartedCallback;
            videoPlayer.loopPointReached -= OnVideoLoopPointReached;
            videoPlayer.errorReceived -= OnVideoErrorReceived;
            videoPlayer.prepareCompleted -= OnPrepareCompleted;
        }
    }

    /// <summary>
    /// 播放视频
    /// </summary>
    /// <param name="videoKey">视频标识（如 "Cutscene_YueWang_Farewell"）</param>
    /// <param name="onFinished">播放完成回调</param>
    public void Play(string videoKey, Action onFinished = null)
    {
        if (isPlaying)
        {
            Debug.LogWarning($"[VideoManager] 视频正在播放中，忽略新调用: {videoKey}");
            return;
        }

        if (string.IsNullOrEmpty(videoKey))
        {
            Debug.LogError("[VideoManager] videoKey 为空");
            onFinished?.Invoke();
            return;
        }

        Log($"开始播放视频: {videoKey}");

        string videoPath = GetVideoPath(videoKey);
        onFinishedCallback = onFinished;
        isPlaying = true;

        videoPlayer.source = VideoSource.Url;
        videoPlayer.url = videoPath;
        videoPlayer.Prepare();
    }

    /// <summary>
    /// 获取视频完整路径
    /// </summary>
    private string GetVideoPath(string videoKey)
    {
        string fileName = videoKey.EndsWith(".mp4") ? videoKey : videoKey + ".mp4";
        return Path.Combine(Application.streamingAssetsPath, "Videos", fileName);
    }

    private void OnVideoStartedCallback(VideoPlayer vp)
    {
        Log("视频开始播放");
        OnVideoStarted?.Invoke();
    }

    private void OnVideoLoopPointReached(VideoPlayer vp)
    {
        Log("视频播放到达终点");
        FinishVideo();
    }

    private void OnVideoErrorReceived(VideoPlayer vp, string message)
    {
        Debug.LogError($"[VideoManager] 视频播放错误: {message}");
        FinishVideo();
    }

    /// <summary>
    /// 停止视频播放
    /// </summary>
    public void Stop()
    {
        if (!isPlaying) return;

        Log("停止视频播放");
        videoPlayer.Stop();
        FinishVideo();
    }

    /// <summary>
    /// 视频播放完成
    /// </summary>
    private void FinishVideo()
    {
        if (!isPlaying) return;

        isPlaying = false;
        Log("视频播放完成");

        if (videoRawImage != null)
        {
            videoRawImage.gameObject.SetActive(false);
        }

        try
        {
            onFinishedCallback?.Invoke();
        }
        catch (Exception e)
        {
            Debug.LogError($"[VideoManager] 回调执行异常: {e.Message}");
        }

        onFinishedCallback = null;
        OnVideoFinished?.Invoke();
    }

    /// <summary>
    /// 日志输出
    /// </summary>
    private void Log(string message)
    {
        if (logVideoEvents)
        {
            Debug.Log($"[VideoManager] {message}");
        }
    }
}
