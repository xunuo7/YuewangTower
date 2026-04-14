using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
public class SceneLoader : MonoBehaviour
{
    public void LoadSubGameScene(string sceneName)
    {
        Debug.Log("正在加载子游戏场景: " + sceneName);
        SceneManager.LoadScene(sceneName);
    }
}