using System.Collections;
using System.Collections.Generic;
using UnityEditorInternal;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class Compelete_End : MonoBehaviour
{
    //print_Button������
    [SerializeField] private Print_Button print_Button;

    // ���� China_CTR
    [SerializeField] private China_CTR chinaCTR;//�����޸���Ϸ������Boolֵ

    //End UI���
    [SerializeField] private GameObject End;

    [SerializeField] private Button end_Button;

    // Start is called before the first frame update
    void Start()
    {
        End.SetActive(false);
        end_Button.onClick.AddListener(Reset);
    }

    // Update is called once per frame
    void Update()
    {
        
    }


    //UI��ʾ
    public void OnEnd()
    {
        StartCoroutine(ShowEndDelay()); ;
    }

    private IEnumerator ShowEndDelay()
    {
        yield return new WaitForSeconds(0.5f);

        //UI��ʾ
        End.SetActive(true);
        Time.timeScale = 0f;

        print_Button.gameObject.SetActive(false);
        print_Button.Scroll.SetActive(false);
        chinaCTR.isGameOver = true;
        
    }

    public void Reset()
    {
        SceneManager.LoadScene("ChinaScene");
        Time.timeScale = 1.0f;
    }
}
