# 当前项目复刻 Okami 毛笔、笔迹与镇纸：实施指南

> 适用工程：`D:\project\华迪杯`，目标场景 `Assets/Scenes/MainScene.unity`。  
> 参考工程：`D:\project\Okami-Celestial-Brush-master` 的 `Assets/Scenes/SampleScene.unity`、`Assets/Scripts/GameManager.cs`、`Assets/PDollar/Scripts/Demo.cs`。  
> 本文按当前工作区资源与 `MainScene` 绑定记录实施状态；文件引用已核对，Game 视图效果仍须在 Unity Play 模式验证。

## 1. 目标与现状

按住 `C`：先拍一帧世界快照，再显示绘画板、毛笔和镇纸；鼠标控制毛笔，按住左键产生墨迹。松开 `C`：退出绘制、识别手势、恢复正常视角。实现时沿用当前项目的 `BrushGameManager` / `BrushGestureHandler`，不再移植原项目的整套 `GameManager` / `Demo`。

| 部分 | 当前工程实况 | 本次需做什么 |
|---|---|---|
| 按 C、快照、画板倾斜 | `BrushGameManager` 已实现；`BrushSnapshotCamera`、`BrushSnapshotRT`、`DrawingBoard/PaperPlane` 已在 Player 预制体中；Player 资产里的 DrawingBoard 为 Inactive，但 MainScene 实例把它覆盖为 Active | 保留现有链路；单独核对画板非绘制时是否应显示，不重新造一套 |
| URP Camera Stack | 主相机已有两台 Overlay；MainScene 对主相机遮罩做了覆盖，实际已排除 `BrushLine` / `BrushObject` | 保持现状，不新建相机或重复改遮罩 |
| 毛笔 | MainScene 中已有 `BrushCusor > OkamiBrush`，`brushCursor`、`brushAnimator` 已绑定；运行效果须在 Game 视图复核 | 保留现有层级和绑定；可选调整运笔动画 |
| 笔迹 | MainScene 已改绑源工程 `DrawingPrefab.prefab`；仍沿用 `BrushGestureHandler`、`BrushLine` 层和原相机栈 | 核对导入的材质/纹理引用与 Play 效果，不重写绘制算法 |
| 镇纸 | `DrawingBoard` 已有 `PaperPlane` 和四条边框，尚无左右镇纸 | 如需镇纸，只在现有画板下加两个 Cube |
| 相机震动 | 当前脚本已有相机复位处理 | 不复制原项目的 Cinemachine Impulse；重点回归“震后不漂移” |

当前工作区的 `MainScene.unity` 有未提交场景覆盖（主相机遮罩 `3071`、Stroke 相机 Clear Depth）。正式实施前先检查 `git status` 并保留这些修改；不要覆盖式复制源项目场景或 Player 预制体。

## 2. 先确认已有基础链路

1. 在 Unity 打开 `MainScene`，展开 `Player/Main Camera`，确认有 `DrawingBoard/PaperPlane`、`BrushStrokeCamera`、`BrushObjectCamera`、`BrushSnapshotCamera`。当前 Player 预制体资产的 `DrawingBoard` 为 Inactive，但 MainScene 实例对它有 `Active = On` 覆盖；不要把资产值误当作场景最终值。`BrushObjectCamera`、`BrushSnapshotCamera` 初始为 Inactive，`BrushStrokeCamera` 可以常驻 Active。
2. 选中 `Player/Main Camera`：URP `Render Type = Base`，Camera Stack 的顺序为 `BrushStrokeCamera` → `BrushObjectCamera`。两台子相机的 `Render Type = Overlay`，Culling Mask 分别仅 `BrushLine`、仅 `BrushObject`，Post Processing 关闭。不要仅靠 Camera Depth 做叠加。
3. 在 Hierarchy 展开根对象 `Manager`，选中其子对象 `BrushSystem`。在 Inspector 的 **Brush Game Manager (Script)** 组件中核对 `Drawing Board`、`Brush Camera`、`Snapshot Camera`；在同一个对象的 **Brush Gesture Handler (Script)** 组件中核对 `Gesture Line Prefab`、`Drawing Surface`。这些引用目前已有，不要重新创建组件。
4. 先做一次基线测试：按住 C 应看到定格画板，左键在画板范围内应出线，松开 C 能恢复移动。若基线不通，先修复已有链路，再加毛笔和镇纸。

对应代码：[BrushGameManager.cs](../Scripts/BrushSystem/BrushGameManager.cs)、[BrushGestureHandler.cs](../Scripts/BrushSystem/BrushGestureHandler.cs)。

## 3. 不要重复创建的结构

`Player/Main Camera` 下已有 `DrawingBoard/PaperPlane`、`BrushStrokeCamera`、`BrushObjectCamera`、`BrushSnapshotCamera`；主相机的 URP Stack 已包含前两台 Overlay。`BrushSystem` 已绑定画板、物体相机、快照相机、笔迹预制体和绘制面。不要再创建第二套画板、线条相机、快照相机或输入脚本。

注意预制体与场景覆盖的区别：`Player.prefab` 的主相机基础 Culling Mask 是 `Everything`，但当前工作区的 `MainScene.unity` 对该 Camera 覆盖为 `3071`，已排除 `BrushLine`（第 10 层）和 `BrushObject`（第 12 层）；快照相机遮罩 `3063` 也已排除 `BrushBoard` / `BrushLine` / `BrushObject`。因此本次**不要求再改相机遮罩**。在 Unity 中选中 **MainScene 的 Player 实例**核对最终 Inspector 值；若该未提交覆盖被撤销，须重新检查此项。

## 4. 毛笔：核对 MainScene 已有的 FBX 与跟随节点

### 4.1 核对现有场景层级，不再放第二支毛笔

1. 打开 `Assets/Scenes/MainScene.unity`，在 Hierarchy 展开 `Player > Main Camera > BrushCusor`（当前对象确实拼作 `BrushCusor`）。这是 **MainScene 场景实例下已有的 GameObject**，不在 `Assets/Prefabs/MainScene/Player.prefab` 资产中；不要在 Player Prefab Mode 再建一个 `BrushCursor`。
2. 选中 `BrushCusor`，核对它初始 Inactive、Layer 为 `BrushObject`（第 12 层），Local Position `(0, 0, 0.4)`。其下已有 `Assets/Art/Models/Okami/OkamiBrush.fbx` 实例，局部 Position 约 `(0, 0.017, -0.017)`、Rotation X `-33.514`、Scale `(0.0235, 0.0235, 0.0235)`；模型及其渲染子物体已设为 `BrushObject`。只在 Game 视图确实显示异常时校准模型子物体，不动主相机或画板。
3. 模型实例上已有一个 Animator。不要再加相机、Collider、Rigidbody、第二支毛笔或第二个 Animator；若其它场景也要毛笔，再单独评估是否将现有场景节点迁入 Player 预制体，不能在当前场景并存两份。

最终层级只有：

```text
Player/Main Camera
├─ DrawingBoard/PaperPlane            （已存在）
├─ BrushStrokeCamera                  （已存在）
├─ BrushObjectCamera                  （已存在）
├─ BrushSnapshotCamera                （已存在）
└─ BrushCusor                          （MainScene 已有，初始 Inactive）
   └─ OkamiBrush                       （已有 FBX 的场景实例，带 Animator）
```

### 4.2 保留模型现有材质

`OkamiBrush.fbx` 的 ModelImporter 已启用材质导入，且没有外部材质重映射。模型拖进 Hierarchy 后若笔杆、笔毫在 Game 视图正常显示，**本节不需要任何操作**：不新建材质、不提取材质，也不重绑 MeshRenderer。

只有出现粉色、白模、缺失材质或透明部分明显错误时，才选中出问题的 MeshRenderer，核对它的具体 Material 槽和 FBX 的 `Materials` 导入页，针对该槽单独修复。现有 `Paint_Material` 系列被 `ChinaScene` 引用，不要为了毛笔外观修改它们。

### 4.3 绑定现有脚本并校准

1. 打开 `Assets/Scenes/MainScene.unity`。在 **Hierarchy** 展开根对象 `Manager`，单击其子对象 `BrushSystem`。Hierarchy 中没有名叫 `BrushGameManager` 的物体；这个名称是脚本类名。
2. 在右侧 **Inspector** 找到挂在 `BrushSystem` 上的 **Brush Game Manager (Script)** 组件。当前 MainScene 的 `Brush Cursor` 已绑定 Hierarchy 中名为 `BrushCusor` 的 **Transform**（注意现有拼写），`Brush Animator` 也已绑定模型上的 Animator；只核对引用不为 Missing。`Drawing Board`、`Brush Camera`、`Snapshot Camera` 三个现有字段不要动。
3. 进入 Play Mode，按住 C。该组件应启用 `BrushCusor`，并在 `LateUpdate()` 把它放到鼠标对应的相机前方 `0.4` 深度；移动鼠标检查跟随，松开 C 检查消失。实际显示效果仍待验证。
4. 如果模型被近裁剪面切掉、比例不对或离笔迹太远，先只检查 `OkamiBrush` 子物体的局部位置/旋转/缩放。`BrushObjectCamera` 在 Player 预制体资产中的 Near Clip 为 `0.3`，MainScene 实例已覆盖为 `0.05`；应以场景 Inspector 的最终值为准，不要再按旧值重复调相机。**不要移动 Main Camera、BrushObjectCamera 或 DrawingBoard 来迁就毛笔。**
5. 如确实调整了场景毛笔，只保存 MainScene；本节不要求修改 Player 预制体。再次打开 MainScene 核查 `brushCursor` 非空；毛笔的 Renderer 应只由已有的 `BrushObjectCamera` 显示。

### 4.4 原版运笔 Animator 与入场位移（按需补）

当前工作区已有 `Assets/Animations/BrushAnim/brushAnimController.controller` 和笔刷动画 Clip；MainScene 的模型 Animator 及 `BrushGameManager.brushAnimator` 也已绑定。**不要再导入一份 Controller/Clips，也不要再加第二个 Animator。**压笔动作在目标工程的 Game 视图中仍须验证。

1. 在 Project 打开当前 `brushAnimController.controller`，核对参数 `X`、`Y`、`isDrawing` 和各状态的 Motion。序列化文件中 `brush_idle` 状态仍指向一个在当前 `Assets/Animations/BrushAnim/` 中找不到对应 `.meta` 的 GUID；若 Inspector 显示该状态 Motion 为 Missing，需先确认实际使用路径，再针对该状态修复，不能宣称所有动画已正常播放。
2. 在 Hierarchy 选中当前模型实例的 Animator，核对 Controller 为上述资源、`Update Mode = Unscaled Time`、`Apply Root Motion = Off`；再选中 `Manager > BrushSystem`，核对 **Brush Game Manager (Script)** 的 `Brush Animator` 非空。进入 Play 后分别移动鼠标与按住/松开左键，观察 Animator 参数和笔头姿态是否变化；该运行效果目前**未验证**。
3. 若还要原版的 `0.3s` 弹出位移，**这一步才**在现有 `BrushCusor` 与 `OkamiBrush` 之间新增一个 `BrushAppearPivot`，初始局部坐标归零。动画 Controller 留在 `OkamiBrush`，入场 Tween 只驱动 `BrushAppearPivot`。随后在 `BrushGameManager.cs` 增加该 Pivot 引用：进入模式时从本地 Y `+0.17`（相对保存的基准位置）Tween 回基准位置，`SetUpdate(true)`；退出和销毁时 Kill Tween 并复位 Pivot。未做这段脚本修改前，不要预先创建空 Pivot。
4. 当前 `EnterDrawMode()` 将系统鼠标光标设为可见。若要只显示毛笔，改为 `Cursor.visible = false`，仍保持 `Cursor.lockState = None`；仅在确认绘制模式没有需要鼠标点击的 UI 后改动。

## 5. 笔迹：复用现有 LineRenderer 与识别器

### 5.1 核对绑定，不创建第二套输入

1. 在 `MainScene` 的 Hierarchy 展开 `Manager`，选中 `BrushSystem`；在 Inspector 的 **Brush Gesture Handler (Script)** 组件中，`Gesture Line Prefab` 当前已指向 `Assets/Prefabs/Okami/DrawingPrefab.prefab` 的 LineRenderer，`Drawing Surface` 仍指向 `Player > Main Camera > DrawingBoard > PaperPlane`。核对两项不为 Missing，不再重绑或新建组件。旧 `GustureLine.prefab` 留在项目中作回退，但当前场景不再引用它。
2. 保留 `BrushGestureHandler.cs`：左键按下实例化一条线，按住左键追加点，松开 C 识别并清线。不要复制原工程 `Demo.cs`，也不要再挂一个 LineRenderer 到毛笔模型上；毛笔与墨迹原本就是两条独立链路。
3. `BrushStrokeCamera` 已在主相机 Stack 中，Render Type 为 Overlay、Culling Mask 只含 `BrushLine`、Post Processing 关闭、Clear Depth 开启。MainScene 的主相机实际遮罩已排除 `BrushLine`。**这几项只核对，不新建或重复修改。**

### 5.2 已接入的 DrawingPrefab：只核对实际设置

已将源工程的 `DrawingPrefab.prefab` 放在目标工程现有 `Assets/Prefabs/Okami/` 目录，并在 MainScene 绑定其 LineRenderer。它只有一个 LineRenderer，不含源工程的 `Demo.cs` 或其他输入组件；`BrushGestureHandler.cs` 仍负责生成线、设置点和退出时清线。

1. 打开 `Assets/Prefabs/Okami/DrawingPrefab.prefab`，选中根物体，核对 Layer 为目标工程的 `BrushLine`（第 10 层）。源工程同名层在第 8 层，直接照搬数字会在目标工程落到 `Ground`；当前导入副本已改为第 10 层。运行时代码也会再次把克隆对象设为 `BrushLine`。
2. 在 **Line Renderer** 中核对 Materials 只有 `Assets/Art/Materials/Brush/Brush.mat` 一份，`Use World Space = On`、`Loop = Off`、`Alignment = View`、`Texture Mode = Tile`、`Width Multiplier = 3`、`Generate Lighting Data = Off`。`Cast Shadows` 已设为 Off，`Light Probes` 也是 Off；后者不是 `Receive Shadows`，不必为 Inspector 中未显示的 Receive Shadows 添加脚本。源预制体的 Sorting Layer 是源工程专有的 `Brush`（其 ID 在目标工程不存在）；当前导入副本已沿用目标旧笔迹的 `UI` / `Order in Layer = 10`，不要在目标工程新建第二个 Sorting Layer。
3. 预制体自带的两个初始点会被 `BrushGestureHandler.cs` 在运行时重写，不手工修改 Position Count。新预制体的 `Width Multiplier = 3`，旧 `GustureLine` 为 `1`，两者宽度曲线也不同；先在 Game 视图画短线和长线，确认宽度与重复纹理效果，再决定是否调 `Width Multiplier`。不要通过改 `ScreenToWorldPoint(..., 10)` 或移动相机来校准线宽。

### 5.3 已导入的原材质与纹理：核对依赖，不再手工建 Graph

本次已按源资源的 GUID 导入 `Assets/Art/Materials/Brush/Brush.mat`、`Assets/Art/Shaders/Brush Shader.shadergraph`、`Assets/Art/Images/brushTexture.png`、`brushTexture_light.png`。Shader Graph 还引用 `brushTexture2.psd` 作为属性默认纹理，也已放在同一个 Images 目录。`Brush.mat` 中实际覆盖了两张 PNG，并保留源工程的叠加强度、UV 缩放参数；不再创建 `BrushInkLine.shadergraph` 或改动旧 `GestureLineMat`。

1. 在 Project 中选中 `DrawingPrefab.prefab`，确认 Line Renderer 的 Material 不是 Missing；再打开 `Brush.mat`，确认 Shader 指向 `Brush Shader.shadergraph`，两张纹理槽不为 Missing。若 Shader Graph 导入报错或线呈粉色，先检查这五个依赖资源及 Console，不要复制源 `Demo.cs`、主相机或源场景。
2. 在 Play 模式按住 C，于纸内分别画短线和长线。当前 `Texture Mode = Tile` 与源预制体一致；若出现重复印章感、接缝或线宽过大，先只调 `DrawingPrefab` 的 Texture Mode / Width Multiplier 并逐项对比 Game 视图。当前材质效果**尚未在目标工程 Play 模式验证**，不能仅凭静态引用判定外观正确。
3. 若导入 Shader 在目标 URP 下不能正常显示，可临时把 MainScene 的 `Gesture Line Prefab` 绑回仍保留的 `Assets/Prefabs/Okami/GustureLine.prefab` 作为回退；确认问题后再处理原 Graph。不要让两个预制体同时参与同一笔输入。

### 5.4 运行时验收

1. 按住 C，在纸中央按住左键画直线与圆。运行时 Hierarchy 应出现 `DrawingPrefab(Clone)`；选中它核对 Layer 为 `BrushLine`、LineRenderer 的 Position Count 持续增加。
2. 将鼠标移出 PaperPlane 再按左键，不应产生有效采样。`drawingSurface` 当前只检测纸面平面边界，不检测镇纸的物理遮挡；镇纸压在纸内时，笔迹仍可能叠在镇纸上。
3. 松开 C 后线条应被识别流程清除；多次进出不应留下 `DrawingPrefab(Clone)`。线条位置使用主相机 `ScreenToWorldPoint(mouseX, mouseY, 10)`，由独立 Overlay 画在同一屏幕坐标上；不要为了“贴纸”直接把这个深度改成 `0.55`。

## 6. 镇纸：直接在现有 DrawingBoard 下加两个 Cube

### 6.1 创建与放置

1. 打开 `Player.prefab` 的 Prefab Mode，找到现有 `Main Camera/DrawingBoard/PaperPlane`。Player 资产中的 DrawingBoard 已是 Inactive；编辑时可临时启用，完成后恢复。另须注意 MainScene 实例当前有 `Active = On` 覆盖，Prefab Mode 的开关不会自动消除该场景覆盖。
2. 右键 `DrawingBoard > 3D Object > Cube`，命名 `LeftPaperweight`；再创建一个 `RightPaperweight`。**两个 Cube 与 PaperPlane 同级**。不要创建新的 `Scenery` 容器、第二张纸、木底座、脚本或专用相机；这次只复刻用户看到的方块镇纸。
3. 当前 PaperPlane 是默认 Unity Plane，局部 Scale `(0.113, 1, 0.064)`，所以纸面在 DrawingBoard 局部坐标约为 X `[-0.565, 0.565]`、Z `[-0.32, 0.32]`。两个镇纸作为 DrawingBoard 的直接子物体，**不继承 PaperPlane 的缩放**。可先填下表，然后在 Game 视图按实际外观微调：

| 对象 | Local Position 起始值 | Local Rotation | Local Scale 起始值 |
|---|---|---|---|
| LeftPaperweight | `(-0.43, 0.035, -0.25)` | `(0, 0, 0)` | `(0.12, 0.07, 0.10)` |
| RightPaperweight | `(0.43, 0.035, -0.25)` | `(0, 0, 0)` | `(0.12, 0.07, 0.10)` |

`+Y` 是纸面的可见侧；底面在纸面附近。`-Z` 对应当前画板的上沿。若 Scene 视图里看不到方块，先检查是否在纸背面，不要移动主相机。

### 6.2 图层、材质、组件

1. 两个 Cube 的 Layer 都设为 `BrushBoard`（当前项目第 3 层），不设为 `BrushObject` 或 `BrushLine`。MainScene 的主相机包含 BrushBoard；已有 `BrushSnapshotCamera` 遮罩排除 BrushBoard，所以镇纸不会出现在拍摄的世界快照中。
2. 当前 `Assets/Art/Materials/Brush/Dark.mat` 已存在，是不透明的 URP Lit 黑色材质（Metallic `0`、Smoothness `0.5`），可先让两个 Cube 的 MeshRenderer 共用它；不要另建 `PaperweightDark.mat`。如 Game 视图确实需要调亮或降低光滑度，先核对该材质是否被别处引用，再决定是调整它还是单独建镇纸材质。不修改被 ChinaScene 使用的 `Paint_Material` 系列。
3. Cube 默认自带 BoxCollider；镇纸不参与碰撞或交互，直接在两个 Cube 上 `Remove Component > Box Collider`。不添加 Rigidbody、Animator 或脚本。
4. 确认两个 Cube 自身 Active，Player 预制体资产中的 `DrawingBoard` 父节点恢复 Inactive。现有 `BrushGameManager` 已负责：进入绘画激活 DrawingBoard 并旋转到 `(60, 180, 0)`，退出时回到 `(90, 180, 0)` 后关闭；两个镇纸会自动跟随，无需新字段或 `SetActive` 代码。但 MainScene 实例目前把 DrawingBoard 覆盖为 Active，需在非绘制状态实测是否露出；如确实露出，再在 MainScene 的 Player 实例上移除该 Active 覆盖，不要误改绘制脚本。

### 6.3 验收

1. 进入 Play Mode，检查正常视角是否看到镇纸；若看到，先处理上一节提到的 MainScene `DrawingBoard` Active 覆盖。按住 C 后，两块深色方块应与纸一起出现、倾斜；松开后应一起消失。此运行效果尚未验证。
2. 连续两次按 C，快照画面中不应“印”上镇纸。若出现，检查镇纸 Layer 是否误设为 Default，或快照相机 Culling Mask 是否被场景覆盖。
3. 在镇纸附近绘制，当前笔迹是 Overlay，可能画在镇纸表面之上。这是现有 `drawingSurface` 只按纸面边界采样的结果；要禁止这块区域绘画，需要后续单独设计屏幕禁画区，不要通过增加无用 Collider 来碰运气。

## 7. 分阶段验收与排错

按下面顺序测试，每阶段通过后再做下一阶段；不要一次把材质、动画、相机、镇纸同时改完。

| 阶段 | 操作 | 通过标准 | 常见问题定位 |
|---|---|---|---|
| A：基线 | 不加模型，按住/松开 C | 快照、画板、笔迹和退出正常 | 检查 `BrushSystem` 四个关键引用与 Console |
| B：图层 | 核对 MainScene 中主相机的有效遮罩与已有 Stack | 线只由 Stroke Overlay 绘制；无重影 | 检查场景覆盖的 Mask、Stack、Overlay Mask、Clear Depth |
| C：毛笔 | 使用现有 `BrushCusor`，移动鼠标 | 毛笔随鼠标且不被切边；松开消失 | 检查 `brushCursor`、子物体图层、材质、近裁剪面 |
| D：笔迹样式 | 在纸内画横线、圆 | 线清晰、与鼠标对齐、无阴影；纸外不画 | 检查 LineRenderer、材质、`drawingSurface`、相机 FOV |
| E：镇纸 | 加左右方块，反复进出 | 随画板同步出现/消失，不进快照、不挡墨迹 | 检查父子层级、Layer、可见面与局部尺寸 |
| F：动画与回归 | 快速点 C、长按 C、连续识别多次 | 不留毛笔/镇纸/旧线；镜头震后回原位 | 检查 Tween Kill、快照取消逻辑、CameraShake 复位 |

额外回归：在进入/退出绘制前后记录主相机 `localPosition`，多次有效手势震屏后应回到玩家相机的初始局部位置；切换 NPC 交互、对话、场景后也不应偏移。现有 `CameraShake`、`PlayerCameraController` 的本地修复不要被源工程代码覆盖。手势动作是否触发属于另一条链：场景中当前绑定名含 `Bomb`，而模板名是 `cherrybomb`；如果验收“炸弹动作”而非仅验收视觉，需要另行修正该绑定，不能把它误判成毛笔/笔迹失效。

## 8. 本次笔迹预制体切换：已改动文件及影响

| 文件/资源 | 当前改动 | 潜在影响 / 待验项 |
|---|---|---|
| `Assets/Scenes/MainScene.unity` | `BrushGestureHandler.gestureLinePrefab` 已从 `GustureLine` 改绑 `DrawingPrefab` 的 LineRenderer；画板、相机、动画绑定不动 | 仅 MainScene 的场景绑定切换；进入 Play 后须确认线能生成、识别退出能清理 |
| `Assets/Prefabs/Okami/DrawingPrefab.prefab` | 导入源预制体；Layer 从源工程第 8 层改成目标 `BrushLine` 第 10 层，Sorting Layer 改用目标已有的 `UI` / Order `10`，`Cast Shadows` 设为 Off；其余 LineRenderer 参数沿用源资源 | 宽度倍率 `3`、`Texture Mode = Tile` 可能比旧线更粗或产生重复纹理；Game 视图尚未验证 |
| `Assets/Art/Materials/Brush/Brush.mat`、`Assets/Art/Shaders/Brush Shader.shadergraph` | 保留源资源及 GUID，作为新预制体的材质与 Shader | Unity 导入、Shader Graph 编译及 URP 下外观尚未验证；若粉色先查 Console 和引用 |
| `Assets/Art/Images/brushTexture.png`、`brushTexture_light.png`、`brushTexture2.psd` | 保留源纹理及 GUID；前两张是材质覆盖值，PSD 是 Graph 默认纹理引用 | 缺任一依赖可能导致材质/Graph 引用丢失；不需要另建纹理或材质 |
| `Assets/Prefabs/Okami/GustureLine.prefab`、`GestureLineMat.mat` | 本次未删除、未作为新笔迹的依赖，保留作回退 | 回退时只改 `Gesture Line Prefab` 一处引用，勿同时生成两种笔迹 |
| `BrushGestureHandler.cs`、`BrushGameManager.cs`、`Player.prefab` | 本次切换不修改这些脚本或预制体；沿用现有输入、相机与画板 | 其他未提交改动属于工作区现状，勿用源工程脚本覆盖 |

本次只切换笔迹外观链路，不新增相机、输入脚本、画板或镇纸。先按 5.4 在 Unity Play 模式验收；若新 Graph 不兼容，可按 5.3 第 3 步回退到旧笔迹预制体。
