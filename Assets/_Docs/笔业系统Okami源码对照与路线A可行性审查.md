# 笔业系统 Okami 源码对照与路线 A 可行性审查

> 审查日期：2026-08-20  
> 源项目：`D:\project\Okami-Celestial-Brush-master`  
> 目标项目：`D:\project\华迪杯`  
> 对照范围：源项目 `Assets/Scripts/`、`Assets/PDollar/Scripts/`、`Assets/Scenes/SampleScene.unity`、预制体/资源，以及当前项目 `Assets/Scripts/BrushSystem/` 与 `Assets/Scenes/MainScene.unity`。

---

## 一、结论

**路线 A 的核心思路可行，但当前不能按既有文档原样落地。**

可保留的思路是：绘制状态独立、主世界隐藏、画板倾斜、线条与画笔分层渲染、手势识别后再分派动作。该设计确实来自 Okami 源项目，能够解决单相机下 LineRenderer 被地面深度遮挡的问题。

需要修正的关键点是：源项目和目标项目均为 Unity 2022.3 / URP，不存在“从 Unity 2019 Built-in 迁移到 URP”的前提。源项目实际使用的是 **一个 Base Camera 加两个 Overlay Camera 的 URP Camera Stack**，而非仅以 `Camera.depth` 排序的多台独立相机。因此目标项目也应按 URP Camera Stack 配置；只创建独立相机并设置 depth，无法保证在 URP 中获得源项目的叠加结果。

当前状态应表述为：**基础手势 Demo 已移植；路线 A 的部分代码已写入但场景、Layer、相机栈、资源和动作链均未完成，尚不可验收。**

---

## 二、源项目事实核验

### 2.1 运行环境

| 项目 | Unity 版本 | URP 版本 | 结论 |
|---|---:|---:|---|
| Okami 源项目 | 2022.3.53f1c1 | 14.0.11 | 已使用 URP |
| 当前项目 | 2022.3.62f3c1 | 14.0.12 | 与源项目兼容 |

因此，资源迁移的主要风险不是渲染管线大版本切换，而是源资产的 Shader、Cinemachine 组件及项目内引用 GUID 无法直接复用。

### 2.2 原版真实架构

源项目 `GameManager` 与 `Demo` 形成如下链路：

```text
C 键
  -> GameManager.SetDrawingMode(state)
      -> 暂停时间、禁用 Cinemachine FreeLook、隐藏 Default/Interactables
      -> 显示画板并做 90° <-> 60° 倾斜动画
      -> 调整 Volume 和画板材质 SepiaAmount
      -> 启用 BrushObjectCamera
  -> Demo.Update 收集鼠标点并实例化 LineRenderer
  -> 松开 C 后 Demo.TryRecognize()
      -> $P 识别
      -> cherrybomb：生成 BombPrefab
      -> line / horizontal line：SphereCast，命中 Cuttable 后调用 TreeScript.Slash()
```

相机结构不是“四台完全独立相机”：

| 相机 | Layer Mask | URP 角色 | 源项目用途 |
|---|---:|---|---|
| Main Camera | 世界层 | Base | 世界、后处理、Cinemachine |
| BrushStrokeCamera | `BrushLine`（第 8 层） | Overlay | 只绘制笔迹，不受地面遮挡 |
| BrushObjectCamera | `BrushObject`（第 10 层） | Overlay | 只绘制笔模型 |

两个 Overlay Camera 都由 Main Camera 的 `UniversalAdditionalCameraData.m_Cameras` 管理，且关闭后处理。这是路线 A 最应复刻的部分。

### 2.3 原版资源与行为依赖

| 原版功能 | 直接依赖 | 目标项目当前状态 |
|---|---|---|
| 画板 | Main Camera 子物体的 Plane，局部位置 `z=0.55`；Renderer 开关与旋转动画 | 缺失 |
| 笔迹 | `GustureLine.prefab` + `BrushLine` Layer + Overlay Camera | 预制体已存在；Layer/相机缺失 |
| 画笔 | `OkamiBrush.fbx`、纹理、Animator、`BrushObject` Layer | 缺失 |
| 炸弹 | `BombPrefab`、`BombScript`、Explosion Particle、Cinemachine Impulse | 缺失 |
| 树切割 | `OkamiTree.prefab`、`Cuttable` Tag、`TreeScript`、Rigidbody、粒子 | 缺失 |
| 手势模板 | `cherrybomb`、`horizontal_line`、`line` XML | 三份模板已迁移 |

---

## 三、当前移植与源项目的对照

| 模块 | 当前实现 | 与原版的关系 | 评估 |
|---|---|---|---|
| 绘制开关 | `BrushGameManager` 监听 C 键，暂停时间、解锁鼠标、调用识别 | 正确替代 `GameManager.SetDrawingMode` | 可用，但路线 A 配置未绑定 |
| 玩家控制 | `PlayerControl.SetCanPlay(false)` 替代原 `freeLook.enabled = false` | 更符合当前项目架构 | 可行；当前 `CameraController` 也以 `iscanplay` 作为输入前置条件 |
| 手势采集 | `BrushGestureHandler` | 已从原 `Demo` 拆分 | 可行 |
| 手势算法 | 当前已由 $P 改为带旋转补偿的 $Q，并做 struct/缓冲优化 | 不是“零修改移植” | 需实测三份模板的准确率后决定保留或回退 $P |
| 模板名称 | 当前 `GestureIO` 保留 `_` | 修复了原版 `horizontal_line -> horizontal line` 的转换问题 | 正确 |
| 动作分派 | `BrushGestureDispatch` + `IBrushAction` | 比原 `Demo` 中硬编码分支更易扩展 | 设计更好，但场景绑定错误 |
| 震屏 | DOTween `DOShakePosition` | 替代原 Cinemachine Impulse | 可行，但表现不完全等价 |
| 斩击 | `ISlashable` 接口 | 替代原 `Cuttable` + `TreeScript.Slash()` | 可行；需写适配器或迁移树逻辑 |
| 画板/相机 | 增加了 `drawingBoard`、`brushCamera`、`worldLayersToHide` 字段 | 仅覆盖原架构的一部分 | 未完成；缺少 Stroke Camera 与 URP Stack 管理 |

---

## 四、当前方案的阻断项

### P0：场景绑定与识别结果不一致

`MainScene` 的绑定名为 `Bomb`、`Line`、`Horizontal_line`，而 XML 识别结果为 `cherrybomb`、`line`、`horizontal_line`。`BrushGestureDispatch` 使用大小写敏感的字符串完全匹配，且三个绑定的 UnityEvent 均为空。

结果：识别成功只会调用硬编码的 `CameraShake` 并设置剧情 Flag，**不会执行炸弹或斩击**。

### P0：路线 A 的基础 Layer 未创建

当前 `TagManager.asset` 没有 `BrushLine`、`Interactables`、`BrushObject`。`BrushGestureHandler` 会把 `LayerMask.NameToLayer("BrushLine")` 的结果保持为 `-1`，新笔迹继续处于预制体的 Default 层；原版“专用相机隔离笔迹”的前提不成立。

### P0：新增字段尚未序列化到场景

`BrushGameManager` 已将原 `worldLayerMask` 改为 `worldLayersToHide`，并添加 `drawingBoard`、`brushCamera` 等字段；但 `MainScene` 仍保存旧字段。因此运行时新字段使用默认值：画板/专用相机为空、世界遮罩为 0，路线 A 代码不会产生预期效果。

### P1：相机配置方案需要改成 URP Stack

现有文档中“专用相机 depth 更高”的描述不够准确。目标实现应：

1. 将主相机设为 Base Camera；
2. 创建 BrushStrokeCamera 与 BrushObjectCamera，均设为 Overlay；
3. 加入主相机 Camera Stack，顺序为 Stroke 后 Object；
4. Overlay Camera 分别只渲染 `BrushLine` / `BrushObject`，关闭后处理；
5. 进入与退出绘制时仅控制需要延迟显示的对象，不破坏 Stack 配置。

### P1：画板退出动画当前不可见

当前退出流程先对画板启动旋转 Tween，紧接着 `SetActive(false)`。对象当帧停用，90° 回正动画不会呈现。应在 Tween 完成后再隐藏，或保持 Renderer 开关与原版一致。

### P1：原版动作预制体不可直接复制即用

`BombPrefab`、`OkamiTree.prefab` 及其子粒子/材质引用了原项目 GUID、Cinemachine Impulse 和多份专用材质。将 prefab 文件直接复制到目标项目会造成引用缺失或材质异常。应采用 Unity Export/Import Package，或只迁移模型/贴图后在目标项目重建预制体和 URP 材质。

---

## 五、推荐实施方案

### 阶段 1：先让基础动作闭环（必须）

1. 在 `MainScene/Manager/BrushSystem` 将绑定名改为全小写：`cherrybomb`、`line`、`horizontal_line`。
2. 为各 binding 绑定实际的 `BombAction.Execute` / `SlashAction.Execute`；未配置资源时应给出明确日志，避免静默失败。
3. 创建 `BrushLine`、`Interactables`、`BrushObject` Layer，并将场景配置保存，使新增字段完成序列化。
4. 新增或迁移一个 `ISlashable` 实现；若复用原 `TreeScript`，使用 `SlashableTree` 适配器转调 `TreeScript.Slash()`，避免动作系统直接依赖 Okami 类。

**验收标准：** 识别三个手势后，可在 Console 验证正确类别和动作分派；炸弹、斩击即使暂用占位预制体，也必须有可观察结果。

### 阶段 2：按原版复刻视觉架构（路线 A）

1. 在主相机下建立画板 Plane：局部位置约 `(0, 0, 0.55)`，初始局部旋转 `(90, 180, 0)`。
2. 在 URP 中配置 Base + 两个 Overlay 的 Camera Stack，不以 `Camera.depth` 替代。
3. 将 LineRenderer 实例置于 `BrushLine` 层，画笔模型置于 `BrushObject` 层。
4. 将画板显示与旋转解耦：进入时显示后转至 60°；退出时先回到 90°，Tween 完成后隐藏。
5. 以现有 Volume 保持墨色氛围；不需要复刻原版 `SepiaAmount` Shader 属性。画板改用 URP Unlit 材质，并按需要配置 `ZWrite Off` / `ZTest Always`。

**验收标准：** 低头或面对任意场景网格时，笔迹稳定显示；画笔、笔迹、世界的渲染互不遮挡；进入/退出绘制不影响主相机的世界恢复。

### 阶段 3：资源迁移与体验对齐（可选）

- 从源项目迁移 `OkamiBrush.fbx`、贴图、`bg-paper-texture.jpg`；在目标项目创建新 URP 材质。
- 重建 Bomb 与 Tree 预制体，不复制源项目的 Cinemachine 依赖；以当前 DOTween 震屏和目标项目粒子替代。
- 对每类手势至少录制 3–5 个模板，并比较当前 $Q 与源 $P 的识别结果。若 $Q 的分数阈值不稳定，应先回退到来源明确的 $P，再单独评估算法升级。

---

## 六、最终判断

| 判断项 | 结果 |
|---|---|
| 路线 A 的产品目标（画板、遮挡修复、画笔独立渲染） | **可行** |
| 当前路线 A 代码是否足以完成目标 | **否**，缺少 Camera Stack、场景绑定和资源链 |
| 当前基础 Demo 是否可作为继续开发的底座 | **可以**，但先修复 P0 动作分派 |
| 是否应直接复制 Okami prefab / shader | **不建议**，应导入资源后重建引用与 URP 材质 |
| 是否应继续使用“源项目是 2019 Built-in”的假设 | **否**，源码明确为 Unity 2022.3 + URP |

建议按“动作闭环 → URP Camera Stack → 资源迁移”的顺序推进。这样每一阶段都可独立运行和验收，避免把场景配置、资源兼容和玩法逻辑同时叠加，导致问题无法定位。
