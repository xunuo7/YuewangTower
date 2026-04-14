using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class canvas_control : MonoBehaviour
{
    public GameObject game_panel;
    public GameObject study_panel;
    public GameObject ui_start;
    public GameObject ui_gameover;
    public GameObject ui_pause;

    private void Start()
    {
        
        Time.timeScale = 1;
    }

    private void Awake()
    {
        FindObjectOfType<move_control>().enabled = false;
    }

    void Update()
    {
        if (Input.GetKey(KeyCode.Space)) 
       {
            pause();
        }

   }

    public void start_game()
    {
        ui_start.SetActive(false);
        ui_pause.SetActive(false);
        Time.timeScale = 1;
        FindObjectOfType<move_control>().enabled = true;
    }

    public void restart()
    {
        SceneManager.LoadScene("YuScene"); // 重新加载场景
        Time.timeScale = 1; // 恢复正常的时间流速
        ui_gameover.SetActive(false);
    }

    public void pause()
    {
        ui_pause.SetActive(true);
        Time.timeScale = 0;
    }
    public void ReturnGame()
    {
        ui_pause.SetActive(false);
        Time.timeScale = 1;
    }

    public void Game_Start()
    {
        Time.timeScale = 0;
        study_panel.SetActive(false);
        ui_pause.SetActive(false);
    }
}
