using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.Video;
using YuewangTower.Input;

public sealed class CutsceneService : MonoBehaviour
{
    [SerializeField] private VideoClip horseYard;
    [SerializeField] private VideoClip potteryKiln;
    [SerializeField] private VideoClip ritualRain;
    [SerializeField] private Font font;

    private static CutsceneService instance;
    private VideoPlayer player;
    private RectTransform overlay;
    private RawImage screen;
    private AspectRatioFitter aspect;
    private TMP_Text skipHint;
    private TMP_FontAsset hintFont;
    private RenderTexture target;
    private bool finished;

    public bool IsPlaying { get; private set; }

    private void Awake()
    {
        instance = this;
        player = gameObject.AddComponent<VideoPlayer>();
        player.playOnAwake = false;
        player.waitForFirstFrame = true;
        player.timeUpdateMode = VideoTimeUpdateMode.UnscaledGameTime;
        player.renderMode = VideoRenderMode.RenderTexture;
        player.audioOutputMode = VideoAudioOutputMode.None;
        player.loopPointReached += OnVideoEnd;
        player.errorReceived += OnVideoError;

        overlay = GameplayOverlay.CreateCanvas("StoryCutscene", 500);
        var black = GameplayOverlay.Rect(overlay, "Letterbox", 0, 0, 0, 0);
        GameplayOverlay.Stretch(black);
        GameplayOverlay.Fill(black, Color.black);
        black.gameObject.AddComponent<RectMask2D>();
        var picture = GameplayOverlay.Rect(black, "Video", 0, 0, 0, 0);
        GameplayOverlay.Stretch(picture);
        picture.pivot = new Vector2(0.5f, 0.5f);
        screen = picture.gameObject.AddComponent<RawImage>();
        screen.raycastTarget = false;
        aspect = picture.gameObject.AddComponent<AspectRatioFitter>();
        aspect.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        var bottom = GameplayOverlay.Rect(black, "SkipHint", -209, -57, 180, 36);
        bottom.anchorMin = bottom.anchorMax = Vector2.right;
        GameplayOverlay.Fill(bottom, new Color(.07f, .08f, .08f, .80f));
        var text = GameplayOverlay.Rect(bottom, "Label", 0, 0, 180, 36);
        hintFont = GameplayOverlay.CreateFont(font);
        skipHint = GameplayOverlay.Label(text, hintFont, 20, new Color(.95f, .87f, .71f, 1f), TextAlignmentOptions.Center, "");
        overlay.gameObject.SetActive(false);
    }

    private void Update()
    {
        if (IsPlaying && !GameplayOverlay.IsMainSceneVisible)
        {
            StopAllCoroutines();
            Close();
            return;
        }
        if (IsPlaying || !GameplayOverlay.CanOpen(PlayerControlSource.Cutscene)) return;
        var story = StoryProgressionManager.Instance;
        if (story.GetFlag(StoryFlagKeys.HORSE_INTRO_HEARD) && !story.GetFlag(StoryFlagKeys.YU_SCENE_COMPLETED) &&
            !story.GetFlag(StoryFlagKeys.HORSE_CUTSCENE_SEEN))
        {
            PlayHorse();
        }
        else if (story.GetFlag(StoryFlagKeys.POTTERY_CUTSCENE_PENDING))
        {
            Play(potteryKiln, () => story.SetFlag(StoryFlagKeys.POTTERY_CUTSCENE_PENDING, false));
        }
    }

    public static void PlayBeforeTraining(Action onFinished)
    {
        var story = StoryProgressionManager.Instance;
        if (instance != null && story.GetFlag(StoryFlagKeys.HORSE_INTRO_HEARD) &&
            !story.GetFlag(StoryFlagKeys.YU_SCENE_COMPLETED) && !story.GetFlag(StoryFlagKeys.HORSE_CUTSCENE_SEEN))
            instance.PlayHorse(onFinished);
        else
            onFinished();
    }

    private void PlayHorse(Action onFinished = null) => Play(horseYard, () =>
    {
        StoryProgressionManager.Instance.SetFlag(StoryFlagKeys.HORSE_CUTSCENE_SEEN, true);
        onFinished?.Invoke();
    });

    public static void PlayRitual(Action onFinished) => Play(instance != null ? instance.ritualRain : null, onFinished);

    public static void Play(VideoClip clip, Action onFinished = null)
    {
        if (clip == null || instance == null || instance.IsPlaying)
        {
            onFinished?.Invoke();
            return;
        }
        instance.StartCoroutine(instance.PlayRoutine(clip, onFinished));
    }

    public static void Skip()
    {
        if (instance != null && instance.IsPlaying) instance.finished = true;
    }

    private IEnumerator PlayRoutine(VideoClip clip, Action onFinished)
    {
        IsPlaying = true;
        finished = false;
        PlayerControlGate.Acquire(PlayerControlSource.Cutscene, PlayerControlChannel.All);
        target = new RenderTexture((int)clip.width, (int)clip.height, 0);
        target.Create();
        screen.texture = target;
        screen.enabled = false;
        aspect.aspectRatio = clip.width / (float)clip.height;
        skipHint.text = GameInput.DialogueCancel.GetBindingDisplayString() + "  跳过";
        overlay.gameObject.SetActive(true);
        Canvas.ForceUpdateCanvases();

        player.clip = clip;
        player.targetTexture = target;
        player.Prepare();
        float deadline = Time.realtimeSinceStartup + 8f;
        yield return null;
        while (!finished && !player.isPrepared && Time.realtimeSinceStartup < deadline)
        {
            if (GameInput.DialogueCancel.WasPressedThisFrame()) finished = true;
            yield return null;
        }
        if (!finished && player.isPrepared)
        {
            player.Play();
            deadline = Time.realtimeSinceStartup + (float)clip.length + 8f;
            while (!finished && Time.realtimeSinceStartup < deadline)
            {
                if (!screen.enabled && player.frame >= 0) screen.enabled = true;
                if (GameInput.DialogueCancel.WasPressedThisFrame()) finished = true;
                yield return null;
            }
        }
        if (!finished) Debug.LogWarning($"[Cutscene] 播放超时：{clip.name}");
        Close();
        onFinished?.Invoke();
    }

    private void OnVideoEnd(VideoPlayer source) => finished = true;

    private void OnVideoError(VideoPlayer source, string message)
    {
        Debug.LogWarning($"[Cutscene] {source.clip?.name}: {message}");
        finished = true;
    }

    private void Close()
    {
        IsPlaying = false;
        overlay.gameObject.SetActive(false);
        player.Stop();
        player.targetTexture = null;
        player.clip = null;
        screen.texture = null;
        target.Release();
        Destroy(target);
        target = null;
        PlayerControlGate.Release(PlayerControlSource.Cutscene);
    }

    private void OnDisable()
    {
        if (!IsPlaying) return;
        StopAllCoroutines();
        Close();
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
        if (overlay != null) Destroy(overlay.gameObject);
        GameplayOverlay.ReleaseFont(hintFont);
    }
}
