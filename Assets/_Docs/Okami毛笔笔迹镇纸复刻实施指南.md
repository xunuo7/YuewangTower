# 当前项目复刻 Okami 毛笔、笔迹与镇纸：实施指南

> 适用工程：`D:\project\华迪杯`，目标场景 `Assets/Scenes/MainScene.unity`。  
> 参考工程：`D:\project\Okami-Celestial-Brush-master` 的 `Assets/Scenes/SampleScene.unity`、`Assets/Scripts/GameManager.cs`、`Assets/PDollar/Scripts/Demo.cs`。  
> 本文是实施文档，**没有直接修改场景或功能代码**。以当前工程的实际配置为准；较早的“路线 A”文档中关于“相机栈尚未建立”等描述已经过时。

## 1. 目标与现状

按住 `C`：先拍一帧世界快照，再显示绘画板、毛笔和镇纸；鼠标控制毛笔，按住左键产生墨迹。松开 `C`：退出绘制、识别手势、恢复正常视角。实现时沿用当前项目的 `BrushGameManager` / `BrushGestureHandler`，不再移植原项目的整套 `GameManager` / `Demo`。

| 部分 | 当前工程实况 | 本次需做什么 |
|---|---|---|
| 按 C、快照、画板倾斜 | `BrushGameManager` 已实现；`BrushSnapshotCamera`、`BrushSnapshotRT`、`DrawingBoard/PaperPlane` 已在 Player 预制体中 | 保留，先验证；不重新造一套 |
| URP Camera Stack | 主相机已有 `BrushStrokeCamera` 与 `BrushObjectCamera` 两台 Overlay，相机遮罩分别是 `BrushLine` 和 `BrushObject` | 核对主相机遮罩，避免重复渲染 |
| 毛笔 | `OkamiBrush.fbx` 和贴图已存在，但 MainScene 的 `brushCursor`、`brushAnimator` 均为空 | 创建毛笔层级、材质、绑定；可选补动画 |
| 笔迹 | `GustureLine.prefab`、`BrushGestureHandler`、`BrushLine` 层已存在 | 修正材质/宽度/遮罩并验收，非重新写绘制算法 |
| 镇纸 | `DrawingBoard` 目前只有 `PaperPlane` | 在画板下创建静态模型；随画板显隐和倾斜 |
| 相机震动 | 本地已有相机复位修复，尚有未提交的代码修改 | 不复制原项目的 Cinemachine Impulse；重点回归“震后不漂移” |

当前工作区已有未提交修改（相机复位相关脚本及 Unity 布局文件）。正式实施前先检查 `git status`，保留这些修改；不要用覆盖式复制源项目脚本、场景或 Player 预制体。

## 2. 先确认已有基础链路

1. 在 Unity 打开 `MainScene`，展开 `Player/Main Camera`，确认有 `DrawingBoard/PaperPlane`、`BrushStrokeCamera`、`BrushObjectCamera`、`BrushSnapshotCamera`。`DrawingBoard`、`BrushObjectCamera`、`BrushSnapshotCamera` 初始应为 Inactive；`BrushStrokeCamera` 可以常驻 Active。
2. 选中 `Player/Main Camera`：URP `Render Type = Base`，Camera Stack 的顺序为 `BrushStrokeCamera` → `BrushObjectCamera`。两台子相机的 `Render Type = Overlay`，Culling Mask 分别仅 `BrushLine`、仅 `BrushObject`，Post Processing 关闭。不要仅靠 Camera Depth 做叠加。
3. 选中 `Manager/BrushSystem`：`Drawing Board` 绑定 `DrawingBoard`，`Brush Camera` 绑定 `BrushObjectCamera`，`Snapshot Camera` 绑定 `BrushSnapshotCamera`；`BrushGestureHandler` 的 `Gesture Line Prefab` 绑定 `GustureLine` 的 LineRenderer，`Drawing Surface` 绑定 `PaperPlane`。上述引用目前在场景中已有，但修改预制体后仍需复核。
4. 先做一次基线测试：按住 C 应看到定格画板，左键在画板范围内应出线，松开 C 能恢复移动。若基线不通，先修复已有链路，再加毛笔和镇纸。

对应代码：[BrushGameManager.cs](../Scripts/BrushSystem/BrushGameManager.cs)、[BrushGestureHandler.cs](../Scripts/BrushSystem/BrushGestureHandler.cs)。

## 3. 优先修正渲染图层

这是毛笔和笔迹稳定显示的前置步骤。当前 `Player` 预制体的主相机 Culling Mask 为 Everything，虽然两个 Overlay 相机已经按图层分工，主相机仍可能再次绘制 `BrushLine` / `BrushObject`，造成线条重影、深度遮挡或模型重复显示。

1. 在主相机的 `Culling Mask` 中**取消** `BrushLine`、`BrushObject`，**保留** `BrushBoard`、正常世界和需要的 UI 层。先不要改变其他世界层。
2. `BrushSnapshotCamera` 是独立向 `BrushSnapshotRT` 输出的 Base Camera，不加入主相机 Stack。检查其 Culling Mask：只包含应拍进定格画面的世界层；排除 `BrushBoard`、`BrushLine`、`BrushObject`，通常也排除 `UI`。它当前的序列化遮罩并不是严格的“纯世界层”，此项须在 Inspector 中复核。
3. `BrushStrokeCamera` 的 `Clear Depth` 保持启用，使墨迹不被世界/纸面深度挡住；`BrushObjectCamera` 同理。两台相机的位置、旋转应与主相机一致，且只在 Stack 中各出现一次。
4. 在 Game 视图测试：绘制时关闭 `BrushStrokeCamera`，墨迹应消失；重新启用后恢复。毛笔完成后也用同样办法验证 `BrushObjectCamera`。这比单看 Inspector 更能确认图层隔离有效。

**影响范围：** 主相机不再直接看见处于 `BrushLine` / `BrushObject` 的对象。因此这两个层只能用于笔迹与毛笔；若场景里有其他物体误用这些层，需先迁出。改动保存到 `Assets/Prefabs/MainScene/Player.prefab`，再保存 `MainScene`。

## 4. 复刻毛笔

### 4.1 创建层级

在 `Player/Main Camera` 下创建：

```text
Main Camera
└─ BrushCursor                    [BrushObject；运行时由脚本移动/显隐]
   └─ BrushVisualOffset           [BrushObject；仅做出场位移动画]
      └─ OkamiBrush               [从现有 OkamiBrush.fbx 拖入；整棵模型设 BrushObject]
```

`BrushCursor` 的 Transform 初始归零，Scale 为 `(1,1,1)`；`BrushVisualOffset` 也从零开始。模型的缩放、朝向只调最内层 `OkamiBrush`，不要通过移动主相机来修正毛笔位置。应用 `BrushObject` 图层时选择 **Yes, change children**，检查 FBX 内所有 MeshRenderer 的图层均已改变。`BrushCursor` 初始可保持 Active，由 `BrushGameManager.Awake()` 在运行时关闭；编辑时不要靠场景手动启停代替脚本绑定。

毛笔跟随代码已在 `BrushGameManager.LateUpdate()`：鼠标屏幕位置以约 `0.4` 的相机深度转世界坐标，`Lerp` 平滑移动，并限制到视口范围。先保持这个逻辑不变，通过模型子层级调整大小与姿态。`BrushObjectCamera` 近裁剪面当前约 `0.3`，若毛笔局部几何伸到近裁剪面以内，优先微调模型子节点的局部 Z/缩放；仍被切掉时再评估将该 Overlay 相机 Near Clip 调小，且核对投影与主相机的一致性。**不要改主相机的 Transform**。

### 4.2 设置材质

现有资源在 `Assets/Art/Models/Okami/`：`OkamiBrush.fbx`、`brushtextures.png`、`brushNormals.png`、`brushAlpha.png`。在 `Assets/Art/Materials/Brush/` 下为毛笔建立或复制专用 URP 材质，并在模型各 MeshRenderer 上检查材质槽，按实际网格分别配置 Albedo/Base Map、Normal Map、透明度。不要直接把原项目的自定义 Shader GUID 粘到目标材质里；当前几个 `Paint_Material` 的纹理槽为空，应在 Inspector 实际核对后再复用。

先让静态模型在 Game 视图清晰可见，再处理动画。推荐检查点：按住 C 后在画板前方看到毛笔；移动鼠标，毛笔不穿纸、不被世界物体挡住、不产生第二个重影；松开 C 后消失。

### 4.3 绑定与动画

在 `Manager/BrushSystem` 的 `BrushGameManager` 中，将 `Brush Cursor` 指向 `BrushCursor`。即使暂时没有 Animator，毛笔显隐和跟随也应先工作。

若要复刻原版“运笔姿态”，从源工程的 `Assets/Animation/brushAnimController.controller` 与整个 `Assets/Animation/BrushClips/` 导入动画资源。建议用 Unity 的 Export/Import Package 有选择地迁入，不覆盖目标工程已有的 FBX、材质、场景或脚本；导入后检查 Controller 中的动画片段引用是否完整。Animator 放在 `OkamiBrush` 模型层或与原动画路径匹配的节点，Controller 指向导入的 `brushAnimController`，`Update Mode = Unscaled Time`（绘画时 `Time.timeScale = 0`），`Apply Root Motion = Off`。再将该 Animator 绑定到 `Brush Animator`。现有代码会写入参数 `X`、`Y`、`isDrawing`；Controller 参数名必须完全一致。

如果动画片段因模型层级路径不匹配而不动，先保留静态毛笔并检查 Animation 窗口中的曲线路径，不要为了“让动画动起来”更改摄像机或笔迹位置。

### 4.4 可选：补原版的弹出效果

当前脚本只对毛笔调用 `SetActive`，没有原版 `DOLocalMoveY(...).From()` 的出场动画。若需要这段效果，仅修改 `BrushGameManager.cs`：

1. 新增序列化字段 `Transform brushVisualRoot`、`float brushAppearOffsetY = 0.17f`、`float brushAppearDuration = 0.3f`，以及私有 `Vector3 brushShownLocalPosition`、`Tween brushAppearTween`。
2. 在 `Awake()` 保存 `brushVisualRoot.localPosition` 为显示时基准位置；不要每次按 C 都从上一帧动画位置取基准。
3. 在 `EnterDrawMode()` 启用 `brushCursor` 后，先 `Kill(false)` 旧 Tween，设置 `brushVisualRoot.localPosition = brushShownLocalPosition + Vector3.up * brushAppearOffsetY`，再 `DOLocalMove(brushShownLocalPosition, brushAppearDuration).SetUpdate(true)`。
4. 在 `ExitDrawModeAndRecognize()` 隐藏毛笔前 Kill Tween、恢复 `brushShownLocalPosition`；在 `OnDestroy()` 也 Kill，避免切场景后悬挂 Tween。
5. `brushVisualRoot` 指向上面的 `BrushVisualOffset`，不要指向 Animator 正在写位移的骨骼/节点，避免两个系统抢同一 Transform。

当前项目进入绘制时设 `Cursor.visible = true`，所以会同时看见系统箭头和毛笔。若目标是原版的“只见毛笔”，可在确认绘画模式不需点 UI 后，把 `EnterDrawMode()` 中的光标可见性改为 `false`；仍保持 `Cursor.lockState = None`，否则鼠标不能自由绘画。此改动会影响绘画模式中的 UI 可用性，须单独测试。

## 5. 复刻墨迹

当前已经用 `BrushGestureHandler` 做了原版 `Demo` 的主要工作：左键按下实例化 `LineRenderer`，按住左键逐点设置 `positionCount` / `SetPosition`，松开 C 后识别并清除。无需复制源项目 `Demo.cs`，否则会出现两套输入与两套笔迹。

1. 打开 `Assets/Prefabs/Okami/GustureLine.prefab`。将根物体 Layer 设置为 `BrushLine`（代码实例化后也会设置一遍；在预制体中设置便于编辑器预览和排错）。`Use World Space = On`，`Loop = Off`。关闭 Cast Shadows、Receive Shadows；笔迹是屏幕叠加效果，不应在纸和世界上投影。
2. 先沿用 `Assets/Art/Materials/Brush/GestureLineMat.mat` 验证黑色线条。其当前不是原版 `Brush.mat` 的纹理笔触效果；想更接近原版，再从源项目导入 `Assets/Shaders/brushTexture.png` 与 `brushTexture_light.png`，用 URP Unlit/Shader Graph 制作透明笔触材质，接到 LineRenderer 材质槽。先确认纹理 Alpha 与材质透明设置，再调颜色和 UV；不要直接搬原版 Shader Graph 而不检查 URP 引用。
3. LineRenderer 的 Width Curve 当前约从 `0.095` 缩到 `0.05`（乘数 1）。先在实际 Game 视图分辨率下测试，若太细再小步调整；不要机械复制源工程的 `widthMultiplier = 3`，两个项目的 FOV 和画板尺寸不同。
4. `BrushGestureHandler.drawingSurface` 目前限制只有指针在 `PaperPlane` 的平面范围内才采点。确认鼠标在纸内持续出线、越过纸边后停止采点；若镇纸盖在纸内，现有检测只检查数学平面范围，**不会检查镇纸遮挡**。镇纸尽量放在纸边或纸外；若必须压在可画区域，需要另加遮挡判定。
5. 当前线的世界坐标由主相机 `ScreenToWorldPoint(mouseX, mouseY, 10)` 得到，而绘制区域判断在近处 `PaperPlane` 上做射线计算。因为线条使用独立 Overlay，相机位置/FOV 一致时仍会落在相同屏幕像素。不要简单把线条世界深度改成画板的 `0.55`：可能引入近裁剪、深度和宽度变化，需单独重测。

## 6. 复刻黑色方块镇纸

原版场景中的“镇纸”不是绘制脚本生成的，而是 `Scenery` 下的静态 `Cube`（左右各一个；旁边还有 Cylinder、木底座和纸面）。原版 `objects.mat` 的基础色偏棕灰，画面里显黑还受贴图与光照影响。目标项目可以先复刻形态与显隐，再调成所需的深色。

1. 在 `Player/Main Camera/DrawingBoard` 下新建 `Scenery`，与 `PaperPlane` **同级**，不要放到 `PaperPlane` 下，否则会继承纸面的 `(0.113, 1, 0.064)` 缩放，尺寸很难控制。
2. 在 `Scenery` 下创建 `LeftPaperweight`、`RightPaperweight` 两个 Cube，按纸面左右边缘摆放；可选另加较薄的木底座。当前 `PaperPlane` 是 Unity Plane，局部宽度约 `1.13`、深度约 `0.64`，因此先按纸面实际边界在 Scene 视图放置，不直接抄原版约 `x = ±5` 的局部坐标。初始可试每块宽 `0.1–0.15`、厚 `0.02–0.04`，然后以 Game 视图效果为准调整。把它们放在纸的可见一侧，避免被纸面遮住。
3. 为镇纸创建独立的 URP Lit 材质，例如深灰/墨黑、低金属度、较低光滑度；需要原版木质感时再导入源项目贴图并重调颜色。镇纸可先使用 `BrushBoard` 层，确保主相机能看见、`BrushSnapshotCamera` 不会拍进快照；不要设成 `BrushObject`，否则它会跟毛笔共用开关与叠加相机。
4. 不给静态摆设添加控制脚本。`Scenery` 在编辑状态设 Active，父节点 `DrawingBoard` 初始 Inactive；现有 `BrushGameManager.EnterDrawMode()` 激活画板、退出动画结束后关闭画板，镇纸会自然随父节点显示/隐藏和旋转。若只想镇纸在进入动画某一刻出现，才考虑独立显隐字段。
5. 默认不需要 Collider。若添加 Collider，务必重测射线交互、绘画区域判断以及近景相机是否穿模。

## 7. 分阶段验收与排错

按下面顺序测试，每阶段通过后再做下一阶段；不要一次把材质、动画、相机、镇纸同时改完。

| 阶段 | 操作 | 通过标准 | 常见问题定位 |
|---|---|---|---|
| A：基线 | 不加模型，按住/松开 C | 快照、画板、笔迹和退出正常 | 检查 `BrushSystem` 四个关键引用与 Console |
| B：图层 | 排除主相机的 `BrushLine/BrushObject` | 线只由 Stroke Overlay 绘制；无重影 | 检查主相机 Mask、Stack、Overlay Mask、Clear Depth |
| C：毛笔 | 仅绑静态 FBX，移动鼠标 | 毛笔随鼠标且不被切边；松开消失 | 检查 `brushCursor`、子物体图层、材质、近裁剪面 |
| D：笔迹样式 | 在纸内画横线、圆 | 线清晰、与鼠标对齐、无阴影；纸外不画 | 检查 LineRenderer、材质、`drawingSurface`、相机 FOV |
| E：镇纸 | 加左右方块，反复进出 | 随画板同步出现/消失，不进快照、不挡墨迹 | 检查父子层级、Layer、可见面与局部尺寸 |
| F：动画与回归 | 快速点 C、长按 C、连续识别多次 | 不留毛笔/镇纸/旧线；镜头震后回原位 | 检查 Tween Kill、快照取消逻辑、CameraShake 复位 |

额外回归：在进入/退出绘制前后记录主相机 `localPosition`，多次有效手势震屏后应回到玩家相机的初始局部位置；切换 NPC 交互、对话、场景后也不应偏移。现有 `CameraShake`、`PlayerCameraController` 的本地修复不要被源工程代码覆盖。手势动作是否触发属于另一条链：场景中当前绑定名含 `Bomb`，而模板名是 `cherrybomb`；如果验收“炸弹动作”而非仅验收视觉，需要另行修正该绑定，不能把它误判成毛笔/笔迹失效。

## 8. 预计会改动的文件及影响

| 文件/资源 | 预计改动 | 潜在影响 |
|---|---|---|
| `Assets/Prefabs/MainScene/Player.prefab` | 主相机/快照相机遮罩；新增 BrushCursor、Scenery 和材质绑定 | 改变所有使用该 Player 预制体的场景显示；应在 MainScene 重点回归 |
| `Assets/Scenes/MainScene.unity` | `BrushGameManager.brushCursor/brushAnimator` 绑定；必要时检查原有引用 | 场景级覆盖可能与 Player 预制体改动不同步，保存后复核 Inspector |
| `Assets/Prefabs/Okami/GustureLine.prefab` | Layer、阴影、笔宽/材质 | 改变墨迹外观；过宽会遮挡画面并影响视觉判断 |
| `Assets/Art/Materials/Brush/` | 新增毛笔、镇纸、可选笔触材质 | 材质 Shader/透明设置不当会发白、发粉或渲染排序异常 |
| `Assets/Scripts/BrushSystem/BrushGameManager.cs` | **仅在需要出场动画/隐藏系统指针时**补少量代码 | Tween 与 Animator 抢位移、快速切换时残留；须用独立视觉节点和 Kill 处理 |
| 原项目动画/纹理资源 | 可选导入 `brushAnimController`、`BrushClips`、笔触纹理 | GUID/动画路径/URP Shader 引用需逐项检查，勿覆盖目标工程现有资产 |

最小可用版本是：**先修正主相机遮罩 → 绑静态毛笔 → 校验现有墨迹 → 加两块静态镇纸**。弹出动画、运笔 Blend Tree、纹理化墨迹是第二轮表现优化，不应阻塞核心验收。
