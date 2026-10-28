# Blender 保守减面工具

正式工具：`Tools/blender_reduce.py`。用于当前项目的静态建筑、家具和道具；不会替换 Unity 原模型或 `.meta`。本机已验证 Blender **4.5.2 LTS**，普通 Python 会自动找到并启动它，无需先打开 Blender 窗口。

**当前资源状态（2026-10-28）：Tower2、Tower3 原路径已经按用户要求覆盖为 75% 档。** 覆盖及 Unity 验证记录见 `Logs/TowerApply75-20261028-run1/覆盖验证结果.md`；未减面原件可从远端迁移分支 `518a6a7` 恢复（本地 `BeforeOverwrite/` 已于 2026-10-28 清理）。现在对同一路径再次运行，会在已减面模型上继续减面，不是重新从最初版本计算 75%。

## 先处理一个模型

在项目根目录的 PowerShell 中执行：

```powershell
python .\Tools\blender_reduce.py --input ".\Assets\Art\Models\Environments\Buildings\亭子.glb" --ratios 0.75 --save-blend
```

`0.75` 表示请求**保留 75% 三角形**。默认生成在 `Logs/BlenderReduction/<模型名_时间>/`，包含模型副本、统计 `.json`，以及通过 `--save-blend` 请求的可编辑 `.blend`。Logs 已被 Git 忽略，不会自动导入 Unity。输出路径会打印在终端；同名输出已存在时拒绝覆盖。

同时生成两个独立档位，每档都从原模型开始：

```powershell
python .\Tools\blender_reduce.py --input ".\Assets\Art\Models\Environments\Tower3\Tower3.glb" --ratios 0.75 0.5 --save-blend
```

先在 Blender 打开输出副本，从近处检查屋檐、栏杆、雕花、门窗和接缝。保持相同视角、灯光与材质比较轮廓、法线光照和 UV。确认后再把副本作为新资源导入 Unity，在 URP 与 Quest 3 上检查；头显视觉及帧率本次**未验证**。

## 如何尽量保留外观

- 默认保护开放边界、非流形边、超过 35° 的折角、标记为 sharp 的边、UV 接缝和材质分界的顶点。
- 每个独立网格小于 20,000 三角形时跳过，避免小构件过早损失细节。共享同一网格的实例一起处理，并保留导出前对象名称、父子关系及变换。
- 保留现有 UV 层与材质槽，不重新展 UV，不重建材质，不缩小贴图。减面可能影响 UV 插值和法线；这些属性仍须目视检查。
- GLB → GLB 时，验证内嵌贴图内容和材质参数可匹配后，恢复源文件的材质名称、材质定义、纹理与采样设置。这样能处理 GLB 中合法的重名材质，以及 Blender 为其自动改名的情况；若匹配失败会报错，需人工复核导出副本。
- 每次候选结果都做双向采样表面距离检查，默认最大值为原网格局部包围盒对角线的 0.2%。失败时逐步减少减面力度，最多重试三次，仍失败则保留原网格。
- 这是有限采样，不保证每个三角形或像素都通过；非均匀缩放实例的世界空间误差也可能更大。不会自动烘焙法线或把雕花细节转移到贴图。

**请求比例不是强制目标。** 若大量顶点受保护，或视觉误差较大，实际减面可能很少。不要为了达到数字而直接取消全部保护；适合 Quest 3 的大幅优化常需要将主结构、雕花、栏杆分别处理，再制作 LOD，必要时手工重拓扑并烘焙法线。

## 常用控制

```powershell
# 只导入并输出统计，不生成模型；仍会在 Logs 中生成 JSON。
python .\Tools\blender_reduce.py --input "模型完整路径.glb" --ratios 0.75 --dry-run

# 只处理名称匹配的对象，明确排除雕花等重要构件。
python .\Tools\blender_reduce.py --input "模型完整路径.glb" --ratios 0.75 --include "墙|地板" --exclude "雕花|栏杆" --save-blend

# 更严格的几何误差阈值，增加采样；可能使实际减面幅度变小。
python .\Tools\blender_reduce.py --input "模型完整路径.glb" --ratios 0.75 --max-error 0.001 --samples 4000
```

`--include` / `--exclude` 匹配的是 **Blender 导入后的对象名**，可以先在 `--dry-run` 的 JSON 中核对。共享网格只要一个实例命中 exclude，整个共享网格就跳过；命中 include 的共享网格会影响其全部实例。

其他参数：`--min-triangles`、`--feature-angle`、`--retries`、`--output-dir`、`--blender`。`--protect boundary sharp uv material` 是默认保护；可显式选择子集，`--protect none` 会取消全部保护，风险较高。完整参数见 `python .\Tools\blender_reduce.py --help`。

## 格式与引用限制

支持 GLB、glTF、FBX、OBJ 输入。默认 FBX 输出 FBX，其他输入输出内嵌贴图的 GLB，也可用 `--format glb` / `--format fbx`。glTF 的外部贴图、FBX 的贴图及 OBJ 的 MTL/贴图必须可读取，找不到已引用贴图时会停止。检查未被导入器识别的材质连接仍需人工确认。

带骨骼或多帧对象动画的文件会拒绝；已有形态键、修改器或顶点组的网格会跳过。灵雨等角色不适合直接套用这个静态模型流程。静态建筑 FBX 若只包含单帧姿态记录，可核对后显式添加 `--allow-single-frame`，以该姿态输出静态副本；驱动器、NLA 和动作修改器仍会拒绝。

发现旧贴图路径时，先核对当前 Unity 材质的真实引用：有对应原图才使用 `--texture-remap "旧文件名.png=现存原图完整路径.png"`。如果确认当前材质本来没有该贴图，可用 `--drop-missing-texture "旧文件名.png"`，只移除这个已失效的图片节点，不会删除磁盘上的原图，也不会用其他贴图猜测补齐。存在的图片不允许通过该参数移除。

**重新导出可能改变 Unity 子资源 fileID、材质覆盖和导入结果。** 不要直接覆盖原 FBX/GLB，尤其是已经在场景、Prefab、MeshCollider 上绑定子网格的模型。FBX 材质与 GLB 的 PBR 表达也不等价，应优先沿用原格式，并在 Unity 检查贴图通道、色彩空间、尺寸与碰撞体引用。

GLB 中还可以包含重名网格和重名节点，Blender 会自动改名。本通用工具恢复材质信息，但没有自动恢复所有源节点与重名网格标识。本次 Tower3 覆盖前另行验证了 28 个节点的对应关系，恢复源节点层级、变换、场景名及两个重名网格名；实际应用文件已提交为 `Assets/Art/Models/Environments/Tower3/Tower3.glb`（提交 `948ca21`；Logs 中的中间副本已于 2026-10-28 清理）。其几何与贴图二进制仍是 75% 候选数据，Unity 中全部 14 个网格子资源标识已核对保留。后续导出仍应重新核对，不应仅保留 `.meta` 就认定所有引用安全。

## 本次验证

- 真实 `亭子.glb`：49,974 → 46,506 三角形，减少约 **6.9%**；请求保留 50% 的档位因采样误差未通过而保留原网格。三个内嵌贴图文件的 SHA-256、材质定义、纹理及采样器配置与源文件一致；像素级外观**未验证**。
- 合成平滑球：3,968 → 1,984 三角形；共享实例、导出前层级与变换检查通过。
- 合成 FBX：减面后重新导入，面数、对象名、父级、位置、UV 层和材质槽检查通过。真实 Tower2 的两档 FBX 也已重新导入 Blender，23 个对象的名称、父级、UV 层和材质槽对应，29 张图片内容一致；`body` 在导出再导入后比导出前统计少 3 个三角形，原因未确认。Unity 内材质绑定与实际外观仍**未验证**。
- 开放网格边界保护、dry-run 只生成报告、已存在输出拒绝覆盖检查通过。

2026-10-28 的 Tower2/Tower3 实际处理另见 `Logs/TowerReduction-20261028-run1/处理结果.md`。原模型及贴图已与远端迁移分支核对，并从独立 LFS 缓存下载验证；生成了保留 75% / 50% 两档候选副本，比例会因保护和误差限制回退。FBX 原始导入网格与 Unity 压缩后的网格统计可能略有差异，应比较同一导入器的处理前后数据。

Tower2 的 `body` 包含单帧记录；`Material.018` 原 FBX 引用找不到的 `texture_pbr_20250901.017.png`，而当前 Unity 的门材质已没有 BaseMap，只保留法线贴图。本次仅对副本显式采用单帧姿态，并移除该失效图片节点。原模型文件未改动。减面副本尚未替换场景现用资源，其 Unity 材质绑定与 Quest 3 效果仍需确认。

验证记录保留在被 Git 忽略的 `Logs/BlenderReductionValidation/`；按规则保留的清理备份（合成测试夹具）已于 2026-10-28 清理。临时测试模型不会作为项目资源或工具交付；本 Python 文件和本文档是正式交付内容。
