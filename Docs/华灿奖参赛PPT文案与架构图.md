# 《越王楼》华灿奖参赛 PPT 文案与架构图

**建议报名方向**　2026 新锐设计竞赛·华灿奖 · 创意赛道 · 数字媒体设计  
**当前游戏标题**　越王楼：盛世重光  
**作品形态**　基于 Unity 的叙事探索与交互游戏  
**内容核对日期**　2026 年 11 月 21 日

以实际报名表填写作品全称、作者、团队分工、学校与指导教师。赛事名称和赛道依据 2026 年通知，PPT 页数和时长为本稿编排建议。 [中国高等教育学会赛事通知](https://art.hsu.edu.cn/_upload/article/files/aa/e0/2031e11044b4b40bb4299f43bf76/796ae0d6-2d34-48ed-84b0-fa546cac6621.pdf)

## 逐页文案

### 01　封面｜《越王楼：盛世重光》

**上屏文案**　从一座楼出发，在御马、制陶与执笔修补中找回被遗忘的故事。

封面用越王楼正面实景和青绿远山。标题可以落在天空留白处，页脚填写比赛及团队信息。「盛世有缺」为游戏的第一章。 [Unity 项目名称](../ProjectSettings/ProjectSettings.asset) · [剧情章节配置](../Assets/Settings/StoryProgression.asset)

### 02　创作立意｜一座楼如何成为可探索的故事

- **空间起点**　以越王楼为视觉锚点，把御马院、制陶坊、楼前广场和临水区域串成一段可步行、可停留的游历路线。
- **故事冲突**　架空剧情中，越王想让百姓免于苦难，却在祈丰文中写下「往事皆忘」。被抹去的记忆凝为墨魇。
- **互动表达**　玩家通过训练、烧制陶盏和执笔修补接触人物的经历。选择保留旧盏裂纹，使「保存记忆」成为一次具体选择。

**讲述提示**　从陶盏的裂纹讲起，解释传统器物、青绿山水和现代游戏交互如何共同承载这段故事。 [剧情设计](剧情扩写-盛世有缺.md) · [赛事通知](https://art.hsu.edu.cn/_upload/article/files/aa/e0/2031e11044b4b40bb4299f43bf76/796ae0d6-2d34-48ed-84b0-fa546cac6621.pdf)

### 03　空间与视觉｜从楼前游历到江山远景

- 越王楼、广场和水岸提供方向参照，小地图和目标提示帮助玩家抵达御马院、制陶坊与登楼入口。
- 青绿山水天空盒以石青、石绿和山脚薄雾呼应《千里江山图》的设色。六个方向分段细化山形、岩层和皴纹，拼成 8192 × 4096 的环景并用于主场景。
- 游戏里的越王楼用于过场取景。实景截图与楼檐处的墨魇镜头可以并排，展示统一的空间和建筑辨识度。

**配图**　1080p 运行截图做主图，远山新旧细节对比做小图，备注图像生成辅助与后续对齐拼接。 [8K 全景资源](../Assets/Art/Textures/Skybox/QianliJiangshan_Panorama_8K.jpg) · [故宫博物院《千里江山图》藏品页](https://www.dpm.org.cn/collection/paint/228354.html)

### 04　玩家流程｜从御马、制陶到祈丰

```mermaid
flowchart LR
    Start["开始或继续"] --> Explore["主场景探索"]
    Explore --> Horse["马场主人<br/>完成御马训练"]
    Horse --> Potter["制陶师<br/>选择陶盏样式并完成制陶"]
    Potter --> Tower["登楼拜访越王<br/>交付奉越王书"]
    Tower --> Rain["离楼触发祈丰<br/>墨魇现身与楼外雨效"]
    Explore -. 可选 .-> Side["修复褪字石牌或祈雨纹样"]
    Horse -. 可选 .-> Letter["旧信与姓名线索"]
    Potter -. 可选 .-> Lamp["旧盏往事与陶灯"]
```

**上屏文案**　马场主人提出委托，制陶师把旧事交给陶盏，越王揭开错愿的来历。可选探索补足人物的记忆。

**讲述提示**　主线箭头表示已配置的剧情路径，本轮整理未重新运行从新档开始的完整流程。 [剧情状态配置](../Assets/Settings/StoryProgression.asset) · [越王楼离楼与祈雨逻辑](../Assets/Scripts/MainScene/YueWangTower/YueWangTowerInteraction.cs)

### 05　核心交互｜御马、制陶与行囊

| 体验 | 玩家实际操作 | 回到主线后的反馈 |
| --- | --- | --- |
| 御马训练 | 控制行进路线，完成训练 | 成功面板触发完成事件，推进制陶目标 |
| 陶盏制作 | 在对话中选择保留裂纹或制作新盏，体验塑形、印花与烧制 | 制陶完成写入剧情进度，返回后衔接陶窑过场及登楼目标 |
| 行囊 | 按 B 查看物品分类与故事信物 | 生花妙笔、通关文牒和奉越王书等物品随剧情状态显示，供玩家回看 |

**配图**　御马成功、陶坯塑形和行囊界面选两到三张实机图。陶盏两种选择可展示对白与记录，祈雨镜头共用陶盏模型。 [御马完成监听](../Assets/Scripts/YuScene/BasicYuLogic/SuccessJudge/YuSceneCompletionListener.cs) · [制陶完成入口](../Assets/Scripts/ChinaScene/Compelete_End.cs) · [行囊](../Assets/Scripts/MainScene/Inventory/InventoryMenu.cs)

### 06　技术亮点｜鼠标笔迹触发游戏效果

```mermaid
flowchart LR
    Draw["进入笔业并绘制"] --> Sample["采集笔迹与当前视角"]
    Sample --> Release["结束绘制并匹配点云模板"]
    Release --> Repair{"命中且满足纹样修复条件"}
    Repair -->|是| Fix["补全缺口<br/>记录修复状态"]
    Repair -->|否| Match["按笔迹分类派发"]
    Match --> Slash["一闪<br/>沿笔迹方向判定接触"]
    Match --> Bomb["墨爆<br/>在确定位置触发范围效果"]
```

**上屏文案**　同一套绘制入口把笔迹转成世界中的动作。绘制结束后，玩家从修复结果、斩击或爆破获得即时反馈。

**讲述提示**　重点演示一次纹样修复和一次一闪或墨爆。绘制结束后，系统用笔迹采样点匹配点云模板。派发时优先尝试修复，其余动作采用识别结果。褪字石牌可通过一闪命中恢复碑文。 [点云识别入口](../Assets/Scripts/BrushSystem/BrushGestureHandler.cs) · [笔迹派发](../Assets/Scripts/BrushSystem/BrushGestureDispatch.cs) · [复笔修复](复笔修复笔业.md)

### 07　系统架构｜常驻主场景与统一剧情状态

```mermaid
flowchart TB
    Player["玩家操作"] --> Input["Unity Input System / GameInput"]
    Input --> Hub["MainScene<br/>探索、NPC、笔业与目标入口"]
    Hub --> Scenes["OptimizedSceneManager<br/>异步加载与卸载子场景"]
    Scenes --> Horse["YuScene<br/>御马"]
    Scenes --> Potter["ChinaScene<br/>制陶"]
    Scenes --> Chat["ChatScene<br/>书本问答"]
    Hub --> Story["StoryProgressionManager<br/>章节、标记与事件"]
    Horse --> Story
    Potter --> Story
    Config["StoryConfig<br/>章节与目标条件"] --> Story
    Story --> Views["任务目标、行囊与世界状态"]
    Story --> Save["GameStateManager<br/>剧情快照与检查点"]
    Save -->|继续游戏| Story
    Save -->|恢复主场景检查点| Hub
    Hub --> Film["CutsceneService<br/>过场播放与返回流程"]
    Film -->|流程回调| Hub
```

**上屏文案**　主场景常驻，御马、制陶和书本问答按需加载。训练结果进入统一剧情状态，任务提示、行囊和存档读取同一组进度。

**讲述提示**　用「制陶完成 → 记录进度 → 回主场景 → 陶窑过场与下一目标」讲清系统协作。切场、过场和交互期间由控制门统一管理相应操作权限。 [场景管理](../Assets/Scripts/MainScene/Scene/OptimizedSceneManager.cs) · [剧情管理](../Assets/Scripts/MainScene/Core/Story/StoryProgressionManager.cs) · [存档管理](../Assets/Scripts/MainScene/State/GameStateManager.cs) · [操作权限](../Assets/Scripts/Gameplay/PlayerControlGate.cs)

### 08　书本入口｜用项目自己的键位回答问题

- 游戏开场菜单和训练子场景隐藏书本入口，进入主场景游玩后可打开问答。
- 「怎么切换视角」「怎么打开行囊」等问题优先命中本地操作条目，答案读取当前输入绑定。例如切换视角按 V，打开行囊按 B。
- 游戏背景问答接有 DeepSeek 请求逻辑，资料可按剧情条件开放。当前世界观、人物关系、地点与器物仍使用占位条目。

**演示问题**　「怎么打开行囊？」用本地回答演示项目如何把操作说明与游戏输入配置保持一致。 [问答知识条目](../Assets/Resources/GameGuideKnowledge.json) · [知识解析](../Assets/Scripts/ChatScene/AI/GameGuideKnowledge.cs) · [书本入口](../Assets/Scripts/ChatScene/Core/ChatSceneVisibilityManager.cs)

### 09　制作流程｜从空间和资产到过场回接

| 制作环节 | 可展示的项目成果 |
| --- | --- |
| 空间与路径 | 在主场景组织越王楼、广场、御马院、制陶坊与水岸，利用建筑、小地图和目标提示引导游历 |
| 资产与动画 | 墨魇预制体保留待机、盘旋游动等动画资源。祈雨陶盏、行囊道具图标和环景共同服务剧情 |
| 镜头与特效 | 现场景取景生成马场墨雾、陶窑和祈雨三段片段。祈雨镜头从墨魇待机过渡到盘旋，墨带和飞墨随动作出现 |
| 应用与验收 | Unity 6.3、URP 和 C# 组织运行。主场景绑定过场素材，通过 Play Mode 检查画面与触发回接 |

**配图**　选用「主场景镜头 → 墨魇动画和飞墨 → 祈雨成片」三格。祈雨片段约 10 秒，适合在本页播放。 [墨魇预制体](../Assets/Art/Models/Characters/MoYan/MoYanCombat.prefab) · [祈雨成片](../Assets/Art/Videos/Story/RitualRain.mp4) · [过场播放服务](../Assets/Scripts/MainScene/Cinematics/CutsceneService.cs)

### 10　实现与验证｜用游戏画面证明成果

| 内容 | 当前可核查的证据 |
| --- | --- |
| 新版天空盒 | 既有 Play Mode 记录确认主相机使用 8192 × 4096 的全景。相同机位留有 1080p 前后对比，曾检查多个朝向 |
| 祈雨过场 | 既有 Play Mode 记录验证新版 240 帧视频在剧情播放器中播放，结束后接续雨效并恢复玩家操作 |
| 剧情与加载 | 当前楼层落点、楼梯触发和主线条件可在场景和配置中核查。仓库有登楼、对话选择、问答入口与存档复用等测试用例 |
| 笔业 | 仓库有一闪、墨爆、修复目标等逻辑与测试用例，可作为玩法和实现的对应证据 |

本轮复用既有运行结果。当前工作区的从新档开始完整通关、独立包运行、DeepSeek 联网端到端以及 Quest 真机效果均为**未验证**。墨魇的正式 Boss 战接入待完成，参赛展示以祈雨出场、动画、墨效和已实现的笔业交互为准。 [剧情 Play Mode 用例](../Assets/Tests/PlayMode/StoryExpansionTests.cs) · [笔业 Play Mode 用例](../Assets/Tests/PlayMode/BrushCombatTests.cs) · [存档 Play Mode 用例](../Assets/Tests/PlayMode/UnifiedProgressTests.cs)

### 11　文化表达与后续应用｜让记忆成为玩家的选择

**上屏文案**　越王楼给玩家一条游历路线，陶盏与文字让玩家有机会亲手留下一段记忆。

- 展陈方向可将楼前游览、制陶塑形和纹样修复用于短时体验。
- 后续可补充经核对的楼阁、器物和工艺资料，再接入书本问答，形成更完整的导览内容。
- 本页用越王楼远景或陶盏特写收尾，保留画面留白，让建筑或器物成为结尾的视觉焦点。

## 路演编排与配图

按约 4 分 45 秒组织。开场与立意约 40 秒，空间与流程约 65 秒，核心交互和架构约 70 秒，问答、制作与运行片段约 75 秒，成果与收尾约 35 秒。现场时长以实际赛区通知为准。

游戏类送审材料需准备游戏包、操作说明和实机演示 MP4，并标明适配设备。本稿的 4 分 45 秒为路演编排。提交的演示视频具体规格和匿名要求以所在赛区的当届通知为准。 [数字媒体设计提交要求](https://www.cxcy.ecnu.edu.cn/fc/a0/c18354a785568/page.htm) · [Windows 演示操作说明](越王楼-Windows演示操作说明.md)

| 放置位置 | 已有素材 |
| --- | --- |
| 封面或第 03 页 | 主场景实景截图 [越王楼 1080p](C:/Users/20586/.codex/previews/yuewang-skybox-8k/MainScene_8K_1080p.jpg) |
| 第 03 页细节图 | [同机位远山新旧对比](C:/Users/20586/.codex/previews/yuewang-skybox-8k/QianliJiangshan_DetailComparison.jpg) |
| 第 09 页短片 | [马场墨雾](../Assets/Art/Videos/Story/HorseYardInk.mp4) · [陶窑](../Assets/Art/Videos/Story/PotteryKiln.mp4) · [祈雨](../Assets/Art/Videos/Story/RitualRain.mp4) |
| 第 10 页运行记录 | [天空盒 Play Mode](C:/Users/20586/.codex/cleanup-audit/qinglv-8k-playmode.xml) · [祈雨 Play Mode](C:/Users/20586/.codex/cleanup-audit/moyan-ritual-playback.xml) |

第 04、06、07 页的 Mermaid 代码可渲染为流程图。放入 16:9 PPT 时，优先导出矢量图。第 07 页可以保留「玩家 → 场景 → 剧情与存档」三层，将脚本类名排成小号图注。源文件链接用于制作和核对，参赛页面可用实际素材替换表中的链接。

## Windows 实机验收与录制顺序

以实际项目标题《越王楼：盛世重光》开场。完整主线演示以祈丰结束后恢复玩家操作为终点。每个镜头从正常玩家入口进入，相邻片段保留任务变化或场景返回，方便剪接时交代进度。

| 顺序 | 演示动作 | 需要保留在画面里的反馈 |
| --- | --- | --- |
| 1. 开场与探索 | 从新档开始，走到楼前，展示青绿远山、小地图和当前目标 | 开场结束后可以移动，书本入口在主场景出现 |
| 2. 笔业与行囊 | 在可修复目标旁按住 C，左键绘制，松开 C 提交。按 B 查看行囊 | 修复前后变化、任务状态或信物 |
| 3. 御马 | 靠近马场主人按 F，按 Enter 推进对白，训练提示出现后按 E，完成御马再返回 | 墨雾过场、御马成功面板、回主场景后的新目标 |
| 4. 制陶 | 与制陶师交谈并选择陶盏，操作陶坯塑形、选饰和烧制 | 陶盏选项、完工、陶窑过场及登楼目标 |
| 5. 登楼与祈丰 | 从楼门进入，经楼梯上三层与越王交谈，从三层出口离开 | 越王对白、墨魇与墨带、楼外雨效、祈丰完成与恢复操作 |
| 6. 书本问答 | 在主场景打开书本，输入「怎么打开行囊？」 | 本地键位回答，并回到主场景 |

主线、新档录制和独立包各自需要验收。片段级测试可以证明对应功能，整段视频仍需从独立包实际操作录制并回看音画。正式墨魇战斗和完整背景问答属于后续展示内容。 [键位配置](../Assets/Resources/GameControls.inputactions) · [任务配置](../Assets/Settings/StoryProgression.asset)
