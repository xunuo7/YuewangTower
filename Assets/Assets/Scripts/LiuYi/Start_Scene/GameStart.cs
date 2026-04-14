using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class GameStart : MonoBehaviour
{
    float timer = 0;
    public Animator camera_animator;
    public Animator player_animator;
    public GameObject obj;
    public GameObject chat;
    public GameObject Tishi;

    void Start()
    {

    }

    void Update()
    {
        timer += Time.deltaTime;
        if (Input.GetKeyDown(KeyCode.E))
        {
            Tishi.SetActive(true);
        }
        if (Input.GetKeyDown(KeyCode.Q))
        {
            chat.SetActive(true);
            player_animator.SetInteger("flag", 1);
            Tishi.SetActive(false);
        }

    }

    public void AnimationPlay()
    {
        camera_animator.SetTrigger("play");
        obj.SetActive(false);       
    }
}
