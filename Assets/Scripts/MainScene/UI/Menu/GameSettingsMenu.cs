using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using YuewangTower.Input;

/// <summary>Gameplay settings reuse the title screen buttons and the shared pause/input gates.</summary>
[DefaultExecutionOrder(-200)]
public sealed class GameSettingsMenu : MonoBehaviour
{
    private RectTransform overlay;
    private bool previousCursorMode;
    public bool IsOpen => overlay != null && overlay.gameObject.activeSelf;

    public void Initialize(Button quitTemplate, Button backTemplate, UnityAction quit)
    {
        overlay = GameplayOverlay.CreateCanvas("SettingsOverlay", 900);
        GameplayOverlay.Fill(overlay, new Color(.025f, .035f, .04f, .78f));
        var panel = GameplayOverlay.AnchoredRect(overlay, "Settings", Vector2.one * .5f,
            Vector2.one * .5f, Vector2.one * .5f, 0, 0, 1060, 720);
        GameplayOverlay.Fill(panel, Color.white, GameplayOverlay.Ornate("ScrollBrocadeFrame"));
        var font = quitTemplate.GetComponentInChildren<TMP_Text>(true).font;
        GameplayOverlay.Label(GameplayOverlay.Rect(panel, "Title", 58, 40, 600, 58), font, 38,
            GameplayOverlay.Ink, TextAlignmentOptions.Left, "游戏设置");
        GameplayOverlay.Label(GameplayOverlay.Rect(panel, "Subtitle", 62, 103, 600, 28), font, 20,
            GameplayOverlay.Muted, TextAlignmentOptions.Left, "越王楼  ·  旅途设定");
        var rule = new Color32(158, 124, 72, 115);
        GameplayOverlay.Fill(GameplayOverlay.Rect(panel, "HeaderRule", 54, 145, 952, 1), rule).raycastTarget = false;
        GameplayOverlay.Fill(GameplayOverlay.Rect(panel, "SidebarRule", 245, 173, 1, 420), rule).raycastTarget = false;
        string[] sections = { "常规", "画面", "声音", "操作" };
        for (int i = 0; i < sections.Length; i++)
        {
            var tab = GameplayOverlay.Rect(panel, "Section_" + i, 55, 180 + i * 76, 165, 56);
            if (i == 0)
            {
                GameplayOverlay.Fill(tab, new Color32(158, 124, 72, 35)).raycastTarget = false;
                GameplayOverlay.Fill(GameplayOverlay.Rect(tab, "ActiveMark", 0, 8, 3, 40), GameplayOverlay.Cinnabar).raycastTarget = false;
            }
            GameplayOverlay.Label(GameplayOverlay.Rect(tab, "Label", 20, 0, 125, 56), font, 26,
                i == 0 ? GameplayOverlay.Cinnabar : GameplayOverlay.Muted, TextAlignmentOptions.Center, sections[i]);
        }
        GameplayOverlay.OrnateImage(panel, "Seal", Vector2.up, Vector2.up, 87, -501, 100, 100,
            "SealBadge", new Color(1, 1, 1, .17f));
        GameplayOverlay.Label(GameplayOverlay.Rect(panel, "GraphicsTitle", 285, 170, 650, 34), font, 25,
            GameplayOverlay.Ink, TextAlignmentOptions.Left, "画面设置");
        var displayRows = new[]
        {
            (Name: "显示模式", Value: "全屏"), (Name: "分辨率", Value: "2560 × 1440"),
            (Name: "画面质量", Value: "高"), (Name: "垂直同步", Value: "开启")
        };
        for (int i = 0; i < displayRows.Length; i++)
        {
            float y = 216 + i * 46;
            GameplayOverlay.Label(GameplayOverlay.Rect(panel, "GraphicsLabel_" + i, 285, y, 240, 36), font, 22,
                GameplayOverlay.Muted, TextAlignmentOptions.Left, displayRows[i].Name);
            var value = GameplayOverlay.Rect(panel, "GraphicsValue_" + i, 560, y, 395, 36);
            GameplayOverlay.Fill(value, new Color32(127, 109, 77, 28)).raycastTarget = false;
            GameplayOverlay.Label(GameplayOverlay.Rect(value, "Value", 18, 0, 345, 36), font, 21,
                GameplayOverlay.Ink, TextAlignmentOptions.Left, displayRows[i].Value);
            GameplayOverlay.Label(GameplayOverlay.Rect(value, "Chevron", 356, 0, 25, 36), font, 19,
                GameplayOverlay.Muted, TextAlignmentOptions.Center, "∨");
        }
        GameplayOverlay.Label(GameplayOverlay.Rect(panel, "AudioTitle", 285, 414, 650, 34), font, 25,
            GameplayOverlay.Ink, TextAlignmentOptions.Left, "声音设置");
        var volumeRows = new[] { (Name: "主音量", Level: 80), (Name: "音乐音量", Level: 70), (Name: "音效音量", Level: 85) };
        for (int i = 0; i < volumeRows.Length; i++)
        {
            float y = 460 + i * 47;
            GameplayOverlay.Label(GameplayOverlay.Rect(panel, "VolumeLabel_" + i, 285, y, 210, 34), font, 22,
                GameplayOverlay.Muted, TextAlignmentOptions.Left, volumeRows[i].Name);
            var track = GameplayOverlay.Rect(panel, "VolumeTrack_" + i, 560, y + 14, 325, 5);
            GameplayOverlay.Fill(track, new Color32(110, 94, 69, 48)).raycastTarget = false;
            float width = 325 * volumeRows[i].Level / 100f;
            GameplayOverlay.Fill(GameplayOverlay.Rect(track, "Fill", 0, 0, width, 5), new Color32(155, 121, 65, 190)).raycastTarget = false;
            GameplayOverlay.Fill(GameplayOverlay.Rect(track, "Thumb", width - 3, -5, 6, 15), GameplayOverlay.Cinnabar).raycastTarget = false;
            GameplayOverlay.Label(GameplayOverlay.Rect(panel, "VolumeValue_" + i, 900, y, 65, 34), font, 20,
                GameplayOverlay.Muted, TextAlignmentOptions.Right, volumeRows[i].Level + "%");
        }
        GameplayOverlay.Fill(GameplayOverlay.Rect(panel, "FooterRule", 54, 620, 952, 1), rule).raycastTarget = false;
        var quitButton = Instantiate(quitTemplate, panel);
        quitButton.name = "QuitGame";
        var quitRect = quitButton.GetComponent<RectTransform>();
        quitRect.anchorMin = quitRect.anchorMax = quitRect.pivot = Vector2.one * .5f;
        quitRect.anchoredPosition = new Vector2(340, -308);
        quitRect.sizeDelta = new Vector2(240, 84);
        quitRect.localScale = Vector3.one;
        quitButton.GetComponentInChildren<TMP_Text>(true).text = "退出游戏";
        quitButton.onClick = new Button.ButtonClickedEvent();
        quitButton.onClick.AddListener(quit);
        var back = Instantiate(backTemplate, panel);
        back.name = "CloseSettings";
        var backRect = back.GetComponent<RectTransform>();
        backRect.anchorMin = backRect.anchorMax = backRect.pivot = Vector2.one * .5f;
        backRect.anchoredPosition = new Vector2(80, -308);
        backRect.sizeDelta = new Vector2(240, 84);
        backRect.localScale = Vector3.one;
        back.GetComponentInChildren<TMP_Text>(true).text = "返回游戏";
        back.onClick = new Button.ButtonClickedEvent();
        back.onClick.AddListener(() => SetOpen(false));
        GameplayOverlay.Label(GameplayOverlay.Rect(panel, "Hint", 62, 650, 400, 32), font, 19,
            GameplayOverlay.Muted, TextAlignmentOptions.Left,
            GameInput.ToggleSettings.GetBindingDisplayString() + "  返回游戏");
        overlay.gameObject.SetActive(false);
    }
    private void Update()
    {
        if (!GameInput.ToggleSettings.WasPressedThisFrame() || !(GameFlowManager.Instance?.IsGameActive ?? false)) return;
        if (IsOpen) { SetOpen(false); return; }
        if ((SceneTransitionManager.Instance?.IsFading ?? false) ||
            (OptimizedSceneManager.Instance?.IsTransitioning ?? false) ||
            (DialoguesModern.Instance?.IsDialogueActive ?? false) ||
            PlayerControlGate.IsHeld(PlayerControlSource.Inventory) ||
            PlayerControlGate.IsHeld(PlayerControlSource.Map) ||
            PlayerControlGate.IsHeld(PlayerControlSource.ItemReward) ||
            PlayerControlGate.IsHeld(PlayerControlSource.Cutscene) ||
            PlayerControlGate.IsHeld(PlayerControlSource.Exhibit) ||
            PlayerControlGate.IsHeld(PlayerControlSource.TowerTeleport)) return;
        SetOpen(true);
    }

    public void SetOpen(bool open)
    {
        if (open == IsOpen) return;
        overlay.gameObject.SetActive(open);
        if (open)
        {
            previousCursorMode = CursorController.SystemUIMode;
            EventSystem.current?.SetSelectedGameObject(null);
            GameFlowManager.Instance.PauseGame(PlayerControlSource.Settings);
            CursorController.SetUIMode(true);
        }
        else
        {
            GameFlowManager.Instance?.ResumeGame(PlayerControlSource.Settings);
            CursorController.SetUIMode(previousCursorMode);
        }
    }

    private void OnDisable() { if (IsOpen) SetOpen(false); }
    private void OnDestroy() { if (overlay != null) Destroy(overlay.gameObject); }
}
