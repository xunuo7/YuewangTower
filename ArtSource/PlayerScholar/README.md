# PlayerScholar 主角模型与走跑动画

## 2026-11-22 已确认版本

已同步人工确认的鞋口拼接模型与新版走路、跑步动作。鞋口对齐踝关节，小腿衔接部分与鞋面组成连续网格，并使用小腿到脚部的渐变蒙皮权重。当前模型为 41 根骨骼、两个蒙皮网格、76,493 个三角面，每顶点最多四根骨骼影响，无未绑定顶点。

正式模型、动画 FBX、Player_Walk.anim、Player_Run.anim、可编辑 PlayerScholar.blend 和 Previews 中的走跑 GIF 均已同步。现有预制体、Animator Controller 和资源 GUID 已核对。Unity 6000.3.17f1 主场景实测移动、Shift 跑步和松键返回站姿通过，站姿骨骼旋转误差为 0 度。

本版模型与动作检查记录为 Review_20261122/ShoeFit_Review/ShoeFit_Inspection.json。下方保留 2026-11-17 的制作记录。

2026-11-17，Blender 4.5.2 LTS / Unity 6000.3.17f1 / URP 17.3.0。

Unity 使用资源位于 `Assets/Prefabs/Player`：

- `PlayerScholar.prefab`：41 根骨骼，两个 SkinnedMeshRenderer，约 7.53 万三角面，有效的 Generic Avatar。
- `Player_Walk.anim`：30 FPS，32 帧，循环时长 1.033 秒。
- `Player_Run.anim`：30 FPS，22 帧，循环时长 0.700 秒。
- `PlayerScholar.controller`：Standing 静态状态与 Locomotion 走跑混合树。

已按要求取消待机动画。Standing 状态没有 Motion / AnimationClip；预制体保存双肩平齐、双臂自然下垂的静态姿势。`PlayerControl` 在站立状态恢复该姿势，并在停止运动的过渡期间进行混合，避免保留跑步末帧。模型在 Blender 中的骨骼绑定姿势仍为 T pose，预制体的默认骨骼姿势为静态站姿。

控制器的 Speed 参数为 0 时站立；运动时由 Locomotion 混合树使用 Player_Walk（阈值 1）与 Player_Run（阈值 2）。Apply Root Motion 关闭。正式 `Assets/Prefabs/MainScene/Player.prefab` 在原 Player 根对象下嵌套 PlayerScholar，移除胶囊的 MeshFilter / MeshRenderer，保留原 Rigidbody、CapsuleCollider、相机和笔业对象。模型脚底对齐碰撞体底部，按既有碰撞体尺寸缩放；未改动场景原有玩家大小、出生点或相机位置。

运行入口：打开 `Assets/Scenes/MainScene.unity`，开始游戏后使用正式 GameInput 的 WASD 移动、左 Shift 跑步。沿用 PlayerControl 原有 move_speed（当前配置 10，跑步为两倍），未引入第二套输入或移动控制器。`Assets/Scripts/MainScene/Player/PlayerControl.cs` 的 modelAnimator 引用子对象的 Animator，根据实际水平速度与输入驱动走跑，并只旋转人物外观以朝向移动方向；站姿恢复只影响模型骨骼，不重置玩家位置与相机。移动锁定复用 PlayerControlGate。

本次美术修正：重新约束两只脚的站立位置和步幅，重烘焙腿部与八根袍摆骨骼，减小髋部下沉和袍摆过度侧摆，修整袍底与鞋口的重叠关系，并补充隐藏于袍内的鞋口衔接网格。两个网格名称仍为 Player_Scholar 和 Player_Shoes。鞋口衔接部分使用 PlayerScholar_UnderRobe 材质；其他部分复用原 PBR 材质与贴图。

模型与动画 FBX 源文件位于 `Assets/Art/Models/Characters/PlayerScholar`，可编辑文件为 `ArtSource/PlayerScholar/PlayerScholar.blend`，仅保留 Player_Walk、Player_Run 两个 Action。原始桌面 player.fbx 未改动。自动绑定与原始动作来自 Mixamo，之后在 Blender 修正服装、脚位和动画。

验证结果：54 帧动作的循环、鞋底与袍底离地高度已检查；两个 FBX 各抽查 5 帧重新导入骨骼位置，最大误差小于 0.003 毫米。每顶点最多 4 根骨骼影响，无未绑定顶点。Unity Play 模式已检查静态站立、走路、跑步及跑后回到静态站姿，站姿恢复旋转误差为 0 度，运行检查未记录异常。保留的模型、动作、预制体和控制器 GUID 不变。骨骼袍摆不包含实时布料模拟，原 AI 网格的细小边缘瑕疵仍需后续美术打磨。

`ArtSource/PlayerScholar/Previews` 中保留更新后的 Walk.gif、Run.gif、Blender 正侧面检查图与 Unity_Fixed_Standing/Walk/Run/StandingAfterRun.png 实际运行截图。历史待机预览与旧动作截图已移出交付目录。

正式主角接入后，两个角色验证场景与独立预览控制脚本已清理，MainScene 中多余的独立展示角色实例已移除。Unity Play 模式实测走路、跑步、停止后站姿、移动锁定与按住 Shift 恢复移动均通过，停止后的骨骼站姿旋转误差为 0 度。原玩家的出生位置、大小、速度、跳跃、碰撞体、相机位置/旋转/FOV/剔除层及相机玩家绑定逐项比对一致；此次未完整重跑 NPC 对话、笔业解谜或存档流程。管理员备份与接入报告位于 `C:/Users/20586/AppData/Local/Codex/PlayerMainIntegration-20261117`；前次美术修正记录保留于 `C:/Users/20586/AppData/Local/Codex/PlayerRobeFix-20261117`。