using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using System.Collections.Generic;
using YuewangTower.Input;

public class China_CTR : MonoBehaviour
{
    public enum china_State { shape, paint, Fire }
    public bool isGameOver;
    [SerializeField] private Transform[] ListBones;
    [SerializeField] private float fSpeed = .18f;
    [SerializeField] private float mnValue = .88f;
    [SerializeField] private float mxValue = 1.12f;
    [SerializeField] private float shapingDuration = 1.2f;
    [SerializeField] private Print_Button PrintButton;
    [SerializeField] private Fire fire;
    [SerializeField] private Camera workCamera;
    [SerializeField] private SkinnedMeshRenderer vessel;
    [SerializeField] private GraphicRaycaster workshopUI;
    private PointerEventData pointerEvent;
    private readonly List<RaycastResult> uiHits = new();
    private float shapingTime;
    public china_State State { get; private set; }
    public float ShapeProgress => Mathf.Clamp01(shapingTime / shapingDuration);
    public bool CanGlaze => !isGameOver && State != china_State.Fire && ShapeProgress >= 1;
    public bool CanFire => !isGameOver && State == china_State.paint && PrintButton.HasSelection;
    public bool KeepCrack { get; private set; }

    private void Start()
    {
        CursorController.SetUIMode(true);
        pointerEvent = new PointerEventData(EventSystem.current);
        isGameOver = false;
        State = china_State.shape;
        KeepCrack = StoryProgressionManager.Instance?.GetFlag(StoryFlagKeys.POTTERY_KEEP_CRACK) ?? false;
        PrintButton.ResetSelection();
    }

    private void OnDestroy() => CursorController.SetUIMode(false);

    private void Update()
    {
        if (isGameOver || Time.timeScale == 0 || PlayerControlGate.IsBlocked(PlayerControlChannel.UI)) return;
        if (State == china_State.shape)
        {
            float direction = (GameInput.Primary.IsPressed() ? 1 : 0) - (GameInput.Secondary.IsPressed() ? 1 : 0);
            if (direction != 0)
            {
                pointerEvent.position = GameInput.Pointer.ReadValue<Vector2>();
                uiHits.Clear();
                workshopUI.Raycast(pointerEvent, uiHits);
                if (uiHits.Count == 0) ShapeAt(pointerEvent.position, direction, Time.deltaTime);
            }
        }
        if (State != china_State.Fire) transform.Rotate(Vector3.up, 22 * Time.deltaTime, Space.World);
    }

    public void ShapeAt(Vector2 pointer, float direction, float deltaTime)
    {
        if (State != china_State.shape || isGameOver || deltaTime <= 0) return;
        var bounds = vessel.bounds;
        Vector2 min = new(float.MaxValue, float.MaxValue), max = new(float.MinValue, float.MinValue);
        for (int i = 0; i < 8; i++)
        {
            Vector3 corner = bounds.center + Vector3.Scale(bounds.extents,
                new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
            Vector2 screen = workCamera.WorldToScreenPoint(corner);
            min = Vector2.Min(min, screen); max = Vector2.Max(max, screen);
        }
        if (!Rect.MinMaxRect(min.x, min.y, max.x, max.y).Contains(pointer)) return;
        float bottom = workCamera.WorldToScreenPoint(ListBones[0].position).y;
        float top = workCamera.WorldToScreenPoint(ListBones[ListBones.Length - 1].position).y;
        float selected = Mathf.Clamp01((pointer.y - bottom) / (top - bottom)) * (ListBones.Length - 1);
        bool changed = false;
        // 邻近四圈平滑变形，保留纵向缩放，避免旧实现 y=0 压扁与硬折线。
        for (int i = 0; i < ListBones.Length; i++)
        {
            float influence = Mathf.SmoothStep(0, 1, Mathf.Max(0, 1 - Mathf.Abs(i - selected) / 4));
            Vector3 scale = ListBones[i].localScale;
            float radius = Mathf.Clamp(scale.x + direction * deltaTime * fSpeed * influence, mnValue, mxValue);
            changed |= !Mathf.Approximately(radius, scale.x);
            ListBones[i].localScale = new Vector3(radius, 1, radius);
        }
        if (changed) shapingTime += deltaTime;
    }

    public void BeginShape()
    {
        if (isGameOver || State == china_State.Fire) return;
        State = china_State.shape;
        PrintButton.ResetSelection();
    }

    public void BeginGlaze()
    {
        if (!CanGlaze) return;
        State = china_State.paint;
        PrintButton.Scroll.SetActive(true);
    }

    public void BeginFire()
    {
        if (!CanFire) return;
        State = china_State.Fire;
        PrintButton.Scroll.SetActive(false);
        fire.OnFire();
    }
}
