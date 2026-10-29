using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 纯淡入淡出：只操作 Canvas/Image，不参与场景加载。
/// 由 SceneTransitionManager 持有，保持现有场景挂载不变。
/// </summary>
public sealed class ScreenFader
{
    private readonly MonoBehaviour host;
    private readonly Canvas canvas;
    private readonly Image image;
    private readonly Action<string> log;

    private Color color;
    private float minDisplayTime;
    private float currentAlpha;
    private bool isFading;
    private Action onFadeOutComplete;
    private Action onFadeInComplete;

    public bool IsFading => isFading;
    public float CurrentAlpha => currentAlpha;

    public ScreenFader(MonoBehaviour host, Canvas canvas, Image image, Color color, float minDisplayTime, Action<string> log)
    {
        this.host = host;
        this.canvas = canvas;
        this.image = image;
        this.color = color;
        this.minDisplayTime = Mathf.Max(0f, minDisplayTime);
        this.log = log;
    }

    public void SetColor(Color value)
    {
        color = value;
        if (image != null)
            image.color = new Color(color.r, color.g, color.b, currentAlpha);
    }

    public void FadeOut(float duration, Action onComplete = null)
    {
        if (isFading)
        {
            log?.Invoke("正在过渡中，忽略 FadeOut 请求");
            return;
        }

        if (canvas == null || image == null)
        {
            log?.Invoke("缺少 Fade Canvas/Image，跳过淡出");
            onComplete?.Invoke();
            return;
        }

        onFadeOutComplete = onComplete;
        host.StartCoroutine(FadeOutRoutine(duration));
    }

    public void FadeIn(float duration, Action onComplete = null)
    {
        if (isFading)
        {
            log?.Invoke("正在过渡中，忽略 FadeIn 请求");
            return;
        }

        if (canvas == null || image == null)
        {
            log?.Invoke("缺少 Fade Canvas/Image，跳过淡入");
            onComplete?.Invoke();
            return;
        }

        onFadeInComplete = onComplete;
        host.StartCoroutine(FadeInRoutine(duration));
    }

    private IEnumerator FadeOutRoutine(float duration)
    {
        isFading = true;
        canvas.gameObject.SetActive(true);

        float elapsed = 0f;
        float startAlpha = currentAlpha;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            currentAlpha = Mathf.Lerp(startAlpha, 1f, elapsed / duration);
            image.color = new Color(color.r, color.g, color.b, currentAlpha);
            yield return null;
        }

        currentAlpha = 1f;
        image.color = new Color(color.r, color.g, color.b, 1f);
        log?.Invoke("淡出完成");

        if (minDisplayTime > 0f)
            yield return new WaitForSecondsRealtime(minDisplayTime);

        isFading = false;
        onFadeOutComplete?.Invoke();
        onFadeOutComplete = null;
    }

    private IEnumerator FadeInRoutine(float duration)
    {
        isFading = true;
        canvas.gameObject.SetActive(true);

        float elapsed = 0f;
        float startAlpha = currentAlpha;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            currentAlpha = Mathf.Lerp(startAlpha, 0f, elapsed / duration);
            image.color = new Color(color.r, color.g, color.b, currentAlpha);
            yield return null;
        }

        currentAlpha = 0f;
        image.color = new Color(color.r, color.g, color.b, 0f);
        canvas.gameObject.SetActive(false);
        isFading = false;
        log?.Invoke("淡入完成");

        onFadeInComplete?.Invoke();
        onFadeInComplete = null;
    }
}
