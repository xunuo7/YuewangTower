using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class fanye_ui : MonoBehaviour
{
    public GameObject text_panel;
    public GameObject text_next;
    public GameObject button;

    public void fanye_next()
    {
        gameObject.SetActive(false);
        text_panel.SetActive(false);
        text_next.SetActive(true);
        button.SetActive(true);
    }

    public void fanye_back()
    {
        gameObject.SetActive(true);
        text_panel.SetActive(true);
        text_next.SetActive(false);
        button.SetActive(false);
    }
}
