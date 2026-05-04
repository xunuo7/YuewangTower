using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Networking;

public class AliyunTTS : MonoBehaviour
{
    [SerializeField]
    private AliyunSettings m_AliyunSettings;

    private const string TTS_URL_FORMAT = "https://nls-gateway-cn-shanghai.aliyuncs.com/stream/v1/tts";

    private AudioSource m_AudioSource;

    private void Awake()
    {
        m_AudioSource = gameObject.AddComponent<AudioSource>();
    }

    public void Speak(string text, Action onComplete = null)
    {
        if (string.IsNullOrEmpty(text))
            return;

        Stop();
        StartCoroutine(DoSpeak(text, onComplete));
    }

    public void Stop()
    {
        if (m_AudioSource != null)
            m_AudioSource.Stop();
        StopAllCoroutines();
    }

    private IEnumerator DoSpeak(string text, Action onComplete)
    {
        if (string.IsNullOrEmpty(m_AliyunSettings?.m_Token))
        {
            yield return new WaitUntil(() => !string.IsNullOrEmpty(m_AliyunSettings?.m_Token));
        }

        string jsonBody = "{\"appkey\":\"" + m_AliyunSettings.m_AppKey +
                         "\",\"text\":\"" + EscapeJson(text) +
                         "\",\"format\":\"pcm\",\"sample_rate\":16000,\"voice\":\"zhixiaobai\"}";
        byte[] bodyData = System.Text.Encoding.UTF8.GetBytes(jsonBody);

        using (UnityWebRequest request = new UnityWebRequest(TTS_URL_FORMAT, "POST"))
        {
            request.uploadHandler = new UploadHandlerRaw(bodyData);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("X-NLS-Token", m_AliyunSettings.m_Token);
            request.SetRequestHeader("Content-Type", "application/json");

            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.Success)
            {
                byte[] pcmData = request.downloadHandler.data;
                if (pcmData != null && pcmData.Length > 0)
                {
                    AudioClip clip = CreateAudioClipFromPCM(pcmData, 16000);
                    if (clip != null)
                    {
                        m_AudioSource.clip = clip;
                        m_AudioSource.Play();
                    }
                }
            }
        }

        onComplete?.Invoke();
    }

    private string EscapeJson(string text)
    {
        return text.Replace("\\", "\\\\")
                   .Replace("\"", "\\\"")
                   .Replace("\n", "\\n")
                   .Replace("\r", "\\r")
                   .Replace("\t", "\\t");
    }

    private AudioClip CreateAudioClipFromPCM(byte[] pcmData, int sampleRate)
    {
        int sampleCount = pcmData.Length / 2;
        AudioClip clip = AudioClip.Create("TTS", sampleCount, 1, sampleRate, false);

        float[] samples = new float[sampleCount];
        for (int i = 0; i < sampleCount; i++)
        {
            short value = BitConverter.ToInt16(pcmData, i * 2);
            samples[i] = value / 32768f;
        }

        clip.SetData(samples, 0);
        return clip;
    }
}