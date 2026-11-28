/// <summary>
/// 剧情Flag常量定义 - 所有Flag键名应在此统一管理
/// 使用方式: StoryProgressionManager.Instance.SetFlag(StoryFlagKeys.YU_SCENE_COMPLETED, true)
/// </summary>
public static class StoryFlagKeys
{
    // ========== YuScene相关 ==========
    /// <summary>御马小游戏已完成</summary>
    public const string YU_SCENE_COMPLETED = "yuScene_completed";
    public const string CHINA_SCENE_COMPLETED = "chinaScene_completed";

    // ========== 越王楼相关 ==========
    /// <summary>已与越王对话过</summary>
    public const string YUEWANG_TALKED = "yueWangTalked";
    /// <summary>Cutscene2已触发</summary>
    public const string CUTSCENE2_TRIGGERED = "cutscene2_triggered";
    public const string TOWER_STORY_COMPLETED = "towerStory_completed";
    public const string MOYAN_DEFEATED = "moyan_defeated";
    public const string FIRST_INSCRIPTION_RESTORED = "memory_firstInscription";
    public const string SECOND_INSCRIPTION_RESTORED = "memory_secondInscription";
    public const string HORSE_INTRO_HEARD = "memory_horseIntro";
    public const string HORSE_CUTSCENE_SEEN = "horseCutscene_seen";
    public const string POTTERY_CUTSCENE_PENDING = "potteryCutscene_pending";
    public const string LETTER_RECEIVED = "memory_letterReceived";
    public const string LETTER_DELIVERED = "memory_letterDelivered";
    public const string POTTERY_CHOICE_MADE = "memory_potteryChoice";
    public const string POTTERY_KEEP_CRACK = "memory_keepCrack";
    public const string POTTER_MEMORY_HEARD = "memory_potterHeard";
    public const string LAMP_RESOLVED = "memory_lampResolved";
    public const string LAMP_LIT = "memory_lampLit";
    public const string WITNESSES_RECORDED = "memory_witnessesRecorded";
    public const string YUEWANG_TRUTH_HEARD = "memory_yuewangTruth";
    public const string HORSE_RAIN_HEARD = "memory_horseRain";
    public const string POTTER_RAIN_HEARD = "memory_potterRain";
    public const string YUEWANG_RAIN_HEARD = "memory_yuewangRain";
    public const string REPAIR_PATTERN_COMPLETED = "brush_prayerPatternRepaired";
    public const string BRUSH_REPAIR_USED = "brush_Repair_used";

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
/// 场景名称常量定义
/// </summary>
public static class SceneNames
{
    /// <summary>主场景</summary>
    public const string MAIN = "MainScene";
    public const string YU = "YuScene";
}
