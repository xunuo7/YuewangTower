/// <summary>
/// 物品分类。数值与 Item.xlsx 中的“类别号”保持一致。
/// </summary>
public enum InventoryItemCategory
{
    /// <summary>
    /// 关键物品。
    /// </summary>
    KeyItem = 0,

    /// <summary>
    /// 可消耗物品。
    /// </summary>
    Consumable = 1,

    /// <summary>
    /// 任务物品。
    /// </summary>
    Quest = 2
}
