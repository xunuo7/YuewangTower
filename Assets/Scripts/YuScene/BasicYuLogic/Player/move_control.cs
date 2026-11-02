using UnityEngine;
using YuewangTower.Input;

public class move_control : MonoBehaviour
{
    public float speed;
    public float turnSpeed;
    public GameObject GameOver;
    public GameObject SuccessPanel;
    public Animator animator;
    public LayerMask groundLayer;

    private Vector3 startPosition;
    private Quaternion startRotation;
    private float horizontalInput;
    private bool isGameEnded;  // 防止重复触发

    private void Awake()
    {
        startPosition = transform.position;
        startRotation = transform.rotation;
        animator.Play("hourse_animation");
    }

    void Update()
    {
        float target = GameInput.InspectMove.ReadValue<Vector2>().x;
        if (target != 0f && Mathf.Sign(target) != Mathf.Sign(horizontalInput)) horizontalInput = 0f;
        horizontalInput = Mathf.MoveTowards(horizontalInput, target, 3f * Time.deltaTime);
        float x = horizontalInput;
        transform.Translate(x * turnSpeed * Time.deltaTime, 0, speed * Time.deltaTime);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (isGameEnded) return;

        if (other.CompareTag("barrier"))
        {
            isGameEnded = true;
            GameFlowManager.Instance?.PauseGame();
            GameOver.SetActive(true);
        }
        else if (other.CompareTag("Finish"))
        {
            isGameEnded = true;
            GameFlowManager.Instance?.PauseGame();
            SuccessPanel.SetActive(true);
        }
    }

    /// <summary>
    /// 重置玩家的位置、动画、碰撞标志等
    /// </summary>
    public void ResetState()
    {
        transform.position = startPosition;
        transform.rotation = startRotation;
        animator.Play("hourse_animation");
        isGameEnded = false;
        enabled = false;   // 重置后禁止移动，等待开始游戏

        // 确保 UI 面板隐藏
        if (GameOver != null) GameOver.SetActive(false);
        if (SuccessPanel != null) SuccessPanel.SetActive(false);
    }
}