using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Networking;

public class BaiduSTT : MonoBehaviour
{
    [SerializeField] private BaiduSettings m_BaiduSettings;

    private const string ASR_URL = "https://vop.baidu.com/server_api";

    public void RecognizeAudio(AudioClip clip, Action<string> onResult)
    {
        if (clip == null || m_BaiduSettings == null)
        {
            onResult?.Invoke(null);
            return;
        }

        StartCoroutine(DoRecognize(clip, onResult));
    }

    private IEnumerator DoRecognize(AudioClip clip, Action<string> onResult)
    {
        if (string.IsNullOrEmpty(m_BaiduSettings.m_Token))
        {
            yield return new WaitUntil(() => !string.IsNullOrEmpty(m_BaiduSettings.m_Token));
        }

        byte[] pcmData = ConvertAudioClipToPCM16(clip);
        string base64Audio = Convert.ToBase64String(pcmData);

        string jsonBody = $"{{\"format\":\"pcm\",\"rate\":16000,\"channel\":1,\"cuid\":\"unity_client\",\"token\":\"{m_BaiduSettings.m_Token}\",\"speech\":\"{base64Audio}\",\"len\":{pcmData.Length}}}";

        using (UnityWebRequest request = new UnityWebRequest(ASR_URL, "POST"))
        {
            byte[] bodyRaw = System.Text.Encoding.UTF8.GetBytes(jsonBody);
            request.uploadHandler = new UploadHandlerRaw(bodyRaw);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");

            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.Success)
            {
                string responseText = request.downloadHandler.text;
                Debug.Log("百度STT响应: " + responseText);

                BaiduASRResponse response = JsonUtility.FromJson<BaiduASRResponse>(responseText);
                if (response != null && response.err_no == 0 && response.result != null && response.result.Length > 0)
                {
                    onResult?.Invoke(response.result[0]);
                }
                else
                {
                    Debug.LogWarning("百度语音识别失败: " + (response != null ? response.err_msg : "未知错误"));
                    onResult?.Invoke(null);
                }
            }
            else
            {
                Debug.LogError("百度STT请求失败: " + request.error);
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
    private class BaiduASRResponse
    {
        public int err_no;
        public string err_msg;
        public string[] result;
    }
}
