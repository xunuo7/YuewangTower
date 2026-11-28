using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

/// <summary>Baidu speech authentication, short sentence recognition and the guide's spoken replies.</summary>
public sealed class BaiduSpeechService : MonoBehaviour
{
    private const string ConfigResource = "AIConfig";
    private const string TokenEndpoint = "https://aip.baidubce.com/oauth/2.0/token";
    private const string RecognitionEndpoint = "https://aip.baidubce.com/rest/2.0/speech/publiccloudspeech/v1/voice/server_api";
    private const string SynthesisEndpoint = "https://tsn.baidu.com/text2audio";
    private const string RecognitionModel = "qianfan-asr-v1";
    private const int SampleRate = 16000;
    private BaiduSpeechConfig config;
    private string token;
    private long expiresAt;
    private bool requestingToken;
    private readonly string clientId = Guid.NewGuid().ToString("N");
    private AudioSource speaker;
    private Coroutine speaking;
    public string LastError { get; private set; }
    public bool TokenReady => !string.IsNullOrEmpty(token) && DateTimeOffset.UtcNow.ToUnixTimeSeconds() < expiresAt - 60;

    private void Awake()
    {
        speaker = gameObject.AddComponent<AudioSource>();
        var file = Resources.Load<TextAsset>(ConfigResource);
        try { config = file == null ? null : JsonUtility.FromJson<AIConfig>(file.text)?.baidu; }
        catch (ArgumentException) { LastError = "AIConfig.json 格式错误。"; }
    }

    public IEnumerator EnsureToken()
    {
        if (TokenReady) yield break;
        if (requestingToken)
        {
            yield return new WaitUntil(() => !requestingToken);
            yield break;
        }
        if (config == null || string.IsNullOrWhiteSpace(config.apiKey) || string.IsNullOrWhiteSpace(config.secretKey))
        {
            LastError = "请在 AIConfig.json 的 baidu 节点填写 API Key 和 Secret Key。";
            yield break;
        }
        requestingToken = true;
        LastError = null;
        var form = new WWWForm();
        form.AddField("grant_type", "client_credentials");
        form.AddField("client_id", config.apiKey.Trim());
        form.AddField("client_secret", config.secretKey.Trim());
        using (var request = UnityWebRequest.Post(TokenEndpoint, form))
        {
            request.timeout = 20;
            yield return request.SendWebRequest();
            TokenResponse response = null;
            try { response = JsonUtility.FromJson<TokenResponse>(request.downloadHandler.text); }
            catch (ArgumentException) { LastError = "百度语音鉴权结果无法读取。"; }
            if (request.result == UnityWebRequest.Result.Success && !string.IsNullOrEmpty(response?.access_token))
            {
                token = response.access_token;
                expiresAt = DateTimeOffset.UtcNow.ToUnixTimeSeconds() + response.expires_in;
            }
            else
            {
                LastError = response?.error_description switch
                {
                    "unknown client id" => "百度 API Key 无效，请从应用列表复制完整 API Key。",
                    "Client authentication failed" => "百度 Secret Key 不匹配，请复制同一应用的 Secret Key。",
                    _ => "百度语音鉴权失败，请检查网络和应用权限。"
                };
                Debug.LogWarning($"[BaiduSpeech] Token request failed: HTTP {request.responseCode}, code={response?.error ?? "network_or_invalid_response"}");
            }
        }
        requestingToken = false;
    }

    public void RecognizeAudio(AudioClip clip, Action<string> onResult)
    {
        LastError = null;
        if (clip == null) { LastError = "没有可识别的录音。"; onResult(null); return; }
        byte[] pcm = EncodePcm16(clip);
        if (pcm == null) { LastError = "无法读取录音数据。"; onResult(null); return; }
        StartCoroutine(Recognize(pcm, onResult));
    }

    private IEnumerator Recognize(byte[] pcm, Action<string> onResult)
    {
        yield return EnsureToken();
        if (!TokenReady) { onResult(null); yield break; }
        var body = new RecognitionRequest
        {
            format = "pcm", rate = SampleRate, channel = 1, cuid = clientId, token = token,
            model = RecognitionModel, speech = Convert.ToBase64String(pcm), len = pcm.Length
        };
        using (var request = new UnityWebRequest(RecognitionEndpoint, UnityWebRequest.kHttpVerbPOST))
        {
            request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(JsonUtility.ToJson(body)));
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            request.timeout = 30;
            yield return request.SendWebRequest();
            RecognitionResponse response = null;
            try { response = JsonUtility.FromJson<RecognitionResponse>(request.downloadHandler.text); }
            catch (ArgumentException) { LastError = "百度语音识别结果无法读取。"; }
            if (request.result == UnityWebRequest.Result.Success && response?.err_no == 0 && response.result?.Length > 0)
            {
                onResult(response.result[0]);
                yield break;
            }
            LastError = response?.err_no == 3301 ? "没有听清语音，请靠近麦克风重试。" : "百度语音识别失败，请检查网络、应用授权和可用额度。";
            Debug.LogWarning($"[BaiduSpeech] ASR failed: HTTP {request.responseCode}, code={response?.err_no}");
            onResult(null);
        }
    }

    private static byte[] EncodePcm16(AudioClip clip)
    {
        float[] samples = new float[clip.samples * clip.channels];
        if (!clip.GetData(samples, 0)) return null;
        int frames = Mathf.Max(1, Mathf.RoundToInt(clip.samples * (float)SampleRate / clip.frequency));
        var pcm = new byte[frames * 2];
        for (int i = 0; i < frames; i++)
        {
            float position = i * (float)clip.frequency / SampleRate;
            int first = Mathf.Min((int)position, clip.samples - 1), second = Mathf.Min(first + 1, clip.samples - 1);
            float value = 0;
            for (int c = 0; c < clip.channels; c++)
                value += Mathf.Lerp(samples[first * clip.channels + c], samples[second * clip.channels + c], position - first);
            short sample = (short)(Mathf.Clamp(value / clip.channels, -1, 1) * short.MaxValue);
            pcm[i * 2] = (byte)(sample & 255);
            pcm[i * 2 + 1] = (byte)((sample >> 8) & 255);
        }
        return pcm;
    }

    public void Speak(string text)
    {
        StopSpeaking();
        if (!string.IsNullOrWhiteSpace(text)) speaking = StartCoroutine(Synthesize(text));
    }

    private IEnumerator Synthesize(string text)
    {
        yield return EnsureToken();
        if (!TokenReady) yield break;
        var form = new WWWForm();
        form.AddField("tex", Uri.EscapeDataString(text));
        form.AddField("tok", token);
        form.AddField("cuid", clientId);
        form.AddField("ctp", 1);
        form.AddField("lan", "zh");
        form.AddField("per", 0);
        form.AddField("aue", 4);
        using (var request = UnityWebRequest.Post(SynthesisEndpoint, form))
        {
            request.timeout = 25;
            yield return request.SendWebRequest();
            if (request.result != UnityWebRequest.Result.Success ||
                !(request.GetResponseHeader("Content-Type")?.StartsWith("audio/", StringComparison.OrdinalIgnoreCase) ?? false))
            {
                Debug.LogWarning($"[BaiduSpeech] TTS failed: HTTP {request.responseCode}; check speech synthesis authorization.");
                yield break;
            }
            byte[] pcm = request.downloadHandler.data;
            float[] samples = new float[pcm.Length / 2];
            for (int i = 0; i < samples.Length; i++) samples[i] = (short)(pcm[i * 2] | pcm[i * 2 + 1] << 8) / 32768f;
            if (samples.Length == 0) yield break;
            if (speaker.clip != null) Destroy(speaker.clip);
            speaker.clip = AudioClip.Create("BaiduSpeechReply", samples.Length, 1, SampleRate, false);
            speaker.clip.SetData(samples, 0);
            speaker.Play();
        }
    }

    public void StopSpeaking()
    {
        if (speaking != null) { StopCoroutine(speaking); speaking = null; }
        if (speaker != null) speaker.Stop();
    }
    private void OnDisable() { StopSpeaking(); StopAllCoroutines(); requestingToken = false; }
    private void OnDestroy() { if (speaker != null && speaker.clip != null) Destroy(speaker.clip); }
    [Serializable] private class TokenResponse { public string access_token; public long expires_in; public string error, error_description; }
    [Serializable] private class RecognitionRequest { public string format, cuid, token, model, speech; public int rate, channel, len; }
    [Serializable] private class RecognitionResponse { public int err_no; public string[] result; }
}
