# 笔业系统路线 A：后续实施手册

> 项目：华迪杯（Unity 2022.3.62f1c1 / URP 14.0.12）
>
> 本文只保留尚未实现的内容。当前画板、绘制范围限制、手势派发和炸弹已完成；“画板显示进入绘制前的镜头定格”**尚未实现**。

## 0. 当前状态与执行规则

目前工程中已存在 `Player/Main Camera/BrushSnapshotCamera`，且它处于 Inactive；这是正确的初始状态。但 `BrushGameManager` 还没有 `snapshotCamera` 字段或激活该对象的协程，因此现在按 C 时它**不会**启用。

本功能确定采用：**按需离屏相机一帧 + RenderTexture**。

- 不采用来源项目的“持续离屏相机”，避免每个正常游戏帧重复渲染一次世界。
- 不采用 `ReadPixels`、`CaptureScreenshotAsTexture` 或 `AsyncGPUReadback`，避免 CPU 读回、卡顿或额外内存。
- 必须按本文顺序执行：**先写代码并确认编译通过，再配置 URP 资源，最后做 Inspector 绑定**。仅创建相机或 RenderTexture 不会自动实现定格。

---

## 1. 先实现定格控制代码

文件：[BrushGameManager.cs](../Scripts/BrushSystem/BrushGameManager.cs)

### 1.1 添加命名空间和字段

在文件顶部加入：

```csharp
using System.Collections;
```

在 `BrushGameManager` 类中，`brushCamera` 字段后加入：

```csharp
[Header("画板视角定格")]
[SerializeField] private Camera snapshotCamera;

private static readonly WaitForEndOfFrame SnapshotEndOfFrame = new WaitForEndOfFrame();
private bool snapshotInProgress;
private bool cancelSnapshot;
```

### 1.2 替换 `Update()` 的 C 键处理部分

保留原有的对话和玩家可操作判断，但把当前的 `EnterDrawMode()` 直接调用替换为：

```csharp
if (Input.GetKeyDown(toggleKey))
{
    if (IsDrawing || snapshotInProgress || !PlayerControl.iscanplay) return;
    if (DialoguesModern.Instance != null && DialoguesModern.Instance.IsDialogueActive) return;

    cancelSnapshot = false;
    StartCoroutine(CaptureSnapshotThenEnter());
}
else if (Input.GetKeyUp(toggleKey))
{
    if (snapshotInProgress)
        cancelSnapshot = true;
    else
        ExitDrawModeAndRecognize();
}
```

### 1.3 添加协程

在 `Update()` 后新增：

```csharp
private IEnumerator CaptureSnapshotThenEnter()
{
    snapshotInProgress = true;

    if (snapshotCamera != null)
    {
        snapshotCamera.gameObject.SetActive(true);
        yield return SnapshotEndOfFrame;
        snapshotCamera.gameObject.SetActive(false);
    }
    else
    {
        Debug.LogWarning("[Brush] Snapshot Camera is not configured; entering draw mode without a new snapshot.");
        yield return null;
    }

    snapshotInProgress = false;
    if (!cancelSnapshot && Input.GetKey(toggleKey))
        EnterDrawMode();
}
```

`EnterDrawMode()` 与 `ExitDrawModeAndRecognize()` 不需要再添加任何 `BrushSnapshotCamera` 的启停代码。相机只由协程临时激活一个渲染帧。

### 1.4 第一轮检查

保存脚本，等待 Unity 编译完成。此时 Inspector 的 `Brush Game Manager` 应出现 **Snapshot Camera** 槽位；若没有出现，先解决 Console 的编译错误，后续步骤均不要继续。

---

## 2. 创建 RenderTexture

1. 在 `Assets/Art/RenderTextures/` 创建 `Render Texture`，命名 `BrushSnapshotRT`。
2. 宽高先设 `1920 x 1080`，Anti-Aliasing 选 `None`，Filter Mode 选 `Bilinear`。
3. Unity 2022 的 **Depth Stencil Format** 选 `D32_SFloat`。`D24_UNORM` 出现“不支持并回退到 D32_SFloat”提示时，直接改选 `D32_SFloat`。
4. 不选 `No Depth Buffer`：本方案用 Camera 渲染世界，仍需要深度测试来正确显示遮挡。

---

## 3. 配置 URP 离屏相机

对象使用已有的 `Player/Main Camera/BrushSnapshotCamera`。若该对象不存在，再创建为 Main Camera 的子对象；Local Position、Local Rotation 均为 `(0,0,0)`，Scale 为 `(1,1,1)`。

添加 `Camera` 组件后，在 **Unity 2022.3 URP Camera Inspector** 中配置：

| URP Inspector 分组 | 字段 | 值 |
|---|---|---|
| `Rendering` | `Render Type` | `Base` |
| `Rendering` | `Renderer` | 与 Main Camera 相同，通常为 `Default Renderer` |
| `Rendering` | `Post Processing` | 与 Main Camera 的普通游戏状态一致 |
| `Projection` | `Projection` / `Field of View` / `Clipping Planes` | 与 Main Camera 完全一致 |
| `Environment` | `Culling Mask` | 正常世界层；排除 `BrushBoard`、`BrushLine`、`BrushObject` |
| `Environment` | `Background Type` / `Background` | 与 Main Camera 一致，例如 `Skybox` |
| `Environment` | `Volume Mask` / `Volume Trigger` | 与 Main Camera 一致；Volume Trigger 指向自身 Transform |
| `Output` | `Output Texture` | `BrushSnapshotRT` |
| `Output` | `Target Display` | `Display 1`（默认值） |

配置要求：

1. **不要**添加到 Main Camera 的 `Stack`，也不要设为 `Overlay`；这是单独向 RenderTexture 输出的 `Base Camera`。
2. 不使用 Built-In 的 `Clear Flags` 或 `Target Texture` 教程字段；URP 对应字段是 `Environment > Background Type` 和 `Output > Output Texture`。
3. 在 Hierarchy 或 Inspector 顶部取消勾选 **BrushSnapshotCamera GameObject 的 Active**。不要寻找或操作 Camera 组件的 `Enabled`。

---

## 4. 创建画板快照材质

当前已创建的 `BrushSnapshotBoard.shadergraph` 是正确的 **URP Unlit** 图，但刚创建时它没有属性、节点或连线。选中它后看到的 Inspector 不能配置节点；必须点击 **Open Shader Editor** 进入图编辑器。

### 4.1 在 Blackboard 创建属性

1. 点击 **Open Shader Editor**。若左侧 Blackboard 折叠，点击窗口左上角的 Blackboard 按钮展开它。
2. 在 Blackboard 点击 `+`，选择 **Texture 2D**。选中该属性后，在右侧 Graph Inspector 设置：
   - `Display Name`：`Snapshot Texture`
   - `Reference`：`_SnapshotTex`
   - 勾选 `Exposed`
   - 将 `Assets/Art/RenderTextures/BrushSnapshotRT` 拖到 `Default` 纹理槽。
3. 再创建一个 **Texture 2D**：
   - `Display Name`：`Paper Texture`
   - `Reference`：`_PaperTex`
   - 勾选 `Exposed`
   - `Default` 赋为 `bg-paper-texture.jpg`。
4. 再创建一个 **Vector 1**（Float）：
   - `Display Name`：`Paper Strength`
   - `Reference`：`_PaperStrength`
   - 勾选 `Exposed`
   - `Default`：`0.12`

完成后 Blackboard 中必须可见三个属性；若属性的 Reference 没有按上述名称填写，后续材质仍可显示，但会与本手册的节点名称不一致。

### 4.2 创建并连接节点

这一节只处理“纹理如何变成画板颜色”。打开 Shader Graph 后，右侧应有一个 **Fragment** 区块，其中包含 `Base Color` 端口；这是本图唯一需要接入的输出端。

#### 第一步：从 Blackboard 拖出三个属性节点

直接从左侧 Blackboard 将以下属性拖到中间画布。每拖一次会生成一个 Property Node：

1. `Snapshot Texture` 放在最左上方。
2. `Paper Texture` 放在最左下方。
3. `Paper Strength` 放在中间偏下方。

不要从 Blackboard 把纹理直接连到 `Base Color`；Texture2D 是纹理资源，必须先由 `Sample Texture 2D` 按 UV 采样成颜色。

#### 第二步：创建节点

在画布空白处按 **Space**（或右键选择 `Create Node`），逐个搜索并创建：

| 搜索词 | 创建数量 | 放置位置 | 用途 |
|---|:---:|---|---|
| `Sample Texture 2D` | 2 | 两个属性节点右侧 | 把快照/纸张纹理按 UV 取样为颜色 |
| `Multiply` | 1 | 两个 Sample 节点右侧 | 将快照颜色乘上纸张颜色，得到纸张染色版本 |
| `Lerp` | 1 | Multiply 右侧、Fragment 左侧 | 以 Paper Strength 决定原快照与染色快照的混合比例 |

为了避免混淆，将上方的 Sample 看作“Snapshot Sample”，下方的 Sample 看作“Paper Sample”。节点名称不必修改；这里只是说明其职责。

#### 第三步：连接纹理与 Sample 节点

每个 `Sample Texture 2D` 节点左侧有 `Texture` 和 `UV` 输入端，右侧有一个 `RGBA` 整体输出端，以及 `R`、`G`、`B`、`A` 四个单通道输出端。

1. 从 `Snapshot Texture` Property Node 右侧的输出圆点，拖到上方 `Sample Texture 2D` 左侧的 **Texture** 输入圆点。
2. 从 `Paper Texture` Property Node 右侧的输出圆点，拖到下方 `Sample Texture 2D` 左侧的 **Texture** 输入圆点。
3. 两个 Sample 节点的 **UV 都不连线**，保留默认 UV0；Plane 的默认 UV 会使两张纹理铺满画板。

若节点的 `Texture` 输入仍显示为 `None`，说明线没有接到圆形端口上；应从 Property Node 的输出圆点重新拖到 `Texture` 输入圆点，而不是拖到节点标题或参数文字。

#### 第四步：连接颜色混合节点

按下面顺序拖线；这里全部使用 Sample 节点右侧的 **RGBA 整体输出**。不要分别连接 `R`、`G`、`B`，也不需要创建 Combine 节点。`Multiply` 和 `Lerp` 会处理 Vector4；最终连接到 Fragment 的 `Base Color`（Vector3）时，Shader Graph 会自动使用 RGB 并丢弃 Alpha。由于当前 Graph 是 Opaque，Alpha 不参与画板透明度。

1. 上方 **Snapshot Sample / RGBA** → `Multiply` 左侧 **A**。
2. 下方 **Paper Sample / RGBA** → `Multiply` 左侧 **B**。
3. 上方 **Snapshot Sample / RGBA** 再拖一根线 → `Lerp` 左侧 **A**。
4. `Multiply` 右侧输出 → `Lerp` 左侧 **B**。
5. `Paper Strength` Property Node 输出 → `Lerp` 左侧 **T**。
6. `Lerp` 右侧输出 → Fragment 区块的 **Base Color**。

其中 `Lerp(A, B, T)` 的含义是：

```text
T = 0   ：完全显示原始快照 A
T = 1   ：完全显示快照 × 纸张纹理的染色版本 B
T = 0.12：轻微叠加纸张质感
```

图形关系应为：

```text
Snapshot Texture → Sample ───────────────→ Lerp A
                         └→ Multiply A
Paper Texture    → Sample ───────────────→ Multiply B
Multiply ─────────────────────────────────→ Lerp B
Paper Strength ───────────────────────────→ Lerp T
Lerp ────────────────────────────────────→ Fragment / Base Color
```

无需添加 Alpha 节点：该 Graph 保持 URP Unlit 的 Opaque 默认设置即可。所有连线完成后，Graph Preview 不再是纯灰色；保存 Shader Graph（`Ctrl + S`）。

若 Graph Preview 仍为灰色，先检查三个地方：两个 Property Node 是否已经接入各自 Sample 的 `Texture`，`Lerp` 是否接入 Fragment 的 `Base Color`，以及 Blackboard 属性是否有有效的 Default 纹理。运行时的最终纹理由材质中的属性值决定。

### 4.3 创建真正用于画板的材质

图片中 Shader Graph Inspector 下方显示的 `BrushSnapshotBoard (Material)` 只是该 Shader Graph 的预览/默认材质展示，**不要**把它当成项目中已创建的材质资产。

1. 在 `Assets/Art/Materials/Brush/` 右键，选择 `Create > Material`，命名为 `BrushSnapshotBoardMat`。
2. 在该材质的 Shader 下拉框中，选择 `Shader Graphs/BrushSnapshotBoard`。
3. 材质 Inspector 将出现 `Snapshot Texture`、`Paper Texture`、`Paper Strength` 三项：
   - Snapshot Texture：`BrushSnapshotRT`
   - Paper Texture：`bg-paper-texture.jpg`
   - Paper Strength：`0.12`
4. 选中 `Player/Main Camera/DrawingBoard/PaperPlane`，在 `Mesh Renderer > Materials` 将当前错误绑定的 **`GestureLineMat`** 替换为 **`BrushSnapshotBoardMat`**。
5. 保存 Player Prefab。

若快照画面上下颠倒，只在 **Snapshot Sample** 的 UV 输入前增加 `Tiling And Offset`：Tiling Y = `-1`，Offset Y = `1`；不要翻转 Plane 或 Paper Texture。

---

## 5. Inspector 绑定与验收

1. 选中 `Manager/BrushSystem`，在 **Brush Game Manager > Snapshot Camera** 槽位拖入 `Player/Main Camera/BrushSnapshotCamera` 的 Camera 组件。Inactive 对象可以被正常引用。
2. 保存 Player Prefab 和 MainScene。
3. 进入 Play Mode，看向辨识度高的物体，按住 C：
   - `BrushSnapshotCamera` 会在一帧内从 Inactive 变为 Active，再立即恢复 Inactive；
   - 画板最多延后一帧出现；
   - 画板显示按 C 前的第一人称世界画面；
   - 画板画面不含 UI、画笔、笔迹或画板自身。
4. 保持 C 不放，移动鼠标或等待使用非缩放时间的动画：画板画面必须不变。
5. 松开 C、转向另一方向并重新按住 C：画板必须刷新为新视角。
6. 在 Profiler 的 CPU Usage > GC Alloc 中确认：正常移动时没有快照造成的逐帧分配；仅按 C 时允许出现一次极小的协程状态机分配。

---

## 6. 其余待完成项

1. 建立实现 `ISlashable` 的 Cube 测试目标，验收 `Line` 与 `Horizontal_line` 的斩击。
2. 接入已导入的 `OkamiBrush`、贴图和可选 Animator，放入 `BrushObject` 层并绑定 `Brush Cursor`。
3. 连续测试 `Bomb`，仅在对应粒子报 Shader 错误时，将该粒子材质替换为 `Universal Render Pipeline/Particles/Unlit`。
4. 对 `Bomb`、`Line`、`Horizontal_line` 各以不同速度、大小、方向测试至少 10 次；仅在实测误判时调整 `recognitionThreshold`。
