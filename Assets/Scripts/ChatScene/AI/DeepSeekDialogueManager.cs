using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Networking;
using Newtonsoft.Json;

public class DeepSeekDialogueManager : MonoBehaviour
{
    private const string ApiConfigResource = "AIConfig";
    private const string GuidePrompt = "你是《越王楼》的向导灵雨。用简洁中文回答玩家的问题，只采用下方经游戏解锁的背景资料。资料不足就说明，勿编造剧情、操作键位或任务进度。";
    private string apiKey;
    private string apiUrl;
    private string modelName;
    private const int MaxTokens = 1000;
    private GameGuideKnowledge knowledge;

    private static DeepSeekDialogueManager instance;

    public static DeepSeekDialogueManager GetInstance()
    {
        if (instance == null)
        {
            GameObject go = new GameObject("DeepSeekDialogueManager");
            instance = go.AddComponent<DeepSeekDialogueManager>();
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

        knowledge = GameGuideKnowledge.Load();
    }

    private bool LoadConfig()
    {
        TextAsset configFile = Resources.Load<TextAsset>(ApiConfigResource);
        try
        {
            var config = configFile == null ? null : JsonConvert.DeserializeObject<AIConfig>(configFile.text)?.deepseek;
            if (config == null || string.IsNullOrWhiteSpace(config.apiKey) ||
                string.IsNullOrWhiteSpace(config.modelName) ||
                !Uri.TryCreate(config.apiUrl, UriKind.Absolute, out var endpoint) ||
                (endpoint.Scheme != Uri.UriSchemeHttps && endpoint.Scheme != Uri.UriSchemeHttp))
            {
                Debug.LogWarning("AIConfig 的模型服务配置不完整");
                return false;
            }
            apiKey = config.apiKey;
            apiUrl = config.apiUrl;
            modelName = config.modelName;
            return true;
        }
        catch (JsonException)
        {
            Debug.LogWarning("AIConfig 的 JSON 格式错误");
            return false;
        }
    }

    public void SendMessage(string question, Action<string> onComplete)
    {
        if (knowledge == null)
        {
            onComplete?.Invoke("游戏知识库暂时无法读取。");
            return;
        }

        var (reply, background) = knowledge.Lookup(question);
        if (reply != null)
        {
            onComplete?.Invoke(reply);
            return;
        }

        if (apiKey == null && !LoadConfig())
        {
            onComplete?.Invoke("背景问答服务暂时不可用。");
            return;
        }
        StartCoroutine(PostRequest(question, background, onComplete));
    }

    private IEnumerator PostRequest(string message, string background, Action<string> onComplete)
    {
        var requestBody = new
        {
            model = modelName,
            max_tokens = MaxTokens,
            messages = new[]
            {
                new { role = "system", content = $"{GuidePrompt}\n\n已解锁的游戏资料\n{background}" },
                new { role = "user", content = message }
            },
        };

        string jsonBody = JsonConvert.SerializeObject(requestBody);

        using var request = new UnityWebRequest(apiUrl, "POST");
        byte[] bodyRaw = System.Text.Encoding.UTF8.GetBytes(jsonBody);

        request.uploadHandler = new UploadHandlerRaw(bodyRaw);
        request.downloadHandler = new DownloadHandlerBuffer();
        request.SetRequestHeader("Content-Type", "application/json");
        request.SetRequestHeader("Authorization", "Bearer " + apiKey);

        yield return request.SendWebRequest();

        if (request.result != UnityWebRequest.Result.Success)
        {
            Debug.LogWarning($"背景问答请求失败（HTTP {request.responseCode}）");
            onComplete?.Invoke(null);
            yield break;
        }

        string reply = null;
        try
        {
            var response = JsonConvert.DeserializeObject<DeepSeekResponse>(request.downloadHandler.text);
            if (response?.choices?.Length > 0) reply = response.choices[0]?.message?.content;
        }
        catch (JsonException)
        {
            Debug.LogWarning("背景问答响应格式错误");
        }
        onComplete?.Invoke(reply);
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

