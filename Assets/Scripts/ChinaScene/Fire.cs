using System.Collections;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;

public class Fire : MonoBehaviour
{
    [SerializeField] private GameObject Fire_Object;
    // Start is called before the first frame update

    //END UI´æ·Å
    [SerializeField] private Compelete_End End_Ui;

    private Coroutine fireCoroutine;
    void Start()
    {
        Fire_Object.SetActive(false);

    }

    public void OnFire()
    {
        if( fireCoroutine != null)
        {
            StopCoroutine(fireCoroutine);
        }

        fireCoroutine = StartCoroutine(FireDelay());

        
    }

    private IEnumerator FireDelay()
    {
        Fire_Object.SetActive(true);
        yield return new WaitForSeconds(3.5f);
        Fire_Object.SetActive(false);

        End_Ui.OnEnd();
        fireCoroutine = null;
    }
}
