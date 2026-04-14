using UnityEngine;
using UnityEngine.SceneManagement;

public class PlayerControl : MonoBehaviour
{
    public static PlayerControl instance;

    public static bool iscanplay = true;
    public static bool mouseleftRot = true;

    #region 运动参数
    public float move_speed = 5f;
    public float speedX = 3;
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
    float defaultFov;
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
    private float originalDrag;
    private float airDrag = 0f;
    private float groundDrag = 0f;
    private float jumpCooldown = 0.1f;
    private float lastJumpTime = 0f;
    private float lastGroundedTime = 0f;
    private float jumpBufferTime = 0.2f;
    private float lastJumpInputTime = 0f;
    private float horizontalInput = 0f;
    private float verticalInput = 0f;
    private float fallMultiplier = 2.5f;
    private float lowJumpMultiplier = 2f;

    float inputtime = 0;

    void Awake()
    {
        if (instance == null)
            instance = this;
        else
            Destroy(gameObject);
    }

    void Start()
    {
        RefreshReferences();
        iscanplay = true;
        Debug.Log($"PlayerControl Start: iscanplay={iscanplay}");

        if (MainCamera != null)
        {
            startcameraPos = MainCamera.position;
            startcameraRot = MainCamera.rotation;
            fov = MainCamera.GetComponent<Camera>().fieldOfView;
            defaultFov = fov;
        }
        startplayerPos = transform.position;
        startplayerRot = transform.rotation;

        rigidbody = GetComponent<Rigidbody>();
        baseMoveSpeed = move_speed;

        CapsuleCollider capsuleCollider = GetComponent<CapsuleCollider>();
        if (capsuleCollider != null)
        {
            capsuleRadius = capsuleCollider.radius;
            capsuleHeight = capsuleCollider.height;
            capsuleCenterY = capsuleCollider.center.y;
        }

        rigidbody.freezeRotation = true;
        originalDrag = rigidbody.drag;
        airDrag = 0f;
        groundDrag = 5f;
        rigidbody.drag = groundDrag;
    }

    void OnEnable()
    {
        RefreshReferences();
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        Debug.Log($"PlayerControl 场景已加载: {scene.name}");
        RefreshReferences();
    }

    public void RefreshCameraReference()
    {
        MainCamera = null;
        RefreshReferences();
    }

    public void SetCanPlay(bool canPlay)
    {
        iscanplay = canPlay;
        // 同时重置其他可能影响控制的状态
        mouseleftRot = true;
        horizontalInput = 0f;
        verticalInput = 0f;
        
        // 确保刚体和物理状态正常
        if (rigidbody != null)
        {
            rigidbody.isKinematic = false;
            rigidbody.WakeUp();
        }
        
        Debug.Log($"PlayerControl.SetCanPlay: {canPlay}, mouseleftRot={mouseleftRot}");
    }

    void Update()
    {
        if (!iscanplay)
        {
            return;
        }

        if (MainCamera == null)
            RefreshReferences();

        horizontalInput = 0f;
        verticalInput = 0f;

        if (Input.GetKey(KeyCode.W)) verticalInput = 1f;
        if (Input.GetKey(KeyCode.S)) verticalInput = -1f;
        if (Input.GetKey(KeyCode.D)) horizontalInput = 1f;
        if (Input.GetKey(KeyCode.A)) horizontalInput = -1f;
        if (Input.GetKeyDown(KeyCode.Space)) lastJumpInputTime = Time.time;

        CheckGround();
        HandleJump();
        ViewMove();

        if (Input.GetKeyDown(KeyCode.LeftShift))
            move_speed = baseMoveSpeed * 2;
        else if (Input.GetKeyUp(KeyCode.LeftShift))
            move_speed = baseMoveSpeed;

        #region 视角缩放
        if (Input.GetKey(KeyCode.Z))
        {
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
        if (Camera.main != null)
            Camera.main.fieldOfView = fov;
        #endregion

        if (isGrounded)
            lastGroundedTime = Time.time;
    }

    void FixedUpdate()
    {
        if (!iscanplay) return;
        HandleMovement();
        ImproveFallPhysics();
        LimitFallSpeed();
    }

    private void CheckGround()
    {
        Vector3 rayStart = transform.position + Vector3.up * (capsuleCenterY - capsuleHeight * 0.5f + 0.05f);
        int rayCount = 5;
        float angleStep = 360f / rayCount;
        float rayRadius = capsuleRadius * 0.8f;

        isGrounded = false;

        for (int i = 0; i < rayCount; i++)
        {
            float angle = i * angleStep * Mathf.Deg2Rad;
            Vector3 offset = new Vector3(Mathf.Cos(angle) * rayRadius, 0, Mathf.Sin(angle) * rayRadius);
            Vector3 rayOrigin = rayStart + offset;
            if (Physics.Raycast(rayOrigin, Vector3.down, out RaycastHit hit, groundCheckDistance, groundLayer))
            {
                isGrounded = true;
                break;
            }
        }

        if (!isGrounded)
        {
            if (Physics.Raycast(rayStart, Vector3.down, out RaycastHit hitCenter, groundCheckDistance, groundLayer))
            {
                isGrounded = true;
            }
        }

        rigidbody.drag = isGrounded ? groundDrag : airDrag;
    }

    private void HandleMovement()
    {
        if (MainCamera == null) return;

        if (horizontalInput != 0f || verticalInput != 0f)
        {
            Vector3 cameraForward = MainCamera.forward;
            Vector3 cameraRight = MainCamera.right;
            cameraForward.y = 0f;
            cameraRight.y = 0f;
            cameraForward.Normalize();
            cameraRight.Normalize();

            Vector3 moveDir = (cameraForward * verticalInput + cameraRight * horizontalInput).normalized;
            float controlFactor = isGrounded ? 1f : airControlFactor;
            Vector3 targetVelocity = moveDir * move_speed;
            Vector3 currentVelocity = rigidbody.velocity;
            Vector3 newHorizontalVelocity = Vector3.Lerp(
                new Vector3(currentVelocity.x, 0, currentVelocity.z),
                targetVelocity,
                controlFactor * Time.fixedDeltaTime * 10f);
            newHorizontalVelocity.y = currentVelocity.y;
            rigidbody.velocity = newHorizontalVelocity;
        }
        else if (isGrounded)
        {
            Vector3 vel = rigidbody.velocity;
            vel.x *= 0.9f;
            vel.z *= 0.9f;
            rigidbody.velocity = vel;
        }
    }

    private void HandleJump()
    {
        bool canJump = isGrounded;
        if (Time.time - lastJumpInputTime <= jumpBufferTime && canJump && Time.time - lastJumpTime > jumpCooldown)
        {
            PerformJump();
            lastJumpTime = Time.time;
            lastJumpInputTime = 0f;
        }
    }

    private void PerformJump()
    {
        Vector3 vel = rigidbody.velocity;
        vel.y = jumpForce;
        rigidbody.velocity = vel;
        isGrounded = false;
    }

    private void ImproveFallPhysics()
    {
        if (rigidbody.velocity.y < 0)
            rigidbody.velocity += Vector3.up * Physics.gravity.y * (fallMultiplier - 1) * Time.fixedDeltaTime;
        else if (rigidbody.velocity.y > 0 && !Input.GetKey(KeyCode.Space))
            rigidbody.velocity += Vector3.up * Physics.gravity.y * (lowJumpMultiplier - 1) * Time.fixedDeltaTime;
    }

    private void LimitFallSpeed()
    {
        if (rigidbody.velocity.y < -maxFallSpeed)
        {
            Vector3 vel = rigidbody.velocity;
            vel.y = -maxFallSpeed;
            rigidbody.velocity = vel;
        }
    }

    void ViewMove()
    {
        if (MainCamera == null) return;

        if (mouseleftRot)
        {
            if (Input.GetMouseButton(0))
            {
                inputtime += Time.deltaTime;
                if (inputtime >= 0.5f)
                {
                    transform.Rotate(0, Input.GetAxis("Mouse X") * speedX, 0);
                    rotationY -= Input.GetAxis("Mouse Y") * speedY;
                    rotationY = Mathf.Clamp(rotationY, minimumY, maximumY);
                    MainCamera.localEulerAngles = new Vector3(rotationY, 0, 0);
                }
            }
        }
        if (Input.GetMouseButtonUp(0))
            inputtime = 0;

        if (Input.GetMouseButtonDown(1))
        {
            rotationY = MainCamera.localEulerAngles.x;
            if (rotationY >= 300) rotationY -= 360;
        }
        if (Input.GetMouseButton(1))
        {
            transform.Rotate(0, Input.GetAxis("Mouse X") * speedX, 0);
            rotationY -= Input.GetAxis("Mouse Y") * speedY;
            rotationY = Mathf.Clamp(rotationY, minimumY, maximumY);
            MainCamera.localEulerAngles = new Vector3(rotationY, 0, 0);
        }
    }

    public void ForceReset(bool canPlay, bool resetMouseRot)
    {
        Debug.Log("=== PlayerControl.ForceReset 被调用 ===");

        // 1. 强制设置静态控制变量
        iscanplay = canPlay;
        mouseleftRot = resetMouseRot;

        Debug.Log($"设置: iscanplay={iscanplay}, mouseleftRot={mouseleftRot}");

        // 2. 重置输入状态
        horizontalInput = 0f;
        verticalInput = 0f;
        inputtime = 0f;
        lastJumpInputTime = 0f;
        lastJumpTime = 0f;

        // 3. 重置刚体状态
        if (rigidbody != null)
        {
            rigidbody.velocity = Vector3.zero;
            rigidbody.angularVelocity = Vector3.zero;
            Debug.Log("刚体速度已重置");
        }

        // 4. 重置相机旋转
        rotationY = 0f;
        if (MainCamera != null)
        {
            MainCamera.localEulerAngles = Vector3.zero;
            Debug.Log("相机旋转已重置");
        }

        // 5. 刷新引用
        RefreshReferences();

        Debug.Log("=== PlayerControl.ForceReset 完成 ===");
    }

    private void RefreshReferences()
    {
        if (MainCamera == null)
        {
            MainCamera = FindMainCameraInMainScene();
        }
    }

    /// <summary>
    /// 在主场景中查找MainCamera（避免子场景干扰）
    /// </summary>
    private Transform FindMainCameraInMainScene()
    {
        string mainSceneName = "MainScene";
        Scene mainScene = SceneManager.GetSceneByName(mainSceneName);

        if (!mainScene.IsValid())
        {
            Debug.LogWarning("主场景无效，使用Camera.main查找");
            Camera cam = Camera.main;
            if (cam != null)
                return cam.transform;
            return null;
        }

        GameObject[] rootObjects = mainScene.GetRootGameObjects();
        foreach (GameObject obj in rootObjects)
        {
            Camera cam = obj.GetComponentInChildren<Camera>();
            if (cam != null && cam.CompareTag("MainCamera"))
            {
                Debug.Log($"在主场景中找到MainCamera: {cam.name}");
                return cam.transform;
            }
        }

        Debug.LogWarning("在主场景中未找到MainCamera，使用Camera.main查找");
        Camera mainCam = Camera.main;
        if (mainCam != null)
            return mainCam.transform;
        return null;
    }
}