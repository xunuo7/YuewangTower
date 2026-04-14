using System;
using System.Collections;
using System.Collections.Generic;
using System.Xml.Serialization;
using UnityEngine;
using UnityEngine.UI;

public class ShowText : MonoBehaviour
{
    [SerializeField] private int letterPerSecond;//显示的速度
    private Text dialogText;
    public string dialog;

    private void Start()
    {
      
    }

    private void Awake()
    {
        dialogText = GetComponent<Text>();
        StartCoroutine(TypeDialog(dialog));
    }


    public IEnumerator TypeDialog(string dialog)
    {
        dialogText.text = "";
        foreach (var letter in dialog.ToCharArray())
        {
            dialogText.text += letter;
            yield return new WaitForSeconds(1f/letterPerSecond);//字体显示停顿时间
        }
        //FindObjectOfType<GameStart>().animator.SetInteger("",0);
    }

}

