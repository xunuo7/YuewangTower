# 墨魇 BOSS 战设计与接入方案

2026-11-22。已按方案接入 MainScene。第 1 节记录实施前核对，第 2～11 节保留设计依据，实际资源与验证范围见第 12 节。数值平衡和从新游戏开始的全主线人工通玩仍为未验证。

2026-11-26 演出更新：胜利段延长到 16 秒，墨魇在前 5 秒的大雨中溶解消失，随后退雨、散云并恢复旧版天空、光照、雾、地面和水面材质，当前场景布局与植物保留。雨效复用 `RainEffectController`，晴天恢复使用 `TourWeatherTransition`；跳过演出同样完成环境恢复，既有 `MOYAN_DEFEATED` 标记保证继续存档保持晴天、新游戏恢复阴天。过场文字使用思源黑体。祈雨视频当前引用 `Assets/Art/Videos/Story/RitualRainStorm.mp4`，旧版视频保留。

上述自然结束、跳过、读档、新游戏和大雨粒子在 Unity PlayMode 中检查通过，实际大雨粒子峰值为 2401。录制预览和测试记录位于项目外 `C:/Users/20586/.codex/cleanup-audit/tour-cinematic-20261126/`。独立打包版本未验证。

## 1. 当前项目核对结果

| 类型 | 当前资源或代码 | 已核对的用途 |
| --- | --- | --- |
| 预制体资源 | Assets/Art/Models/Characters/MoYan/MoYanCombat.prefab | 墨魇骨骼、Animator、分段非 Trigger 胶囊碰撞体、盘旋墨水特效 |
| Animator Controller | Assets/Art/Models/Characters/MoYan/MoYanCombat.controller | Idle、CoilingSwim、DiveWindup、DiveStrike、HitRecoil、WeakPoint 六个状态 |
| Blender 源文件 | ArtSource/MoYan/MoYan_Actions.blend | 后续动作精修与导出源 |
| 特效脚本类 | MoYanCombatEffects | Swim 标签控制墨带、粒子与描线，PlayCue(int) 播放动作提示 |
| 视频资源 | Assets/Art/Videos/Story/RitualRain.mp4 | 当前 MainScene 越王楼版本的祈雨与墨魇现身片段 |
| 笔业脚本类 | BrushGameManager | 按住 C 进入画境，松开 C 结算，复用统一暂停与控制锁 |
| 手势派发类 | BrushGestureDispatch | 优先尝试 RepairAction，成功后结束派发，否则处理一闪与墨爆 |
| 受击组件类 | BrushCombatTarget | vulnerable 控制窗口，acceptedTechniques 筛选技能，onHit 提交招式与命中点 |
| 缺口组件类 | BrushRepairTarget | 提供缺口端点，供复笔检查真实笔迹 |
| 基础设施 | GameFlowManager、PlayerControlGate、CutsceneService | 暂停、输入权限和视频播放 |
| 进度设施 | StoryProgressionManager、NPCGameStateManager | 剧情 Flag 与统一存档 |
| 本轮任务与物品 UI | StoryObjectivePanel、InventoryMenu | 后续通关目标与纪念物品提示的接入点 |

实施前 Gameplay 与 Combat 代码中没有正式 BOSS 生命值、攻击 AI 或玩家生命值实现。MoYanCombatEffects 负责动画特效。本轮已在 MainScene 补齐正式战斗目标，不使用展示场景替代实战验证。

预制体的 Animator 更新模式为 Normal，已查到的粒子 useUnscaledTime 为 0。常规时间暂停可冻结这些组件，新增路径移动、攻击计时和危险区域也要遵循同一规则。

## 2. 剧情与战斗流程

使用当前 MainScene 的越王楼与楼前广场。三层出口的祈丰雨结束后，墨魇从楼檐旁的墨带中成形，进入广场上空。短篇主线继续围绕马场主人、制陶师、越王与墨魇收束。

1. 出场镜头约 6～8 秒，墨水聚拢，播放盘旋游动，再露出金色裂隙。
2. 镜头回到现有玩家相机，显示墨魇与玩家血条，进入第一阶段。
3. 第一阶段交替使用墨弹与俯冲，攻击后提供反击窗口。
4. 生命值降至一半后进入第二阶段，强化墨弹，增加墨池与复笔破防窗口。
5. BOSS 生命值归零后立即关闭所有伤害源，再播放约 8～12 秒通关镜头。
6. 墨壳化为细雨，楼前景物恢复，显示通关 UI，并更新目标、道具和存档。

~~~mermaid
stateDiagram-v2
    [*] --> Entrance
    Entrance --> PhaseOne: 出场结束或跳过
    PhaseOne --> Telegraph: 选择攻击
    Telegraph --> Attack: 前摇结束
    Attack --> Recovery: 关闭攻击窗口
    Recovery --> PhaseOne: HP大于50%
    Recovery --> PhaseTwo: HP不高于50%
    PhaseOne --> PhaseTwo: 生命值降至50%
    PhaseTwo --> Telegraph: 强化攻击
    PhaseTwo --> WeakPoint: 复笔窗口
    WeakPoint --> PhaseTwo: 修复成功或窗口结束
    PhaseOne --> Victory: BOSS生命值归零
    PhaseTwo --> Victory: BOSS生命值归零
    Victory --> Cleared: 通关镜头结束或跳过
    PhaseOne --> Defeat: 玩家生命值归零
    PhaseTwo --> Defeat: 玩家生命值归零
    Defeat --> Entrance: 重试
~~~

## 3. 最小接入架构

拟新增 MoYanBossController，统一持有 BOSS 生命值、阶段、攻击选择、攻击窗口和结束条件。拟新增 PlayerHealth，统一处理玩家生命值、无敌期、反馈与死亡。

拟建立 Hierarchy 根对象 MoYanEncounter，挂载 MoYanBossController，引用现有 MoYanCombat.prefab 实例、玩家战前位置、广场中心、攻击点位及 HUD。类名与对象名均为拟新增名称，实际路径和程序集引用在实施时核对。

~~~mermaid
flowchart TD
    Story[剧情条件] --> Boss[拟新增 MoYanBossController]
    Boss --> Animator[现有 Animator]
    Boss --> FX[MoYanCombatEffects]
    Boss --> Attack[攻击窗口与范围]
    Attack --> Health[拟新增 PlayerHealth]
    Brush[BrushGameManager] --> Pause[GameFlowManager 统一暂停]
    Brush --> Gesture[BrushGestureDispatch]
    Gesture --> Target[BrushCombatTarget 与 BrushRepairTarget]
    Target --> Boss
    Boss --> HUD[玩家与BOSS血条]
    Boss --> Ending[实时通关镜头与现有玩家相机]
    Ending --> Save[剧情完成与统一存档]
~~~

动画与特效组件通过引用接收状态，生命值只由上述两个控制入口修改。相机、笔业、暂停与存档继续调用现有基础设施。

## 4. 出场动画

| 时间段 | 镜头与动作 | 效果与衔接 |
| --- | --- | --- |
| 0～2 秒 | 当前越王楼楼檐与雨幕近景，使用 Idle 的呼吸与躯干起伏 | 黑墨向轮廓聚拢，纸白边缘提高轮廓可读性 |
| 2～5 秒 | 使用 CoilingSwim，绕过楼檐进入广场视野 | 复用墨带、飞墨与描线，保留弱点可见区域 |
| 5～8 秒 | 使用 DiveWindup 起势，停在战斗起始位置 | 显示名称与血条，恢复玩家相机控制 |

RitualRain 已有当前场景取景，可作为剪辑衔接素材。专用出场片段或实时镜头需制作真实播放预览。视频结束与跳过均进入同一战斗初始化入口。

## 5. BOSS 受击判定与动画

在战斗根上保留一个逻辑身体受击目标，多个身体 Collider 归属同一个 BrushCombatTarget，使现有一闪与墨爆的 HashSet 去重生效。

- 一闪沿真实笔迹检测最近实体表面，命中开放目标时扣血。
- 墨爆在实际落点播放即时效果并结算范围伤害。
- 复笔使用单独的缺口目标，仅接受 Repair，通过成功回调使墨魇破防。
- 身体目标接受 Slash 与 Bomb，vulnerable 由战斗阶段控制。
- 受击成功后进入 HitRecoil，破防时接 WeakPoint，裂隙变亮。
- 俯冲前摇允许受击打断。俯冲生效期间可按配置保留动作，结束后进入恢复。
- 致死受击优先进入胜利，停止攻击、弹体与危险区域。胜利状态拦截后续遗留伤害回调。

攻击窗口应以标准化动画时间校准，避免瞬间切换状态后继续保留旧攻击范围。现有动作资源尚未接成正式战斗伤害链。

反击点位应让弱点进入一闪当前 15 米和墨爆当前 30 米的有效检测距离，并在第一、第三人称中均可看见。位移路径与前摇应为玩家留出接近和瞄准空间。

## 6. 按住 C 时固定 MoYan

沿用当前按住 C 绘制、松开 C 结算的输入方式。冻结范围覆盖根位置、骨骼、路径、攻击倒计时、弹体、危险区域、粒子与玩家受击无敌期。

1. BrushGameManager 进入画境时复用 GameFlowManager.PauseGame(Brush)。
2. 新增 AI、路径与伤害窗口使用缩放时间，暂停期间不推进。Animator 使用 Normal，粒子与战斗 Tween 使用缩放时间。
3. 保留受击 Collider、当前弱点状态和射线可见性，固定本次笔迹对应的目标窗口。
4. 世界固定后才完成 Snapshot 相机截图。画境说明和笔迹 UI 使用非缩放时间更新。
5. 松开 C 时复用 FinishDrawMode 的同步恢复与技能结算调用栈，一次手势只结算一次，下一帧 AI 再继续。
6. 菜单或其他系统锁定 Draw 时取消笔画，只释放 Brush 自身的暂停与控制来源。死亡和退出同样进行配对清理。

验收时记录进入前与按住 2 秒后的根 Transform、选定骨骼矩阵、Animator normalizedTime、弹体位置及攻击剩余时间，要求一致，同时鼠标可继续绘制。此项目前未进行正式 BOSS 实战验证。

## 7. 攻击、动作与特效

以下为首版建议数值，待接入后调平衡。

| 攻击 | 前摇与动作 | 伤害判定 | 特效与恢复 |
| --- | --- | --- | --- |
| 墨弹 | Idle 转头蓄墨，约 0.8 秒 | 朝玩家当时位置发射单枚墨弹，命中销毁 | 嘴边聚墨、细墨尾与落点墨花，约 1 秒恢复 |
| 俯冲 | DiveWindup，约 1.1 秒地面方向预告 | DiveStrike 沿锁定方向冲刺，活动窗口约 0.55 秒 | 身旁墨带加粗，冲过后墨痕淡出，约 1.6 秒反击窗口 |
| 墨池 | 第二阶段 CoilingSwim，约 1 秒落点预告 | 玩家旧位置生成约 1.8 米半径墨池，持续约 3 秒 | 先浅圈后深墨，生效前闪动提示 |
| 裂隙暴露 | 第二阶段攻击后进入 WeakPoint | 约 3 秒复笔窗口 | 金色端点与黑墨形成对比，成功后播放失衡反馈 |

第二阶段墨弹可改为有间隔的三连发，保留明确逃离方向。首版同时保留一个主要主动攻击窗口，墨池作为持续地面威胁。

身体已有胶囊体用于空间和笔业射线。主动伤害通过单独范围或扫掠查询结算，按攻击实例记录已命中的玩家，避免多段身体重复扣血。

BombAction 当前不做墙壁遮挡结算。正式战斗接入时补上落点到目标的遮挡检查，并处理目标自身碰撞体，避免场景墙体造成隔墙爆破。

MoYanCombatEffects.PlayCue(int) 的槽位需要核对后以具名配置绑定。墨水特效应始终让出玩家轮廓、弱点与危险区域提示。

## 8. 玩家血量与受击

建议最大生命值 100。墨弹伤害 15，俯冲 25，墨池每 1 秒最多 10。受击无敌期暂定 1 秒，按世界时间推进，画境暂停时一起暂停。所有数值放在 Inspector 配置。

PlayerHealth 统一拦截无敌期与死亡后的伤害。攻击实例去重与玩家无敌期同时生效，避免一次俯冲连续触发多个碰撞体伤害。

受击反馈采用短暂暗红屏幕边缘、衣服亮度变化与轻微 CameraShake。专用玩家受击和倒地动作属于待补资源，需要播放预览后接入。

玩家生命值归零后关闭伤害源，取消画境，显示重试和返回按钮。重试恢复双方生命值、攻击状态与弹体，回到战前安全位置。存档保存战前检查点和最终胜利结果，战斗中途按检查点重开。

## 9. C 画境的三行技能说明

在当前画境 Canvas 的纸面外侧增加三行说明，避开绘制区、快照和笔迹。进入画境后显示，退出或取消时隐藏。键位提示读取当前绑定。

1. **一闪**　在目标上划一道线，斩击命中的弱点。
2. **墨爆**　在目标附近画圈，释放范围墨爆。
3. **复笔**　沿金色缺口连接两端，补全纹样并使墨魇失衡。

三行分别对应 SlashAction、BombAction、RepairAction。墨爆画法需要按 Resources/GestureSet/brush 的实际模板核对并制作示意图，说明与识别模板一起验收。

建议 BOSS 最大生命值 300。一闪伤害 15，墨爆伤害 25，复笔成功伤害 35，并使其失衡约 3 秒。指定战场修复锚点的复笔成功可恢复玩家 15 HP，使用次数和间隔由关卡配置。上述均为待验证初值。

## 10. 通关动画与结果 UI

建议通关镜头约 8～12 秒。墨魇先从受击姿态舒展，墨壳剥落，裂隙金光展开。盘旋墨带逐渐变细，飞墨化为细雨。镜头拉向当前 MainScene 越王楼与广场，用“记住苦难并继续生活”的短句收束主线。

通关 UI 提供“继续游览”和“返回主菜单”按钮，绑定现有游戏流程与菜单入口。墨魇消散、玩家倒地和专用通关片段仍需制作与预览。

拟新增 StoryFlagKeys.MOYAN_DEFEATED，在 StoryConstants.cs 统一声明。胜利成立时记录一次，跳过与自然结束调用同一完成入口。任务配置增加最终目标，剧情纪念道具通过行囊发放标记进入本轮获得弹窗。继续已通关存档时恢复结果。

战斗纪念道具在胜利且伤害源清空后展示，避免获得弹窗占用玩家操作时仍受到攻击。战斗中的其他任务奖励延后到安全状态展示，接入时扩展现有弹窗可显示条件。

## 11. 后续实施与验收

| 阶段 | 交付 | 验收 |
| --- | --- | --- |
| 战斗骨架 | 战斗根、双方血量、进入与重试 | 从正常剧情入口开始战斗 |
| 命中闭环 | 三种笔业驱动实际受击 | 弱点开关、多 Collider 去重、HP 与反馈一致 |
| 冻结与说明 | C 画境冻结、三行说明 | 位置、骨骼、弹体和计时固定，鼠标正常绘制 |
| 攻击演出 | 墨弹、俯冲、墨池及预警 | 动作、窗口、特效与玩家扣血一致 |
| 出场与通关 | 新镜头、跳过、结局按钮 | 自然结束与跳过结果一致，伤害源清空 |
| 实机回归 | 完整录像与读档继续 | 从剧情入口到通关无需测试脚本或直接设置 Flag |

每个新增动作或镜头阶段提供实际播放预览。最终验证覆盖第一、第三人称、多个暂停来源、连续受击、失败重试、胜利残留弹体和通关存档。

## 12. 本轮实际接入记录

### 已落地的对象与资源

| 类型 | 准确位置或名称 | 实际行为 |
| --- | --- | --- |
| Hierarchy | MainScene / MoYanEncounter | 挂载 MoYanBossController、MoYanBossHUD；引用 ArenaCenter、PlayerSpawn、ExitPoint、BossAnchor、GoldenRepairGap |
| BOSS 实例 | MoYanEncounter / BossAnchor / MoYanCombat | 复用原有六段动作、35 个身体碰撞体与盘旋墨水特效，合并为一个逻辑身体受击目标 |
| 玩家组件 | MainScene 的 Player / PlayerHealth | 气血 100、世界时间 1 秒无敌期、受击与死亡事件；非战斗期间不接受战斗伤害 |
| 战斗控制代码 | Assets/Scripts/MainScene/Combat/MoYanBossController.cs | 自动剧情入口、300 HP、两阶段攻击、反击与复笔窗口、失败重试、结束与存档 |
| 攻击代码 | Assets/Scripts/MainScene/Combat/MoYanAttack.cs | 墨弹扫掠检测；墨池平面范围与每秒伤害；统一使用缩放时间 |
| 战斗 UI 代码 | Assets/Scripts/MainScene/Combat/MoYanBossHUD.cs | 双方血条、窗口提示、受击红闪、跳过、重新挑战、返回广场、继续游览、返回主菜单 |
| 玩家动作资源 | Assets/Prefabs/Player/Player_CombatHit.anim、Player_CombatDeath.anim | 0.5 秒受击、1.4 秒倒地；在原 PlayerScholar.controller 增加 CombatHit、CombatDeath 状态，保留原站立、走跑资源 |
| 结束材质 | Assets/Art/Shaders/MoYanDissolve.shader | 从实际 GLTF 材质读取 baseColorTexture / baseColorFactor，播放金边溶解；重试时恢复原材质 |
| 墨材质 | Assets/Art/Models/Characters/MoYan/MoYanBattleInk.mat | 深墨色实体墨弹与墨池；墨尾继续复用原有墨带材质 |
| 道具定义 | Assets/Art/Data/Inventory/ItemDefinitions/Item_2002_清雨墨痕.asset | 通关纪念物，复用已有墨痕图标，由 moyan_defeated Flag 发放 |
| 目标配置 | Assets/Settings/StoryProgression.asset / defeat_moyan | 祈雨完成后跟踪“驱散墨魇”；小地图绑定广场中心 |

正式入口：YueWangTowerInteraction 原有祈雨流程结束后写入 TOWER_STORY_COMPLETED；玩家处于主场景塔外并进入楼前广场范围时自动开始。未把测试用 Flag 设置、Editor 菜单或预览脚本作为玩家入口。

### 实际流程和约束

- 出场与通关使用当前 MainScene 实时镜头，分别为 7 秒和 9 秒，复用 PlayerCameraController.UseDialogueView / RestoreGameplayView；跳过与自然结束进入同一后续方法，不使用旧地图视频替代新场景。
- 战斗期间只锁定 NPC 交互与塔层传送，保留移动、视角、笔业与暂停；任务大面板、书本入口及背包不干扰战斗。演出和结果锁定游戏操作，保留 UI 输入，使鼠标按钮可点。
- PlayerControlChannel.Gameplay 表示全部游戏操作通道，不含 UI。背包和获得物品弹窗也使用该掩码；显式 UI 锁仍由原 BehaviourGate 处理。
- 墨弹 / 俯冲 / 墨池分别采用 15 / 25 / 10 伤害；一闪 / 墨爆 / 复笔分别造成 15 / 25 / 35 伤害。复笔恢复玩家 15 HP、失衡 3 秒，同一次攻击只提供一次复笔窗口。
- C 继续按住进入、松开结算。三行说明位于纸面外侧；世界、骨骼、动画、粒子、攻击计时与弹体均使用原统一暂停。既有墨爆模板含引线，实测纯圆仍可识别，因此保留现有模板，没有叠加重复模板。
- 修复缺口放在玩家与墨魇之间，避开身体碰撞体遮挡。墨爆增加落点到目标的实体遮挡检查。
- 战斗中不覆盖战前安全检查点。胜利立即清除所有伤害源、记录 MOYAN_DEFEATED、保存，并延后纪念物弹窗至安全状态。重试与继续中途存档均重新初始化战斗；通关存档不再生成墨魇。

### 验证与限制

Unity 6000.3.17f1 已完成 20 项 PlayMode 主回归、4 项 UI 复验、3 项补验与 2 项动作时序复验，各组全部通过，组间有重叠。覆盖三种真实纸面笔迹的识别与伤害、两种视角、墨弹 / 俯冲 / 墨池实际扣血、复笔治疗、离开危险区、2 秒画境冻结、失败重试、通关奖励与读档，以及既有笔业、任务弹窗和存档回归。补验还确认战斗中保存不会覆盖战前安全检查点、主菜单继续和新游戏重置正常、墨爆不能隔墙命中、UI 输入模块不会被弹窗自身禁用。

动作时序按实际片长校准：DiveWindup 为 1.2 秒、DiveStrike 为 1 秒，控制器按前摇与冲刺的配置时长调整 Animator 播放速度，使动作完整播放；长破防在受击后接 WeakPoint，通关在受击后接盘旋游动与金色细雨。临时场景制作、预览脚本及各自 .meta 共 4 文件已逐项备份校验后清理；清理后 Unity 批处理编译退出码为 0，记录为 C:/Users/20586/.codex/cleanup-audit/moyan-brush-tower-clean-compile.log。

冻结测试先覆盖正式 EnterDrawMode / ExitDrawModeAndRecognize 入口，后续又通过虚拟键盘事件驱动实际 C 键 Update 路径并验证通过；不是人工键盘实操录像。实际图形播放预览已从 MainScene 捕获，包括出场、攻击、受击、倒地、通关、三行说明、8 像素笔迹与奖励界面。未验证：从新游戏开始完成御马、制陶、越王剧情直至 BOSS 的完整人工通玩，以及多种硬件上的帧率与数值难度平衡。

