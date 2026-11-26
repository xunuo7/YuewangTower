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
    private RectTransform baguaRing;
    private RectTransform inkCircleRing;
    private UnityEngine.UI.Image repairCardImage;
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

            var topSweep = GameplayOverlay.OrnateImage(skillHints, "BrushTopPlaque", new Vector2(.5f, 1f), new Vector2(.5f, 1f), 0, -22, 440, 52, "InkBrushSweep", GameplayOverlay.InkDark);
            GameplayOverlay.AddGoldTrim(topSweep.rectTransform, 44f, 6f, 6f);
            GameplayOverlay.Label(GameplayOverlay.AnchoredRect(topSweep.rectTransform, "Label", new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(.5f, .5f), 0, 0, 340, 36),
                hintFont, 20, GameplayOverlay.GoldBright, TextAlignmentOptions.Center, "画境凝滞 · 执笔破墨");

            baguaRing = GameplayOverlay.OrnateImage(skillHints, "BronzeCompass", new Vector2(.5f, .5f), new Vector2(.5f, .5f), 0, 36, 330, 330, "BronzeCompassRing",
                new Color(1f, 1f, 1f, 0.56f)).rectTransform;
            inkCircleRing = GameplayOverlay.OrnateImage(skillHints, "InkRing", new Vector2(.5f, .5f), new Vector2(.5f, .5f), 0, 36, 320, 320, "InkCircleRing",
                new Color(0.09f, 0.1f, 0.12f, 0.62f)).rectTransform;

            var row = GameplayOverlay.AnchoredRect(skillHints, "ThreeTechniques", new Vector2(.5f, 0f), new Vector2(.5f, 0f), new Vector2(.5f, 0f), 0, 56, 980, 114);
            (string Title, string Desc, string Icon, Color Accent)[] cards = {
                ("一闪 · 斩墨", "画直线，斩击开放的墨壳。", "IconSlash", GameplayOverlay.Cinnabar),
                ("墨爆 · 震浪", "画圆圈，落笔处引爆冲击。", "IconBomb", new Color(.15f, .36f, .32f)),
                ("复笔 · 续金", "连金色缺口，震慑并回血。", "IconRepair", new Color(.61f, .37f, .05f))
            };
            for (int i = 0; i < cards.Length; i++)
            {
                var card = GameplayOverlay.AnchoredRect(row, "Card" + i, new Vector2(0f, .5f), new Vector2(0f, .5f), new Vector2(0f, .5f), i * 332f, 0, 316, 110);
                GameplayOverlay.OrnateImage(card, "EdgeSplat", new Vector2(0f, .5f), new Vector2(.5f, .5f), 8, 6, 86, 82, "InkSplatCompact",
                    new Color(0.08f, 0.09f, 0.1f, 0.55f));
                var cardBg = card.gameObject.AddComponent<UnityEngine.UI.Image>();
                GameplayOverlay.ApplyDeckledFrame(cardBg, GameplayOverlay.Theme.paper);
                cardBg.raycastTarget = false;
                if (i == 2) repairCardImage = cardBg;
                GameplayOverlay.OrnateImage(card, "Icon", new Vector2(0f, .5f), new Vector2(0f, .5f), 20, 0, 52, 52, cards[i].Icon, Color.white);
                GameplayOverlay.Label(GameplayOverlay.Rect(card, "Title", 82, 18, 212, 28), hintFont, 19, cards[i].Accent, TextAlignmentOptions.Left, "<b>" + cards[i].Title + "</b>");
                GameplayOverlay.Label(GameplayOverlay.Rect(card, "Desc", 82, 48, 212, 44), hintFont, 15, GameplayOverlay.Ink, TextAlignmentOptions.Left, cards[i].Desc);
            }

            var hintPlaque = GameplayOverlay.OrnateImage(skillHints, "ReleasePlaque", new Vector2(.5f, 0f), new Vector2(.5f, 0f), 0, 12, 580, 40, "InkBrushSweep", GameplayOverlay.InkDark);
            GameplayOverlay.AddGoldTrim(hintPlaque.rectTransform, 48f, 5f, 5f);
            releaseHint = GameplayOverlay.Label(GameplayOverlay.AnchoredRect(hintPlaque.rectTransform, "ReleaseHint", new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(.5f, .5f), 0, 0, 520, 28),
                hintFont, 15, GameplayOverlay.GoldBright, TextAlignmentOptions.Center, "");
            skillHints.gameObject.SetActive(false);
        }
    }

    private void Update()
    {
        if (IsDrawing)
        {
            if (baguaRing != null) baguaRing.Rotate(0f, 0f, -Time.unscaledDeltaTime * 14f);
            if (inkCircleRing != null) inkCircleRing.Rotate(0f, 0f, Time.unscaledDeltaTime * 9f);
            if (repairCardImage != null)
            {
                bool weak = MoYanBossController.Instance != null &&
                    MoYanBossController.Instance.WindowHint.StartsWith("金隙已现");
                float glow = weak ? .88f + Mathf.PingPong(Time.unscaledTime * 1.8f, .12f) : 1f;
                repairCardImage.color = weak ? new Color(1f, glow, .74f, 1f) : Color.white;
            }
        }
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
                value => drawModeVolume.weight = value).SetUpdate(true).OnComplete(() => volumeTween = null);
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
                    value => drawModeVolume.weight = value).SetUpdate(true).OnComplete(() => volumeTween = null);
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
