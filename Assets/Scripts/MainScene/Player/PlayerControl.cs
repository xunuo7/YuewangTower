using UnityEngine;
using YuewangTower.Input;
using UnityEngine.SceneManagement;

public class PlayerControl : MonoBehaviour
{
    public static PlayerControl instance;

    public static bool iscanplay = false;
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
    private CapsuleCollider capsuleCollider;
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

        capsuleCollider = GetComponent<CapsuleCollider>();

        rigidbody.freezeRotation = true;
        originalDrag = rigidbody.linearDamping;
        airDrag = 0f;
        groundDrag = 5f;
        rigidbody.linearDamping = groundDrag;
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
        mouseleftRot = true;
        horizontalInput = 0f;
        verticalInput = 0f;

        if (rigidbody != null)
        {
            if (canPlay)
            {
                rigidbody.isKinematic = false;
                rigidbody.WakeUp();
            }
            else
            {
                rigidbody.linearVelocity = Vector3.zero;
                rigidbody.angularVelocity = Vector3.zero;
            }
        }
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

        Vector2 movement = GameInput.Move.ReadValue<Vector2>();
        horizontalInput = movement.x;
        verticalInput = movement.y;
        if (GameInput.Jump.WasPressedThisFrame()) lastJumpInputTime = Time.time;

        CheckGround();
        HandleJump();
        ViewMove();

        if (GameInput.Sprint.WasPressedThisFrame())
            move_speed = baseMoveSpeed * 2;
        else if (GameInput.Sprint.WasReleasedThisFrame())
            move_speed = baseMoveSpeed;

        #region 视角缩放
        if (GameInput.ZoomIn.IsPressed())
        {
            fov -= zoomSensitivity * Time.deltaTime * 5f;
            fov = Mathf.Clamp(fov, minFov, maxFov);
        }
        else if (GameInput.ZoomOut.IsPressed())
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
        if (capsuleCollider == null) return;

        Vector3 bottomCenter = capsuleCollider.bounds.center - Vector3.up * (capsuleCollider.bounds.extents.y - capsuleCollider.radius);
        float radius = capsuleCollider.radius;
        float checkDistance = 0.2f;

        Vector3 rayStart = bottomCenter + Vector3.up * 0.05f;

        isGrounded = Physics.SphereCast(rayStart, radius, Vector3.down, out RaycastHit hit, checkDistance, groundLayer);

        if (!isGrounded)
        {
            isGrounded = Physics.Raycast(bottomCenter, Vector3.down, checkDistance + 0.1f, groundLayer);
        }

        rigidbody.linearDamping = isGrounded ? groundDrag : airDrag;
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
            Vector3 currentVelocity = rigidbody.linearVelocity;
            Vector3 newHorizontalVelocity = Vector3.Lerp(
                new Vector3(currentVelocity.x, 0, currentVelocity.z),
                targetVelocity,
                controlFactor * Time.fixedDeltaTime * 10f);
            newHorizontalVelocity.y = currentVelocity.y;
            rigidbody.linearVelocity = newHorizontalVelocity;
        }
        else if (isGrounded)
        {
            Vector3 vel = rigidbody.linearVelocity;
            vel.x *= 0.9f;
            vel.z *= 0.9f;
            rigidbody.linearVelocity = vel;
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
        Vector3 vel = rigidbody.linearVelocity;
        vel.y = jumpForce;
        rigidbody.linearVelocity = vel;
        isGrounded = false;
    }

    private void ImproveFallPhysics()
    {
        if (rigidbody.linearVelocity.y < 0)
            rigidbody.linearVelocity += Vector3.up * Physics.gravity.y * (fallMultiplier - 1) * Time.fixedDeltaTime;
        else if (rigidbody.linearVelocity.y > 0 && !GameInput.Jump.IsPressed())
            rigidbody.linearVelocity += Vector3.up * Physics.gravity.y * (lowJumpMultiplier - 1) * Time.fixedDeltaTime;
    }

    private void LimitFallSpeed()
    {
        if (rigidbody.linearVelocity.y < -maxFallSpeed)
        {
            Vector3 vel = rigidbody.linearVelocity;
            vel.y = -maxFallSpeed;
            rigidbody.linearVelocity = vel;
        }
    }

    void ViewMove()
    {
        if (MainCamera == null) return;

        if (mouseleftRot)
        {
            if (GameInput.Primary.IsPressed())
            {
                inputtime += Time.deltaTime;
                if (inputtime >= 0.5f)
                {
                    transform.Rotate(0, GameInput.Look.ReadValue<Vector2>().x * speedX, 0);
                    rotationY -= GameInput.Look.ReadValue<Vector2>().y * speedY;
                    rotationY = Mathf.Clamp(rotationY, minimumY, maximumY);
                    MainCamera.localEulerAngles = new Vector3(rotationY, 0, 0);
                }
            }
        }
        if (GameInput.Primary.WasReleasedThisFrame())
            inputtime = 0;

        if (GameInput.Secondary.WasPressedThisFrame())
        {
            rotationY = MainCamera.localEulerAngles.x;
            if (rotationY >= 300) rotationY -= 360;
        }
        if (GameInput.Secondary.IsPressed())
        {
            transform.Rotate(0, GameInput.Look.ReadValue<Vector2>().x * speedX, 0);
            rotationY -= GameInput.Look.ReadValue<Vector2>().y * speedY;
            rotationY = Mathf.Clamp(rotationY, minimumY, maximumY);
            MainCamera.localEulerAngles = new Vector3(rotationY, 0, 0);
        }
    }

    public void ForceReset(bool canPlay, bool resetMouseRot)
    {
        iscanplay = canPlay;
        mouseleftRot = resetMouseRot;

        horizontalInput = 0f;
        verticalInput = 0f;
        inputtime = 0f;
        lastJumpInputTime = 0f;
        lastJumpTime = 0f;

        if (rigidbody != null)
        {
            rigidbody.linearVelocity = Vector3.zero;
            rigidbody.angularVelocity = Vector3.zero;
        }

        rotationY = 0f;
        if (MainCamera != null)
        {
            MainCamera.localEulerAngles = Vector3.zero;
        }

        RefreshReferences();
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
                return cam.transform;
            }
        }

        Camera mainCam = Camera.main;
        if (mainCam != null)
            return mainCam.transform;
        return null;
    }
}