# 笔业系统「路线 A」代码修改计划（待授权）

> 文档版本：v1.0
> 关联：《笔业系统部署适配方案 v1.2》第八节
> 状态：**仅规划，未经授权不修改任何代码**
> 参考原项目：`D:\project\Okami-Celestial-Brush-master`（`Scripts/GameManager.cs`、`PDollar/Scripts/Demo.cs`）

---

## 一、修改范围总览

| 脚本 | 当前作用 | 是否修改 | 修改性质 |
|------|---------|:---:|----------|
| `BrushSystem/BrushGameManager.cs` | 绘制模式总控（C 键、进/退绘制、Volume、光标、Time.timeScale） | ✅ | **核心重构** |
| `BrushSystem/BrushGestureHandler.cs` | 手势采集 + LineRenderer 画线 + $P 识别 + 震屏 | ✅ | 少量改动（线条图层） |
| `BrushSystem/Actions/SlashAction.cs` | 斩击动作（SphereCast → ISlashable） | ✅ | 少量改动（适配原版树） |
| `BrushSystem/Actions/BombAction.cs` | 炸弹动作（Instantiate bombPrefab） | ⚠️ | 基本不改（仅 Inspector 赋 prefab） |
| `BrushSystem/BrushGestureDispatch.cs` | 手势→动作分发（bindings） | ⚠️ | 基本不改（仅 Inspector 配 bindings） |
| `BrushSystem/Utils/CameraShake.cs` | DOTween 震屏 | ❌ | 不改（通用工具） |
| `BrushSystem/PDollarGestureRecognizer/*.cs` | $P 点云识别算法（6 个纯算法类） | ❌ | 不改（纯算法零依赖） |
| `BrushSystem/BrushSystemActivator.cs` | 可选场景入口 | ❌ | 不改 |

---

## 二、各脚本详解

### 2.1 `BrushGameManager.cs`（核心重构）

**当前作用**：笔业系统的总开关。监听 C 键，进入/退出绘制模式；进入时解锁光标、禁用玩家控制、Volume 权重 0→1、显示画笔、冻结时间；退出时恢复、触发识别。

**要改什么**（对照原版 `GameManager.SetDrawingMode`）：

1. 新增字段：
   - `public Camera brushCamera;` —— 画笔专用相机（只渲染画笔，对照原版 `BrushObjectCamera`）
   - `public Transform drawingBoard;` —— 画板 Plane（内置 Plane 网格）的 Transform（做倾斜动画）
   - 保留 `brushCursor`（画笔模型）、`brushAnimator`、`drawModeVolume`、`toggleKey`
   - 注：线条由另一台 `BrushStrokeCamera` 渲染（对照原版），该相机不在此脚本内管理

2. `EnterDrawMode()` 增加逻辑：
   - **隐藏世界**：`Camera.main.cullingMask &= ~(1 << LayerMask.NameToLayer("Default"))`，再 `&= ~(1 << LayerMask.NameToLayer("Interactables"))`（进入前先保存原 cullingMask，对照原版同时隐藏 Default 与 Interactables）
   - **画板倾斜**：`drawingBoard.DOLocalRotate(new Vector3(60,180,0), 0.5f, RotateMode.Fast).SetUpdate(true)`（从竖直 90° 倾斜到 60°）
   - **激活 brushCamera**：`brushCamera.gameObject.SetActive(true)`（渲染画笔）
   - 保留原有：解锁光标、`SetCanPlay(false)`、Volume 权重过渡、画笔显示、`Time.timeScale=0`

3. `ExitDrawModeAndRecognize()` 增加逻辑：
   - 恢复 `cullingMask`、画板转回 90°、关闭 `brushCamera`、隐藏画笔
   - 保留原有：识别、`Time.timeScale=1`、`SetCanPlay(true)`、锁定光标

**参考**：原版 `GameManager.cs:62-100`（`SetDrawingMode` 方法）。

### 2.2 `BrushGestureHandler.cs`（线条图层）

**当前作用**：监听鼠标左键，用 LineRenderer 画出轨迹、收集点；松 C 后调 `TryRecognize()` 做 $P 识别，命中则震屏并派发事件。

**要改什么**：线条实例化后把图层切到 `BrushLine` 层（约 2 行）：

```csharp
currentLine = Instantiate(gestureLinePrefab, ...);
currentLine.gameObject.layer = LayerMask.NameToLayer("BrushLine");  // 新增
```

这样线条由专用 `BrushStrokeCamera`（只渲染 BrushLine 层）渲染，**不再与世界地面做深度测试，根治低头被遮挡**。

**参考**：原版 `Demo.cs:94-108`；原版线条在 `BrushLine(8)` 层，由 `BrushStrokeCamera`（cullingMask 只含第 8 层）渲染。

### 2.3 `SlashAction.cs`（斩击适配）

**当前作用**：`SphereCast` 命中后取 `ISlashable` 组件调 `OnSlash`。

**要改什么**（原版树用的是 `Tag="Cuttable"` + `TreeScript.Slash()`，与当前 `ISlashable` 接口不一致）：
- 方案一（推荐）：保留 `ISlashable`，给迁移进来的 `OkamiTree` 挂一个极小的 `SlashableTree : MonoBehaviour, ISlashable` 包装，内部转发到 `TreeScript.Slash()`。
- 方案二：`SlashAction` 额外判断 `hit.collider.CompareTag("Cuttable")` 并调用 `GetComponent<TreeScript>().Slash()`。

> 优先方案一，不动 SlashAction 主逻辑；若迁移原版 `TreeScript.cs`/`TreeUpperScript.cs`，用方案二更直接。届时二选一，不两边都改。

### 2.4 `BombAction.cs` / `BrushGestureDispatch.cs`（基本不改）

- `BombAction`：只需在 Inspector 把迁移来的 `BombPrefab.prefab` 赋给 `bombPrefab`。
- `BrushGestureDispatch`：只需在 Inspector 配 `bindings`（`Bomb`→BombAction、`Line`/`Horizontal_line`→SlashAction）。

### 2.5 不修改的脚本（及原因）

| 脚本 | 不改原因 |
|------|----------|
| `PDollarGestureRecognizer/*.cs` | 纯算法，零 Unity 依赖，跨版本稳定 |
| `Utils/CameraShake.cs` | DOTween 震屏通用工具，与画板方案无关 |
| `BrushSystemActivator.cs` | 可选入口，不影响路线 A |
| `GestureIO.cs` | 已修复 `horizontal_line` 下划线问题，无需再动 |

---

## 三、新增内容（场景/资产，非脚本，Unity Editor 手工建）

| 新增 | 说明 |
|------|------|
| Layer `BrushLine` + `BrushObject` | `TagManager` 加两层，分别给线条/画笔用（对照原版第 8/10 层）|
| 画板 `DrawingBoard` | 内置 **Plane** 网格 + URP Unlit 纸纹理材质，挂在 **Main Camera 下**（局部位置 z=0.55），初始旋转 `(90,180,0)`，`ZWrite Off`/`ZTest Always` |
| 专用相机 `BrushStrokeCamera` | `Camera`，`Culling Mask` 只勾 `BrushLine`，画线用，depth 高于主相机 |
| 专用相机 `BrushObjectCamera` | `Camera`，`Culling Mask` 只勾 `BrushObject`，画笔用，depth 高于主相机 |
| URP 材质重做 | 画笔/炸弹/树的 `.mat` 用 URP `Unlit`/`Lit` 重做（原版 UTS2/ShaderGraph 已废弃） |

---

## 四、移植后适配问题能否解决（对照表）

| # | 适配问题 | 方案 | 能否解决 |
|---|----------|------|:---:|
| 1 | 线条低头被地面遮挡 | 线条放 `BrushLine` 层，由 `BrushStrokeCamera` 渲染（不渲染地面） | ✅ 根治 |
| 2 | 缺少「画板倾斜下来」效果 | 新增画板 Plane + `DOLocalRotate(90→60)` | ✅ 可复刻 |
| 3 | 画板墨色（原版 `SepiaAmount`） | 原版用 UTS2 已废弃 → 改用 URP 材质颜色动画或 Volume | ✅ 可替代（观感需手动调） |
| 4 | 画笔模型缺失 | 迁移 `OkamiBrush.fbx`，材质 URP 重做 | ✅ 可解决 |
| 5 | 炸弹/斩击无效果 | 迁移 `BombPrefab`/`OkamiTree`，SlashAction 适配 `Cuttable` | ✅ 可解决 |
| 6 | 四相机 URP 兼容 | 专用相机用 URP Camera（depth 排序） | ✅ 可解决 |
| 7 | DOTween 报错 | 已补 Modules | ✅ 已解决 |
| 8 | 原版 toon 水墨 shader 无法 1:1 | UTS2/ShaderGraph 全弃，用 URP 材质逼近 | ⚠️ 能复刻核心体验，观感需微调 |
| 9 | 画笔动画（brushAnimator） | 待确认 `OkamiBrush.fbx` 是否带动画；无则画笔静态跟随 | ⚠️ 需迁移后确认 |

---

## 五、修改顺序与授权

1. 先写本计划文档 ✅（当前步骤）
2. **等你授权后**，按顺序改：`BrushGameManager.cs` → `BrushGestureHandler.cs` → `SlashAction.cs`（若需要）
3. 资源迁移（`OkamiBrush.fbx`、炸弹/树 prefab、纸纹理）需你在 Unity Editor 用 **Export/Import Package** 完成，与代码改动并行
4. 场景手工配置（画板、brushCamera、Layer、材质）由你按文档操作或我出详细步骤

**未经你的明确授权，我不会修改任何现有代码。**

---

## 六、性能/GC 优化项（详细修改方案）

> 目标文件均为当前项目 `Assets/Scripts/BrushSystem/` 下脚本。标注「✅ 已解决」的是迁移时已顺手改进、无需再动的；其余待授权后实施。改完 `Point` 后（6.1），`Point` 参数会按值复制，但仅 12 字节，可忽略。
>
> **实施状态**：6.1 / 6.3 / 6.4 / 6.5 / 6.7 已按本方案修改完成（`Point.cs`、`Geometry.cs`、`PointCloudRecognizer.cs`、`BrushGestureHandler.cs`、`BrushGameManager.cs`）。6.2 / 6.6 为可选未做；6.8 按表处理。

### 6.0 优先级总表

| 优先级 | 项 | 文件 | 一句话 |
|--------|-----|------|--------|
| 高 | 6.1 `Point` 改 struct | `PDollarGestureRecognizer/Point.cs` | 消除所有点对象堆分配 |
| 高 | 6.3 `CloudDistance` 复用 bool[] | `PDollarGestureRecognizer/PointCloudRecognizer.cs` | 消除识别时数组分配 |
| 高 | 6.4 `Geometry.Rotate` 复用缓冲 | `PDollarGestureRecognizer/Geometry.cs` | 消除 $Q 旋转搜索的数组分配 |
| 中 | 6.5 缓存 `trainingSet` 数组 | `BrushGestureHandler.cs` | 消除每次识别 ToArray |
| 中 | 6.7 缓存 `Camera.main` | `BrushGameManager.cs` / `BrushGestureHandler.cs` | 逐帧收益 |
| 低 | 6.2 / 6.6 / 6.8 | — | 微调，或合并进架构改造 |

### 6.1 `Point` 由 class 改为 struct（GC 最大头）

**现状**（`PDollarGestureRecognizer/Point.cs`）：
```csharp
public class Point
{
    public float X, Y;
    public int StrokeID;
    public Point(float x, float y, int strokeId) { this.X = x; this.Y = y; this.StrokeID = strokeId; }
}
```

**改法**：把 `class` 改成 `struct`，其余不变。

**备注**：
- 收益：`new Point()` 不再进托管堆；`List<Point>`、`Point[]` 的元素不再各自分配对象，只在容器扩容时分配数组。识别时 `Gesture` 构造从「3 个数组 + 2N+33 个对象」降到「3 个数组」，GC 尖峰大幅减小。
- 风险：struct 按值传递。已核查全部用法——`Gesture.Scale/TranslateTo/Resample`、`Geometry.Rotate`、`PointCloudRecognizer.CloudDistance`、`BrushGestureHandler.currentPoints.Add`、`GestureIO.ReadGesture`——都是值操作、无按引用修改 `Point` 的场景，改 struct 安全。
- 附带：`Gesture.Centroid` 返回 `new Point(...)`，改 struct 后该分配也消失。

### 6.2 `Gesture` 构造减少数组分配（可选）

**现状**（`PDollarGestureRecognizer/Gesture.cs` 构造）：
```csharp
this.Points = Scale(points);                            // 数组分配 1
this.Points = TranslateTo(Points, Centroid(Points));    // 数组分配 2 + 1 个 Point
this.Points = Resample(Points, SAMPLING_RESOLUTION);    // 数组分配 3
```

**改法**：6.1 后元素分配已消除，仅剩 3 次数组。若要进一步：把 `Scale` 的 min/max 扫描与 `Centroid` 的求和合并为一次遍历，`Scale`+`TranslateTo` 合成一步（只分配 1 个数组）。

**备注**：收益相对 6.1 小，优先级低；可只做 6.1。

### 6.3 `CloudDistance` 复用 `bool[]`

**现状**（`PointCloudRecognizer.cs`）：
```csharp
private static float CloudDistance(Point[] points1, Point[] points2, int startIndex)
{
    int n = points1.Length;
    bool[] matched = new bool[n];   // 每次调用都 new
    Array.Clear(matched, 0, n);
    ...
}
```

**改法**：加一个静态复用缓冲（resample 后 n 恒为 32）：
```csharp
private static readonly bool[] matchedBuffer = new bool[32];
private static float CloudDistance(Point[] points1, Point[] points2, int startIndex)
{
    int n = points1.Length;
    bool[] matched = matchedBuffer;
    Array.Clear(matched, 0, n);
    ...
}
```

**备注**：n 恒为 32，缓冲够用；识别是同步单线程，复用安全。

### 6.4 `Geometry.Rotate` 复用缓冲

**现状**（`Geometry.cs`）：
```csharp
public static Point[] Rotate(Point[] original, float radians)
{
    Point[] rotated = new Point[n];   // $Q 每个旋转角度都 new
    ...
    rotated[i] = new Point(rx, ry, original[i].StrokeID);
    ...
}
```
`PointCloudRecognizer.QDollarCloudMatch` 每个旋转角度都调一次 `Rotate`。

**改法**：改成写入调用方传入的缓冲：
```csharp
public static void Rotate(Point[] original, Point[] target, float radians)
{
    int n = original.Length;
    float cos = (float)Math.Cos(radians);
    float sin = (float)Math.Sin(radians);
    for (int i = 0; i < n; i++)
    {
        float rx = original[i].X * cos - original[i].Y * sin;
        float ry = original[i].X * sin + original[i].Y * cos;
        target[i].X = rx; target[i].Y = ry; target[i].StrokeID = original[i].StrokeID;
    }
}
```
`QDollarCloudMatch` 里预分配一个 `Point[] rotatedBuffer`（n=32）复用。

**备注**：$Q 旋转搜索是当前项目相对原版（$P）多出来的分配源，识别时约 `n/step` 次 `new Point[n]`。风险中：需保证 `rotatedBuffer` 生命周期覆盖整个 `Classify` 调用（作为 `Classify` 内局部数组传入，或静态复用）。

### 6.5 缓存 `trainingSet` 数组

**现状**（`BrushGestureHandler.cs`）：
```csharp
Result result = PointCloudRecognizer.Classify(candidate, trainingSet.ToArray());
```

**改法**：加字段 `private Gesture[] trainingArray;`，`Start` 加载完模板后 `trainingArray = trainingSet.ToArray();`，识别时 `Classify(candidate, trainingArray)`。

**备注**：`AddTrainingGesture` 增加模板后需刷新 `trainingArray`（当前 Demo 不动态加模板，只刷一次即可）。

### 6.6 `currentPoints.ToArray()` 优化（低优先）

**现状**：`lastRecordedPoints = currentPoints.ToArray();`

**备注**：6.1 后单次识别只分配一个约 2.4KB 的数组，可接受。若要彻底，把 `currentPoints` 换成定长 `Point[]` + 计数；改动大，Demo 阶段不必做。

### 6.7 缓存 `Camera.main`

**现状**：`BrushGameManager.LateUpdate` / `ClampPosition`、`BrushGestureHandler.Update` 每帧多次 `Camera.main`。

**改法**：加字段 `private Camera mainCamera;`，`Start` 赋值 `mainCamera = Camera.main;`，替换所有 `Camera.main`；`ClampPosition` 改为实例方法直接用 `mainCamera`。

**备注**：`Camera.main` 内部是 FindObjectWithTag（会因物体创建/销毁失效重查），缓存引用更快。相机可能重建时需刷新——`mainCamera == null` 或 `mainCamera.gameObject == null` 时重取。`BrushGameManager` 与 `BrushGestureHandler` 各自缓存一份。

### 6.8 低优先级 / 已解决项

| 项 | 状态 |
|----|------|
| `FindObjectOfType<Demo>()` | ✅ 已解决（当前用 `GetComponent<BrushGestureHandler>` 缓存） |
| `SetVertexCount` 旧 API | ✅ 已解决（当前用 `positionCount`） |
| `using UnityEditor;` | ✅ 已解决（当前 `SaveLastGestureTemplate` 用 `#if UNITY_EDITOR` 包裹） |
| `isDrawing` 公开字段 | ✅ 已解决（当前 `IsDrawing` 属性） |
| TryRecognize 重复代码 | ✅ 已解决（当前 `ClearLines()` 复用） |
| Cinemachine 震屏 | ✅ 已解决（当前 DOTween `CameraShake`） |
| 职责拆分 | ✅ 已解决（Handler / Dispatch / Actions） |
| `Input.GetAxis` / `SetFloat` 字符串 | ⏸ 当前 `brushAnimator` 为空不执行，迁入画笔动画时再改 |
| z=10 魔法数字 | ⏸ 提为字段 `lineDepth`（低优先） |
| 线条/炸弹对象池 | ⏸ 可选，Demo 阶段影响小 |
| namespace | ⏸ 与《综合方案》架构改造合并 |

### 6.9 2026-08-22：导入 Bomb 资源的兼容性处理

本次导入的 `BombPrefab` 是来源项目的原始预制体，不能直接保留其 `CinemachineImpulseSource` 和 `Universal Render Pipeline/Toon` 依赖。已完成以下处理：

| 对象 | 已处理项 | 结果 |
|---|---|---|
| `Assets/Scripts/BombScript.cs` | 移除 `using Cinemachine` 与 `CinemachineImpulseSource`，爆炸时改调 `CameraShake.Shake()` | 不需要安装 Cinemachine；等待使用 `WaitForSecondsRealtime`，绘制暂停期间也安全 |
| `Assets/Prefabs/BombPrefab.prefab` | 移除遗留的 `CinemachineImpulseSource` 序列化组件 | Inspector 不会再显示 Missing Script；保留 `BombScript`、爆炸粒子、刚体和 Animator |
| `bombMaterial 1.mat` | 改为项目已验证的 URP Lit Shader，继续使用 `BombTexture.png` 作为 Base Map | 不再调用不兼容的 Okami Toon Shader |
| `MainScene/BrushActions/BombAction` | 修复为指向 `Assets/Prefabs/BombPrefab.prefab` | 手势 `Bomb` 生成的是当前导入且引用完整的预制体 |
| `Assets/Art/Shaders/Okami/Toon` | 删除未被使用、与 URP 14 不兼容的 Toon Shader 源码 | 消除 `viewDirWS` 的 Shader 编译错误 |

编辑器重新完成脚本编译后，执行一次 Play Mode 验收：画出 `Bomb` 手势，确认炸弹生成，约 2 秒后生成 `ExplosionParticle`、触发 DOTween 震屏并销毁自身。若粒子材质还有单独的 Shader 报错，再按该报错逐个替换为 `Universal Render Pipeline/Particles/Unlit`；不要重新导入本次已移除的 Toon Shader。
