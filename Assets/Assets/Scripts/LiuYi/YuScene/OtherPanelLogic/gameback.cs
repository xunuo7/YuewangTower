using UnityEngine;

public class GameExitHandler : MonoBehaviour
{
    // 该方法用于退出游戏，返回桌面（或退出应用）
    public void QuitGame()
    {
            Application.Quit();
    }
}
