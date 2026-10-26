using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using YuewangTower.Input;

public class China_CTR : MonoBehaviour
{
    //设置游戏结束的Bool值
    public bool isGameOver = false;

    //旋转相关变量
    private float fRotSpeed = 50.0f;
    bool isRotation = false;

    //状态机的枚举变量
    public enum china_State
    {
        None,
        shape,
        paint,
        Fire,
    }

    static public china_State state = china_State.None;

    [SerializeField] private Transform[] ListBones;
    [SerializeField] private float fSpeed = 1.0f;
    [SerializeField] private float mnValue = 0.1f;
    [SerializeField] private float mxValue = 3.0f;

    [SerializeField] private Print_Button PrintButton;

    [SerializeField] private Fire fire;
    // Update is called once per frame

    private void Start()
    {
        isGameOver = false;
    }
    void Update()
    {
        if (isGameOver == false)
        {
            switch (state)
            {
                case china_State.shape:
                    Handle_shape();
                    //                print("shape");

                    isRotation = true;
                    break;
                case china_State.paint:
                    PrintButton.OnButonClick();
                    //              print("paint");

                    isRotation = true;
                    break;
                case china_State.Fire:
                    //               print("fire");
                    fire.OnFire();

                    state = china_State.None;
                    isRotation = false;
                    break;
            }
        }

        if (isRotation)
        {
            transform.Rotate(Vector3.up * fRotSpeed * Time.deltaTime);
        }

    }

    private void Handle_shape()
    {

        float bottomY = Camera.main.WorldToScreenPoint(ListBones[0].position).y;
        float topY = Camera.main.WorldToScreenPoint(ListBones[ListBones.Length - 1].position).y;

        //获取是哪一段的骨骼被bouse瞄准
        int index = (int)((GameInput.Pointer.ReadValue<Vector2>().y - bottomY) / (topY - bottomY) * ListBones.Length);
        //限制
        index = Mathf.Clamp(index, 0, ListBones.Length - 1);

        //左键放大，右键缩小
        float scaleValue = ListBones[index].localScale.x;
        /*按下鼠标左键*/
        if (GameInput.Primary.IsPressed())
        {
            scaleValue += Time.deltaTime * fSpeed;
        }
        /*按下右键*/
        if (GameInput.Secondary.IsPressed())
        {
            scaleValue -= Time.deltaTime * fSpeed;
        }

        scaleValue = Mathf.Clamp(scaleValue, mnValue, mxValue);

        ListBones[index].localScale = new Vector3(scaleValue, 0, scaleValue);
    }

}
