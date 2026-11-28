using System.Linq;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using YuewangTower.Input;

public sealed class InventoryMenu : MonoBehaviour
{
    [SerializeField] private InventoryItemDefinition[] items;
    [SerializeField] private Font titleFont;
    [SerializeField] private Font bodyFont;

    private static readonly string[] Categories = { "关键物品", "消耗物品", "任务物品" };
    private static readonly Color Ink = new Color32(49, 45, 38, 255);
    private static readonly Color InkLight = new Color32(112, 101, 83, 255);
    private static readonly Color Jade = new Color32(142, 57, 43, 255);
    private static readonly Color Gold = new Color32(178, 165, 137, 255);
    private static readonly Color Cream = new Color32(249, 246, 236, 255);
    private const int Columns = 3;

    private RectTransform overlay;
    private RectTransform grid;
    private ScrollRect scroll;
    private Image[] tabs;
    private TMP_Text[] tabLabels;
    private Image[] cards;
    private TMP_Text[] cardCounts;
    private Image portrait;
    private TMP_Text title;
    private TMP_Text category;
    private TMP_Text description;
    private TMP_Text empty;
    private TMP_Text total;
    private TMP_Text bindings;
    private TMP_FontAsset headings;
    private TMP_FontAsset copy;
    private int selected;
    private int activeCategory;
    private bool previousCursorMode;
    private readonly Queue<InventoryItemDefinition> rewards = new();
    private RectTransform rewardOverlay;
    private Image rewardIcon;
    private TMP_Text rewardName;
    private TMP_Text rewardDescription;
    private bool rewardCursorMode;

    public bool IsOpen => overlay != null && overlay.gameObject.activeSelf;

    private void Awake()
    {
        headings = GameplayOverlay.CreateFont(titleFont);
        copy = GameplayOverlay.CreateFont(bodyFont);
        overlay = GameplayOverlay.CreateCanvas("InventoryOverlay", 300);
        var dim = GameplayOverlay.Rect(overlay, "Backdrop", 0, 0, 0, 0);
        GameplayOverlay.Stretch(dim);
        GameplayOverlay.Fill(dim, new Color(.05f, .08f, .08f, .73f));
        var panel = GameplayOverlay.Rect(dim, "Inventory", -558, -330, 1116, 660);
        panel.anchorMin = panel.anchorMax = new Vector2(.5f, .5f);
        var sheet = GameplayOverlay.Fill(panel, Color.white, GameplayOverlay.Theme.paper);
        sheet.gameObject.AddComponent<Shadow>().effectColor = new Color(0, 0, 0, .24f);
        var surface = GameplayOverlay.Rect(panel, "Surface", 2, 2, 1112, 656);
        GameplayOverlay.Fill(surface, Color.clear).raycastTarget = false;
        GameplayOverlay.Fill(GameplayOverlay.Rect(surface, "Binding", 18, 25, 2, 610), new Color(.55f, .22f, .17f, .35f)).raycastTarget = false;

        GameplayOverlay.Label(GameplayOverlay.Rect(surface, "Title", 34, 23, 300, 62), headings, 38,
            Ink, TextAlignmentOptions.Left, "行囊");
        total = GameplayOverlay.Label(GameplayOverlay.Rect(surface, "Summary", 676, 42, 332, 30), copy, 20,
            InkLight, TextAlignmentOptions.Right, "");
        var close = GameplayOverlay.Rect(surface, "Close", 1037, 36, 40, 36);
        GameplayOverlay.Fill(close, Color.clear);
        close.gameObject.AddComponent<Button>().onClick.AddListener(() => SetOpen(false));
        GameplayOverlay.Label(GameplayOverlay.Rect(close, "Glyph", 0, 0, 40, 36), copy, 26, Ink,
            TextAlignmentOptions.Center, "×");

        tabs = new Image[Categories.Length];
        tabLabels = new TMP_Text[Categories.Length];
        for (int i = 0; i < Categories.Length; i++)
        {
            int index = i;
            var tab = GameplayOverlay.Rect(surface, Categories[i], 34 + i * 200, 106, 188, 46);
            tabs[i] = GameplayOverlay.Fill(tab, Color.clear);
            tab.gameObject.AddComponent<Button>().onClick.AddListener(() =>
            {
                activeCategory = index;
                selected = -1;
                Refresh();
                scroll.verticalNormalizedPosition = 1;
            });
            tabLabels[i] = GameplayOverlay.Label(GameplayOverlay.Rect(tab, "Label", 0, 0, 188, 46), copy, 21,
                Ink, TextAlignmentOptions.Center, Categories[i]);
        }

        GameplayOverlay.Fill(GameplayOverlay.Rect(surface, "Divider", 34, 169, 1044, 1), Gold);
        var list = GameplayOverlay.Rect(surface, "Items", 34, 189, 630, 387);
        scroll = list.gameObject.AddComponent<ScrollRect>();
        scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 26;
        list.gameObject.AddComponent<RectMask2D>();
        scroll.viewport = list;
        grid = GameplayOverlay.Rect(list, "Grid", 0, 0, 630, 387);
        scroll.content = grid;
        var layout = grid.gameObject.AddComponent<GridLayoutGroup>();
        layout.cellSize = new Vector2(198, 170);
        layout.spacing = new Vector2(14, 14);
        layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        layout.constraintCount = Columns;

        cards = new Image[items.Length];
        cardCounts = new TMP_Text[items.Length];
        for (int i = 0; i < items.Length; i++)
        {
            int index = i;
            var card = GameplayOverlay.Rect(grid, items[i].DisplayName, 0, 0, 198, 170);
            cards[i] = GameplayOverlay.Fill(card, Color.clear);
            card.gameObject.AddComponent<Button>().onClick.AddListener(() =>
            {
                selected = index;
                Refresh();
            });
            var icon = GameplayOverlay.Fill(GameplayOverlay.Rect(card, "Portrait", 38, 4, 122, 118), Color.white);
            icon.sprite = items[i].Icon;
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            GameplayOverlay.Label(GameplayOverlay.Rect(card, "Name", 2, 118, 194, 39), copy, 19, Ink,
                TextAlignmentOptions.Center, items[i].DisplayName);
            cardCounts[i] = GameplayOverlay.Label(GameplayOverlay.Rect(card, "Count", 134, 6, 53, 24), copy, 17,
                InkLight, TextAlignmentOptions.Right, "");
        }
        empty = GameplayOverlay.Label(GameplayOverlay.Rect(surface, "Empty", 34, 249, 630, 103), copy, 22, Ink,
            TextAlignmentOptions.Center, "");

        var details = GameplayOverlay.Rect(surface, "Details", 686, 189, 392, 405);
        GameplayOverlay.Fill(details, new Color(1, 1, 1, .18f));

        portrait = GameplayOverlay.Fill(GameplayOverlay.Rect(details, "Portrait", 92, 11, 209, 209), Color.white);
        portrait.preserveAspect = true;
        portrait.raycastTarget = false;
        category = GameplayOverlay.Label(GameplayOverlay.Rect(details, "Category", 22, 19, 105, 27), copy, 17,
            InkLight, TextAlignmentOptions.Left, "");
        GameplayOverlay.Fill(GameplayOverlay.Rect(details, "Rule", 22, 235, 348, 1), InkLight);
        title = GameplayOverlay.Label(GameplayOverlay.Rect(details, "Name", 22, 244, 348, 54), headings, 32, Ink,
            TextAlignmentOptions.Left, "");
        description = GameplayOverlay.Label(GameplayOverlay.Rect(details, "Description", 22, 310, 348, 72), copy,
            20, Ink, TextAlignmentOptions.TopLeft, "");
        description.lineSpacing = 6f;
        bindings = GameplayOverlay.Label(GameplayOverlay.Rect(surface, "Keys", 34, 611, 630, 25), copy, 17, InkLight,
            TextAlignmentOptions.Left, "");
        overlay.gameObject.SetActive(false);
        rewardOverlay = GameplayOverlay.CreateCanvas("ItemRewardOverlay", 350);
        var backdrop = GameplayOverlay.Rect(rewardOverlay, "Backdrop", 0, 0, 0, 0);
        GameplayOverlay.Stretch(backdrop);
        GameplayOverlay.Fill(backdrop, new Color(.03f, .06f, .05f, .72f));
        var reward = GameplayOverlay.Rect(backdrop, "ItemReward", -340, -205, 680, 410);
        reward.anchorMin = reward.anchorMax = new Vector2(.5f, .5f);
        GameplayOverlay.Fill(reward, Color.white, GameplayOverlay.Ornate("ScrollBrocadeFrame") ?? GameplayOverlay.Theme.paper);
        GameplayOverlay.AddSlimRollers(reward, 14f);
        var rewardSeal = GameplayOverlay.OrnateImage(reward, "RewardSeal", Vector2.up, Vector2.up,
            30, -24, 38, 38, "SealBadge", Color.white);
        GameplayOverlay.Label(GameplayOverlay.Rect(rewardSeal.transform, "Glyph", 0, 0, 38, 38), copy, 22,
            Cream, TextAlignmentOptions.Center, "得");
        GameplayOverlay.OrnateImage(reward, "RewardTassel", Vector2.one, Vector2.up,
            -24, -334, 22, 86, "RedTassel", Color.white);
        var paper = GameplayOverlay.Rect(reward, "Paper", 3, 3, 674, 404);
        GameplayOverlay.Fill(paper, Color.clear).raycastTarget = false;
        GameplayOverlay.Label(GameplayOverlay.Rect(paper, "Title", 84, 20, 510, 48), headings, 28,
            InkLight, TextAlignmentOptions.Left, "收入行囊");
        var rewardClose = GameplayOverlay.Rect(paper, "Close", 618, 21, 38, 38);
        var closeImage = GameplayOverlay.Fill(rewardClose, Color.clear);
        var closeButton = rewardClose.gameObject.AddComponent<Button>();
        closeButton.targetGraphic = closeImage;
        closeButton.onClick.AddListener(AcknowledgeReward);
        GameplayOverlay.Label(GameplayOverlay.Rect(rewardClose, "Glyph", 0, 0, 38, 38), copy, 28,
            Ink, TextAlignmentOptions.Center, "×");

        GameplayOverlay.AddGoldTrim(paper, 29, 77, 84);
        GameplayOverlay.OrnateImage(paper, "RewardMedallion", Vector2.up, Vector2.up,
            29, -89, 178, 178, "BronzeCompassRing", new Color(1f, 1f, 1f, .7f));
        rewardIcon = GameplayOverlay.Fill(GameplayOverlay.Rect(paper, "Icon", 39, 99, 158, 158), Color.white);
        rewardIcon.preserveAspect = true;
        rewardIcon.raycastTarget = false;
        rewardName = GameplayOverlay.Label(GameplayOverlay.Rect(paper, "Name", 235, 94, 398, 50), headings,
            30, Ink, TextAlignmentOptions.Left, "");
        rewardDescription = GameplayOverlay.Label(GameplayOverlay.Rect(paper, "Description", 235, 155, 398, 112),
            copy, 22, Ink, TextAlignmentOptions.TopLeft, "");
        GameplayOverlay.Label(GameplayOverlay.Rect(paper, "Hint", 30, 287, 614, 28), copy, 19,
            InkLight, TextAlignmentOptions.Center, "已放入行囊，可按 " + GameInput.ToggleInventory.GetBindingDisplayString() + " 查看");
        var collect = GameplayOverlay.Rect(paper, "Collect", 232, 335, 210, 46);
        var collectImage = GameplayOverlay.Fill(collect, Jade, GameplayOverlay.Theme.inkStroke);
        var collectButton = collect.gameObject.AddComponent<Button>();
        collectButton.targetGraphic = collectImage;
        collectButton.onClick.AddListener(AcknowledgeReward);
        GameplayOverlay.Label(GameplayOverlay.Rect(collect, "Label", 0, 0, 210, 46), copy, 23,
            Cream, TextAlignmentOptions.Center, "收下");
        rewardOverlay.gameObject.SetActive(false);
    }

    private void OnEnable()
    {
        StoryProgressionManager.OnProgressChanged += OnProgressChanged;
        StoryProgressionManager.OnFlagChanged += OnFlagChanged;
    }

    private void OnFlagChanged(string key, bool value)
    {
        if (!value) return;
        foreach (var item in items)
            if (item.GrantFlag == key && item.GetOwnedCount(StoryProgressionManager.Instance) > 0)
                rewards.Enqueue(item);
    }

    private void OnProgressChanged()
    {
        if (!(NPCGameStateManager.Instance?.IsSessionActive ?? false))
        {
            HideReward();
            rewards.Clear();
        }
        Refresh();
    }

    private void Update()
    {
        if (rewardOverlay.gameObject.activeSelf)
        {
            if (!GameplayOverlay.CanOpen(PlayerControlSource.ItemReward)) HideReward();
            else if (GameInput.DialogueCancel.WasPressedThisFrame()) AcknowledgeReward();
            return;
        }
        if (!IsOpen && rewards.Count > 0 && GameplayOverlay.CanOpen(PlayerControlSource.ItemReward))
        {
            var item = rewards.Peek();
            rewardIcon.sprite = item.Icon;
            rewardName.text = item.DisplayName;
            rewardDescription.text = item.Description;
            rewardCursorMode = CursorController.SystemUIMode;
            CursorController.SetUIMode(true);
            PlayerControlGate.Acquire(PlayerControlSource.ItemReward, PlayerControlChannel.Gameplay);
            rewardOverlay.gameObject.SetActive(true);
            return;
        }
        if (IsOpen)
        {
            if (!GameplayOverlay.CanOpen(PlayerControlSource.Inventory) ||
                GameInput.ToggleInventory.WasPressedThisFrame() || GameInput.DialogueCancel.WasPressedThisFrame())
                SetOpen(false);
        }
        else if (GameInput.ToggleInventory.WasPressedThisFrame() && GameplayOverlay.CanOpen(PlayerControlSource.Inventory))
        {
            SetOpen(true);
        }
    }

    private void AcknowledgeReward()
    {
        if (!rewardOverlay.gameObject.activeSelf) return;
        rewards.Dequeue();
        HideReward();
    }

    private void HideReward()
    {
        if (rewardOverlay == null || !rewardOverlay.gameObject.activeSelf) return;
        rewardOverlay.gameObject.SetActive(false);
        PlayerControlGate.Release(PlayerControlSource.ItemReward);
        CursorController.SetUIMode(rewardCursorMode);
    }

    private void SetOpen(bool open)
    {
        if (open == IsOpen) return;
        overlay.gameObject.SetActive(open);
        if (open)
        {
            previousCursorMode = CursorController.SystemUIMode;
            CursorController.SetUIMode(true);
            PlayerControlGate.Acquire(PlayerControlSource.Inventory, PlayerControlChannel.Gameplay);
            bindings.text = GameInput.ToggleInventory.GetBindingDisplayString() + "  关闭行囊     ·     " +
                GameInput.DialogueCancel.GetBindingDisplayString() + "  返回";
            Refresh();
            scroll.verticalNormalizedPosition = 1;
        }
        else
        {
            PlayerControlGate.Release(PlayerControlSource.Inventory);
            CursorController.SetUIMode(previousCursorMode);
        }
    }

    private void Refresh()
    {
        if (!IsOpen) return;
        var story = StoryProgressionManager.Instance;
        int[] counts = new int[Categories.Length];
        int visible = 0;
        int first = -1;
        for (int i = 0; i < items.Length; i++)
        {
            int count = items[i].GetOwnedCount(story);
            int group = (int)items[i].Category;
            if (count > 0) counts[group]++;
            bool show = count > 0 && group == activeCategory;
            cards[i].gameObject.SetActive(show);
            if (!show) continue;
            cardCounts[i].text = count > 1 ? "×" + count : "";
            if (visible++ == 0) first = i;
        }
        if (selected < 0 || !cards[selected].gameObject.activeSelf) selected = first;
        for (int i = 0; i < items.Length; i++)
            cards[i].color = i == selected ? new Color(.58f, .36f, .22f, .14f) : Color.clear;
        for (int i = 0; i < Categories.Length; i++)
        {
            tabs[i].color = i == activeCategory ? new Color(.58f, .36f, .22f, .13f) : Color.clear;
            tabLabels[i].color = i == activeCategory ? Jade : InkLight;
            tabLabels[i].text = Categories[i] + "  " + counts[i];
        }
        grid.sizeDelta = new Vector2(630, Mathf.Max(387, Mathf.CeilToInt(visible / (float)Columns) * 184 - 14));
        total.text = $"已持有 {counts.Sum()} / {items.Length}";
        empty.gameObject.SetActive(first < 0);
        empty.text = "暂无" + Categories[activeCategory];

        var item = selected >= 0 ? items[selected] : null;
        portrait.enabled = item != null;
        portrait.sprite = item?.Icon;
        category.text = item != null ? Categories[activeCategory] : "";
        title.text = item != null ? item.DisplayName : "";
        description.text = item != null ? item.Description : "";
    }

    private void OnDisable()
    {
        StoryProgressionManager.OnProgressChanged -= OnProgressChanged;
        StoryProgressionManager.OnFlagChanged -= OnFlagChanged;
        HideReward();
        rewards.Clear();
        if (IsOpen) SetOpen(false);
    }

    private void OnDestroy()
    {
        if (overlay != null) Destroy(overlay.gameObject);
        if (rewardOverlay != null) Destroy(rewardOverlay.gameObject);
        GameplayOverlay.ReleaseFont(headings);
        GameplayOverlay.ReleaseFont(copy);
    }
}

