using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class button_cmd : MonoBehaviour
{
    [SerializeField] private Button shapedButton;
    [SerializeField] private Button paintButton;
    [SerializeField] private Button fireButton;


    private void Awake()
    {
        shapedButton.onClick.AddListener(OnshapedButton);
        paintButton.onClick.AddListener(OnPaintButton);
        fireButton.onClick.AddListener(OnFiredButton);
    }

    //×´Ì¬»úµÄ¿ØÖÆ
    public void OnshapedButton()
    {
        China_CTR.state=China_CTR.china_State.shape;
    }
    public void OnPaintButton()
    {
        China_CTR.state = China_CTR.china_State.paint;
    }
    public void OnFiredButton()
    {
        China_CTR.state = China_CTR.china_State.Fire;
    }
}
