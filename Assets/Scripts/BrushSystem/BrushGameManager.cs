using System.Collections;
using DG.Tweening;
using UnityEngine;
using YuewangTower.Input;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

[RequireComponent(typeof(BrushGestureHandler))]
public class BrushGameManager : MonoBehaviour
{
    public static BrushGameManager Instance { get; private set; }

    [Header("画笔模型")]
    public Transform brushCursor;
    public Animator brushAnimator;

    [Header("URP Volume 后处理")]
    public Volume drawModeVolume;
    public float transitionDuration = 0.3f;

    [Header("画板 + 专用相机（路线 A）")]
    public Transform drawingBoard;
    public Camera brushCamera;

    [Header("画板视角定格")]
    [SerializeField] private Camera snapshotCamera;

    public LayerMask worldLayersToHide = 0;
    public Vector3 boardDrawRotation = new Vector3(60f, 180f, 0f);
    public Vector3 boardIdleRotation = new Vector3(90f, 180f, 0f);
    public float boardTiltDuration = 0.5f;

    [Header("绘制设置")]
    public KeyCode toggleKey = KeyCode.C;

    public static bool IsDrawing { get; private set; }

    private ColorAdjustments colorAdjustments;
    private Vignette vignette;
    private FilmGrain filmGrain;
    private BrushGestureHandler gestureHandler;
    private Camera mainCamera;
    private int defaultCullingMask;
    private DG.Tweening.Tween boardTiltTween;
    private static readonly WaitForEndOfFrame SnapshotEndOfFrame = new WaitForEndOfFrame();
    private bool snapshotInProgress;
    private bool cancelSnapshot;

    void Awake()
    {
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this;
        GameInput.ConfigureDrawModeKey(toggleKey);
        gestureHandler = GetComponent<BrushGestureHandler>();

        if (drawModeVolume != null)
        {
            drawModeVolume.profile.TryGet(out colorAdjustments);
            drawModeVolume.profile.TryGet(out vignette);
            drawModeVolume.profile.TryGet(out filmGrain);
            drawModeVolume.weight = 0f;
        }

        if (brushCursor != null)
            brushCursor.gameObject.SetActive(false);
    }

    void Update()
    {
        if (GameInput.DrawMode.WasPressedThisFrame())
        {
            if (IsDrawing || snapshotInProgress || !PlayerControl.iscanplay) return;
            if (DialoguesModern.Instance != null && DialoguesModern.Instance.IsDialogueActive) return;

            cancelSnapshot = false;
            StartCoroutine(CaptureSnapshotThenEnter());
        }
        else if (GameInput.DrawMode.WasReleasedThisFrame())
        {
            if (snapshotInProgress)
                cancelSnapshot = true;
            else
                ExitDrawModeAndRecognize();
        }
    }

    private IEnumerator CaptureSnapshotThenEnter()
    {
        snapshotInProgress = true;

        if (snapshotCamera != null)
        {
            snapshotCamera.gameObject.SetActive(true);
            yield return SnapshotEndOfFrame;
            snapshotCamera.gameObject.SetActive(false);
        }
        else
        {
            Debug.LogWarning("[Brush] Snapshot Camera is not configured; entering draw mode without a new snapshot.");
            yield return null;
        }

        snapshotInProgress = false;
        if (!cancelSnapshot && GameInput.DrawMode.IsPressed())
            EnterDrawMode();
    }

    void LateUpdate()
    {
        if (!IsDrawing) return;
        if (brushCursor == null) return;
        if (mainCamera == null) mainCamera = Camera.main;
        if (mainCamera == null) return;

        Vector3 mousePos = (Vector3)GameInput.Pointer.ReadValue<Vector2>();
        mousePos.z = 0.4f;
        brushCursor.position = Vector3.Lerp(brushCursor.position, mainCamera.ScreenToWorldPoint(mousePos), 0.5f);
        ClampPosition(brushCursor);

        if (brushAnimator != null && brushAnimator.gameObject.activeSelf)
        {
            brushAnimator.SetFloat("X", Mathf.Lerp(brushAnimator.GetFloat("X"), GameInput.Look.ReadValue<Vector2>().x * 2, 0.07f));
            brushAnimator.SetFloat("Y", Mathf.Lerp(brushAnimator.GetFloat("Y"), GameInput.Look.ReadValue<Vector2>().y * 2, 0.07f));
            brushAnimator.SetBool("isDrawing", GameInput.Primary.IsPressed());
        }
    }

    public void EnterDrawMode()
    {
        if (IsDrawing) return;
        IsDrawing = true;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        PlayerControl.instance?.SetCanPlay(false);

        if (mainCamera == null) mainCamera = Camera.main;
        if (mainCamera != null)
        {
            defaultCullingMask = mainCamera.cullingMask;
            if (worldLayersToHide != 0)
                mainCamera.cullingMask &= ~worldLayersToHide;
        }

        if (drawingBoard != null)
        {
            drawingBoard.gameObject.SetActive(true);
            boardTiltTween?.Kill();
            boardTiltTween = drawingBoard
                .DOLocalRotate(boardDrawRotation, boardTiltDuration, RotateMode.Fast)
                .SetUpdate(true);
        }

        if (brushCamera != null)
            brushCamera.gameObject.SetActive(true);

        if (drawModeVolume != null)
            DOVirtual.Float(0, 1, transitionDuration, v => drawModeVolume.weight = v)
                     .SetUpdate(true);

        if (brushCursor != null)
            brushCursor.gameObject.SetActive(true);

        GameFlowManager.Instance?.PauseGame();
    }

    public void ExitDrawModeAndRecognize()
    {
        if (!IsDrawing) return;

        if (mainCamera != null)
            mainCamera.cullingMask = defaultCullingMask;

        if (drawingBoard != null)
        {
            boardTiltTween?.Kill();
            boardTiltTween = drawingBoard
                .DOLocalRotate(boardIdleRotation, boardTiltDuration, RotateMode.Fast)
                .SetUpdate(true)
                .OnComplete(() =>
                {
                    if (!IsDrawing && drawingBoard != null)
                        drawingBoard.gameObject.SetActive(false);
                });
        }

        if (brushCamera != null)
            brushCamera.gameObject.SetActive(false);

        if (drawModeVolume != null)
            DOVirtual.Float(1, 0, transitionDuration, v => drawModeVolume.weight = v)
                     .SetUpdate(true);

        if (brushCursor != null)
            brushCursor.gameObject.SetActive(false);

        if (gestureHandler != null)
            gestureHandler.TryRecognize();

        GameFlowManager.Instance?.ResetTimeScale();

        PlayerControl.instance?.SetCanPlay(true);

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        IsDrawing = false;
    }

    void ClampPosition(Transform obj)
    {
        if (mainCamera == null) return;
        Vector3 pos = mainCamera.WorldToViewportPoint(obj.position);
        pos.x = Mathf.Clamp01(pos.x);
        pos.y = Mathf.Clamp01(pos.y);
        obj.position = mainCamera.ViewportToWorldPoint(pos);
    }
}
