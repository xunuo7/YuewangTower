using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using YuewangTower.Input;

public class button_cmd : MonoBehaviour
{
    [SerializeField] private Button shapedButton;
    [SerializeField] private Button paintButton;
    [SerializeField] private Button fireButton;
    [SerializeField] private China_CTR pottery;
    [SerializeField] private Fire kiln;
    [SerializeField] private Print_Button glazes;
    [SerializeField] private TMP_Text taskLabel;
    [SerializeField] private TMP_Text guideLabel;
    [SerializeField] private TMP_Text progressLabel;
    [SerializeField] private Slider progress;
    [SerializeField] private GameObject workshopLayout;
    private TMP_Text shapeLabel, glazeLabel, fireLabel;
    private void Awake()
    {
        shapeLabel = shapedButton.GetComponentInChildren<TMP_Text>();
        glazeLabel = paintButton.GetComponentInChildren<TMP_Text>();
        fireLabel = fireButton.GetComponentInChildren<TMP_Text>();
        shapedButton.onClick.AddListener(OnshapedButton);
        paintButton.onClick.AddListener(OnPaintButton);
        fireButton.onClick.AddListener(OnFiredButton);
    }

    private void LateUpdate()
    {
        bool visible = GameplayOverlay.IsSceneVisible(gameObject.scene) && !pottery.isGameOver && !(GameFlowManager.Instance?.IsPaused ?? false);
        workshopLayout.SetActive(visible);
        if (!visible) return;
        shapedButton.interactable = !pottery.isGameOver && pottery.State != China_CTR.china_State.Fire;
        paintButton.interactable = pottery.CanGlaze;
        fireButton.interactable = pottery.CanFire;
        shapeLabel.color = pottery.State == China_CTR.china_State.shape ? GameplayOverlay.Cinnabar : GameplayOverlay.Ink;
        glazeLabel.color = pottery.State == China_CTR.china_State.paint ? GameplayOverlay.Cinnabar : pottery.CanGlaze ? GameplayOverlay.Ink : GameplayOverlay.Muted;
        fireLabel.color = pottery.State == China_CTR.china_State.Fire ? GameplayOverlay.Cinnabar : pottery.CanFire ? GameplayOverlay.Ink : GameplayOverlay.Muted;
        taskLabel.text = pottery.KeepCrack ? "祈雨陶盏\n旧盏 · 保留裂纹" : "祈雨陶盏\n新盏 · 不留裂纹";
        if (pottery.State == China_CTR.china_State.shape)
        {
            progress.value = pottery.ShapeProgress;
            progressLabel.text = pottery.CanGlaze ? "陶坯已稳 · 可进入施釉" : "塑形  " + Mathf.RoundToInt(progress.value * 100) + "%";
            guideLabel.text = "按住 " + GameInput.Primary.GetBindingDisplayString() + " 向外推，" + GameInput.Secondary.GetBindingDisplayString() + " 向内收。\n上下移动鼠标调整盏形，成型后点击「施釉」。";
        }
        else if (pottery.State == China_CTR.china_State.paint)
        {
            progress.value = glazes.HasSelection ? 1 : 0;
            progressLabel.text = glazes.SelectedName;
            guideLabel.text = "点击右侧釉样查看效果，选定后点击「入窑」。\n返回塑形后，需要重新选釉。";
        }
        else
        {
            progress.value = kiln.Progress;
            progressLabel.text = kiln.Phase + "  " + Mathf.RoundToInt(progress.value * 100) + "%";
            guideLabel.text = "等待升温、烧成与冷却。\n烧制期间不能更改盏形和釉色。";
        }
    }
    public void OnshapedButton() => pottery.BeginShape();
    public void OnPaintButton() => pottery.BeginGlaze();
    public void OnFiredButton() => pottery.BeginFire();
}
