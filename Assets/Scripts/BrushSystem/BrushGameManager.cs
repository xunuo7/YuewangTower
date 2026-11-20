using System.Collections;
using DG.Tweening;
using UnityEngine;
using UnityEngine.Rendering;
using YuewangTower.Input;

[RequireComponent(typeof(BrushGestureHandler))]
public class BrushGameManager : MonoBehaviour
{
    public static BrushGameManager Instance { get; private set; }
    public static bool IsDrawing { get; private set; }

    [Header("画笔模型")]
    public Transform brushCursor;
    public Animator brushAnimator;
    [Header("URP Volume 后处理")]
    public Volume drawModeVolume;
    public float transitionDuration = 0.3f;
    [Header("画板与相机")]
    public Transform drawingBoard;
    public Camera brushCamera;
    [SerializeField] private Camera snapshotCamera;
    public LayerMask worldLayersToHide;
    public Vector3 boardDrawRotation = new Vector3(60f, 180f, 0f);
    public Vector3 boardIdleRotation = new Vector3(90f, 180f, 0f);
    public float boardTiltDuration = 0.5f;
    public KeyCode toggleKey = KeyCode.C;

    private BrushGestureHandler gestureHandler;
    private Camera mainCamera;
    private PlayerCameraController borrowedCamera;
    private int defaultCullingMask;
    private DG.Tweening.Tween boardTiltTween;
    private DG.Tweening.Tween volumeTween;
    private Coroutine captureRoutine;
    private bool previousUIMode;
    private static readonly int AnimatorX = Animator.StringToHash("X");
    private static readonly int AnimatorY = Animator.StringToHash("Y");
    private static readonly int AnimatorDrawing = Animator.StringToHash("isDrawing");

    private void Awake()
    {
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this;
        GameInput.ConfigureDrawModeKey(toggleKey);
        gestureHandler = GetComponent<BrushGestureHandler>();
        if (drawModeVolume != null) drawModeVolume.weight = 0f;
        if (brushCursor != null) brushCursor.gameObject.SetActive(false);
    }

    private void Update()
    {
        if (IsDrawing && PlayerControlGate.IsBlocked(PlayerControlChannel.Draw, PlayerControlSource.Brush))
        {
            FinishDrawMode(false);
            return;
        }
        if (GameInput.DrawMode.WasPressedThisFrame())
            EnterDrawMode();
        else if (GameInput.DrawMode.WasReleasedThisFrame())
            ExitDrawModeAndRecognize();
    }

    public void EnterDrawMode()
    {
        if (Instance != this || IsDrawing || !isActiveAndEnabled ||
            PlayerControlGate.IsBlocked(PlayerControlChannel.Move | PlayerControlChannel.Draw))
            return;
        if (DialoguesModern.Instance != null && DialoguesModern.Instance.IsDialogueActive) return;

        mainCamera = PlayerRigService.Active?.ViewCamera ?? Camera.main;
        if (mainCamera == null || GameFlowManager.Instance == null) return;

        IsDrawing = true;
        previousUIMode = CursorController.SystemUIMode;
        CursorController.SetUIMode(true);
        PlayerControlGate.Acquire(PlayerControlSource.Brush,
            PlayerControlChannel.Move | PlayerControlChannel.Look | PlayerControlChannel.Draw |
            PlayerControlChannel.Interact | PlayerControlChannel.Teleport);
        GameFlowManager.Instance.PauseGame(PlayerControlSource.Brush);
        CameraShake.Stop(mainCamera);
        if (mainCamera.TryGetComponent<PlayerCameraController>(out var controller) &&
            controller.isActiveAndEnabled && !controller.IsFirstPerson)
        {
            borrowedCamera = controller;
            borrowedCamera.UseBrushView();
        }
        defaultCullingMask = mainCamera.cullingMask;
        mainCamera.cullingMask &= ~worldLayersToHide;

        boardTiltTween?.Kill();
        if (drawingBoard != null)
        {
            drawingBoard.gameObject.SetActive(true);
            boardTiltTween = drawingBoard.DOLocalRotate(boardDrawRotation, boardTiltDuration).SetUpdate(true);
        }
        if (brushCamera != null) brushCamera.gameObject.SetActive(true);
        if (brushCursor != null) brushCursor.gameObject.SetActive(true);
        volumeTween?.Kill();
        if (drawModeVolume != null)
            volumeTween = DOVirtual.Float(drawModeVolume.weight, 1f, transitionDuration,
                value => drawModeVolume.weight = value).SetUpdate(true);
        captureRoutine = StartCoroutine(CaptureSnapshot());
    }

    private IEnumerator CaptureSnapshot()
    {
        if (snapshotCamera != null)
        {
            snapshotCamera.transform.SetPositionAndRotation(mainCamera.transform.position, mainCamera.transform.rotation);
            snapshotCamera.fieldOfView = mainCamera.fieldOfView;
            snapshotCamera.orthographic = mainCamera.orthographic;
            snapshotCamera.orthographicSize = mainCamera.orthographicSize;
            snapshotCamera.gameObject.SetActive(true);
        }
        // 世界已暂停；等待这一帧的相机渲染，避免先截图后暂停产生位置偏差。
        yield return null;
        if (snapshotCamera != null) snapshotCamera.gameObject.SetActive(false);
        captureRoutine = null;
        gestureHandler.BeginSession(mainCamera, snapshotCamera != null ? snapshotCamera : mainCamera);
    }

    public void ExitDrawModeAndRecognize() => FinishDrawMode(true);

    private void FinishDrawMode(bool recognize)
    {
        if (Instance != this || (!IsDrawing && recognize)) return;
        bool wasDrawing = IsDrawing;
        bool canRecognize = recognize && captureRoutine == null;
        if (captureRoutine != null) StopCoroutine(captureRoutine);
        captureRoutine = null;
        if (snapshotCamera != null) snapshotCamera.gameObject.SetActive(false);
        if (wasDrawing && mainCamera != null) mainCamera.cullingMask = defaultCullingMask;
        if (borrowedCamera != null) borrowedCamera.RestoreGameplayView();
        borrowedCamera = null;
        IsDrawing = false;
        boardTiltTween?.Kill();
        volumeTween?.Kill();
        if (drawingBoard != null)
        {
            if (recognize)
                boardTiltTween = drawingBoard.DOLocalRotate(boardIdleRotation, boardTiltDuration).SetUpdate(true)
                    .OnComplete(() => drawingBoard.gameObject.SetActive(false));
            else
            {
                drawingBoard.localEulerAngles = boardIdleRotation;
                drawingBoard.gameObject.SetActive(false);
            }
        }
        if (brushCamera != null) brushCamera.gameObject.SetActive(false);
        if (brushCursor != null) brushCursor.gameObject.SetActive(false);
        if (drawModeVolume != null)
        {
            if (recognize)
                volumeTween = DOVirtual.Float(drawModeVolume.weight, 0f, transitionDuration,
                    value => drawModeVolume.weight = value).SetUpdate(true);
            else drawModeVolume.weight = 0f;
        }

        if (!wasDrawing) return;
        GameFlowManager.Instance?.ResumeGame(PlayerControlSource.Brush);
        PlayerControlGate.Release(PlayerControlSource.Brush);
        CursorController.SetUIMode(previousUIMode || (GameFlowManager.Instance?.IsPaused ?? false));
        // 先恢复模式，再执行技能；技能回调不能使玩家遗留在暂停状态。
        gestureHandler.EndSession(canRecognize);
    }

    private void LateUpdate()
    {
        if (!IsDrawing || brushCursor == null || mainCamera == null) return;
        Vector3 pointer = GameInput.Pointer.ReadValue<Vector2>();
        pointer.z = 0.4f;
        brushCursor.position = mainCamera.ScreenToWorldPoint(pointer);
        if (brushAnimator == null || !brushAnimator.gameObject.activeInHierarchy) return;
        Vector2 look = GameInput.Look.ReadValue<Vector2>();
        brushAnimator.SetFloat(AnimatorX, Mathf.Lerp(brushAnimator.GetFloat(AnimatorX), look.x * 2f, 0.07f));
        brushAnimator.SetFloat(AnimatorY, Mathf.Lerp(brushAnimator.GetFloat(AnimatorY), look.y * 2f, 0.07f));
        brushAnimator.SetBool(AnimatorDrawing, GameInput.Primary.IsPressed());
    }

    private void OnDisable() => FinishDrawMode(false);

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }
}
