# UI 纸墨风格改版与资源来源

2026-11-22。针对此前生成界面重复使用墨绿大矩形、金线、等距卡片和大号书法标题的问题，改为纸面、宋体、少量朱色及真实水墨笔触。没有使用图像生成模型制作本轮界面素材。

## 核对与保留

已核对 InventoryMenu、StoryObjectivePanel、MoYanBossHUD、BrushGameManager、DialoguesModern 的新增选项，以及 ChinaScene 中现有 Canvas、工序按钮、选釉按钮、结算按钮和绑定。沿用既有输入、控制锁、任务、背包和存档逻辑，继续使用 B 开行囊、C 进入笔业。原主菜单、主对话立绘和用户原有 UI 美术保留。

## 实际采用的网上资源

| 资源 | 作者及原始地址 | 许可 | 项目内位置 |
| --- | --- | --- | --- |
| Paper-Textures (seamless)，其中 Papier7.png | Leschge；https://opengameart.org/content/paper-textures-seamless | CC0 1.0；源页面直接标明 CC0 | Assets/Art/Sprites/TraditionalUI/Paper.png |
| Source Han Serif SC Regular | Adobe；https://github.com/adobe-fonts/source-han-serif/tree/release/OTF/SimplifiedChinese | SIL Open Font License 1.1 | Assets/Fonts/SourceHanSerif/SourceHanSerifSC-Regular.otf |

纸张使用原始图像，没有修改图像内容。原包只将实际使用的一张纸纹导入项目。来源记录为同目录 LICENSE-CC0.txt；字体完整官方许可证为 Assets/Fonts/SourceHanSerif/LICENSE.txt。

字体下载自官方仓库的 release 分支；原始文件 SHA256 为 `78aa7a328fd974df2d688c8a9fd74a33d8334dfa84ab24d9d11efb2ffc464117`。纸纹原包保存在项目外 `C:/Users/20586/.codex/cleanup-audit/papertextures-source-20261122.zip`，作为来源备份，不参与 Unity 编译与 Git 提交。

同时复用项目已有 `Assets/Art/Sprites/UI/横向水墨笔触.png`。该图片属于原项目资源，本轮不重新声明其外部许可。

## 改版内容

- **制陶**：撤掉横跨屏幕的深色大标题和大卡片。左上为标题小笺，左侧为三道工序，选釉时才出现右侧釉样，底部只保留必要操作和进度。标题、提示及结算文案使用直接的操作语言；三种釉色配小色样。中央留给实际陶盏模型。
- **行囊**：纸页底纹、左侧装订线、透明物件区和右侧物品说明。弱化物件卡片底色，以字色和轻微底纹表现当前类别和选中物品。保留分类、滚动、物件数量、详情与关闭事件。
- **道具提示**：改为“收入行囊”的纸笺，去掉金框和深色内卡。保留叉号、收下和奖励队列。
- **任务导览**：小型行程笺，改用宋体和深墨字。保留完成变色、消散、更新及侧边收起按钮。
- **战斗**：血条改到下方，以水墨笔触承托必要文字。结算采用纸面。进入笔业时隐藏下方血条，给三行技能说明留出空间。
- **对话新增选项与交互提示**：统一字体、选项纸纹和较轻的状态色；保留原立绘、主面板和事件。

## 实现位置

`Assets/Resources/TraditionalUI/Theme.asset` 是共享配置资源，记录纸纹、现有笔触和字体。`GameUITheme` 是该资源的数据类型；既有 `GameplayOverlay.Fill` 增加可选 Sprite 参数供多个模块复用，没有新增 UI 管理器或另一套业务流程。

ChinaScene 继续使用原组件、序列化字段和 Button 事件。清除旧的空 Canvas 后，沿用原操作 Canvas；结算、关闭和返回仍由原组件处理。此前展开保存的多份闲置火焰对象恢复为一份原预制体引用，保留现有位姿及关闭音频的覆盖，不改烧制时长或完成判定，也不删除源预制体。

## 验证

运行检查、截图和临时工具清理完成后在此补充实际结果。界面审美仍需结合用户观感确认，不将功能测试通过描述为审美验收通过。
