# Input System 按键迁移

项目版本：Unity `6000.3.17f1`，Input System `1.19.0`。

## 现有对象与资源

- 复用原有 `PlayerControl`、`PlayerCameraController`、画笔系统、驭马和陶艺脚本。没有新增玩家对象、相机或 `PlayerInput` 组件。
- 业务按键统一配置在项目资源 `Assets/Resources/GameControls.inputactions` 的 `Desktop` Action Map。运行时 `YuewangTower.Input.GameInput` 克隆该资源并管理其启停，跨场景共享；进入下一次运行时清理旧实例。
- 四个构建场景 `MainScene`、`YuScene`、`ChatScene`、`ChinaScene` 复用原来的 `EventSystem` 对象，将 `StandaloneInputModule` 换为 `InputSystemUIInputModule`。UI 使用 Input System 包内默认 UI Actions 的持久资源引用，保留按钮及面板事件绑定。

## 按键与动作

| 现有操作 | 按键 | Desktop Action |
| --- | --- | --- |
| 主场景移动 | WASD | Move |
| 跳跃 / 驭马暂停 | 空格 | Jump / Pause |
| 加速 | 左 Shift | Sprint |
| 范围交互 | E | Interact |
| NPC 靠近交互 | F | NpcInteract |
| 对话补全文字／继续 | Enter | DialogueAdvance |
| 结束／提前离开 NPC 对话 | Esc | DialogueCancel |
| 对话末尾进入可用训练 | E | Interact |
| 按住进入画笔，松开识别 | C | DrawMode |
| 左键操作 / 右键操作 | 鼠标左右键 | Primary / Secondary |
| 光标位置 / 鼠标移动 | 鼠标 | Pointer / Look |
| 展品、学习相机缩放 | 滚轮 | Scroll |
| 主视角缩放 | Z / X | ZoomIn / ZoomOut |
| 光标锁定切换 | 左 Alt | ToggleCursor |
| 关闭展品 | Enter | CloseExhibit |
| 展品旋转、驭马横移 | WASD、方向键 | InspectMove |
| 学习相机左键环绕修饰键 | 左右 Ctrl | OrbitModifier |

`Look` 使用 `ScaleVector2(x=0.1,y=0.1)`，与原 InputManager 的 Mouse X/Y sensitivity 一致。`Scroll` 使用 `Scale(factor=0.1)`，配合 Input System 1.19 默认的统一滚轮刻度。驭马横移保留旧 Horizontal 的 3 单位/秒渐变和反向归零。实际设备上的手感仍需人工体验确认。

画笔脚本保留现有序列化字段 `BrushGameManager.toggleKey`，现有主场景为 C。默认绑定可在 Actions 资源修改；非默认 Inspector 字母键配置会应用运行时覆盖。

## Input System 独享

`ProjectSettings/ProjectSettings.asset` 的 `activeInputHandler: 1` 表示仅启用新 Input System，Unity 6 的 Input Manager 弃用警告随之消失。

- `ExhibitData` 使用 `GameInput.Primary.WasPressedThisFrame()` + `Pointer` 屏幕坐标射线检测，按碰撞体归属判断点击对象。
- 2026-11-14：NPC 改用独立的 `GameInput.NpcInteract`（F），由 `PlayerControl` 统一发起，选择 `NPCInteraction.interactionDistance` 内最近的 NPC，当前主场景统一为 3 个 Unity 单位。距离按现有碰撞体边界计算，鼠标点击不再启动 NPC 对话；通用 `Interact` 的 E 绑定保持不变。
- NPC 目标提示与训练入口提示共用现有 Canvas 下的 `NpcInteractionHint`，显示实际输入绑定。F 只开启交谈；Enter 补全当前句或继续，最后一句读完后保持对话，Esc 结束并恢复控制。提前离开不计为完整读完；E 复用可用的小游戏按钮。UI 不提示 Enter、Esc，绑定仍统一配置在 Input Actions 资源，供后续设置界面使用。
- 提示复用现有新魏 SDF 字体并补齐所需字形；对应源 `.TTF` 已从 Git LFS 恢复，根 `.gitattributes` 增加大写 `.TTF` 匹配，避免源字体仍为占位文本而无法生成新字形。
- `Assets/Plugins/_Reserved/Book-Page Curl Pro` 仍有旧 `Input.mousePosition`，但该插件未被任何场景或预制体引用，不影响运行。
- 2026-11-04 验证：EditMode 12/12、PlayMode 4/4 通过。

这次是桌面键鼠输入迁移；Quest 3 控制器、OpenXR、XR 射线交互与真机运行未验证，不能以此记录认定已支持 Quest 3 操作。

## 编辑器启动时的句柄错误

截图发生在默认 `Editor.log` 改名为 `Editor-prev.log` 的文件操作。安装输入后切换后端会触发编辑器重启，不能据此认定 Input Actions 或输入包损坏。共享 UPM 缓存日志还记录了多个包的 `EBADF` 改名失败；两者的共同系统根因未验证。

排查期间曾使用临时启动脚本，为每次启动指定独立日志，并仅对该编辑器进程设置项目 `.utmp/unity6-upm-cache`。该方式已用于 UI 迁移检查；没有更改全局环境配置。用户后续反馈正常打开项目已不再出现日志报错。

2026-10-26 按用户要求移除了临时启动脚本和迁移菜单脚本。历史日志仍位于已忽略的 `Logs/Unity6Migration/`；保留现有包缓存，正常使用 Unity Hub 打开项目。

## 验证

- 四场景 UI 迁移执行成功，Unity 退出码 0。
- 针对性测试 5/5 通过，Unity 退出码 0：键盘按下/按住/松开、鼠标位置与增量、方向键隔离、画笔 Inspector 自定义键、四场景 UI 资源绑定。结果为 `Logs/Unity6Migration/Input-EditMode-3.xml`。输入测试进入 Play Mode 后使用模拟设备，并仅在测试中临时忽略窗口焦点；测试后恢复原设置，没有修改项目的焦点配置。
- 未执行远程 CI/CD、部署或 Quest 3 真机测试。
