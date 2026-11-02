// MiniGameExit.cs - 与OptimizedSceneManager配合使用
using UnityEngine;
using UnityEngine.UI;

public class MiniGameExit : MonoBehaviour
{
    [Header("基本设置")]
    [SerializeField] private Button exitButton;

    private void Start()
    {
        if (exitButton == null)
            exitButton = GetComponent<Button>();

        if (exitButton != null)
            exitButton.onClick.AddListener(ExitNow);
    }

    /// <summary>
    /// 退出当前子场景：禁用按钮防止重复点击，然后交给 OptimizedSceneManager 返回主场景
    /// </summary>
    public void ExitNow()
    {
        if (exitButton != null)
            exitButton.interactable = false;

        OptimizedSceneManager.Instance.ReturnToMainScene();
    }
}
