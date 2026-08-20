# 笔业系统路线 A：Unity 编辑器配置与移植实施手册

> 适用项目：华迪杯（Unity 2022.3.62f3c1 / URP 14.0.12）  
> 来源项目：Okami-Celestial-Brush-master（Unity 2022.3.53f1c1 / URP 14.0.11）  
> 前置阅读：[Okami 源码对照与路线 A 可行性审查](笔业系统Okami源码对照与路线A可行性审查.md)

本手册按可验收的小阶段执行。请始终在 **MainScene** 中配置，并在每个阶段完成后保存场景、进入 Play Mode 验证；不要一次性导入全部原项目 Prefab 和 Shader。

---

## 0. 准备与原则

1. 在 Unity 中打开 `Assets/Scenes/MainScene.unity`，确认 Console 无现有编译错误。
2. 在版本控制中记录当前状态，或复制 `MainScene.unity` 备份；场景是本次配置的主要变更对象。
3. 当前项目的 `Manager/BrushSystem` 已挂载 `BrushGameManager`、`BrushGestureHandler`、`BrushGestureDispatch`。保留该对象，不要重复创建第二套 Manager。
4. 路线 A 使用 **URP Camera Stack**：Main Camera 为 Base Camera；笔迹相机和画笔相机均为 Overlay Camera。不要只设置 `Camera.depth`。

---

## 1. 建立 Layer 与 Tag

打开 `Edit > Project Settings > Tags and Layers`，在空的 User Layer 槽位创建：

| 名称 | 用途 | 必需 |
|---|---|:---:|
| `BrushLine` | 画板和 LineRenderer，仅由笔迹 Overlay Camera 渲染 | 是 |
| `Interactables` | 进入绘制时从主相机隐藏的可交互世界物体 | 推荐 |
| `BrushObject` | 画笔模型，仅由画笔 Overlay Camera 渲染 | 画笔模型迁移后必需 |

若要直接使用来源项目的树，还需在 Tags 中创建 `Cuttable`；若按当前项目接口方案实现 `ISlashable`，则不必依赖该 Tag。

保存 Project Settings，再回到场景。此步骤必须先做，否则 `BrushGestureHandler` 无法把新线条放进 `BrushLine` 层。

---

## 2. 创建画板 DrawingBoard

源项目的画板是 Main Camera 子物体，局部 `z=0.55`，旋转在 `(90,180,0)` 与 `(60,180,0)` 之间变化。目标项目按以下步骤复刻：

1. 在 Hierarchy 找到带 `MainCamera` Tag 的 **Main Camera**。
2. 右键 Main Camera，选择 `Create Empty`，命名为 `DrawingBoard`。
3. 在 DrawingBoard 下选择 `3D Object > Plane`，命名 `PaperPlane`；或将 Plane 直接改名为 DrawingBoard。建议采用前者，便于管理。
4. 设置 DrawingBoard Transform：
   - Local Position：`(0, 0, 0.55)`。此值高于常见的 Main Camera Near Clip Plane（0.1），不会被近裁剪面裁掉。
   - Local Rotation：`(90, 180, 0)`。Plane 初始法线朝上，经此旋转后朝向相机；进入绘制时脚本再转至 `(60, 180, 0)`。
   - Local Scale：**不要机械沿用来源项目的 `(0.0728, 0.0405, 0.0405)`**。该值对应来源项目的透视相机（FOV 40、距离 0.55、约 16:9）。目标第一人称相机应按下列公式计算，再在 Play Mode 微调。

   ```text
   可见高度 H = 2 × 距离 D × tan(FOV / 2)
   可见宽度 W = H × 屏幕宽高比

   Plane 的 X 缩放 = W / 10
   Plane 的 Z 缩放 = H / 10
   ```

   Unity 内置 Plane 的原始尺寸是 10 × 10。若第一人称相机 FOV 为 60、画板距离仍为 0.55、显示器为 16:9，则 `H ≈ 0.635`、`W ≈ 1.129`，Plane 推荐从 **Local Scale `(0.113, 1, 0.064)`** 开始。若 Plane 是 DrawingBoard 的子物体，将此缩放填在 Plane 子物体，而 DrawingBoard 根对象保持 `(1,1,1)`。
5. 将 **DrawingBoard 根对象及其子物体** 的 Layer 设为 `BrushLine`，在弹窗中选择 `Yes, change children`。
6. 为 Plane 创建材质 `BrushBoardMat`：`Create > Material`，Shader 选 `Universal Render Pipeline/Unlit`，可将源项目 `Assets/Images/bg-paper-texture.jpg` 作为 Base Map。材质表面类型设为 Opaque；若世界仍可遮挡画板，再将 Surface Type 改为 Transparent，并在材质/Shader 的深度选项中关闭 ZWrite。
7. 初始时取消勾选 DrawingBoard 根对象的 Active。`BrushGameManager` 进入绘制时会显示它，退出动画完成后自动隐藏。

> 不要使用原项目的 Sepia Shader 属性 `SepiaAmount`。当前项目已用 URP Volume 实现墨色效果，画板只需普通 URP 材质。

> 来源项目经源码核验同样是**透视 Main Camera**（FOV 40、`orthographic: false`），不是正交俯视摄像机。第一人称与其最主要的差异是实际 FOV 和头部相机的动态旋转，而不是投影模式；因此位置/旋转可以沿用，缩放必须按本节公式适配。

---

## 3. 配置 URP Camera Stack

### 3.1 创建笔迹 Overlay Camera

1. 右键 Main Camera，选择 `Create Empty`，命名 `BrushStrokeCamera`。
2. 添加 `Camera` 组件。Transform 保持 Local Position `(0,0,0)`、Local Rotation `(0,0,0)`。
3. 在 Camera Inspector 的 **Rendering** 区域，将 Render Type 设为 `Overlay`。
4. Culling Mask 仅勾选 `BrushLine`。
5. Post Processing 关闭；Clear Depth 开启；不要设置 Render Texture。

### 3.2 创建画笔 Overlay Camera

1. 以相同方式创建 `BrushObjectCamera`，同样是 Main Camera 的子物体。
2. Render Type 设为 `Overlay`，Culling Mask 仅勾选 `BrushObject`，关闭 Post Processing，开启 Clear Depth。
3. 初始禁用该 GameObject；`BrushGameManager.brushCamera` 会在绘制期间启用它。

### 3.3 加入主相机栈

1. 选中 Main Camera，确认其 Render Type 为 `Base`。
2. 在 Inspector 的 **Stack** 列表点击 `+`，依次添加 `BrushStrokeCamera`、`BrushObjectCamera`。
3. 顺序必须为：Main Camera（Base）→ BrushStrokeCamera → BrushObjectCamera。后者在最上层，画笔不会被笔迹盖住。
4. 运行一次 Play Mode，确认 Console 没有“Overlay camera cannot be stacked”或 Renderer 不一致报错。

> 若 Main Camera 来自 Prefab，优先在 Prefab Mode 配置 Stack；若不能保存引用，可将两个 Overlay Camera 建为同一 Prefab 子物体后再 Apply。

---

## 4. 配置 BrushSystem 组件

在 Hierarchy 选择 `Manager/BrushSystem`。

### 4.1 BrushGameManager

| 字段 | 编辑器赋值 |
|---|---|
| `drawModeVolume` | Main Camera 上已配置的 Global Volume |
| `drawingBoard` | 第 2 节创建的 DrawingBoard 根 Transform |
| `brushCamera` | BrushObjectCamera 的 Camera 组件 |
| `worldLayersToHide` | 勾选 `Default`、`Interactables`；不要勾选 `BrushLine`、`BrushObject` |
| `boardDrawRotation` | `(60,180,0)` |
| `boardIdleRotation` | `(90,180,0)` |
| `boardTiltDuration` | `0.5` |
| `toggleKey` | `C` |

`brushCursor` 与 `brushAnimator` 可暂时留空；此时仍能画线和识别，只是没有笔模型。

### 4.2 BrushGestureHandler

| 字段 | 编辑器赋值 |
|---|---|
| `gestureLinePrefab` | `Assets/Prefabs/Okami/GustureLine.prefab` |
| `recognitionThreshold` | 先用 `0.75`；测试后在 `0.65–0.85` 范围调优 |
| `recordingGestureClass` | 新录制模板的名称，如 `circle` |

确认 XML 位于 `Assets/Resources/GestureSet/brush/`，且手势名称为 `cherrybomb`、`line`、`horizontal_line`。当前代码保留 `_`，绑定名也应使用全小写下划线形式。

### 4.3 BrushGestureDispatch

创建三个 bindings，名称分别为：

| `gestureClass` | 推荐动作 |
|---|---|
| `cherrybomb` | `BombAction.Execute(Vector3)` |
| `line` | `SlashAction.Execute(Vector3)` |
| `horizontal_line` | `SlashAction.Execute(Vector3)` |

当前代码已兼容大小写和首尾空格，但仍推荐按上表统一配置。每个 binding 的 `On Recognized` 点击 `+`，拖入包含动作组件的 GameObject，选择对应的 **Dynamic Vector3** `Execute` 方法；不要选择静态参数版本。

---

## 5. 配置动作组件与临时验证资源

### 5.1 BombAction

1. 在 `BrushSystem` 或新建 `BrushActions` 子物体上添加 `BombAction`。
2. 暂无正式炸弹时，先创建一个 Cube Prefab 作为 `bombPrefab`，并赋给组件。
3. 保持 `spawnScale = 1`、`spawnDuration = 0.2`。代码已改为从零缩放到目标比例，避免原先 `spawnScale=0` 导致不可见。
4. 在 Dispatch 的 `cherrybomb` binding 中绑定此组件的 Dynamic Vector3 `Execute`。

### 5.2 SlashAction

1. 在同一对象添加 `SlashAction`。
2. `slashableLayers` 先勾选放置目标物的 Layer；测试时可用 `Default`，正式项目建议创建专用敌人/可切割层。
3. 新建一个测试 Cube，添加实现 `ISlashable` 的组件。实现中可先关闭对象或输出日志。
4. 将该 Cube 放在笔迹中心沿 Main Camera forward 的 15 单位范围内。
5. 在 Dispatch 中将 `line` 与 `horizontal_line` 都绑定到 `SlashAction.Execute(Vector3)`。

`SlashAction` 已改为从被命中的 Collider 向父级查找 `ISlashable`，因此根对象挂适配组件、子 Collider 命中也能正常切割。

---

## 6. 从 Okami 项目迁移正式资源

不要从文件系统直接复制包含 `.meta` 的 Prefab；会带入错误的 GUID 引用。推荐在来源项目使用 `Assets > Export Package`，在目标项目使用 `Assets > Import Package > Custom Package`。

### 6.1 第一批：画笔和画板资源

从 `D:\project\Okami-Celestial-Brush-master` 选择导出：

- `Assets/Models/MikMik/OkamiBrush.fbx`
- `Assets/Models/MikMik/brushAlpha.png`
- `Assets/Models/MikMik/brushNormals.png`
- `Assets/Models/MikMik/brushtextures.png`
- `Assets/Images/bg-paper-texture.jpg`

导入后，为画笔重新建立 URP Lit 或 URP Unlit 材质。把模型放在 Main Camera 下，Layer 设为 `BrushObject`，初始禁用，拖给 `BrushGameManager.brushCursor`；如模型含 Animator，再赋给 `brushAnimator`。

### 6.2 第二批：炸弹与树

来源项目的 `BombPrefab`、`OkamiTree.prefab` 依赖 `BombScript`、`TreeScript`、`TreeUpperScript`、Cinemachine 和多个原材质。推荐迁移模型、贴图和粒子后，在目标项目重建 Prefab：

- 炸弹：将目标项目 `BombAction` 作为入口，爆炸效果用现有 URP 粒子或另行实现生命周期；不再依赖 `BombScript` 与 Cinemachine Impulse。
- 树：保留原树的“完整形态 / 切断形态 / 刚体 / 烟雾粒子”结构，为根对象添加 `ISlashable` 适配组件，在 `OnSlash` 中切换形态、施加力并播放粒子。

这比直接导入原 Prefab 更稳定，也避免把来源项目的 Shader 和 Cinemachine 配置耦合进主项目。

---

## 7. 验收清单

每项均通过后，路线 A 的视觉与输入骨架才算完成：

- [ ] 按 C 后玩家移动和视角输入停止，鼠标可见且解锁。`PlayerControl` 和 `PlayerCameraController` 都应受 `PlayerControl.iscanplay` 门控。
- [ ] 世界的 Default / Interactables 物体隐藏，画板仍显示。
- [ ] 画板从 90° 平滑转为 60°；松开 C 后先回正再隐藏。
- [ ] 笔迹始终可见，不被地面、墙体或模型遮挡。
- [ ] 松开 C 后世界渲染、鼠标锁定和玩家控制恢复。
- [ ] `cherrybomb`、`line`、`horizontal_line` 都能在 Console 显示正确分派；三个 binding 不为空。
- [ ] 炸弹占位物生成；斩击测试目标收到 `ISlashable.OnSlash`。
- [ ] 切换场景或重复按 C 不会出现重复 Overlay Camera、残留线条或时间缩放未恢复。

## 8. 已完成的代码支持

本轮已更新以下代码：

- `BrushGameManager`：画板退出时等待旋转 Tween 完成后再隐藏，避免动画不可见。
- `BrushGestureHandler`：主相机丢失时安全跳过本帧画线，避免空引用。
- `BrushGestureDispatch`：绑定名称忽略大小写和首尾空格；无 binding 时输出明确警告。
- `BombAction`：默认缩放改为 1，从零缩放至目标尺寸。
- `SlashAction`：缺失 Main Camera 时安全返回，并支持从命中 Collider 的父级查找 `ISlashable`。
- `PlayerCameraController`：绘制状态下遵守 `PlayerControl.iscanplay`，防止 Time.timeScale 为 0 时仍接收鼠标并转动第一人称视角。

这些改动不替代编辑器配置；只有完成第 1–5 节的场景绑定后，路线 A 才会真正生效。
