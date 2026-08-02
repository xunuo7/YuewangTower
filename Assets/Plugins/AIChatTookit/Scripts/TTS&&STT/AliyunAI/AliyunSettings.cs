using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;

public class AliyunSettings : MonoBehaviour
{
    [Header("AccessKey ID")]
    public string m_AccessKeyId = string.Empty;

    [Header("AccessKey Secret")]
    public string m_AccessKeySecret = string.Empty;

    [Header("AppKey")]
    public string m_AppKey = string.Empty;

    [Header("区域ID")]
    public string m_RegionId = "cn-shanghai";

    [SerializeField]
    private bool m_GetTokenFromServer = true;

    public string m_Token = string.Empty;

    [SerializeField]
    private string m_TokenUrl = "https://nls-meta.cn-shanghai.aliyuncs.com/oauth/2.0/token";

    private void Awake()
    {
        LoadConfigFromFile();

        if (m_GetTokenFromServer && !string.IsNullOrEmpty(m_AccessKeyId) && !string.IsNullOrEmpty(m_AccessKeySecret))
        {
            StartCoroutine(GetToken(GetTokenAction));
        }
    }

    private void LoadConfigFromFile()
    {
        TextAsset configFile = Resources.Load<TextAsset>("AIConfig");
        if (configFile == null) return;

        AIConfig config = JsonUtility.FromJson<AIConfig>(configFile.text);
        if (config?.aliyun == null) return;

        if (string.IsNullOrEmpty(m_AccessKeyId) && !string.IsNullOrEmpty(config.aliyun.accessKeyId))
            m_AccessKeyId = config.aliyun.accessKeyId;
        if (string.IsNullOrEmpty(m_AccessKeySecret) && !string.IsNullOrEmpty(config.aliyun.accessKeySecret))
            m_AccessKeySecret = config.aliyun.accessKeySecret;
        if (string.IsNullOrEmpty(m_AppKey) && !string.IsNullOrEmpty(config.aliyun.appKey))
            m_AppKey = config.aliyun.appKey;
        if (!string.IsNullOrEmpty(config.aliyun.regionId))
            m_RegionId = config.aliyun.regionId;
    }

    private void GetTokenAction(string _token)
    {
        m_Token = _token;
    }

    private IEnumerator GetToken(System.Action<string> _callback)
    {
        System.DateTime now = System.DateTime.UtcNow;
        string timestamp = now.ToString("yyyy-MM-ddTHH:mm:ss");
        if (now.Kind == System.DateTimeKind.Utc)
        {
            timestamp += "Z";
        }
        string signatureNonce = System.Guid.NewGuid().ToString();

        string timestampEncoded = PercentEncode(timestamp);
        string signatureNonceEncoded = PercentEncode(signatureNonce);

        Dictionary<string, string> parameters = new Dictionary<string, string>
        {
            { "AccessKeyId", m_AccessKeyId },
            { "Action", "CreateToken" },
            { "SignatureMethod", "HMAC-SHA1" },
            { "SignatureNonce", signatureNonce },
            { "SignatureVersion", "1.0" },
            { "Version", "2019-02-28" },
            { "Timestamp", timestamp }
        };

        string sortedQueryString = GetCanonicalizedQueryString(parameters);
        string stringToSign = "GET&" + PercentEncode("/") + "&" + PercentEncode(sortedQueryString);

        byte[] keyBytes = System.Text.Encoding.UTF8.GetBytes(m_AccessKeySecret + "&");
        byte[] dataBytes = System.Text.Encoding.UTF8.GetBytes(stringToSign);

        byte[] hash;
        using (var hmac = new System.Security.Cryptography.HMACSHA1(keyBytes))
        {
            hash = hmac.ComputeHash(dataBytes);
        }
        string signature = PercentEncode(System.Convert.ToBase64String(hash));

        string fullUrl = m_TokenUrl + "?AccessKeyId=" + PercentEncode(m_AccessKeyId) +
            "&Action=CreateToken&SignatureMethod=HMAC-SHA1&SignatureNonce=" + signatureNonceEncoded +
            "&SignatureVersion=1.0&Version=2019-02-28&Timestamp=" + timestampEncoded +
            "&Signature=" + signature;

        using (UnityWebRequest request = new UnityWebRequest(fullUrl, "GET"))
        {
            request.downloadHandler = new DownloadHandlerBuffer();
            yield return request.SendWebRequest();

            if (request.isDone && request.result == UnityWebRequest.Result.Success)
            {
                string _msg = request.downloadHandler.text;
                string token = ExtractValueFromXml(_msg, "<Id>");
                if (!string.IsNullOrEmpty(token))
                {
                    _callback(token);
                }
            }
        }
    }

    private string GetCanonicalizedQueryString(Dictionary<string, string> parameters)
    {
        var sorted = new List<string>(parameters.Keys);
        sorted.Sort();

        List<string> encodedParts = new List<string>();
        foreach (var key in sorted)
        {
            string encodedKey = PercentEncode(key);
            string encodedValue = PercentEncode(parameters[key]);
            encodedParts.Add(encodedKey + "=" + encodedValue);
        }

        return string.Join("&", encodedParts.ToArray());
    }

    private string PercentEncode(string value)
    {
        string result = "";
        foreach (char c in value)
        {
            if ((c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == '-' || c == '_' || c == '.' || c == '~')
            {
                result += c;
            }
            else if (c == ' ')
            {
                result += "%20";
            }
            else
            {
                result += "%" + ((int)c).ToString("X2");
            }
        }
        return result;
    }

    private string ExtractValueFromXml(string xml, string tag)
    {
        int startIndex = xml.IndexOf(tag);
        if (startIndex < 0)
            return null;

        startIndex += tag.Length;
        int endIndex = xml.IndexOf("</", startIndex);
        if (endIndex < 0)
            return null;

        return xml.Substring(startIndex, endIndex - startIndex);
    }
}