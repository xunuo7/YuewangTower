using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// 下雨效果控制器 - 管理下雨粒子特效和音效
/// </summary>
public class RainEffectController : MonoBehaviour
{
    public static RainEffectController Instance { get; private set; }

    [Header("下雨粒子系统")]
    [SerializeField] private ParticleSystem rainParticleSystem;  // 下雨粒子（可以是预制体或场景对象）
    [SerializeField] private ParticleSystem rainSplashEffect;     // 溅射效果

    [Header("下雨位置")]
    [SerializeField] private Transform rainAnchorPoint;  // 下雨粒子生成位置，不设置则用自身坐标

    [Header("音效")]
    [SerializeField] private AudioSource rainAudioSource;         // 下雨音效
    [SerializeField] private AudioClip[] rainSounds;             // 下雨音效列表（随机选择）

    [Header("随机参数范围")]
    [SerializeField] private float minIntensity = 0.3f;    // 最小强度
    [SerializeField] private float maxIntensity = 1.0f;   // 最大强度
    [SerializeField] private float minDuration = 3f;      // 最小持续时间
    [SerializeField] private float maxDuration = 8f;      // 最大持续时间

    [Header("调试")]
    [SerializeField] private bool logRainEvents = true;   // 是否打印下雨事件日志

    // 运行时状态
    private bool isRaining = false;
    private Coroutine rainCoroutine;
    private Action onRainComplete;
    private ParticleSystem rainInstance;
    private ParticleSystem splashInstance;
    private bool rainWasPrefab = false;
    private bool splashWasPrefab = false;

    // ========== 生命周期 ==========

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void Start()
    {
        InitializeParticleSystem();
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    // ========== 初始化 ==========

    /// <summary>初始化粒子系统配置</summary>
    private void InitializeParticleSystem()
    {
        if (rainParticleSystem != null)
        {
            // 初始时停止
            if (rainParticleSystem.isPlaying)
                rainParticleSystem.Stop();
        }

        if (rainSplashEffect != null)
        {
            if (rainSplashEffect.isPlaying)
                rainSplashEffect.Stop();
        }
    }

    // ========== 公共API ==========

    /// <summary>开始下雨效果</summary>
    /// <param name="intensity">下雨强度 (0-1)</param>
    /// <param name="duration">持续时间（秒）</param>
    /// <param name="onComplete">下雨结束回调</param>
    public void StartRain(float intensity, float duration, Action onComplete = null)
    {
        if (isRaining)
        {
            Log("下雨已在进行中，等待当前下雨结束");
            return;
        }

        if (rainCoroutine != null)
            StopCoroutine(rainCoroutine);

        onRainComplete = onComplete;
        rainCoroutine = StartCoroutine(RainSequence(intensity, duration));
    }

    /// <summary>停止下雨效果</summary>
    public void StopRain()
    {
        if (rainCoroutine != null)
        {
            StopCoroutine(rainCoroutine);
            rainCoroutine = null;
        }

        StopRainEffects();
    }

    // ========== 下雨序列 ==========

    /// <summary>下雨序列协程</summary>
    private IEnumerator RainSequence(float intensity, float duration)
    {
        isRaining = true;
        Log($"开始下雨 - 强度: {intensity:F2}, 持续: {duration:F2}秒");

        // 启动粒子效果
        StartRainEffects(intensity);

        // 播放音效
        PlayRainSound();

        // 等待持续时间
        yield return new WaitForSeconds(duration);

        // 淡出效果
        yield return StartCoroutine(FadeOutRain());

        // 停止效果
        StopRainEffects();

        isRaining = false;
        Log("下雨结束");

        // 回调
        onRainComplete?.Invoke();
        onRainComplete = null;
    }

    // ========== 粒子效果控制 ==========

    /// <summary>启动下雨粒子效果</summary>
    private void StartRainEffects(float intensity)
    {
        Vector3 spawnPos = rainAnchorPoint != null ? rainAnchorPoint.position : transform.position;
        spawnPos.y = 20f;

        if (rainParticleSystem != null)
        {
            rainInstance = rainParticleSystem;
            if (!rainParticleSystem.gameObject.scene.IsValid())
            {
                rainInstance = UnityEngine.Object.Instantiate(rainParticleSystem, spawnPos, Quaternion.identity);
                rainWasPrefab = true;
            }

            var emission = rainInstance.emission;
            emission.rateOverTime = intensity * 100f;

            var main = rainInstance.main;
            var startColor = main.startColor;
            var color = startColor.color;
            color.a = Mathf.Lerp(0.3f, 0.8f, intensity);
            startColor.color = color;
            main.startColor = startColor;

            if (!rainInstance.isPlaying)
                rainInstance.Play();
        }

        if (rainSplashEffect != null)
        {
            splashInstance = rainSplashEffect;
            if (!rainSplashEffect.gameObject.scene.IsValid())
            {
                splashInstance = UnityEngine.Object.Instantiate(rainSplashEffect, spawnPos, Quaternion.identity);
                splashWasPrefab = true;
            }

            var splashEmission = splashInstance.emission;
            splashEmission.rateOverTime = intensity * 50f;

            if (!splashInstance.isPlaying)
                splashInstance.Play();
        }
    }

    /// <summary>淡出下雨效果</summary>
    private IEnumerator FadeOutRain()
    {
        float fadeDuration = 1f;
        float timer = 0f;

        float initialEmissionRate = 100f;
        float initialSplashRate = 50f;

        if (rainInstance != null)
        {
            var emission = rainInstance.emission;
            initialEmissionRate = emission.rateOverTime.constant;
        }

        if (splashInstance != null)
        {
            var emission = splashInstance.emission;
            initialSplashRate = emission.rateOverTime.constant;
        }

        while (timer < fadeDuration)
        {
            timer += Time.deltaTime;
            float t = 1f - (timer / fadeDuration);

            if (rainInstance != null)
            {
                var emission = rainInstance.emission;
                emission.rateOverTime = initialEmissionRate * t;
            }

            if (splashInstance != null)
            {
                var emission = splashInstance.emission;
                emission.rateOverTime = initialSplashRate * t;
            }

            yield return null;
        }
    }

    /// <summary>停止下雨粒子效果</summary>
    private void StopRainEffects()
    {
        if (rainInstance != null && rainInstance.isPlaying)
            rainInstance.Stop();

        if (splashInstance != null && splashInstance.isPlaying)
            splashInstance.Stop();

        if (rainWasPrefab && rainInstance != null)
        {
            UnityEngine.Object.Destroy(rainInstance.gameObject);
            rainInstance = null;
            rainWasPrefab = false;
        }

        if (splashWasPrefab && splashInstance != null)
        {
            UnityEngine.Object.Destroy(splashInstance.gameObject);
            splashInstance = null;
            splashWasPrefab = false;
        }

        StopRainSound();
    }

    // ========== 音效控制 ==========

    /// <summary>播放下雨音效</summary>
    private void PlayRainSound()
    {
        if (rainAudioSource != null && rainSounds != null && rainSounds.Length > 0)
        {
            // 随机选择一个音效
            AudioClip clip = rainSounds[UnityEngine.Random.Range(0, rainSounds.Length)];
            rainAudioSource.clip = clip;
            rainAudioSource.loop = true;
            rainAudioSource.volume = 0.5f;
            rainAudioSource.Play();
        }
    }

    /// <summary>停止下雨音效</summary>
    private void StopRainSound()
    {
        if (rainAudioSource != null && rainAudioSource.isPlaying)
        {
            // 淡出音效
            StartCoroutine(FadeOutAudio());
        }
    }

    /// <summary>音效淡出</summary>
    private IEnumerator FadeOutAudio()
    {
        float fadeDuration = 0.5f;
        float timer = 0f;
        float initialVolume = rainAudioSource.volume;

        while (timer < fadeDuration)
        {
            timer += Time.deltaTime;
            rainAudioSource.volume = Mathf.Lerp(initialVolume, 0f, timer / fadeDuration);
            yield return null;
        }

        rainAudioSource.Stop();
        rainAudioSource.volume = initialVolume;  // 恢复初始音量
    }

    // ========== 随机参数生成 ==========

    /// <summary>生成随机下雨强度</summary>
    public float GenerateRandomIntensity()
    {
        return UnityEngine.Random.Range(minIntensity, maxIntensity);
    }

    /// <summary>生成随机下雨持续时间</summary>
    public float GenerateRandomDuration()
    {
        return UnityEngine.Random.Range(minDuration, maxDuration);
    }

    /// <summary>生成随机参数（强度和持续时间）</summary>
    public void GenerateRandomParams(out float intensity, out float duration)
    {
        intensity = GenerateRandomIntensity();
        duration = GenerateRandomDuration();
    }

    // ========== 查询 ==========

    /// <summary>检查是否正在下雨</summary>
    public bool IsRaining() => isRaining;

    // ========== 组件配置 ==========

    /// <summary>获取主下雨粒子系统</summary>
    public ParticleSystem GetRainParticleSystem() => rainParticleSystem;

    /// <summary>设置主下雨粒子系统</summary>
    public void SetRainParticleSystem(ParticleSystem ps)
    {
        rainParticleSystem = ps;
        InitializeParticleSystem();
    }

    /// <summary>获取溅射粒子系统</summary>
    public ParticleSystem GetSplashEffect() => rainSplashEffect;

    /// <summary>设置溅射粒子系统</summary>
    public void SetSplashEffect(ParticleSystem ps)
    {
        rainSplashEffect = ps;
    }

    /// <summary>获取下雨音效 AudioSource</summary>
    public AudioSource GetAudioSource() => rainAudioSource;

    /// <summary>设置下雨音效 AudioSource</summary>
    public void SetAudioSource(AudioSource source)
    {
        rainAudioSource = source;
    }

    /// <summary>获取下雨音效列表</summary>
    public AudioClip[] GetRainSounds() => rainSounds;

    /// <summary>设置下雨音效列表</summary>
    public void SetRainSounds(AudioClip[] sounds)
    {
        rainSounds = sounds;
    }

    /// <summary>添加单个下雨音效</summary>
    public void AddRainSound(AudioClip sound)
    {
        if (sound == null) return;

        if (rainSounds == null)
            rainSounds = new AudioClip[1] { sound };
        else
        {
            Array.Resize(ref rainSounds, rainSounds.Length + 1);
            rainSounds[rainSounds.Length - 1] = sound;
        }
    }

    // ========== 直接控制 ==========

    /// <summary>直接启动下雨粒子效果（不包含音效）</summary>
    public void StartRainParticles(float intensity)
    {
        StartRainEffects(intensity);
    }

    /// <summary>直接停止下雨粒子效果（不包含音效）</summary>
    public void StopRainParticles()
    {
        if (rainParticleSystem != null && rainParticleSystem.isPlaying)
            rainParticleSystem.Stop();

        if (rainSplashEffect != null && rainSplashEffect.isPlaying)
            rainSplashEffect.Stop();
    }

    /// <summary>直接播放下雨音效（不包含粒子）</summary>
    public void PlayRainAudio()
    {
        PlayRainSound();
    }

    /// <summary>直接停止下雨音效（不包含粒子）</summary>
    public void StopRainAudio()
    {
        StopRainSound();
    }

    // ========== 日志 ==========

    private void Log(string message)
    {
        if (logRainEvents)
        {
            Debug.Log($"[Rain] {message}");
        }
    }

    // ========== 测试 ==========

    [ContextMenu("测试下雨（随机参数）")]
    public void TestRainRandom()
    {
        float intensity, duration;
        GenerateRandomParams(out intensity, out duration);
        Debug.Log($"[Rain] 测试下雨 - 强度: {intensity:F2}, 持续: {duration:F2}秒");
        StartRain(intensity, duration);
    }

    [ContextMenu("测试下雨（固定参数）")]
    public void TestRainFixed()
    {
        StartRain(0.7f, 5f);
    }

    [ContextMenu("停止下雨")]
    public void TestStopRain()
    {
        StopRain();
    }
}
