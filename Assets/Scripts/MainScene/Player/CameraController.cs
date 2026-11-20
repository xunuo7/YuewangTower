using UnityEngine;
using YuewangTower.Input;

[RequireComponent(typeof(Camera))]
public class PlayerCameraController : MonoBehaviour
{
    private const float DefaultOrbitDistance = 5.3f;
    private const float DefaultOrbitPitch = 10f;
    private const float OrbitPivotHeight = .5f;
    private const float CameraCollisionRadius = .28f;

    // Look 的像素输入已经在 Input Actions 中缩放。
    public float mouseSensitivity = 4.2f;
    public float xRotation;
    public Transform playerBody;
    [SerializeField] private Transform playerModel;
    [SerializeField] private Vector3 firstPersonLocalPosition = new(0f, 0.85f, 0f);

    private Camera view;
    private Renderer[] modelRenderers;
    private readonly RaycastHit[] cameraHits = new RaycastHit[16];
    private float defaultFov;
    private float orbitYaw;
    private float orbitPitch = DefaultOrbitPitch;
    private float orbitDistance = DefaultOrbitDistance;
    private float followDistance = DefaultOrbitDistance;

    public bool IsFirstPerson { get; private set; }
    public Vector3 RestingLocalPosition { get; private set; }

    private void Awake()
    {
        view = GetComponent<Camera>();
        if (playerBody == null) playerBody = transform.parent;
        modelRenderers = playerModel != null ? playerModel.GetComponentsInChildren<Renderer>(true) : System.Array.Empty<Renderer>();
        defaultFov = view.fieldOfView;
        RestoreGameplayView();
    }

    private void Start() => CursorController.SetUIMode(false);

    private void OnDisable() => CursorController.SetHoldMode(false);

    private void OnDestroy() => CameraShake.Stop(view);

    private void Update()
    {
        if (Application.isFocused)
            CursorController.SetHoldMode(GameInput.ToggleCursor.IsPressed());

        if (PlayerControlGate.IsBlocked(PlayerControlChannel.Look) || CursorController.IsUIMode ||
            (DialoguesModern.Instance != null && DialoguesModern.Instance.IsDialogueActive)) return;

        if (GameInput.TogglePerspective.WasPressedThisFrame())
        {
            if (!IsFirstPerson) playerBody.Rotate(Vector3.up, orbitYaw, Space.World);
            orbitYaw = 0f;
            IsFirstPerson = !IsFirstPerson;
            RestoreGameplayView();
            return;
        }

        float zoom = GameInput.ZoomIn.IsPressed() ? -1f : GameInput.ZoomOut.IsPressed() ? 1f : 0f;
        Vector2 look = GameInput.Look.ReadValue<Vector2>() * mouseSensitivity;
        if (!IsFirstPerson)
        {
            orbitYaw = Mathf.Repeat(orbitYaw + look.x, 360f);
            orbitPitch = Mathf.Clamp(orbitPitch - look.y, -45f, 65f);
            orbitDistance = zoom == 0f
                ? Mathf.MoveTowards(orbitDistance, DefaultOrbitDistance, Time.deltaTime * 7f)
                : Mathf.Clamp(orbitDistance + zoom * Time.deltaTime * 3f, 3.6f, 7f);
            return;
        }

        view.fieldOfView = zoom == 0f
            ? Mathf.Lerp(view.fieldOfView, defaultFov, Time.deltaTime * 10f)
            : Mathf.Clamp(view.fieldOfView + zoom * Time.deltaTime * 10f, 10f, 80f);
        xRotation = Mathf.Clamp(xRotation - look.y, -70f, 70f);
        playerBody.Rotate(Vector3.up, look.x, Space.World);
        transform.localRotation = Quaternion.Euler(xRotation, 0f, 0f);
    }

    private void LateUpdate()
    {
        if (!IsFirstPerson && !BrushGameManager.IsDrawing && !CameraShake.IsShaking(view)) UpdateOrbit();
    }

    private void UpdateOrbit()
    {
        var rotation = Quaternion.Euler(orbitPitch, playerBody.eulerAngles.y + orbitYaw, 0f);
        Vector3 pivot = playerBody.TransformPoint(Vector3.up * OrbitPivotHeight);
        Vector3 backwards = rotation * Vector3.back;
        float distance = orbitDistance;
        int count = Physics.SphereCastNonAlloc(pivot, CameraCollisionRadius, backwards, cameraHits, distance,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
        {
            RaycastHit hit = cameraHits[i];
            if (!hit.collider.transform.IsChildOf(playerBody))
                distance = Mathf.Min(distance, Mathf.Max(.05f, hit.distance - .07f));
        }

        followDistance = Mathf.Min(distance, Mathf.MoveTowards(followDistance, distance, Time.deltaTime * 10f));
        transform.SetPositionAndRotation(pivot + backwards * followDistance, rotation);
        RestingLocalPosition = transform.localPosition;
    }

    public void UseDialogueView()
    {
        CameraShake.Stop(view);
        view.orthographic = false;
        view.fieldOfView = defaultFov;
        enabled = false;
    }

    public void RestoreGameplayView()
    {
        CameraShake.Stop(view);
        ApplyView(IsFirstPerson, playerBody.rotation * Quaternion.Euler(xRotation, 0f, 0f));
        enabled = true;
    }

    public void UseBrushView()
    {
        float yaw = playerModel != null ? playerModel.eulerAngles.y : playerBody.eulerAngles.y;
        ApplyView(true, Quaternion.Euler(0f, yaw, 0f));
    }

    private void ApplyView(bool firstPerson, Quaternion firstPersonRotation)
    {
        view.orthographic = false;
        view.fieldOfView = defaultFov;
        if (firstPerson)
            transform.SetPositionAndRotation(playerBody.TransformPoint(firstPersonLocalPosition), firstPersonRotation);
        else
        {
            followDistance = orbitDistance;
            UpdateOrbit();
        }

        RestingLocalPosition = transform.localPosition;
        foreach (var renderer in modelRenderers) renderer.forceRenderingOff = firstPerson;
    }

    public void ForceReset(bool enabledState, float lookPitch = 0f)
    {
        xRotation = lookPitch;
        orbitYaw = 0f;
        orbitPitch = DefaultOrbitPitch;
        orbitDistance = DefaultOrbitDistance;
        RestoreGameplayView();
        enabled = enabledState;
        CursorController.SetUIMode(false);
    }
}
