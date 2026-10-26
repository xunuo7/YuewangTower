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

## 为何暂时使用 Both

`ProjectSettings/ProjectSettings.asset` 的 `activeInputHandler: 2` 表示 Both。业务脚本的直接按键读取已经使用新版 Actions，但 `NPCInteraction` 和 `ExhibitData` 仍有原有 `OnMouseDown` 回调。迁移这些三维对象点击之前保留 Both，避免破坏现有点击交互。旧 TMP 示例和保留插件也仍有旧输入调用。

这次是桌面键鼠输入迁移；Quest 3 控制器、OpenXR、XR 射线交互与真机运行未验证，不能以此记录认定已支持 Quest 3 操作。

## 编辑器启动时的句柄错误

截图发生在默认 `Editor.log` 改名为 `Editor-prev.log` 的文件操作。安装输入后切换后端会触发编辑器重启，不能据此认定 Input Actions 或输入包损坏。共享 UPM 缓存日志还记录了多个包的 `EBADF` 改名失败；两者的共同系统根因未验证。

`Tools/OpenUnity6.ps1` 为每次启动指定独立日志，同时仅为该编辑器进程使用项目 `.utmp/unity6-upm-cache`。不搬移或删除全局日志、缓存，也不修改全局环境配置。当前项目已打开时先正常关闭编辑器，再从项目目录执行：

```powershell
.\Tools\OpenUnity6.ps1
```

日志生成于已忽略的 `Logs/Unity6Migration/`。这种启动方式已用于本次 UI 迁移检查并正常退出；通过 Hub 默认启动是否仍复现原报错未验证。

## 验证

- 四场景 UI 迁移执行成功，Unity 退出码 0。
- 针对性测试 5/5 通过，Unity 退出码 0：键盘按下/按住/松开、鼠标位置与增量、方向键隔离、画笔 Inspector 自定义键、四场景 UI 资源绑定。结果为 `Logs/Unity6Migration/Input-EditMode-3.xml`。输入测试进入 Play Mode 后使用模拟设备，并仅在测试中临时忽略窗口焦点；测试后恢复原设置，没有修改项目的焦点配置。
- 未执行远程 CI/CD、部署或 Quest 3 真机测试。
