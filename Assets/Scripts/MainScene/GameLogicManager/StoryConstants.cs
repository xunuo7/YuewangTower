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

    // ========== 开场动画相关 ==========
    /// <summary>开场动画已播放</summary>
    public const string INTRO_PLAYED = "intro_played";

    // ========== 剧情章节相关 ==========
    /// <summary>当前剧情章节</summary>
    public const string CURRENT_ACT = "currentAct";

    // ========== NPC对话相关 ==========
    /// <summary>NPC引导对话已完成</summary>
    public const string NPC_GUIDE_COMPLETED = "npcGuide_completed";

    // ========== 游戏结局相关 ==========
    /// <summary>游戏结束</summary>
    public const string GAME_ENDED = "game_ended";
}

/// <summary>
/// 剧情事件ID常量定义 - 所有事件ID应在此统一管理
/// </summary>
public static class StoryEventIds
{
    /// <summary>御马小游戏完成事件</summary>
    public const string YU_SCENE_COMPLETED = "yuScene_completed";
    /// <summary>进入越王楼事件</summary>
    public const string ENTER_YUEWANG_TOWER = "enter_yuewang_tower";
    /// <summary>离开越王楼事件</summary>
    public const string EXIT_YUEWANG_TOWER = "exit_yuewang_tower";
    /// <summary>越王对话开始</summary>
    public const string YUEWANG_DIALOGUE_START = "yuewang_dialogue_start";
    /// <summary>越王对话结束</summary>
    public const string YUEWANG_DIALOGUE_END = "yuewang_dialogue_end";
    /// <summary>下雨开始</summary>
    public const string RAIN_START = "rain_start";
    /// <summary>下雨结束</summary>
    public const string RAIN_END = "rain_end";
    /// <summary>游戏结局开始</summary>
    public const string ENDING_START = "ending_start";
}

/// <summary>
/// Timeline ID常量定义 - 所有Timeline ID应在此统一管理
/// </summary>
public static class TimelineIds
{
    /// <summary>开场动画</summary>
    public const string INTRO = "Cutscene_Intro";
    /// <summary>越王告别过渡动画</summary>
    public const string YUEWANG_FAREWELL = "Cutscene_YueWang_Farewell";
    /// <summary>结束动画</summary>
    public const string ENDING = "Cutscene_Ending";
}

/// <summary>
/// 场景名称常量定义
/// </summary>
public static class SceneNames
{
    /// <summary>主场景</summary>
    public const string MAIN = "MainScene";
    /// <summary>越王楼场景</summary>
    public const string YUEWANG_TOWER = "YueWangTower";
    /// <summary>御马小游戏场景</summary>
    public const string YU_SCENE = "YuScene";
    /// <summary>御马小游戏场景（别名）</summary>
    public const string MINI_GAME = "MiniGameScene";
}
