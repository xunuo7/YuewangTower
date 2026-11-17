using UnityEngine;
using YuewangTower.Input;
using UnityEngine.SceneManagement;

public class PlayerControl : MonoBehaviour, IPlayerRig
{
    public static PlayerControl instance;

    public Transform Root => transform;
    public Camera ViewCamera
    {
        get
        {
            RefreshReferences();
            return MainCamera != null ? MainCamera.GetComponent<Camera>() : null;
        }
    }
    public bool IsActive => isActiveAndEnabled;
    public NPCInteraction InteractionTarget { get; private set; }

    public void SetPose(Vector3 position, Quaternion rotation)
    {
        transform.SetPositionAndRotation(position, rotation);
    }

    #region 运动参数
    public float move_speed = 5f;
    public float jumpForce = 8f;
    public float groundCheckDistance = 0.2f;
    public LayerMask groundLayer;
    public float airControlFactor = 0.8f;
    public float maxFallSpeed = 20f;

    float zoomSensitivity = 2;
    float minFov = 10;
    float maxFov = 80;
    float fov;
    float defaultFov;
    #endregion

    Transform MainCamera;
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
    private bool wasMoveBlocked;

    [Header("人物动画")]
    [SerializeField] private Animator modelAnimator;
    [SerializeField, Min(0f)] private float modelTurnSpeed = 540f;
    private static readonly int SpeedHash = Animator.StringToHash("Speed");
    private static readonly int StandingHash = Animator.StringToHash("Standing");
    private BonePose[] standingPose;

    private struct BonePose
    {
        public Transform bone;
        public Vector3 position;
        public Quaternion rotation;
        public Vector3 scale;
    }

    void Awake()
    {
        if (instance == null)
            instance = this;
        else
            Destroy(gameObject);

        if (modelAnimator != null)
        {
            Transform[] hierarchy = modelAnimator.GetComponentsInChildren<Transform>();
            standingPose = new BonePose[hierarchy.Length - 1];
            for (int i = 1; i < hierarchy.Length; i++)
                standingPose[i - 1] = new BonePose
                {
                    bone = hierarchy[i], position = hierarchy[i].localPosition,
                    rotation = hierarchy[i].localRotation, scale = hierarchy[i].localScale
                };
        }
    }

    void Start()
    {
        RefreshReferences();

        if (MainCamera != null)
        {
            fov = MainCamera.GetComponent<Camera>().fieldOfView;
            defaultFov = fov;
        }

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
        PlayerRigService.Register(this);
    }

    void OnDisable()
    {
        InteractionTarget = null;
        SceneManager.sceneLoaded -= OnSceneLoaded;
        PlayerRigService.Unregister(this);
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

    void Update()
    {
        InteractionTarget = null;
        bool moveBlocked = PlayerControlGate.IsBlocked(PlayerControlChannel.Move);

        if (moveBlocked && !wasMoveBlocked)
        {
            horizontalInput = 0f;
            verticalInput = 0f;

            if (rigidbody != null)
            {
                rigidbody.linearVelocity = Vector3.zero;
                rigidbody.angularVelocity = Vector3.zero;
            }
        }

        wasMoveBlocked = moveBlocked;

        if (moveBlocked)
            return;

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

        move_speed = GameInput.Sprint.IsPressed() ? baseMoveSpeed * 2f : baseMoveSpeed;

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

        if (!PlayerControlGate.IsBlocked(PlayerControlChannel.Interact))
        {
            InteractionTarget = NPCInteraction.FindNearest(transform.position);
            if (GameInput.NpcInteract.WasPressedThisFrame())
                InteractionTarget?.Interact();
        }
    }

    void FixedUpdate()
    {
        if (PlayerControlGate.IsBlocked(PlayerControlChannel.Move)) return;
        HandleMovement();
        ImproveFallPhysics();
        LimitFallSpeed();
    }

    void LateUpdate()
    {
        if (modelAnimator == null) return;

        Vector3 velocity = rigidbody.linearVelocity;
        velocity.y = 0f;
        bool moving = !wasMoveBlocked && (horizontalInput != 0f || verticalInput != 0f)
            && velocity.sqrMagnitude > 0.01f;
        modelAnimator.SetFloat(SpeedHash, moving ? (move_speed > baseMoveSpeed ? 2f : 1f) : 0f,
            0.1f, Time.deltaTime);
        if (moving)
            modelAnimator.transform.rotation = Quaternion.RotateTowards(modelAnimator.transform.rotation,
                Quaternion.LookRotation(velocity), modelTurnSpeed * Time.deltaTime);

        // Standing has no clip: restore the prefab pose without resetting the actor or camera.
        float blend;
        if (modelAnimator.IsInTransition(0))
        {
            if (modelAnimator.GetNextAnimatorStateInfo(0).shortNameHash != StandingHash) return;
            blend = Mathf.Clamp01(modelAnimator.GetAnimatorTransitionInfo(0).normalizedTime);
        }
        else
        {
            if (modelAnimator.GetCurrentAnimatorStateInfo(0).shortNameHash != StandingHash) return;
            blend = 1f;
        }

        foreach (BonePose pose in standingPose)
        {
            pose.bone.localPosition = Vector3.Lerp(pose.bone.localPosition, pose.position, blend);
            pose.bone.localRotation = Quaternion.Slerp(pose.bone.localRotation, pose.rotation, blend);
            pose.bone.localScale = Vector3.Lerp(pose.bone.localScale, pose.scale, blend);
        }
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

    public void ForceReset()
    {
        horizontalInput = 0f;
        verticalInput = 0f;
        lastJumpInputTime = 0f;
        lastJumpTime = 0f;

        if (rigidbody != null)
        {
            rigidbody.linearVelocity = Vector3.zero;
            rigidbody.angularVelocity = Vector3.zero;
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
        Scene mainScene = SceneManager.GetSceneByName(SceneNames.MAIN);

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
