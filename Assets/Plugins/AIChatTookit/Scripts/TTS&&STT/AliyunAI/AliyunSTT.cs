using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Networking;

public class AliyunSTT : MonoBehaviour
{
    [SerializeField]
    private AliyunSettings m_AliyunSettings;

    private const string ASR_URL_FORMAT = "https://nls-gateway-cn-shanghai.aliyuncs.com/stream/v1/asr?appkey={0}&format=pcm&sample_rate=16000&enable_punctuation_prediction=true&enable_inverse_text_normalization=true";

    public void RecognizeAudio(AudioClip clip, Action<string> onResult)
    {
        if (clip == null || m_AliyunSettings == null)
        {
            onResult?.Invoke(null);
            return;
        }

        StartCoroutine(DoRecognize(clip, onResult));
    }

    private IEnumerator DoRecognize(AudioClip clip, Action<string> onResult)
    {
        if (string.IsNullOrEmpty(m_AliyunSettings.m_Token))
        {
            yield return new WaitUntil(() => !string.IsNullOrEmpty(m_AliyunSettings.m_Token));
        }

        byte[] pcmData = ConvertAudioClipToPCM16(clip);
        string asrUrl = string.Format(ASR_URL_FORMAT, m_AliyunSettings.m_AppKey);

        using (UnityWebRequest request = new UnityWebRequest(asrUrl, "POST"))
        {
            request.uploadHandler = new UploadHandlerRaw(pcmData);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("X-NLS-Token", m_AliyunSettings.m_Token);
            request.SetRequestHeader("Content-Type", "application/octet-stream");

            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.Success)
            {
                string responseText = request.downloadHandler.text;
                AliyunASRResponse response = JsonUtility.FromJson<AliyunASRResponse>(responseText);
                if (response != null && response.status == 20000000 && !string.IsNullOrEmpty(response.result))
                {
                    onResult?.Invoke(response.result);
                }
                else
                {
                    onResult?.Invoke(null);
                }
            }
            else
            {
                onResult?.Invoke(null);
            }
        }
    }

    private byte[] ConvertAudioClipToPCM16(AudioClip clip)
    {
        float[] samples = new float[clip.samples * clip.channels];
        clip.GetData(samples, 0);

        byte[] pcmData = new byte[samples.Length * 2];
        int byteIndex = 0;

        for (int i = 0; i < samples.Length; i++)
        {
            short value = (short)(Mathf.Clamp(samples[i], -1f, 1f) * short.MaxValue);
            pcmData[byteIndex] = (byte)(value & 0xFF);
            pcmData[byteIndex + 1] = (byte)((value >> 8) & 0xFF);
            byteIndex += 2;
        }

        return pcmData;
    }

    [Serializable]
    private class AliyunASRResponse
    {
        public string task_id;
        public string result;
        public int status;
        public string message;
    }
}