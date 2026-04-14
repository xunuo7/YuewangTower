using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using UnityEngine.EventSystems;

public class PlayerControl : MonoBehaviour
{
    public static PlayerControl instance;

    public static bool iscanplay = true;
    public static bool mouseleftRot = true;

    #region 控制参数

    public float move_speed = 5f;  
    public float speedX = 3;  //x轴旋转速度
    public float speedY = 3; 
    public float jumpForce = 8f; 
    public float groundCheckDistance = 0.2f;  
    public LayerMask groundLayer;  
    public float airControlFactor = 0.8f; 
    public float maxFallSpeed = 20f; 

    float minimumY = -60F;
    float maximumY = 60F;
    float rotationY = 0F;

    float zoomSensitivity = 2;
    float minFov = 10;
    float maxFov = 80;
    float fov;
    float defaultFov;  // 添加默认FOV
    #endregion

    Transform MainCamera;
    private Vector3 startplayerPos;
    private Quaternion startplayerRot;
    private Vector3 startcameraPos;
    private Quaternion startcameraRot;

    new Rigidbody rigidbody;
    private float baseMoveSpeed;

    private bool isGrounded = true;
    private float capsuleHeight = 2f;
    private float capsuleRadius = 0.5f;
    private float capsuleCenterY = 1f;
    private Vector3 moveDirection = Vector3.zero;
    private float originalDrag;  // 保存原始阻力
    private float airDrag = 0f;  // 空中阻力
    private float groundDrag = 0f;  // 地面阻力
    private float jumpCooldown = 0.1f;  // 跳跃冷却时间
    private float lastJumpTime = 0f;  // 上次跳跃时间
    //private float coyoteTime = 0.15f;  // 离地后可跳跃的短暂时间窗口,即土狼时间，后续可以考虑加入
    private float lastGroundedTime = 0f;  // 最后接触地面的时间
    private float jumpBufferTime = 0.2f;  // 跳跃缓冲时间
    private float lastJumpInputTime = 0f;  // 最后跳跃输入时间
    private float horizontalInput = 0f;
    private float verticalInput = 0f;
    private float fallMultiplier = 2.5f;  // 下落倍增器，让下落更快
    private float lowJumpMultiplier = 2f;  // 低跳倍增器，让短按跳跃键时跳得低

    void Awake()
    {
        if (instance == null)
        {
            instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }

    void Start()
    {
        iscanplay = true;
        MainCamera = transform.Find("Main Camera");
        startcameraPos = MainCamera.position;
        startcameraRot = MainCamera.rotation;
        startplayerPos = transform.position;
        startplayerRot = transform.rotation;
        fov = MainCamera.GetComponent<Camera>().fieldOfView;
        defaultFov = fov;  // 保存默认FOV
        rigidbody = GetComponent<Rigidbody>();
        baseMoveSpeed = move_speed;

        // 获取胶囊体碰撞器信息
        CapsuleCollider capsuleCollider = GetComponent<CapsuleCollider>();
        if (capsuleCollider != null)
        {
            capsuleRadius = capsuleCollider.radius;
            capsuleHeight = capsuleCollider.height;
            capsuleCenterY = capsuleCollider.center.y;
        }

        // 设置刚体属性
        rigidbody.freezeRotation = true;
        originalDrag = rigidbody.drag;
        airDrag = 0f;  // 空中无阻力
        groundDrag = 5f;  // 地面有一定阻力

        // 初始阻力
        rigidbody.drag = groundDrag;
    }

    void Update()
    {
        if (!iscanplay) return;

        horizontalInput = 0f;
        verticalInput = 0f;

        if (Input.GetKey(KeyCode.W))
        {
            verticalInput = 1f;
        }
        if (Input.GetKey(KeyCode.S))
        {
            verticalInput = -1f;
        }
        if (Input.GetKey(KeyCode.D))
        {
            horizontalInput = 1f;
        }
        if (Input.GetKey(KeyCode.A))
        {
            horizontalInput = -1f;
        }
        if (Input.GetKeyDown(KeyCode.Space))
        {
            lastJumpInputTime = Time.time;
        }
        CheckGround();
        HandleJump();
        ViewMove();
        // 加速功能
        if (Input.GetKeyDown(KeyCode.LeftShift))
        {
            move_speed = baseMoveSpeed * 2;
        }
        else if (Input.GetKeyUp(KeyCode.LeftShift))
        {
            move_speed = baseMoveSpeed;
        }

        #region 视角缩放功能
        if (Input.GetKey(KeyCode.Z))
        {
            // 按下Z键时减小FOV
            fov -= zoomSensitivity * Time.deltaTime * 5f;
            fov = Mathf.Clamp(fov, minFov, maxFov);
        }
        else if (Input.GetKey(KeyCode.X))
        {
            fov += zoomSensitivity * Time.deltaTime * 5f;
            fov = Mathf.Clamp(fov, minFov, maxFov);
        }
        else
        {
            fov = Mathf.Lerp(fov, defaultFov, Time.deltaTime * 10f);
        }

        // 应用FOV变化
        if (Camera.main != null)
        {
            Camera.main.fieldOfView = fov;
        }
        #endregion

        // 更新最后接触地面的时间
        if (isGrounded)
        {
            lastGroundedTime = Time.time;
        }
    }

    void FixedUpdate()
    {
        if (!iscanplay) return;
        HandleMovement();
        ImproveFallPhysics();
        LimitFallSpeed();
    }

    /// <summary>
    /// 检测是否在地面上
    /// </summary>
    private void CheckGround()
    { 
        Vector3 rayStart = transform.position + Vector3.up * (capsuleCenterY - capsuleHeight * 0.5f + 0.05f);
        int rayCount = 5;
        float angleStep = 360f / rayCount;
        float rayRadius = capsuleRadius * 0.8f;

        bool wasGrounded = isGrounded;
        isGrounded = false;

        for (int i = 0; i < rayCount; i++)
        {
            float angle = i * angleStep * Mathf.Deg2Rad;
            Vector3 offset = new Vector3(Mathf.Cos(angle) * rayRadius, 0, Mathf.Sin(angle) * rayRadius);
            Vector3 rayOrigin = rayStart + offset;

            RaycastHit hit;
            float rayLength = groundCheckDistance;

            if (Physics.Raycast(rayOrigin, Vector3.down, out hit, rayLength, groundLayer))
            {
                isGrounded = true;
                break;
            }
        }
        // 中间额外发射一条射线（注：增加准确性）
        if (!isGrounded)
        {
            RaycastHit hit;
            float rayLength = groundCheckDistance;
            if (Physics.Raycast(rayStart, Vector3.down, out hit, rayLength, groundLayer))
            {
                isGrounded = true;
            }
        }
        // 更新阻力
        rigidbody.drag = isGrounded ? groundDrag : airDrag;
    }

    /// <summary>
    /// 处理移动
    /// </summary>
    private void HandleMovement()
    {
        Vector3 moveDir = Vector3.zero;

        if (horizontalInput != 0f || verticalInput != 0f)
        {
            Vector3 cameraForward = MainCamera.forward;
            Vector3 cameraRight = MainCamera.right;

            cameraForward.y = 0f;
            cameraRight.y = 0f;
            cameraForward.Normalize();
            cameraRight.Normalize();

            moveDir = cameraForward * verticalInput + cameraRight * horizontalInput;
            moveDir.Normalize();
            float controlFactor = isGrounded ? 1f : airControlFactor;
            Vector3 targetVelocity = moveDir * move_speed;
            Vector3 currentVelocity = rigidbody.velocity;
            Vector3 horizontalVelocity = new Vector3(currentVelocity.x, 0, currentVelocity.z);
            Vector3 newHorizontalVelocity = Vector3.Lerp(horizontalVelocity, targetVelocity,controlFactor * Time.fixedDeltaTime * 10f);

            newHorizontalVelocity.y = currentVelocity.y;

            rigidbody.velocity = newHorizontalVelocity;
        }
        else
        {
            if (isGrounded)
            {
                Vector3 currentVelocity = rigidbody.velocity;
                currentVelocity.x *= 0.9f;
                currentVelocity.z *= 0.9f;
                rigidbody.velocity = currentVelocity;
            }
        }
    }

    /// <summary>
    /// 处理跳跃
    /// </summary>
    private void HandleJump()
    { 
        bool canJump = false;
        if (isGrounded)
        {
            canJump = true;
        }
        float timeSinceJumpInput = Time.time - lastJumpInputTime;
        if (timeSinceJumpInput <= jumpBufferTime && canJump && Time.time - lastJumpTime > jumpCooldown)
        {
            PerformJump();
            lastJumpTime = Time.time;
            lastJumpInputTime = 0f; // 重置跳跃输入时间
        }
    }
    /// <summary>
    /// 执行跳跃
    /// </summary>
    private void PerformJump()
    {
        Vector3 currentVelocity = rigidbody.velocity;
        currentVelocity.y = jumpForce;
        rigidbody.velocity = currentVelocity;
        isGrounded = false;

        // 后续：可以在这里添加跳跃音效或粒子效果
    }

    /// <summary>
    /// 改进下落物理
    /// </summary>
    private void ImproveFallPhysics()
    {
        // 如果玩家在下落，增加下落速度
        if (rigidbody.velocity.y < 0)
        {
            // 增加下落速度
            rigidbody.velocity += Vector3.up * Physics.gravity.y * (fallMultiplier - 1) * Time.fixedDeltaTime;
        }
        // 如果玩家在上升但未按住跳跃键，减少上升速度
        else if (rigidbody.velocity.y > 0 && !Input.GetKey(KeyCode.Space))
        {
            // 减少上升速度
            rigidbody.velocity += Vector3.up * Physics.gravity.y * (lowJumpMultiplier - 1) * Time.fixedDeltaTime;
        }
    }

    /// <summary>
    /// 限制最大下落速度
    /// </summary>
    private void LimitFallSpeed()
    {
        if (rigidbody.velocity.y < -maxFallSpeed)
        {
            Vector3 velocity = rigidbody.velocity;
            velocity.y = -maxFallSpeed;
            rigidbody.velocity = velocity;
        }
    }

    float inputtime = 0;

    /// <summary>
    /// 镜头移动
    /// </summary>
    void ViewMove()
    {
        if (mouseleftRot)
        {
            if (Input.GetMouseButton(0))
            {
                inputtime += Time.deltaTime;
                if (inputtime >= 0.5f)
                {
                    // 绕Y轴旋转玩家
                    transform.Rotate(0, Input.GetAxis("Mouse X") * speedX, 0);

                    // 绕X轴旋转相机
                    rotationY -= Input.GetAxis("Mouse Y") * speedY;
                    rotationY = Mathf.Clamp(rotationY, minimumY, maximumY);
                    MainCamera.localEulerAngles = new Vector3(rotationY, 0, 0);
                }
            }
        }

        if (Input.GetMouseButtonUp(0))
        {
            inputtime = 0;
        }

        if (Input.GetMouseButtonDown(1))
        {
            rotationY = MainCamera.localEulerAngles.x;
            if (rotationY >= 300)
            {
                rotationY = rotationY - 360;
            }
        }
        if (Input.GetMouseButton(1))
        {
            // 右键直接旋转，无延迟
            transform.Rotate(0, Input.GetAxis("Mouse X") * speedX, 0);
            rotationY -= Input.GetAxis("Mouse Y") * speedY;
            rotationY = Mathf.Clamp(rotationY, minimumY, maximumY);
            MainCamera.localEulerAngles = new Vector3(rotationY, 0, 0);
        }
    }

    /// <summary>
    /// 在编辑器中可视化地面检测
    /// </summary>
    private void OnDrawGizmosSelected()
    {
        if (Application.isPlaying)
        {
            // 绘制地面检测射线
            Gizmos.color = isGrounded ? Color.green : Color.red;

            Vector3 rayStart = transform.position + Vector3.up * (capsuleCenterY - capsuleHeight * 0.5f + 0.05f);
            int rayCount = 5;
            float angleStep = 360f / rayCount;
            float rayRadius = capsuleRadius * 0.8f;

            for (int i = 0; i < rayCount; i++)
            {
                float angle = i * angleStep * Mathf.Deg2Rad;
                Vector3 offset = new Vector3(Mathf.Cos(angle) * rayRadius, 0, Mathf.Sin(angle) * rayRadius);
                Vector3 rayOrigin = rayStart + offset;

                Gizmos.DrawLine(rayOrigin, rayOrigin + Vector3.down * groundCheckDistance);
            }

            // 中间射线
            Gizmos.DrawLine(rayStart, rayStart + Vector3.down * groundCheckDistance);
        }
    }

    public void SetCameraView(Vector3 pos, Vector3 rot)
    {
        MainCamera.position = pos;
        MainCamera.eulerAngles = rot;
    }

    public void SetCameraView(Vector3 pos, Quaternion rot)
    {
        MainCamera.position = pos;
        MainCamera.rotation = rot;
    }
}