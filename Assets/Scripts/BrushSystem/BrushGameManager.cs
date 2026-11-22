using System.Collections;
using DG.Tweening;
using UnityEngine;
using UnityEngine.Rendering;
using YuewangTower.Input;
using TMPro;
using UnityEngine.InputSystem;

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
    [SerializeField] private Font skillHintFont;
    private RectTransform skillHints;
    private TMP_Text releaseHint;
    private TMP_FontAsset hintFont;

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
        if (skillHintFont != null)
        {
            hintFont = GameplayOverlay.CreateFont(skillHintFont);
            skillHints = GameplayOverlay.CreateCanvas("BrushSkillGuide", 245);
            var paper = GameplayOverlay.Rect(skillHints, "ThreeTechniques", 320, 740, 960, 145);
            paper.anchorMin = paper.anchorMax = new Vector2(.5f, 0);
            paper.anchoredPosition = new Vector2(-480, 155);
            GameplayOverlay.Fill(paper, Color.white, GameplayOverlay.Theme.paper).raycastTarget = false;
            string[] descriptions = {
                "一闪：画直线，斩击开放的墨壳。",
                "墨爆：画圆圈，在落笔处释放冲击。",
                "复笔：连起金色缺口，使墨魇失衡并恢复气血。"
            };
            for (int i = 0; i < descriptions.Length; i++)
                GameplayOverlay.Label(GameplayOverlay.Rect(paper, "Technique" + i, 25, 6 + i * 33, 910, 33),
                    hintFont, 20, GameplayOverlay.Ink, TextAlignmentOptions.Left, descriptions[i]);
            releaseHint = GameplayOverlay.Label(GameplayOverlay.Rect(paper, "ReleaseHint", 25, 109, 910, 29),
                hintFont, 17, GameplayOverlay.Muted, TextAlignmentOptions.Center, "");
            skillHints.gameObject.SetActive(false);
        }
    }

    private void Update()
    {
        if (IsDrawing && (!GameplayOverlay.IsMainSceneVisible || PlayerControlGate.IsBlocked(PlayerControlChannel.Draw, PlayerControlSource.Brush)))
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
        if (Instance != this || IsDrawing || !isActiveAndEnabled || !GameplayOverlay.IsMainSceneVisible ||
            PlayerControlGate.IsBlocked(PlayerControlChannel.Move | PlayerControlChannel.Draw))
            return;
        if (DialoguesModern.Instance != null && DialoguesModern.Instance.IsDialogueActive) return;

        mainCamera = PlayerRigService.Active?.ViewCamera ?? Camera.main;
        if (mainCamera == null || GameFlowManager.Instance == null) return;

        IsDrawing = true;
        if (skillHints != null)
        {
            skillHints.gameObject.SetActive(true);
            releaseHint.text = $"按住 {GameInput.DrawMode.GetBindingDisplayString()} 绘制 · 松开结算 · 每次画境施放一次";
        }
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
    public void CancelDrawing() => FinishDrawMode(false);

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
        if (skillHints != null) skillHints.gameObject.SetActive(false);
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
        if (skillHints != null) Destroy(skillHints.gameObject);
        GameplayOverlay.ReleaseFont(hintFont);
        if (Instance == this) Instance = null;
    }
}
