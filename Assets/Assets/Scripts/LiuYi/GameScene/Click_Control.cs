using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Click_Control : MonoBehaviour
{
    public GameObject Study_panel;
    public Animator ani;
    public Animator panel_ani;

    void Start()
    {
        Study_panel.gameObject.SetActive(false);
    }

    void Update()
    {
        if (Input.GetMouseButtonDown(0))
        {
            Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
            RaycastHit hit;

            if (Physics.Raycast(ray, out hit))
            {
                GameObject clickedObject = hit.collider.gameObject;

                if (clickedObject.CompareTag("book"))
                {
                    Study_panel.gameObject.SetActive(true);
                }
            }
        }

        if (Input.GetKey(KeyCode.Z))
        {
            ani.SetInteger("flag",1);
        }

        if (Input.GetKey(KeyCode.Q))
        {
            panel_ani.Play("panel_animation");
        }

    }

    public void Back()
    {
        Study_panel.gameObject.SetActive(false);
    }
}
