# 工作区强制规则

本项目的强制代码规范是 `Docs/代码规范-禁止屎山代码.md`。所有代码改动必须严格遵循，不符合规范的实现不得提交。

## 执行要求

1. 修改前先阅读 `Docs/代码规范-禁止屎山代码.md`。
2. 能一句话或一个方法实现的，不做多层封装、备用实现、重复协程或只转发一层的包装。
3. 同一功能禁止在 `MainScene`、`YuScene`、`ChatScene`、`ChinaScene`、`BrushSystem` 等 Space 重复实现；先检查 `PlayerControl.instance`、`GameInput`、`StoryProgressionManager`、`OptimizedSceneManager` 等现有基础设施。
4. 不提交死代码、未使用字段/方法/事件、注释掉的旧代码、未实现枚举项。
5. 场景名、资源路径、按键、Flag 键必须使用常量或配置，不写裸字符串。
6. 为实现验证产生的临时脚本和文件，流程结束后必须清理。
7. 交付前自查：是否新增重复实现、是否有绕圈子的中间层、是否有跨 Space 重复功能、是否有死代码。

发现既有代码违反规范时，优先指出并重构，不要复制其坏模式。

## 当前分支工作记忆：制陶师模型与动作

- 用户于 2026-11-19 指定当前分支只处理制陶师模型绑骨、检查与动作导出；不扩展到其他角色或玩法。
- 输入为桌面 `越王楼素材/制陶师.glb`。每次执行先核对当前文件，保留源文件，不复用已被用户否决并隔离的旧模型、旧绑骨或旧动画。
- 固定流程：在 Mixamo 绑骨 → 下载并导入 Blender → 检查实际骨骼、蒙皮变形、贴图和渲染 → 制作或选取待机与说话动作 → 分别导出对应动作文件。Mixamo 若需要其他格式，先从源模型生成独立转换文件，不覆盖源 GLB。
- 骨骼绑好并在 Blender 检查后，必须提供骨骼和渲染预览，等待用户人工审核，再继续动画阶段。
- 待机动作需要能明显看到身体摆动；动画预览提供实际播放的 GIF，可同时提供 MP4。待机完成后必须等待用户人工审核；说话动作也提供可播放预览供审核。
- 导出时记录实际文件路径、动作名称与时长、骨架和贴图检查结果。未实测的 Blender 或 Unity 效果明确标记“未验证”，不得以导出成功代替运行验证。
- 保留项目原有旧资源，未经要求不替换场景、预制体或 Animator。正式交付物与临时验证文件分开；清理遵守本工作区文件操作规则。
- 本条是流程记忆，不代表绑骨、检查、动画或导出已经完成；执行状态以本次实测及用户审核为准。
- 本轮进度（2026-11-19）：Mixamo 绑骨已成功，文件实际自动下载到 `D:/Downloads/`，下载事件未返回路径不代表下载失败。保留 `D:/Downloads/Potter_Mixamo_RigProxy_Welded.fbx`；带 `(1)` 的重复导出经管理员核验，并在 Blender 比对网格、UV、法线、骨架、蒙皮权重和动作数据一致后已删除（两份 FBX 二进制因导出时间和内部编号等信息不同）。审计位于 `C:/Users/20586/.codex/cleanup-audit/potter-duplicate-removal-20261119.json`。
- 续做文件位于桌面 `越王楼素材/制陶师_Mixamo_20261119/`。优先使用 `Potter_Mixamo_RigProxy_Welded.fbx`（49,980 顶点、100,000 三角面、单一连通网格、保留 UV）。制作代理须先合并位置重合顶点再减面，直接对导入 GLB 减面曾产生碎片。`02_RigProxy_Blender_Front.png` 为代理恢复源材质后的渲染预览，尚无骨架；其他上传测试文件待流程结束后按文件规则清理。
- 内置浏览器标记时，若必须扩大视图以显示完整双手，应在打开 Auto-Rigger 前固定视图尺寸；绑骨界面打开后再改变尺寸，曾导致模型与标记坐标不同步。成功设置截图为 `Mixamo_Markers_Fixed.jpg`，成功 Review 截图为 `Mixamo_Rig_Review.jpg`。动画制作仍等待 Blender 检查与用户审核。
- Blender 检查已完成并等待用户审核：实际为 33 根骨骼、49,980 顶点、100,000 三角面，未蒙皮顶点为 0；源 GLB 的三张 4K 贴图已恢复并打包进 `Potter_Mixamo_Rigged_Review.blend`。实际手部仅有食指链，没有独立拇指及其他手指链；不能按网页 Standard Skeleton (65) 选项推断下载文件含 65 根骨骼。
- 本阶段预览：`03_Rig_Skeleton_Front.png`、`03_Rig_Skeleton_Back.png`、`03_Rig_Render_Front.png`、`03_Rig_Render_Back.png`、`03_Rig_Skinning_Test.gif`。GIF 是蒙皮变形测试，不是待机动画；报告为 `Rig_Inspection.json`。Unity 尚未验证；待机与说话动画均未开始，必须先等本阶段人工审核。临时帧目录 `Rig_Inspection_Frames` 待完整流程结束后按规则清理。
- 后续授权与状态（2026-11-19）：用户已要求制作待机、说话动作并提供效果预览，可以继续动画阶段；上述“动画未开始、等待骨骼审核”为此前状态。已在 Mixamo 选择 Weight Shift Idle 和 General Conversation，但尚无经 Blender 验证的完整动作下载，不能报告动画制作完成。
- 最新续做检查：`Potter_Mixamo_Rigged_Review.blend` 仍可正常打开，33 根骨骼、100,000 三角面、三张贴图已打包，无活动动画。内置浏览器 Mixamo 会话已失效，停在 Adobe 登录页，已请用户重新登录。下载目录的 `.crdownload` 尚未完成，归属未完整核实，不应重命名当成可交付 FBX，也不能据此声称待机或说话已下载成功。新增管理员检查记录为 `C:/Users/20586/.codex/cleanup-audit/potter-animation-resume.json`；旧测试文件与迟到的 `(2)` 下载仍待流程结束后核验清理。
- 后续实际进展：用户指定改用 Edge；Edge 已登录且保留该角色。纯动作 `D:/Downloads/Idle.fbx`（500 帧）及 `D:/Downloads/Talking.fbx`（309 帧）已保存并成功导入 Blender，均为 30 fps、33 骨骼。Edge 的下载“打开/另存为/保存”提示必须点击保存，否则会留下等待处理的 `.crdownload`；不要盲目重复导出。
- 动作已按静止骨骼矩阵校正后逐帧烘焙到既有模型；输出 `Potter_Idle.blend`、`Potter_Idle.fbx`、`Potter_Talking.blend`、`Potter_Talking.fbx`，位于上述桌面续做目录。FBX 重新导入已验证骨骼、网格和动画存在（Blender 回读帧号偏移一帧，时长不变）。预览 `04_Potter_Idle.gif`、`05_Potter_Talking.gif`，检查记录 `Animation_Inspection.json`；以预览文件实际生成状态为准。待用户人工审核；Unity 尚未验证，说话为身体手势，不含嘴型。渲染帧目录 `Preview_Frames_Idle`、`Preview_Frames_Talking` 是临时内容，流程结束后需按文件规则清理。
- 两段 GIF 已实际生成并检查非静止：待机 167 张预览帧、16.7 秒；交谈 103 张预览帧、10.3 秒。三个临时渲染帧目录及四个失败的上传测试文件已在管理员权限下逐项备份校验后清理，共 310 文件、264,551,423 字节；备份集中在 `C:/Users/20586/.codex/cleanup-audit/potter-working-backup-20261119`，审计为 `potter-animation-cleanup.json`。上述临时目录不再作为操作入口。下载目录中的旧 `.crdownload` 和迟到的 `(2)` 文件尚未清理，未核实归属/内容前不得删除。
- 嘴型增补：用户要求无需按台词对口型的嘴型动画，已在既有说话版本上切分唇缝、补简单暗色口腔，新增 `Mouth_Open` 形态键和 `Potter_Mouth_Loop` 动作（含开合变化及短暂停顿）。正式文件为 `Potter_Talking_Mouth.blend`、`Potter_Talking_Mouth.fbx`，近景 GIF 为 `06_Potter_Mouth.gif`（103 帧、10.3 秒），闭口/张口对比为 `06_Mouth_Comparison.jpg`。FBX 重新导入 Blender 已验证形态键及其动画曲线存在，Unity 未验证，等待人工审核。源 GLB 与先前动画文件保留。
- 本次嘴型临时帧、工作中间 blend 及测试静帧已按管理员检查和逐项备份校验规则清理，审计 `C:/Users/20586/.codex/cleanup-audit/potter-mouth-cleanup.json`；备份在同级 `potter-mouth-backup-20261119`，不参与项目运行和版本提交。
- Unity 导入已完成（2026-11-20，用户已认可嘴型）：新版放在 `Assets/Art/Models/Characters/PotteryMaster_Mixamo/`，包含 `Potter_Idle.fbx`、`Potter_Talking_Mouth.fbx`、两份 URP 材质及基础色、法线、Metallic/Smoothness 贴图。保留项目旧制陶师资源；未替换场景对象、预制体和 Animator。使用 Generic 骨架保留原始骨骼及嘴型曲线，两段动画设置循环。
- Unity 6000.3.17f1 批处理实测：待机 1 个动画、1 个蒙皮网格；带嘴型说话 1 个动画、2 个蒙皮网格、1 条 blendShape 曲线；采样嘴型权重约 0、55、76.3、0，检查通过。Unity 回读时长分别约 16.633、10.267 秒（帧区间计算）。此验证是导入及动画数据采样，尚未进行 Unity 图形渲染和场景播放验收。记录 `C:/Users/20586/.codex/cleanup-audit/potter-unity-validation.txt`。
- 本次临时 Editor 导入检查脚本及 `.meta`、转换中间贴图及 `.meta` 共 4 文件已管理员逐项备份校验并清理。审计 `potter-unity-helper-cleanup.json`，备份 `potter-unity-helper-backup`（均在上述 cleanup-audit 目录）。清理后再次启动 Unity 批处理检查正常退出，返回码 0；临时脚本不得作为后续使用入口。
