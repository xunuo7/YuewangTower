# Unity 6.3 LTS 迁移记录

迁移日期：2026-10-22；最近验证：2026-11-04。迁移分支：`codex/unity-6.3-migration`。

基线提交为 `1245b21`，原编辑器为 `2022.3.62f3c1`。目标编辑器已实际运行：`6000.3.17f1 (cf0352b38e81)`。本次保留原有四个构建场景、对象层级、脚本 GUID、相机及 URP 资源绑定。

## 已完成的迁移

- `ProjectSettings/ProjectVersion.txt` 声明目标版本。原中国版版本号中的 `c1` 导致 Unity 6 包管理器的自动升级解析失败，已按实际安装的目标编辑器更新声明。
- 按目标编辑器的内置兼容清单更新开发工具包 `1.0.2`、URP `17.3.0`、Timeline `1.8.12`、uGUI `2.0.0`、Visual Scripting `1.9.11`。TextMeshPro 使用 uGUI 内提供的实现，移除独立旧包声明；保留现有字体资源和 GUID。
- 保留官方 Newtonsoft `3.2.1` 和 glTFast `6.14.1`。`Packages/packages-lock.json` 已由目标编辑器解析更新。
- Rigidbody 的旧 `velocity`、`drag` 调用迁移为 `linearVelocity`、`linearDamping`。对象查找 API 使用新版接口，集合查找保留原有 InstanceID 排序语义。
- 修正 `_Sandbox/TMP_Examples` 下两份旧示例的 UV 类型与网格写入方式，保留新版 TextMeshPro 的四维 UV 数据。
- TMP Essential Resources 已更新，编辑器主场景画面已观察到中文按钮正常显示。后续键鼠迁移记录见 `InputSystem迁移.md`；用户安装的 Input System `1.19.0` 和 Newtonsoft `3.2.2` 已保留。
- 现有 URP 全局设置迁移至新版序列化格式，关闭兼容模式；运行时检查确认 Render Graph 已启用。材质保留原 Shader 引用，URP 升级器更新相关材质版本。
- 四个现有构建场景已通过目标编辑器打开并保存；场景脚本 GUID 集合相对基线无变化。
- `Tools/RunUnityTests.ps1` 和 GitHub Actions 的编辑器路径更新为目标版本。测试脚本增加版本核对，避免使用其他版本打开迁移后的项目。工作流使用仓库现有的 Windows x64 自托管 runner，不再以旧编辑器版本标签限制调度。
- 迁移期间曾使用临时编辑器工具检查构建场景中的缺失脚本与 Renderer 材质 Shader，并执行四场景 Windows 构建验证。2026-10-26 已按用户要求移除这些临时工具，历史报告保留在 `Logs/Unity6Migration/`。

## 实测结果

| 检查 | 2022 基线 | Unity 6000.3.17f1 |
| --- | --- | --- |
| EditMode 剧情进度测试 | 7/7 通过 | 7/7 通过，退出码 0 |
| PlayMode 主场景初始化、聊天场景往返、楼层传送 | 3/3 通过 | 3/3 通过，退出码 0 |
| 四个构建场景打开与保存 | 主场景编辑器画面已观察 | 4/4 成功 |
| 场景 Renderer 材质 Shader 检查 | 未做同项基线扫描 | 四场景均未报告错误 |
| Render Graph | URP 14 | 已启用 |
| 四场景 Windows 开发构建 | 未验证 | 首次构建成功、0 错误；TMP 资源和输入更新后未重建 |
| 新版编辑器主场景画面及运行 | 不适用 | 编辑器画面和中文按钮已观察；迁移后的完整玩法未验证 |

2022 基线 EditMode 保存了通过结果，但停滞在退出阶段；在日志已进入关闭阶段、结果保存超过 30 秒后结束了该基线进程。新版两组测试均正常退出。

测试输出位于 `Logs/Unity6Migration/`，不纳入源代码提交：`2022-EditMode.xml`、`2022-PlayMode.xml`、`6000.3.17f1-EditMode.xml`、`6000.3.17f1-PlayMode.xml`。场景报告为 `scene-validation.json`，构建日志为 `6000.3.17f1-WindowsBuild.log`。

## 2026-10-26 提交前验证与待修复画面

- 重新执行构建场景检查，四场景均可读取，Render Graph 已启用；缺失脚本仍为下表三处。重新执行 PlayMode 测试，3/3 通过、0 失败，结果为 `Logs/Unity6Migration/20261026-PlayMode.xml`。
- 人工运行已观察到主菜单和中文文本显示、驭马开始及失败界面、陶艺上色和烧制按钮、烧制完成界面与返回入口可以响应。陶艺塑形效果、驭马暂停及转向尚未充分验证，在线 AI、语音和 Quest 3 真机仍未验证。
- 人工运行确认仍有画面问题：陶艺初始陶坯和烧制粒子呈紫红色；选择纹样后陶坯呈灰色；聊天角色部分头发呈紫红色；马身存在异常密集高光。三份陶艺纹样材质的 `_BaseMap` 与 `_MainTex` 引用为空，后续需由用户在 Inspector 核对和修复。
- 自动检查只扫描 Renderer 材质 Shader 是否为空、是否为错误 Shader 及 `isSupported`，未覆盖所有实际渲染通道、Terrain 和运行时材质。报告中 `shaderProblems` 为空不能作为画面全部正常的依据。
- 本次提交保存上述迁移状态，尚未开展 Shader、材质和贴图的专项修复；后续由用户操作、Codex 提供核查和指导。

## 2026-10-26 后续修复与工具清理

- 已恢复详情介绍背景 `Assets/Art/Sprites/UI/水墨古风极简边框墨渍墨迹标题框.png` 及原 `.meta`，保留 GUID `c57e5893f3b59e943848cb5312985b2c`。资源来自 `fd6f4bd` 的历史文件，YuScene 中的 Raw Image 引用已恢复。
- 灵雨的部分材质由用户在指导下改为 URP 材质；`新建材质.mat` 重命名为 `发带2.mat`，保留原 GUID。此前修复状态已提交并推送为 `c15d75b`。
- 已修复 `Everiment/玩家/3D Models at 3dxy` 的马身、鬃毛、尾巴和马蹄材质。三张颜色图使用 Default、sRGB；清除误用颜色图的 Normal Map。复用现有 `HORBODY.mat`，新增 `HORAIR.mat`、`HORCASCO.mat`，通过 `file.fbx` 的材质重映射绑定。眼睛材质保持原配置。
- 材质校验确认模型资源和打开的 YuScene 各有 7 个相关 Renderer 绑定正确，报告为 `Logs/Unity6Migration/yu-horse-materials.json`。编辑器及 Play Mode 场景视图已观察到棕色马身、黑色鬃尾；用户随后确认显示正常。完整玩法及 Quest 3 真机仍未验证。
- 已移除本次新增的临时迁移/验证菜单脚本、临时启动脚本及本地诊断脚本和 Process Monitor 工具。删除前以管理员权限备份并核对明确清单中的 15 个文件：源、备份均为 2,282,621 字节，逐文件 SHA-256 一致。清理报告为 `Logs/Unity6Migration/repair-tools-cleanup.json`，备份及报告均不纳入 Git。
- 保留运行时 `GameInput`、输入 Actions、输入测试、原有 `MaterialURPConverter` 和 `Tools/RunUnityTests.ps1`。

## 基线已有的缺失脚本（2026-11-04 已修复）

以下三处缺失脚本在基线 `1245b21` 时即存在，迁移未删除这些组件。2026-11-04 已在 `Revise` 分支修复，测试日志中不再出现 `The referenced script ... is missing`。

| 场景中的对象 | 项目预制体资源 | 原缺失脚本 GUID | 处理方式 |
| --- | --- | --- | --- |
| `MainScene`：`Canvas/MenuPanel` | `Assets/Prefabs/MainScene/Canvas.prefab` | `6e820aaac05183d47aee65ddddb3d645` | 恢复 `Assets/Scripts/MainScene/Menu/InputButton.cs`，`.meta` 沿用原 GUID，`InterGame` 按钮恢复功能 |
| `YuScene`：`LoadManager` | `Assets/Prefabs/YuScene/OtherPanel/LoadManager.prefab` | `63aad4ae4d3101744bc14820af6ab665` | 旧脚本依赖已删除的 `SceneLoader` 与旧场景名，已由 `OptimizedSceneManager` 取代；移除预制体中的失效组件及 `YuScene` 中的属性覆盖 |
| `YuScene`：`Canvas/学习界面/详情展示 Variant/详情介绍/分段（1）（2）` | `Assets/Prefabs/YuScene/StudyPanel/详情展示 Variant.prefab`、`Assets/Prefabs/YuScene/OtherPanel/详情展示.prefab` | `5b89c95f197aa134c833ff9f55983437` | 预制体引用改为当前 `ShowText.cs` 的 GUID `5ab29bf6f5528d94e861975977478838`，字段 `letterPerSecond`、`dialog` 保持一致 |

同一轮还修复了管理器持久化：6 个管理器都是 `MainScene` 根物体 `Manager` 的子物体，原 `DontDestroyOnLoad(gameObject)` 对子物体无效并反复告警；现统一改为 `DontDestroyOnLoad(transform.root.gameObject)`。EditMode 12/12、PlayMode 3/3 通过，测试日志中 `DontDestroyOnLoad` 与缺失脚本告警均为 0。

## 环境情况与未验证范围

- 首次包下载遇到本机共享 UPM 缓存的 `EBADF` 写入错误。为完成首次解析，曾仅对一个升级进程设置 `UPM_CACHE_ROOT=D:\project\华迪杯\.utmp\unity6-upm-cache`；旧缓存未搬移或删除，未更改用户的全局缓存配置。随后不设置该变量的正常进程已完成场景检查和两组测试；共享缓存仍有元数据写入警告，之后新增包时若再次下载失败，需要独立处理该本机缓存问题。
- 部分旧 TextMeshPro 示例仍使用弃用属性，存在非阻塞编译警告。
- GitHub Actions runner `YuewangTower-Windows` 在检查时离线，远程 CI 执行未验证。
- 尚未接入 OpenXR、XR Interaction Toolkit 或 Meta XR SDK；Quest 3 的 Android ARM64 构建、控制器交互、双眼显示和真机帧率均未验证。
- 本次自动化测试未覆盖所有玩法的完整通关、在线 AI 服务、全部语音功能、所有未引用示例资源以及 Quest 3 体验。

迁移前的 `main`、`TestBeta` 基线仍为 `1245b21`。切换回旧分支时需使用其对应的 2022 编辑器；Unity 6 分支使用 `6000.3.17f1`。
