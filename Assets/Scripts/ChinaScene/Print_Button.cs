using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class Print_Button : MonoBehaviour
{
    //¹öÂÖÒþ²Ø
    public GameObject Scroll;

    [SerializeField] GameObject china;

    [SerializeField] GameObject turn;

    [SerializeField] Button Paint1;
    [SerializeField] Button Paint2;
    [SerializeField] Button Paint3;

    [SerializeField] Material Paint1_tree;
    [SerializeField] Material Paint2_qing;
    [SerializeField] Material Paint3_flower;

    private Renderer china_Renderer;
    // Start is called before the first frame update
    void Start()
    {
        Scroll.SetActive(false);

        turn.SetActive(false);
        Paint1.onClick.AddListener(OnPaint1);
        Paint2.onClick.AddListener(OnPaint2);
        Paint3.onClick.AddListener(OnPaint3);

        china_Renderer = china.GetComponent<Renderer>();
    }

    private void OnPaint1()
    {
        china_Renderer.material = Paint1_tree;
    }

    private void OnPaint2()
    {
        china_Renderer.material = Paint2_qing;
    }

    private void OnPaint3()
    {
        china_Renderer.material = Paint3_flower;
    }

    public void OnButonClick()
    {
        turn.SetActive(true);
        Scroll.SetActive(true);
    }
}
