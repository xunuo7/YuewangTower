# 当前碑文资源取景依据

本目录的 16 张 PNG 是 2026-11-29 在 Unity 6000.3.17f1 中打开当前 `Assets/Scenes/MainScene.unity` 后导出的编辑器资源取景，用于高保真图稿的模型与文字对照。取景复用项目已有的游览区渲染方法，未保存场景。

模型采用当前场景引用的 `Assets/Art/Models/Environments/石碑.fbx` 与 `Assets/Art/Materials/MemoryStelePBR.mat`，可见兽首冠饰、矩形碑身及雕刻石座。前后状态读取 `StoryWorldState` 的序列化文字与显隐引用，仅为展示对照，不是玩家按键触发或存档恢复的运行验收。

| 文件前缀 | 当前对象 | 当前世界坐标 | 对照内容 |
| --- | --- | --- | --- |
| `MemoryInscription_Pottery` | `Building/MemoryInscription_Pottery` | 489, 11.198, 454 | 丰年常在、家家无忧与墨中低语 |
| `MemoryInscription_Horse` | `Building/MemoryInscription_Horse` | 608, 11.198, 454 | 驿路平安、归人有名与墨中低语 |
| `PrayerPattern_Repair` | `Building/PrayerPattern_Repair` | 473, 11.618, 516 | 斜向金色断口与连通后的纹样 |
| `MemoryStele_Witnesses` | `Building/MemoryStele_Witnesses` 所在碑组 | 614, 11.198, 522 | 实体空白碑面与记名后的四行文字 |

`Before`、`After` 分别表示展示用前后状态。方形取景为 1200×1200，带 `Wide` 的横幅取景为 1800×900。图稿中会按原容器裁切，完整原图保留于此，便于核对冠饰、碑面、石座和背景。

该目录是正式设计依据，不是临时帧目录。临时取景脚本不作为后续操作入口；执行日志、旧稿备份与清理审计保存在项目外 `C:/Users/20586/.codex/cleanup-audit/`。
