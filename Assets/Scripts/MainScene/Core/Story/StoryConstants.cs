/// <summary>
/// 剧情Flag常量定义 - 所有Flag键名应在此统一管理
/// 使用方式: StoryProgressionManager.Instance.SetFlag(StoryFlagKeys.YU_SCENE_COMPLETED, true)
/// </summary>
public static class StoryFlagKeys
{
    // ========== YuScene相关 ==========
    /// <summary>御马小游戏已完成</summary>
    public const string YU_SCENE_COMPLETED = "yuScene_completed";

    // ========== 越王楼相关 ==========
    /// <summary>玩家在越王楼内</summary>
    public const string IN_YUEWANG_TOWER = "inYueWangTower";
    /// <summary>已与越王对话过</summary>
    public const string YUEWANG_TALKED = "yueWangTalked";
    /// <summary>Cutscene2已触发</summary>
    public const string CUTSCENE2_TRIGGERED = "cutscene2_triggered";

}

/// <summary>
/// 剧情事件ID常量定义 - 所有事件ID应在此统一管理
/// </summary>
public static class StoryEventIds
{
    /// <summary>御马小游戏完成事件</summary>
    public const string YU_SCENE_COMPLETED = "yuScene_completed";
}

/// <summary>
/// 视频文件 Key 常量定义 - 所有视频Key应在此统一管理
/// </summary>
public static class VideoKeys
{
    /// <summary>越王告别视频</summary>
    public const string YUEWANG_FAREWELL = "Cutscene_YueWang_Farewell";
    /// <summary>结束视频</summary>
    public const string ENDING = "Cutscene_Ending";
    /// <summary>越王楼二楼触发视频</summary>
    public const string TOWER_FLOOR2 = "Cutscene_Tower_Floor2";
}

/// <summary>
/// 场景名称常量定义
/// </summary>
public static class SceneNames
{
    /// <summary>主场景</summary>
    public const string MAIN = "MainScene";
}
