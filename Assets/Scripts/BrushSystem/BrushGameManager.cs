using DG.Tweening;
using UnityEngine;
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

    [Header("绘制设置")]
    public LayerMask worldLayerMask = -1;
    public KeyCode toggleKey = KeyCode.C;

    public static bool IsDrawing { get; private set; }

    private ColorAdjustments colorAdjustments;
    private Vignette vignette;
    private FilmGrain filmGrain;
    private int defaultCullingMask;
    private BrushGestureHandler gestureHandler;

    void Awake()
    {
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this;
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

    void Start()
    {
        defaultCullingMask = Camera.main ? Camera.main.cullingMask : -1;
    }

    void Update()
    {
        if (Input.GetKeyDown(toggleKey))
        {
            if (!PlayerControl.iscanplay) return;
            if (DialoguesModern.Instance != null && DialoguesModern.Instance.IsDialogueActive) return;
            EnterDrawMode();
        }
        else if (Input.GetKeyUp(toggleKey))
        {
            ExitDrawModeAndRecognize();
        }
    }

    void LateUpdate()
    {
        if (!IsDrawing) return;
        if (brushCursor == null) return;
        if (Camera.main == null) return;

        Vector3 mousePos = Input.mousePosition;
        mousePos.z = 0.4f;
        brushCursor.position = Vector3.Lerp(brushCursor.position, Camera.main.ScreenToWorldPoint(mousePos), 0.5f);
        ClampPosition(brushCursor);

        if (brushAnimator != null && brushAnimator.gameObject.activeSelf)
        {
            brushAnimator.SetFloat("X", Mathf.Lerp(brushAnimator.GetFloat("X"), Input.GetAxis("Mouse X") * 1, 0.07f));
            brushAnimator.SetFloat("Y", Mathf.Lerp(brushAnimator.GetFloat("Y"), Input.GetAxis("Mouse Y") * 1, 0.07f));
            brushAnimator.SetBool("isDrawing", Input.GetMouseButton(0));
        }
    }

    public void EnterDrawMode()
    {
        if (IsDrawing) return;
        IsDrawing = true;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        PlayerControl.instance?.SetCanPlay(false);

        if (Camera.main != null)
        {
            Camera.main.cullingMask = 0;
        }

        if (drawModeVolume != null)
            DOVirtual.Float(0, 1, transitionDuration, v => drawModeVolume.weight = v)
                     .SetUpdate(true);

        if (brushCursor != null)
            brushCursor.gameObject.SetActive(true);

        Time.timeScale = 0f;
    }

    public void ExitDrawModeAndRecognize()
    {
    if (!IsDrawing) return;

    if (Camera.main != null)
        {
            Camera.main.cullingMask = defaultCullingMask;
        }

        if (drawModeVolume != null)
            DOVirtual.Float(1, 0, transitionDuration, v => drawModeVolume.weight = v)
                     .SetUpdate(true);

        if (brushCursor != null)
            brushCursor.gameObject.SetActive(false);

        if (gestureHandler != null)
            gestureHandler.TryRecognize();

        Time.timeScale = 1f;

        PlayerControl.instance?.SetCanPlay(true);

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        IsDrawing = false;
    }

    void ClampPosition(Transform obj)
    {
        if (Camera.main == null) return;
        Vector3 pos = Camera.main.WorldToViewportPoint(obj.position);
        pos.x = Mathf.Clamp01(pos.x);
        pos.y = Mathf.Clamp01(pos.y);
        obj.position = Camera.main.ViewportToWorldPoint(pos);
    }
}
