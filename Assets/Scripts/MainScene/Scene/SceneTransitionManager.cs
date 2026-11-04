using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

/// <summary>
/// 场景过渡管理器：只保留淡入淡出（ScreenFader）和 Canvas 配置。
/// 场景加载/卸载/返回统一由 OptimizedSceneManager 负责。
/// </summary>
public class SceneTransitionManager : MonoBehaviour
{
    public static SceneTransitionManager Instance { get; private set; }

    [Header("过渡配置")]
    [SerializeField] private float fadeDuration = 0.5f;
    [SerializeField] private float minFadeDisplayTime = 0.2f;
    [SerializeField] private Color fadeColor = Color.black;

    [Header("自定义背景图")]
    [SerializeField] private bool useCustomImage = false;
    [SerializeField] private Sprite customLoadingImage;

    [Header("Canvas配置")]
    [SerializeField] private Canvas fadeCanvas;
    [SerializeField] private Image fadeImage;
    [SerializeField] private bool autoCreateCanvas = true;

    [Header("调试")]
    [SerializeField] private bool logTransitions = true;

    private ScreenFader fader;

    public bool IsFading => fader != null && fader.IsFading;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(transform.root.gameObject);
            SetupCanvas();
            fader = new ScreenFader(this, fadeCanvas, fadeImage, fadeColor, minFadeDisplayTime, Log);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void SetupCanvas()
    {
        if (fadeCanvas == null && autoCreateCanvas)
            CreateFadeCanvas();

        if (fadeCanvas != null)
            fadeCanvas.gameObject.SetActive(false);

        ApplyCustomImage();
    }

    private void CreateFadeCanvas()
    {
        GameObject canvasObj = new GameObject("FadeCanvas");
        canvasObj.transform.SetParent(transform);

        fadeCanvas = canvasObj.AddComponent<Canvas>();
        fadeCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        fadeCanvas.sortingOrder = 9999;

        canvasObj.AddComponent<CanvasScaler>();
        canvasObj.AddComponent<GraphicRaycaster>();

        GameObject imageObj = new GameObject("FadeImage");
        imageObj.transform.SetParent(canvasObj.transform);

        fadeImage = imageObj.AddComponent<Image>();
        fadeImage.color = new Color(fadeColor.r, fadeColor.g, fadeColor.b, 0f);

        RectTransform rect = fadeImage.rectTransform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.sizeDelta = Vector2.zero;
        rect.anchoredPosition = Vector2.zero;
    }

    private void ApplyCustomImage()
    {
        if (useCustomImage && customLoadingImage != null && fadeImage != null)
        {
            fadeImage.sprite = customLoadingImage;
            fadeImage.type = Image.Type.Simple;
            fadeImage.color = Color.white;
        }
    }

    public void FadeOut(Action onComplete = null)
    {
        if (fader == null)
        {
            onComplete?.Invoke();
            return;
        }

        fader.FadeOut(fadeDuration, onComplete);
    }

    public void FadeIn(Action onComplete = null)
    {
        if (fader == null)
        {
            onComplete?.Invoke();
            return;
        }

        fader.FadeIn(fadeDuration, onComplete);
    }

    public void LoadSceneWithTransition(string sceneName, Action onSceneLoaded = null)
    {
        StartCoroutine(LoadSceneRoutine(sceneName, onSceneLoaded));
    }

    private IEnumerator LoadSceneRoutine(string sceneName, Action onSceneLoaded)
    {
        FadeOut();
        yield return new WaitUntil(() => !IsFading || (fader != null && fader.CurrentAlpha >= 0.99f));
        yield return new WaitForSeconds(0.1f);

        AsyncOperation asyncLoad = SceneManager.LoadSceneAsync(sceneName);
        while (!asyncLoad.isDone)
            yield return null;

        Log($"场景加载完成: {sceneName}");
        yield return null;
        onSceneLoaded?.Invoke();
        FadeIn();
    }

    public void UnloadSceneWithTransition(string sceneName, Action onSceneUnloaded = null)
    {
        StartCoroutine(UnloadSceneRoutine(sceneName, onSceneUnloaded));
    }

    private IEnumerator UnloadSceneRoutine(string sceneName, Action onSceneUnloaded)
    {
        FadeOut();
        yield return new WaitUntil(() => !IsFading || (fader != null && fader.CurrentAlpha >= 0.99f));
        yield return new WaitForSeconds(0.1f);

        AsyncOperation asyncUnload = SceneManager.UnloadSceneAsync(sceneName);
        while (!asyncUnload.isDone)
            yield return null;

        Log($"场景卸载完成: {sceneName}");
        yield return null;
        onSceneUnloaded?.Invoke();
        FadeIn();
    }

    public void ReturnToMainWithTransition(Action onReturned = null)
    {
        StartCoroutine(ReturnToMainRoutine(onReturned));
    }

    private IEnumerator ReturnToMainRoutine(Action onReturned)
    {
        FadeOut();
        yield return new WaitUntil(() => !IsFading || (fader != null && fader.CurrentAlpha >= 0.99f));
        yield return new WaitForSeconds(0.1f);

        if (OptimizedSceneManager.Instance != null)
            OptimizedSceneManager.Instance.ReturnToMainScene();
        else
            SceneManager.LoadScene("MainScene");

        yield return new WaitForSeconds(0.3f);
        onReturned?.Invoke();
        FadeIn();
    }

    public void SetFadeDuration(float duration)
    {
        fadeDuration = Mathf.Max(0.01f, duration);
    }

    public void SetFadeColor(Color color)
    {
        fadeColor = color;
        fader?.SetColor(color);
    }

    private void Log(string message)
    {
        if (logTransitions)
            Debug.Log($"[SceneTransition] {message}");
    }
}
