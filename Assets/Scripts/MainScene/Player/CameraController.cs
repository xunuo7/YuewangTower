using UnityEngine;
using YuewangTower.Input;

[RequireComponent(typeof(Camera))]
public class PlayerCameraController : MonoBehaviour
{
    // Look 的像素输入已经在 Input Actions 中缩放。
    public float mouseSensitivity = 4.2f;
    public float xRotation;
    public Transform playerBody;
    [SerializeField] private Transform playerModel;
    [SerializeField] private Vector3 firstPersonLocalPosition = new(0f, 0.85f, 0f);

    private Camera view;
    private Renderer[] modelRenderers;
    private Vector3 overheadOffset;
    private Quaternion overheadRotation;
    private float defaultOrthoSize;
    private float defaultFov;

    public bool IsFirstPerson { get; private set; }
    public Vector3 RestingLocalPosition { get; private set; }

    private void Awake()
    {
        view = GetComponent<Camera>();
        if (playerBody == null) playerBody = transform.parent;
        modelRenderers = playerModel != null ? playerModel.GetComponentsInChildren<Renderer>(true) : System.Array.Empty<Renderer>();
        overheadOffset = transform.position - playerBody.position;
        overheadRotation = transform.rotation;
        defaultOrthoSize = view.orthographicSize;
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
            CameraShake.Stop(view);
            IsFirstPerson = !IsFirstPerson;
            RestoreGameplayView();
            return;
        }

        float zoom = GameInput.ZoomIn.IsPressed() ? -1f : GameInput.ZoomOut.IsPressed() ? 1f : 0f;
        if (!IsFirstPerson)
        {
            view.orthographicSize = zoom == 0f
                ? Mathf.Lerp(view.orthographicSize, defaultOrthoSize, Time.deltaTime * 10f)
                : Mathf.Clamp(view.orthographicSize + zoom * Time.deltaTime * 6f, defaultOrthoSize * 0.5f, defaultOrthoSize * 2f);
            return;
        }

        view.fieldOfView = zoom == 0f
            ? Mathf.Lerp(view.fieldOfView, defaultFov, Time.deltaTime * 10f)
            : Mathf.Clamp(view.fieldOfView + zoom * Time.deltaTime * 10f, 10f, 80f);
        Vector2 look = GameInput.Look.ReadValue<Vector2>() * mouseSensitivity;
        xRotation = Mathf.Clamp(xRotation - look.y, -70f, 70f);
        playerBody.Rotate(Vector3.up, look.x, Space.World);
        transform.localRotation = Quaternion.Euler(xRotation, 0f, 0f);
    }

    public void UseDialogueView()
    {
        view.orthographic = false;
        view.fieldOfView = defaultFov;
        enabled = false;
    }

    public void RestoreGameplayView()
    {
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
        view.orthographic = !firstPerson;
        view.fieldOfView = defaultFov;
        view.orthographicSize = defaultOrthoSize;
        if (firstPerson)
            transform.SetPositionAndRotation(playerBody.TransformPoint(firstPersonLocalPosition), firstPersonRotation);
        else
            transform.SetPositionAndRotation(playerBody.position + overheadOffset, overheadRotation);

        RestingLocalPosition = transform.localPosition;
        foreach (var renderer in modelRenderers) renderer.forceRenderingOff = firstPerson;
    }

    public void ForceReset(bool enabledState, float lookPitch = 0f)
    {
        CameraShake.Stop(view);
        xRotation = lookPitch;
        RestoreGameplayView();
        enabled = enabledState;
        CursorController.SetUIMode(false);
    }
}
