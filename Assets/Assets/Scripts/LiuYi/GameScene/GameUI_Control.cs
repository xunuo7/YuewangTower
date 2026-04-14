using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameUI_Control : MonoBehaviour
{
    public GameObject In_Light;
    public GameObject Out_Light;
    public GameObject Notice_panel;
    public GameObject Plot_panel;
    public GameObject trigger;
    void Start()
    {

    }
    private void Awake()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (scene.name == "GameOver")
        {
            In_Light.SetActive(false);
            Out_Light.SetActive(false);
            Invoke("show_Notice", 1);
            trigger.SetActive(true);
        }
        if(scene.name == "GameScene")
        {
            Plot_panel.SetActive(true);
        }
    }

    void Update()
    {
        
    }

    public void show_Notice()
    {
        Notice_panel.SetActive(true);
        Invoke("hide_Notice", 2);
    }

    public void hide_Notice()
    {
        Notice_panel.SetActive(false);
    }

    public void hide_Plot()
    {
        Plot_panel.SetActive(false);
    }

}
