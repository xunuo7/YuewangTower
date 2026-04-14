using UnityEngine;
using UnityEngine.SceneManagement;

public class LiYiToMenuClicker : MonoBehaviour
{
    // 玩家点击此模型后，跳转到 MenuScene
    public GameObject clickToStartPrompt;

    private void OnMouseDown()
    {
        Debug.Log("玩家点击了六艺模型，跳转到主菜单场景");
        if (clickToStartPrompt != null)
        {
            Destroy(clickToStartPrompt);
            Debug.Log("UI 提示已销毁");
        }
        SceneManager.LoadScene("MenuScene"); // 跳转到 MenuScene
    }
}