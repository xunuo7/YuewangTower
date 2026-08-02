using System.Collections;
using UnityEngine;
using UnityEngine.Networking;
using Newtonsoft.Json;

public class DeepSeekDialogueManager : MonoBehaviour
{
    private string apiKey;
    private string apiUrl;
    private string modelName;
    private int maxTokens = 1000;

    private static DeepSeekDialogueManager instance;

    public static DeepSeekDialogueManager GetInstance()
    {
        if (instance == null)
        {
            GameObject go = new GameObject("DeepSeekDialogueManager");
            instance = go.AddComponent<DeepSeekDialogueManager>();
            DontDestroyOnLoad(go);
        }
        return instance;
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
        DontDestroyOnLoad(gameObject);

        LoadConfig();
    }

    private void LoadConfig()
    {
        TextAsset configFile = Resources.Load<TextAsset>("AIConfig");
        if (configFile == null)
        {
            Debug.LogError("未找到 AIConfig.json，请从 AIConfig.example.json 复制并填入真实密钥");
            return;
        }

        AIConfig config = JsonConvert.DeserializeObject<AIConfig>(configFile.text);
        if (config?.deepseek == null)
        {
            Debug.LogError("AIConfig.json 中缺少 deepseek 配置");
            return;
        }

        apiKey = config.deepseek.apiKey;
        apiUrl = config.deepseek.apiUrl;
        modelName = config.deepseek.modelName;

        if (string.IsNullOrEmpty(apiKey))
        {
            Debug.LogError("AIConfig.json 中 deepseek.apiKey 为空，请填入真实密钥");
        }
    }

    public void SendMessageToDeepSeek(string data, System.Action<string> onComplete)
    {
        StartCoroutine(PostRequest(data, onComplete));
    }

    private IEnumerator PostRequest(string message, System.Action<string> onComplete)
    {
        var requestBody = new
        {
            model = modelName,
            max_tokens = maxTokens,
            messages = new[]
            {
                new { role = "user", content = message }
            },
        };

        string jsonBody = JsonConvert.SerializeObject(requestBody);
        Debug.Log("发送内容:" + jsonBody);

        UnityWebRequest request = new UnityWebRequest(apiUrl, "POST");
        byte[] bodyRaw = System.Text.Encoding.UTF8.GetBytes(jsonBody);

        request.uploadHandler = new UploadHandlerRaw(bodyRaw);
        request.downloadHandler = new DownloadHandlerBuffer();
        request.SetRequestHeader("Content-Type", "application/json");
        request.SetRequestHeader("Authorization", "Bearer " + apiKey);

        yield return request.SendWebRequest();

        if (request.result == UnityWebRequest.Result.ConnectionError || request.result == UnityWebRequest.Result.ProtocolError)
        {
            Debug.LogError($"请求错误: {request.result}, Error: {request.error}, Response: {request.downloadHandler.text}");
            onComplete?.Invoke(null);
        }
        else
        {
            string responseJson = request.downloadHandler.text;
            Debug.Log("响应:" + responseJson);

            var response = JsonConvert.DeserializeObject<DeepSeekResponse>(responseJson);
            if (response != null && response.choices != null && response.choices.Length > 0)
            {
                string reply = response.choices[0].message.content;
                Debug.Log("DeepSeek回复:" + reply);
                onComplete?.Invoke(reply);
            }
            else
            {
                Debug.LogError("解析响应失败");
                onComplete?.Invoke(null);
            }
        }
        request.Dispose();
    }

    private class DeepSeekResponse
    {
        public Choice[] choices;
    }

    private class Choice
    {
        public Message message;
    }

    private class Message
    {
        public string content;
    }
}

[System.Serializable]
public class AIConfig
{
    public DeepSeekConfig deepseek;
    public AliyunConfig aliyun;
}

[System.Serializable]
public class DeepSeekConfig
{
    public string apiKey;
    public string apiUrl;
    public string modelName;
}

[System.Serializable]
public class AliyunConfig
{
    public string accessKeyId;
    public string accessKeySecret;
    public string appKey;
    public string regionId;
}