using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class Compelete_End : MonoBehaviour
{
    [SerializeField] private Print_Button print_Button;

    [SerializeField] private China_CTR chinaCTR;
    
    [SerializeField] private GameObject End;

    [SerializeField] private Button end_Button;

    void Start()
    {
        End.SetActive(false);
        end_Button.onClick.AddListener(Reset);
    }


    public void OnEnd()
    {
        StartCoroutine(ShowEndDelay()); ;
    }

    private IEnumerator ShowEndDelay()
    {
        yield return new WaitForSeconds(0.5f);

        End.SetActive(true);
        GameFlowManager.Instance?.PauseGame();

        print_Button.gameObject.SetActive(false);
        print_Button.Scroll.SetActive(false);
        chinaCTR.isGameOver = true;
        
    }

    public void Reset()
    {
        GameFlowManager.Instance?.ResetTimeScale();

        if (OptimizedSceneManager.Instance != null)
        {
            OptimizedSceneManager.Instance.ReloadCurrentSubScene();
        }
        else
        {
            SceneManager.LoadScene("ChinaScene");
        }
    }
}
