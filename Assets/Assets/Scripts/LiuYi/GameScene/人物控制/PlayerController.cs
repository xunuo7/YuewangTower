using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerController : MonoBehaviour
{
    private CharacterController cc;
    public float moveSpeed;
    public float jumpSpeed;
    private float horizontalMove, verticalMove;
    private Vector3 dir;

    public float gravity;

    private Vector3 velocity;
    public Transform groundCheck;
    public float checkRedius;
    public LayerMask groundLayer;
    public bool isGround;

    public GameObject tip_panel;

    private void Start()
    {
        cc = GetComponent<CharacterController>();
    }
    private void Update()
    {
        isGround = Physics.CheckSphere(groundCheck.position, checkRedius, groundLayer);
        if (isGround && velocity.y < 0)
        {
            velocity.y = -2f;
        }


        horizontalMove = Input.GetAxis("Horizontal") * moveSpeed;
        verticalMove = Input.GetAxis("Vertical") * moveSpeed;

        dir = transform.forward * verticalMove + transform.right * horizontalMove;
        cc.Move(dir * Time.deltaTime);

        if (Input.GetButtonDown("Jump") && isGround)
        {
            velocity.y = jumpSpeed;
        }

        velocity.y -= gravity * Time.deltaTime;
        cc.Move(velocity * Time.deltaTime);
    }

    void OnTriggerEnter(Collider collision)
    {
        if (collision.GetComponent<Collider>().name == "¥•∑¢Ã· æ")
        {
            tip_panel.SetActive(true);
        }
    }
}