using UnityEngine;

[CreateAssetMenu(
    fileName = "ItemDefinition",
    menuName = "Game/Inventory/Item Definition")]
public sealed class InventoryItemDefinition : ScriptableObject
{
    [SerializeField, Tooltip("四位稳定索引号，例如 0001。创建存档后不得随意修改。")]
    private string itemId = string.Empty;

    [SerializeField]
    private string displayName = string.Empty;

    [SerializeField, TextArea]
    private string description = string.Empty;

    [SerializeField]
    private Sprite icon;

    [SerializeField]
    private InventoryItemCategory category;

    [SerializeField, Min(1)]
    private int maxStack = 1;

    [SerializeField] private bool startsOwned;
    [SerializeField] private string grantFlag;
    [SerializeField] private string handInFlag;

    public string ItemId => itemId;
    public string DisplayName => displayName;
    public string Description => description;
    public Sprite Icon => icon;
    public InventoryItemCategory Category => category;
    public int MaxStack => maxStack;
    public string GrantFlag => grantFlag;

    public int GetOwnedCount(StoryProgressionManager story)
    {
        if (!string.IsNullOrEmpty(handInFlag) && story.GetFlag(handInFlag)) return 0;
        if (startsOwned) return 1;
        if (!string.IsNullOrEmpty(grantFlag)) return story.GetFlag(grantFlag) ? 1 : 0;
        return Mathf.Clamp(story.GetProgress("inventory." + itemId), 0, MaxStack);
    }

    private void OnValidate()
    {
        itemId = itemId?.Trim() ?? string.Empty;
        displayName = displayName?.Trim() ?? string.Empty;
        description = description?.Trim() ?? string.Empty;
        maxStack = Mathf.Max(1, maxStack);
    }
}
