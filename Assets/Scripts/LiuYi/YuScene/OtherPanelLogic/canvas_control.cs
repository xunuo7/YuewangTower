using UnityEngine;
using UnityEngine.SceneManagement;

public class GameUIController : MonoBehaviour
{
    public GameObject game_panel;
    public GameObject study_panel;
    public GameObject ui_start;
    public GameObject ui_gameover;
    public GameObject ui_pause;
    public GameObject ui_success;

    private move_control playerMove;
    private void Awake()
    {
        playerMove = FindObjectOfType<move_control>();
        if (playerMove != null) playerMove.enabled = false;
    }

    private void Start()
    {
        Time.timeScale = 1; 
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Space))
        {
            PauseGame();
        }
    }
    /// <summary>
    /// 各UI板块控制
    /// </summary>
    public void StartGame()//学习界面中[进入游戏]Button
    {
        ui_start.SetActive(false);
        ui_pause.SetActive(false);
        ui_success.SetActive(false); 
        Time.timeScale = 1;
        if (playerMove != null) playerMove.enabled = true;
    }
    public void RestartGame()//结束面板中[重新开始]Button,暂停面板中[退出游戏]Button,但是都有点问题，后续需要优化结构
    {
        SceneManager.LoadScene("YuScene");
        Time.timeScale = 1;
        ui_gameover.SetActive(false);
        ui_success.SetActive(false);
    }
    public void PauseGame()
    {
        ui_pause.SetActive(true);
        Time.timeScale = 0;
    }
    public void ReturnToGame()//暂停界面中[继续游戏]Button
    {
        ui_pause.SetActive(false);
        Time.timeScale = 1;
    }
    public void ShowStartPanel()//开始面板中[开始游戏]Button
    {
        Time.timeScale = 0;
        study_panel.SetActive(false);
        ui_start.SetActive(true);
        ui_pause.SetActive(false);
    }
    public void Again()//结束界面和成功界面中[再来一次]Button
    {
        ResetGameState();
    }
    public void ShowSuccessUI()
    {
        Debug.Log("游戏成功，显示提示UI");
        if (ui_success != null)
        {
            ui_success.SetActive(true);
        }
    }
    public void SuccessUI()
    {
        if (ui_success != null)
        {
            ui_success.SetActive(false);
        }
    }

    ///
    private void ResetGameState()
    {
        // 1. 禁用 StudyPanel → 其子物体上的 ShowText 协程会自动停止
        if (study_panel != null) study_panel.SetActive(false);

        // 2. 重置玩家移动控制器
        if (playerMove != null) playerMove.ResetState();

        // 3. 重置所有 UI 面板状态
        if (ui_start != null) ui_start.SetActive(true);
        if (ui_gameover != null) ui_gameover.SetActive(false);
        if (ui_success != null) ui_success.SetActive(false);
        if (ui_pause != null) ui_pause.SetActive(false);
        // game_panel 按需处理（通常常驻，无需改变）

        // 4. 重置时间缩放 → 开始面板显示时游戏暂停
        Time.timeScale = 0;
    }
}