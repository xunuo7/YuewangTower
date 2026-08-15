# xLua 热更新接入方案（完整企业流程版）

> 文档版本：v2.0
> 整合来源：
> - 《笔业系统集成+结构重构+热更新综合方案》
> - 《项目结构分析与热更新规划》
> - 《代码模块化分析清单》
> - 《简历驱动开发计划》
> - 《源代码说明文档》
> 更新日期：2026-08-13

---

## 一、目标与定位

本方案不再停留在"接入 xLua 能跑起来"，而是完整走通一条企业级热更新流水线。两个目标：

1. **简历加分**：每一项声明都能在代码里指认——xLua 逻辑热更、C# 热补丁、资源热更、版本管理、更新流程，全部有可运行实现。
2. **熟悉企业完整热更新流程**：从出包 → 版本清单 → 启动检查 → 下载 → 校验 → 解压 → 三类热更（逻辑/资源/代码）→ 真机验证，全链路亲自走一遍。

因此，本方案把 **IL2CPP + Hotfix** 从"可选项"提升为**必修项**——它才是"完整热更流程"里企业最看重、简历最有含金量的一环。

---

## 二、选型：xLua 承担的三种热更角色

| 角色 | 热更内容 | 前提 | 本项目落地 |
|------|---------|------|-----------|
| **A. Lua 逻辑层**（C# 调 Lua / Lua 调 C#） | UI/流程/配置逻辑 | Mono / IL2CPP 均可 | UI 编排、对话分支流程迁入 Lua |
| **B. C# Hotfix**（Lua 覆写 C# 方法） | 现有 C# 方法的 bug 与逻辑 | **必须 IL2CPP** + 生成代码 + 注入 | 全部走一遍，并留一个可演示补丁 |
| **C. 资源热更**（Addressables/AssetBundle） | 手势 XML、对话 JSON、Boss SO、Prefab | 独立于 xLua | 与 A/B 共用同一条更新通道 |

> 三条通道共享同一套"版本管理 + 下载/校验/解压"基础设施，这是企业热更的真实形态，也是本方案的核心价值。

**对比结论**：xLua 负责 A + B，Addressables 负责 C，二者合流到统一的热更框架。HybridCLR 仍作为 B 的备选记入风险（见 §七），但本方案主路线用 xLua 走完整流程。

---

## 三、完整热更新架构全景

```
┌─────────────────────────── 客户端启动流程（不可热更，C# Procedure） ───────────────────────────┐
│ ProcedureSplash → ProcedureCheckVersion → ProcedureUpdateResource → ProcedurePreload → 进主场景 │
└────────────────────────────────────────────┬────────────────────────────────────────────────────┘
                                             │
            ┌────────────────────────────────┼────────────────────────────────┐
            ▼                                ▼                                ▼
   ① Lua 逻辑热更                     ② C# 热补丁                      ③ 资源热更
   HotUpdate/Lua/*.lua.txt        [Hotfix] 标记的 C# 方法        Addressables Group / AssetBundle
   LuaManager 从可写目录加载        注入后由 Lua 覆写            手写 XML / 对话 JSON / Boss SO / Prefab
            │                                │                                │
            └────────────────────────────────┼────────────────────────────────┘
                                             ▼
                              ┌───────────────────────────────┐
                              │  统一更新通道（VersionManager）  │
                              │  版本清单 → 差分下载 → MD5 校验   │
                              │  → 解压到 PersistentDataPath     │
                              └───────────────────────────────┘
                                             ▲
                              ┌────────────────┴────────────────┐
                              │ 服务器侧：version.json + CDN 静态资源 │
                              └─────────────────────────────────┘
```

**关键规则**：三类热更物统一从 `PersistentDataPath`（可写目录）加载，`StreamingAssets` 只作首包兜底；加载顺序始终"可写目录最新版 → 内置兜底"。

---

## 四、前置依赖（复用已有 Phase 0，不能跳过）

xLua 的桥接点都长在框架层上，先完成《综合方案》Phase 0：

1. `Framework/Core/GameEntry.cs` + `Procedure/`（启动流程）→ 虚拟机初始化、更新流程的宿主。
2. `Framework/Core/GameEvents.cs` 全局总线 → Lua 与 C# 的唯一通信协议。
3. `Framework/Core/MonoSingleton.cs` + `.asmdef` 拆分 → `Game.Framework` 程序集承载 `LuaManager`、`VersionManager`。

---

## 五、分阶段实施

### Phase 1：xLua 环境接入 + 后端切换（1 天）

- 下载官方仓库最新标签 **v2.1.16**（注意：README 徽章仍停留在 v2.1.15 属陈旧未更新，实际最新 tag 为 v2.1.16）。`v2.1.16` 为 tag 而非正式 Release 包，用源码归档：`https://github.com/Tencent/xLua/archive/refs/tags/v2.1.16.zip`，或 `git clone` 后 `checkout v2.1.16`，把 `Assets/` 内容拷进工程（含 `Plugins/` 原生库）。
- 若需 Apple Silicon / HarmonyOS 等平台，再选对应变体 tag（`v2.1.16_with_silicon_support` / `v2.1.16_with_ohos`）；标准 Windows + Android 用基础 `v2.1.16` 即可。
- **首次就切 IL2CPP 后端**（`Player Settings → Scripting Backend → IL2CPP`）——因为 Hotfix 是必修项，早切早踩坑，避免后期返工。
- 新建 `Framework/Lua/LuaManager.cs`（`MonoSingleton<LuaManager>`）：封装 `LuaEnv` 生命周期、`DoString`、自定义 `CustomLoader`、`LuaTable` 缓存、`FullGc`。
- 目录落位（与《综合方案》§三一致）：

```
Assets/HotUpdate/Lua/
├── Main.lua                 # 入口：require 各模块
├── Framework/Class.lua, Event.lua, Timer.lua, UIBase.lua
├── Config/                  # Excel→Lua table 导出（后续）
└── Module/
```

- 验证：`LuaManager.Instance.DoString("CS.UnityEngine.Debug.Log('hello')")` 在 IL2CPP 下跑通。

### Phase 2：C#↔Lua 桥接（1 天）

- 写 `Framework/Lua/LuaEventBridge.cs`：把 `GameEvents` 的 `static event` 暴露给 Lua 订阅（`AddListener/RemoveListener`），并提供 `LuaTrigger` 从 Lua 广播回 C#。
- 白名单暴露：`StoryProgressionManager`、`OptimizedSceneManager`、`DialoguesModern`、`BrushGameManager` 配 `[LuaCallCSharp]`；回调 delegate 配 `[CSharpCallLua]`。
- 落地演示：Lua 监听 `OnFlagChanged` 打印日志，验证桥接闭环。

### Phase 3：版本管理 + Procedure 启动流程（1 天）

这是"完整热更流程"的骨架，复用《综合方案》§三 已规划的 `Framework/Procedure/`：

- 新建 `Framework/Config/VersionManager.cs`：管理本地版本号、下载版本清单 `version.json`、比较差异。
- 落地 5 个 Procedure：
  - `ProcedureSplash`：闪屏 + 初始化 `LuaEnv`（尽早挂虚拟机）。
  - `ProcedureCheckVersion`：请求服务器 `version.json`，比对本地版本。
  - `ProcedureUpdateResource`：遍历差异清单 → 下载 → MD5 校验 → 解压到 `PersistentDataPath`。
  - `ProcedurePreload`：`LuaManager.DoFile("Main")` + 预加载手势模板/配置。
  - 任一环节失败 → 走兜底（直接读 `StreamingAssets`）进入主场景。
- 服务器侧用**本地 HTTP 静态服务器模拟 CDN**（如 `python -m http.server` 或 `npx http-server`），`version.json` + 资源文件平铺即可。

### Phase 4：统一更新通道 + 三类热更合流（1–2 天）

- `VersionManager` 落地"可写目录优先 → StreamingAssets 兜底"加载策略。
- 打通三类热更物：
  1. **Lua 脚本**：`Assets/HotUpdate/Lua/*.lua.txt` → 打包为更新包 → `LuaManager` 通过 `CustomLoader` 读可写目录。
  2. **资源配置**：手势 XML / 对话 JSON / Boss SO 迁移出 `Resources`（复用《综合方案》P1.10/P1.11），标记 Addressables Group，热更下发。
  3. **C# 热补丁脚本**：热补丁 Lua 随脚本包一起下发。
- 验证：改一个 Lua 文件上传 CDN，重启客户端，不重新打包即可看到行为变化。

### Phase 5：Lua 逻辑试点（1–2 天）

选逻辑稳定、C# 依赖少、最能体现热更价值的模块，用 Lua 重写：

- 首选 **UI 流程逻辑**（主菜单 `MenuButtonManager`、展品面板编排）——"点按钮→淡入淡出→调 StartGame"写进 Lua。
- 次选 **对话分支编排**（`DialoguesModern` 加载流程 + `NPCDialogueStoryBridge` 的 Flag 分支）。
- 不迁移：`PDollar` 算法、`BossCombatManager` 状态机、框架层（保持 C#）。

### Phase 6：C# Hotfix 全流程（2 天，必修）

完整走一遍热补丁链：

1. 打开 `HOTFIX_ENABLE` 宏，目标类打 `[Hotfix]`（例如给 `PlayerControl.iscanplay` 相关逻辑或一个已知可优化点）。
2. 出包前执行 `XLua/Generate Code` + `XLua/Hotfix Inject In Editor`（注入工具）。注意：注入后不可再触发重编译，否则覆盖注入结果。
3. 写热补丁 Lua：`xlua.hotfix(CS.Xxx, 'Method', function(self, ...) ... end)`，用 `util.hotfix_ex` 实现"先跑原逻辑再叠加补丁"。
4. 出 IL2CPP 包 → 真机下发补丁 Lua → 验证 bug 修复/行为改变。
5. 处理 IL2CPP 代码剪裁：`[LuaCallCSharp]` / `[ReflectionUse]` 自动生成 `link.xml`。

> 这一阶段是简历最硬的加分项，务必做到"可复现的完整链路 + 一个真实可演示的补丁"。

### Phase 7：出包自动化 + 真机验证（1 天）

- 参考 xLua 官方 `13_BuildFromCLI` 例子，写 `Editor/Build/BuildPipeline.cs`：命令行一键"生成代码 → 注入 → 打 IL2CPP 包 → 生成 version.json → 上传 CDN"。
- 真机（Windows Standalone / Android）完整验证：首包运行 → 检测更新 → 下载 → 解压 → Lua 逻辑生效 → 热补丁生效。
- 产出可演示清单：改 Lua 不重打包、改 C# 靠补丁不重打包、改配置不重打包，三选一截图/录屏存档。

---

## 六、与现有文档的对接点（避免返工）

| xLua 动作 | 复用已有规划 | 冲突需注意 |
|-----------|-------------|-----------|
| `LuaManager`/`VersionManager` | 放 `Framework/`，`Game.Framework.asmdef` | 先拆 asmdef 再放，否则引用乱 |
| Lua 调 C# 单例 | 依赖 Phase 0 的 `MonoSingleton<T>` 12 管理器 | 先改单例，避免 `GetInstance()` 改名返工 |
| Lua 事件 | 依赖 `GameEvents` 双轨广播 | 旧 static event 一期保留，Lua 只走 `GameEvents` |
| 启动/更新流程 | 复用 `ProcedureCheckVersion/UpdateResource` | 别另写一套下载逻辑 |
| 手势 XML / Boss SO 热更 | 复用《综合方案》六、九章 Addressables 方案 | 与 Phase 4 合并做一次 |
| 对话 JSON 迁移 | 复用 P1.11 `Resources→StreamingAssets` | 与 Phase 5 试点合并做一次 |
| Hotfix 目标类 | 复用 Phase 0 单例改造后的类 | 注入需稳定编译，改类名后要重生成/重注入 |

---

## 七、风险与建议

1. **xLua × Unity 2022.3 + IL2CPP 兼容性是最大风险**：官方 features.md 宣称"各版本均支持"，最新 tag 为 v2.1.16；但官方仓库维护节奏较慢，务必先最小工程验证 `LuaEnv`、`Generate Code`、注入全链路，再进主项目；验证失败再考虑社区 fork。
2. **IL2CPP 代码剪裁**：未加 `LuaCallCSharp`/`ReflectionUse` 的类会被剪掉，热更后调用报 `attempt to call a nil value`——用 `link.xml` 或配置解决（官方 FAQ 已有说明）。
3. **注入与重编译的坑**：`Hotfix Inject` 之后不能再触发编译覆盖注入结果，出包脚本必须保证注入是最后一步（官方 FAQ 明确）。
4. **别过度 Lua 化**：只迁移"编排/UI/配置"，`PDollar`、`BossCombatManager`、框架层保持 C#（《综合方案》§6.3 已明确）。
5. **兜底必须有**：热更失败要能回退 `StreamingAssets` 首包，保证"更新挂了游戏还能玩"，这也是企业流程的标配。
6. **时间预算**：总约 8–10 天，且严格依赖 Phase 0 框架先落地；Phase 6（Hotfix）和 Phase 7（出包+真机）最易超时，建议预留 buffer。
