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
