using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;//使用IPointerClickHandler接口需将其引入
using UnityEngine.SceneManagement;//使用SceneManager需将其引入

public class OptionClick : MonoBehaviour, IPointerClickHandler
{
    private GameObject obj;
    private GameObject panel;
    private Transform ui_panel;
    private Transform child;
    public void Start()
    {
        obj = GameObject.FindWithTag("Player");
        /*panel = GameObject.FindWithTag("panel");
        ui_panel = GameObject.FindWithTag("book");
        child = ui_panel.Find("Text");*/
    } 

    public void OnPointerClick(PointerEventData eventData)
    {
        //ui_panel.SetActive(false);
        //panel.SetActive(true);
        if (GetComponentInChildren<Text>().text == "肃拜礼")
        {
            obj.GetComponent<Animator>().SetTrigger("S");
            //child.GetComponent<Text>().text = "000";
        }

        if (GetComponentInChildren<Text>().text == "叉手礼")
        {
            obj.GetComponent<Animator>().SetTrigger("C");
            //child.GetComponent<Text>().text = "";
        }

        if (GetComponentInChildren<Text>().text == "万福礼")
        {
            obj.GetComponent<Animator>().SetTrigger("W");
            //child.GetComponent<Text>().text = "";
        }

        if (GetComponentInChildren<Text>().text == "鞠躬礼")
        {
            obj.GetComponent<Animator>().SetTrigger("J");
           // child.GetComponent<Text>().text = "";
        }
    }

}



