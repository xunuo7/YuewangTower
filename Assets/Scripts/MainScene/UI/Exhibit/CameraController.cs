using UnityEngine;
using YuewangTower.Input;
using DG.Tweening;

public class CameraController : MonoBehaviour
{
    [Header("瞄准目标（你的3D模型）")]
    public Transform target;

    [Header("旋转设置")]
    public float rotateSpeed = 0.5f;
    public float minAngle = -60f;
    public float maxAngle = 60f;

    [Header("缩放设置")]
    public float minDistance = 1.5f;
    public float maxDistance = 10f;
    public float zoomSpeed = 0.3f;

    [Header("DOTween 平滑")]
    public float smoothTime = 0.15f;

    // 核心：记录初始偏移、初始角度、初始距离
    private Vector3 initialOffset;
    private float currentDistance;
    private float targetDistance;
    private float angleX;
    private float angleY;

    void Start()
    {
        if (target == null) return;

        // ✅ 1. 记录编辑模式下，相机相对于模型的初始偏移（核心！不会再强制拉到正前方）
        initialOffset = transform.position - target.position;

        // ✅ 2. 读取你编辑模式下的初始距离、初始角度，完全不修改
        currentDistance = initialOffset.magnitude;
        targetDistance = currentDistance;

        Vector3 initialEuler = transform.eulerAngles;
        angleX = initialEuler.y;
        angleY = Mathf.DeltaAngle(0, initialEuler.x);
        angleY = Mathf.Clamp(angleY, minAngle, maxAngle);

        Debug.Log("相机初始位置已锁定，不会跳变！");
    }

    void Update()
    {
        if (target == null) return;

        // === 1. 鼠标左键拖动旋转（原功能，完全保留）===
        if (GameInput.Primary.IsPressed())
        {
            angleX += GameInput.Look.ReadValue<Vector2>().x * rotateSpeed;
            angleY -= GameInput.Look.ReadValue<Vector2>().y * rotateSpeed;
            angleY = Mathf.Clamp(angleY, minAngle, maxAngle);
        }

        // === 2. 新增：按键控制旋转（WASD/方向键，不影响原功能）===
        if (GameInput.InspectMove.ReadValue<Vector2>().y > 0f)
        {
            angleY += rotateSpeed;
            angleY = Mathf.Clamp(angleY, minAngle, maxAngle);
        }
        if (GameInput.InspectMove.ReadValue<Vector2>().y < 0f)
        {
            angleY -= rotateSpeed;
            angleY = Mathf.Clamp(angleY, minAngle, maxAngle);
        }
        if (GameInput.InspectMove.ReadValue<Vector2>().x < 0f)
        {
            angleX -= rotateSpeed;
            angleX = Mathf.Repeat(angleX, 360f); // 水平方向无限旋转
        }
        if (GameInput.InspectMove.ReadValue<Vector2>().x > 0f)
        {
            angleX += rotateSpeed;
            angleX = Mathf.Repeat(angleX, 360f); // 水平方向无限旋转
        }

        // === 3. 滚轮缩放（原功能，完全保留）===
        float scroll = GameInput.Scroll.ReadValue<float>();
        if (Mathf.Abs(scroll) > 0.001f)
        {
            targetDistance -= scroll * zoomSpeed;
            targetDistance = Mathf.Clamp(targetDistance, minDistance, maxDistance);

            DOTween.Kill(this);
            DOTween.To(() => currentDistance, x => currentDistance = x, targetDistance, smoothTime).SetTarget(this);
        }

        // ✅ 核心：基于初始偏移计算位置，永远不会强制拉到正前方（原功能，完全保留）
        Quaternion rotation = Quaternion.Euler(angleY, angleX, 0);
        Vector3 finalOffset = rotation * initialOffset.normalized * currentDistance;
        transform.position = target.position + finalOffset;
        transform.rotation = rotation;
    }
}