# 临时文件清理清单（2026-10-28）

- 仓库：`D:\project\华迪杯`（分支 `codex/unity-6.3-migration`，HEAD `948ca21`）
- 依据：项目直接引用的保留；仅被文档/报告间接引用的删冗余、留记录；无任何引用的删除。
- 执行条件：清理时 Unity 已退出，`Temp/` 已由 Unity 自动清空；Git 跟踪的模型、场景与 `.meta` 未改动。

## 一、已删除（两轮合计 14,127.9 MB）

### 第一轮：无引用产物（7,761.4 MB）

| 路径 | 大小 | 依据 |
| --- | --- | --- |
| `Logs/Unity6Migration/WindowsBuild/` | 7,747.6 MB | 构建产物本体无引用；仅其构建日志 `6000.3.17f1-WindowsBuild.log` 被文档引用（日志已保留） |
| `Logs/MeshAudit/` | 9.9 MB | 无任何引用 |
| `Logs/*.log`（AssetImportWorker、shadercompiler、Packages-Update 等 8 个） | 1.63 MB | Unity 自动生成日志，无引用 |
| `.utmp/*.json`、`.utmp/*.renamed`（5 个旧运行结果） | 8.3 KB | 无引用 |
| `obj/Debug/` | 2.4 MB | MSBuild 中间产物，无引用，可再生成 |

### 第二轮：冗余大文件（6,366.5 MB）

| 路径 | 大小 | 依据 |
| --- | --- | --- |
| `Logs/Unity6Migration/RenameTrace.csv`、`.pml`、`.xml` | 1,872.9 MB | Process Monitor 原始抓包，全项目无引用；诊断工具已移除 |
| `Logs/TowerReduction-20261028-run1/Tower2-checked/`、`Tower3/`、`Tower3-half/` | 3,594.0 MB | 中间候选副本（75% 已提交 `948ca21`，50% 未使用）；原件可自 `518a6a7` 恢复；报告与预览图保留 |
| `Logs/TowerApply75-20261028-run1/BeforeOverwrite/` | 502.4 MB | 原件备份，与远端 `518a6a7` 重复；报告已注明可从远端恢复 |
| `Logs/TowerApply75-20261028-run1/Tower3_keep0p75_reference_safe.glb` | 243.8 MB | 已应用文件的中间副本，现用版本提交于 `948ca21` |
| `Logs/BlenderReductionValidation/CleanupBackup-20261028-143812-f76ffdb8/` | 153.4 MB | 已删除的合成测试夹具备份；验证报告保留哈希，夹具可重新生成 |
| `analyze_models.py`、`debug_fbx.py` | 14.2 KB | 仅过期结构清单提及，无功能引用；二者为 Git 跟踪文件，历史提交中可恢复，结构清单已同步更新 |

## 二、保留（间接引用，仅存记录，约 67.5 MB）

| 路径 | 大小 | 保留内容与引用 |
| --- | --- | --- |
| `Logs/Unity6Migration/` | 16.39 MB | 测试 XML/日志、`scene-validation.json`、`yu-horse-materials.json`、`repair-tools-cleanup.json`、15 文件备份；引用见 `Assets/_Docs/InputSystem迁移.md` 与 `Assets/_Docs/Unity6.3.17f1_迁移记录.md` |
| `Logs/TowerReduction-20261028-run1/` | 5.33 MB | `处理结果.md`、预览图、审计 JSON、小型备份；引用 `Tools/blender_reduce.md:72` |
| `Logs/TowerApply75-20261028-run1/` | 31.34 MB | `覆盖验证结果.md`、前后对比图、审计 JSON；引用 `Tools/blender_reduce.md:5,63` |
| `Logs/BlenderReductionValidation/` | 0.01 MB | 验证报告与审计 JSON；引用 `Tools/blender_reduce.md:76` |
| `.utmp/unity6-upm-cache/` | 14.00 MB | 文档明确要求保留现有包缓存，避免共享缓存 `EBADF` 问题重现 |
| 各目录 `_CLEANUP-KEPT.md` | <1 KB/个 | 保留标记，说明处置结论 |

## 三、保留（直接引用）

| 路径 | 大小 | 引用证据 |
| --- | --- | --- |
| `TestResults/` | 0.41 MB | `.github/workflows/unity-tests.yml:71-93`；`Tools/RunUnityTests.ps1:11`；其中 2 个 XML 已被 Git 跟踪 |
| `Temp/` | 0 B（空） | Unity 运行时目录，退出后已自动清空 |

## 四、引用同步更新

- `Tools/blender_reduce.md:5`：不再指向已删除的 `BeforeOverwrite/`，改为注明从远端 `518a6a7` 恢复。
- `Tools/blender_reduce.md:63`：实际应用文件改为指向已提交的 `Assets/Art/Models/Environments/Tower3/Tower3.glb`（`948ca21`）。
- `Tools/blender_reduce.md:76`：注明清理备份已删除，验证记录保留。
- `Logs/TowerReduction-20261028-run1/处理结果.md`：候选输出章节注明已清理，候选链接改为纯文本。
- `Logs/TowerApply75-20261028-run1/覆盖验证结果.md`：注明 `BeforeOverwrite/` 与兼容 GLB 已清理，恢复来源改为 Git 提交。
- `项目结构分析与热更新规划.md`：移除 `analyze_models.py`、`debug_fbx.py` 两行。

## 五、结论

- 累计释放：**14,127.9 MB（约 13.80 GiB）**。
- 清理后临时占用：约 **67.5 MB**（含按要求保留的 14 MB UPM 缓存与 CI 使用的 0.41 MB TestResults）。
- 已无「待定」项；原模型与现用版本均可从 GitHub LFS 恢复（`518a6a7` / `948ca21`）。
- 本清单为新增未跟踪文件；两份文档修改与两个脚本删除尚未提交，是否提交/推送待确认。
