# Quest 3 适配方案

日期：2026-11-04  

## 0. 当前进度

已完成：

- `PlayerControlGate` 六通道模型与桌面消费方。
- `IPlayerRig` / `PlayerRigService`。
- `PlayerControl` 实现桌面 Rig 并注册。
- `Game.XR` 程序集与 `XrPlayerRig` 基础适配。
- `OptimizedSceneManager` 的相机、玩家保存/恢复已优先走 `PlayerRigService`。

待完成：

- 当前 `Packages/manifest.json` 实际未包含下列 XR 包，需要先加入并解析：
  - `com.meta.xr.sdk.core`
  - `com.unity.xr.openxr`
  - `com.unity.xr.interaction.toolkit`
  - `com.unity.xr.hands`
  - `com.unity.xr.management`
- 包加入后再补 `Game.XR` 的 XRI/OpenXR 适配器和 `Game.XR.Meta`。
- MainScene 双 Rig 与 XROrigin 场景接线。

目标设备：Meta Quest 3  
引擎：Unity `6000.3.17f1`  
渲染：URP `17.4.0`

## 1. 目标与边界

### 目标

- 在现有 PC 版本基础上支持 Quest 3 运行。
- 复用现有玩法：越王楼、御马、陶艺、聊天、画笔。
- 复用现有 `PlayerControlGate` 控制锁，不另起一套 XR 玩家状态管理。
- 使用 OpenXR + XR Interaction Toolkit 完成手柄、手部、UI、传送交互。

### 非目标

- 不引入 Meta XR Interaction SDK。
- 不使用旧版 `com.unity.xr.oculus` 插件。
- 不重写现有场景内容或复制一套 XR 专用 MainScene。
- 首期不要求手部追踪覆盖全部交互，可先手柄后手部。

## 2. 核心包

| 包 | 版本 | 用途 |
|---|---|---|
| `com.meta.xr.sdk.core` | `207.0.0` | Meta XR Core SDK / Horizon OS SDK，平台能力 |
| `com.unity.xr.openxr` | `1.18.0` | OpenXR 运行时，已启用 Meta XR Feature、Meta Quest Support |
| `com.unity.xr.interaction.toolkit` | `3.4.1` | XR 交互：射线、抓取、传送、UI |
| `com.unity.xr.hands` | `1.9.0` | 手部追踪，已启用 Hand Tracking + Meta Quest Hand Mesh Data |
| `com.unity.xr.management` | `4.7.0` | XR 插件管理，OpenXR Loader |
| `com.unity.inputsystem` | `1.19.0` | XR 输入 |

控制器 Profile：Quest Touch Plus / Touch Pro。

明确不使用的包：

- `com.unity.xr.oculus`
- `com.meta.xr.sdk.interaction`

## 3. 程序集划分

```
Assembly-CSharp（桌面玩法）
 ├─ 引用 Game.Gameplay
 ├─ 引用 Game.Input
 ├─ 引用 Game.Story
 └─ 不直接引用 XR 包

Game.Gameplay
 ├─ PlayerControlGate
 ├─ PlayerControlGateBehaviourGate
 ├─ IPlayerRig / PlayerRigService
 └─ IBrushStrokeSink
     ↑
Game.XR
 ├─ 引用 Game.Gameplay
 ├─ 引用 Unity.XR.CoreUtils
 ├─ 引用 Unity.XR.Interaction.Toolkit
 ├─ 引用 Unity.XR.Management
 ├─ 引用 Unity.XR.Hands
 ├─ 引用 Unity.XR.OpenXR
 └─ 引用 Unity.InputSystem
     ↑
Game.XR.Meta
 ├─ 引用 Game.XR
 ├─ 引用 Meta XR Core SDK 实际程序集
 └─ versionDefines 检测 com.meta.xr.sdk.core
```

要求：

- `Game.Gameplay` 不出现任何 XR 包类型。
- `Game.XR` 不直接调用 `Assembly-CSharp` 中的类，只通过 `Game.Gameplay` 接口或 UnityEvent。
- `Game.XR.Meta` 使用 `defineConstraints`，未安装 Meta Core 时整体不编译。

## 4. 双 Rig 方案

不复制 MainScene。MainScene 同时保留桌面 Rig 与 XR Rig，运行时启用其中一个。

```
MainScene
├─ Player（桌面 Rig）
│  ├─ PlayerControl
│  ├─ Main Camera
│  └─ PlayerCameraController
├─ XROrigin（Quest Rig）
│  ├─ Camera Offset
│  │  └─ Main Camera（TrackedPoseDriver）
│  ├─ LeftHand Controller
│  ├─ RightHand Controller
│  ├─ Locomotion System
│  ├─ Continuous Move Provider
│  ├─ SnapTurnProvider / ContinuousTurnProvider
│  └─ TeleportationProvider
└─ EventSystem
   └─ XRUIInputModule
```

运行时选择：

- Android / XR 设备：启用 XROrigin，禁用桌面 Player。
- Windows 桌面：启用桌面 Player，禁用 XROrigin。

## 5. PlayerRigService

现有 `OptimizedSceneManager` 直接查找 `PlayerControl` 和 `Camera.main`。XR 下必须改为统一 Rig 接口。

在 `Game.Gameplay` 定义：

```csharp
public interface IPlayerRig
{
    Transform Root { get; }
    Camera Camera { get; }
    bool IsActive { get; }
    void SetPose(Vector3 position, Quaternion rotation);
    void ForceReset();
}
```

新增 `PlayerRigService`：

- 持有一个激活的 `IPlayerRig`
- 桌面实现包装 `PlayerControl` / `PlayerCameraController`
- XR 实现包装 `XROrigin`
- `OptimizedSceneManager` 的玩家/相机保存恢复改为走 `PlayerRigService`

这是双 Rig 方案的前置条件，否则子场景切换会继续找错对象。

## 6. 通道与 XRI 对应

| Gate 通道 | 桌面消费方 | Quest 3 消费方 |
|---|---|---|
| `Move` | `PlayerControl` | `ContinuousMoveProvider` |
| `Look` | `PlayerCameraController` | `SnapTurnProvider` / `ContinuousTurnProvider` |
| `Interact` | NPC / InteractionGate / ExhibitData | XR Ray Interactor、Direct Interactor、抓取 Interactor |
| `UI` | `InputSystemUIInputModule` | `XRUIInputModule` / `TrackedDeviceGraphicRaycaster` |
| `Draw` | 桌面画笔输入 | 手柄扳机 / 手部捏合 |
| `Teleport` | `TowerTeleportManager` | `TeleportationProvider` / `TeleportInteractor` |

原则：

- 头部追踪始终保留，`Look` 只锁人工转向。
- `Move` 与 `Teleport` 分开：连续移动和瞬移是不同移动方式。
- `Interact` 与 `UI` 分开：世界物体交互与 UI 射线是两条管线。
- 菜单、暂停、对话、展品面板不锁 `UI`；场景加载等全屏蔽状态才锁 `UI`。

## 7. XR 适配组件

### 7.1 `XrLocomotionGate`

- `Move` → 启停 `ContinuousMoveProvider`
- `Look` → 启停 `SnapTurnProvider` / `ContinuousTurnProvider`
- 不操作 `TrackedPoseDriver`

### 7.2 `XrInteractGate`

- `Interact` → 启停 `XRBaseInteractor` / `XRBaseControllerInteractor`
- 覆盖射线、抓取、手部捏合
- 优先复用 `PlayerControlGateBehaviourGate`

### 7.3 `XrUIGate`

- `UI` → 启停 `XRUIInputModule`
- 菜单、暂停、对话、展品期间保持 UI 可用
- 场景加载、不可交互过场时禁用 UI 射线

### 7.4 `XrTeleportGate`

- `Teleport` → 启停传送射线/传送 Interactor
- 传送开始时 `Acquire(Teleport)`，落地后 `Release`
- 越王楼传送与 VR 瞬移共用通道，但不合并实现

### 7.5 `XrBrushInput`

- 读取 Touch Plus / Pro 扳机或手部捏合
- 检查 `Draw` 通道
- 调用共享笔画接口，不复制手势识别

在 `Game.Gameplay` 定义：

```csharp
public interface IBrushStrokeSink
{
    void BeginStroke(Vector3 worldPoint);
    void AppendPoint(Vector3 worldPoint);
    void EndStroke();
}
```

桌面画笔和 VR 画笔分别实现/调用，不强行混用屏幕坐标。

## 8. 输入配置

- 新建 `GameXRControls.inputactions`，只包含 XR 动作。
- 或直接使用 XRI 3.4 的 action-based controller。
- 绑定建议：
  - `<XRController>{LeftHand}/thumbstick`
  - `<XRController>{RightHand}/trigger`
  - `<XRController>{LeftHand}/grip`
  - Quest Touch Plus / Touch Pro Profile
- 手部追踪：
  - `com.unity.xr.hands` 的 `XRHandSubsystem`
  - OpenXR Hand Tracking + Meta Quest Hand Mesh Data
  - 捏合/抓取映射到 XRI select
- XR 模式下不使用桌面 `GameInput.Pointer` / `Camera.main` 逻辑。

## 9. Meta XR Core SDK 使用范围

只使用平台能力：

- `OVRManager`：刷新率、Foveation、显示设置
- 系统 UI / 键盘
- 手部网格
- Passthrough（如需）
- 性能等级、GPU/CPU 等级
- Quest 权限声明

不使用 Meta 旧相机 Rig 或旧输入系统替代 XRI。相机与交互统一由 XRI 负责，避免两套 XR 相机/输入并存。

## 10. Quest 3 构建设置

| 项 | 值 |
|---|---|
| 平台 | Android |
| Scripting Backend | IL2CPP，ARM64 |
| Graphics API | Vulkan 优先，GLES3 兜底 |
| Texture Compression | ASTC |
| Color Space | Linear |
| XR Plug-in Management | OpenXR Loader |
| OpenXR Features | Meta XR Feature、Meta Quest Support |
| Hand Tracking | 启用 |
| Meta Quest Hand Mesh Data | 启用 |
| URP | Forward+，MSAA 4x，Single Pass Instanced / Multiview |
| 刷新率 / Foveation | 通过 `OVRManager` 或 Meta Core 设置 |

权限按需声明：手部追踪、场景、Passthrough。

## 11. 测试策略

### 自动测试（PC）

- `PlayerControlGate` EditMode 单测保持。
- XR 适配器 EditMode 测试：
  - 使用 dummy `Behaviour` 验证通道启停
  - 不依赖头显
- PlayMode 桌面测试保持。
- `Game.XR` 在有包时必须编译；`Game.XR.Meta` 用 `versionDefines` 隔离。

### Quest 3 真机手动验证

- 头部追踪
- 左手/右手手柄移动与转向
- 射线抓取、手部捏合
- UI 射线点击
- 传送
- 对话、暂停、场景加载时的通道锁
- 手部追踪与手柄切换
- 越王楼、御马、陶艺、聊天、画笔各跑一遍

### CI

- 当前 CI 不接 Quest 设备。
- 可增加 `build-quest` 任务：Android 构建、签名、产物上传。
- XR Device Simulator 只能做 PC 近似验证，不能替代真机。

## 12. 实施阶段

### 阶段 1：程序集与双 Rig 骨架

- 新增 `Game.XR`、`Game.XR.Meta` 空程序集。
- 确认 Quest 3 包全部可编译。
- 新增 `PlayerRigService` 与 `IPlayerRig`。
- Desktop 实现先接入。

验收：PC 版本行为不变。

### 阶段 2：XR Rig 与场景切换

- MainScene 加入 XROrigin、Locomotion System、各 Provider。
- 运行时选择桌面/XR Rig。
- `OptimizedSceneManager` 改用 `PlayerRigService`。

验收：Quest 3 能进入 MainScene，子场景往返不找错 Rig。

### 阶段 3：XR Gate 适配

- `XrLocomotionGate`
- `XrInteractGate`
- `XrUIGate`
- `XrTeleportGate`

验收：对话、暂停、场景加载、传送时，移动/转向/交互/UI/传送按通道锁生效。

### 阶段 4：输入、UI、手部

- XR 动作资产与手柄绑定。
- 世界空间 UI Canvas 与 XRUIInputModule。
- XR Hands 手部追踪与捏合。

验收：手柄与手部都能完成菜单、对话按钮、NPC 交互。

### 阶段 5：VR 画笔

- 世界坐标笔画接口。
- `XrBrushInput`。
- 画笔模式下的 Gate 行为。

验收：手柄/手部可在画板上完成绘制与识别。

### 阶段 6：Quest 构建与真机

- Android 构建设置、权限、性能。
- Quest 3 真机回归。
- 可选 `build-quest` CI 任务。

## 13. 风险与待确认

1. Meta XR Core SDK 207 与 Unity 6000.3.17f1、URP 17.4.0 的实际兼容性需要首次构建验证。
2. OpenXR Meta Quest Support 与 XR Hands 的启用顺序、权限声明容易遗漏。
3. 双 Rig 必须同步改造 `OptimizedSceneManager`，否则场景切换会操作错误对象。
4. XR 画笔需要世界坐标，不能直接复用桌面屏幕坐标逻辑。
5. 手柄与手部追踪同时启用时，需要明确默认交互源，避免双射线。
6. `Game.XR.Meta` 的具体 asmdef 引用需要导入包后按实际名称填写。
7. Quest 3 真机测试不在当前 CI 范围内，必须保留手动回归清单。

## 14. 与当前代码的关系

已完成：

- `PlayerControlGate` 六通道模型。
- 桌面端 `Move / Look / Interact / UI / Draw / Teleport` 消费方。
- `PlayerControlGateBehaviourGate` 通用 Behaviour 开关。
- 相关 EditMode / PlayMode 测试。

本方案只新增 XR 适配层，不改变 Gate 的通道语义；XR 适配器复用同一套通道，桌面版本保持可用。
