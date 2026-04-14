using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class UI_Control : MonoBehaviour
{
    public GameObject 详情页面;
    public GameObject text;
    private GameObject option;

    public void Start()
    {
        option = GameObject.FindWithTag("book");
    }
    public void show_ui()
    {
        详情页面.SetActive(true);
        Invoke("show_text", 1);
    }

    public void hide_ui()
    {
        详情页面.SetActive(false);
        //text.SetActive(false);
    }

    public void show_text()
    {
        text.SetActive(true);
    }

    public void show_options() 
    { 
        option.SetActive(true);
    }

    public void hide_ui1()
    {
        text.SetActive(false);
    }
}
