using UnityEngine;
using UnityEngine.SceneManagement;

public class move_control : MonoBehaviour
{
    public float speed;
    public float turnSpeed;
    public GameObject GameOver;
    public GameObject win;
    public Animator animator;

    private void Awake()
    {
        animator.Play("hourse_animation");
    }

    void Update()
    {
        float x = Input.GetAxis("Horizontal");
        transform.Translate(x * turnSpeed * Time.deltaTime, 0, speed * Time.deltaTime);  
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.tag == "barrier")
        {
            Time.timeScale = 0;
            GameOver.SetActive(true);
        }
        if (other.tag == "cube")
        {
            Time.timeScale = 0;
            win.SetActive(true);
        }
    }

}