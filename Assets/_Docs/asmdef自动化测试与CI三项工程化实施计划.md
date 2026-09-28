# asmdef、自动化测试与 CI 三项工程化实施计划（3～4 个工作日版）

> 项目：华迪杯  
> Unity：2022.3.62f3c1 / URP 14.0.12  
> 计划周期：3 个工作日完成主体，第 4 个工作日用于完整回归与缓冲  
> 目标：建立最小但可持续扩展的程序集、测试与持续集成闭环，不在本轮进行大规模业务重构。

---

## 1. 当前状态与计划边界

### 1.1 已确认的现状

- `MainScene`、`YuScene`、`ChatScene`、`ChinaScene` 已加入 Build Settings。
- 当前 C# 工程检查结果为 **0 个错误、18 个警告**。
- `Packages/packages-lock.json` 已包含 Unity Test Framework 1.1.33 和 Code Coverage 1.2.6，但项目中尚无测试程序集和测试代码。
- `Assets/Scripts` 下尚无 `.asmdef`，大部分第一方代码仍编译进 `Assembly-CSharp`。
- 仓库中尚无 GitHub Actions、GitLab CI、Jenkins 等 CI 配置。
- `BrushSystem` 与 `MainScene` 当前存在双向业务依赖，不能在本轮直接拆成完全独立的 `Game.Brush` 和 `Game.Main`。
- `Packages/manifest.json` 中的 Newtonsoft.Json 使用本机绝对路径 `file:D:/project/Newtonsoft.Json-for-Unity-upm`，这是全新机器和 CI 环境的阻塞项。

以上结论来自静态项目检查和 C# 编译；Unity Play Mode、完整 Windows 构建及全新机器 CI 运行结果在实施前均属于 **未验证**。

### 1.2 本轮必须完成

1. 建立两个低风险的业务程序集：
   - `Game.Brush.Recognition`
   - `Game.Story`
2. 建立 Editor、EditMode Test、PlayMode Test 程序集。
3. 为手势识别和剧情状态补第一批核心测试。
4. 建立轻量场景冒烟测试。
5. 建立可自动编译、测试并生成 Windows Development Build 的 CI。
6. 输出测试结果、覆盖率、Unity 日志和构建产物。

### 1.3 本轮明确不做

- 不全量拆分 `Game.Runtime`、`Game.Brush`、`Game.UI`、`Game.SceneFlow`。
- 不重写 `OptimizedSceneManager`、`GameStateManager` 等大型管理器。
- 不接入 Quest 3、OpenXR、Android IL2CPP 构建。
- 不接入 xLua、HybridCLR 或 Addressables。
- 不测试真实 DeepSeek 网络请求。
- 不承诺全项目高覆盖率。

这些内容如果强行塞入 3～4 天，会显著提高场景引用、UnityEvent 和 Prefab 序列化损坏的风险。

---

## 2. 实施原则

1. **先保护现状，再做结构调整**：每天开始和结束都执行编译与核心流程检查。
2. **小步拆分**：只拆依赖边界清晰的手势算法和剧情状态，不直接拆整个 `Assets/Scripts`。
3. **保留 `.meta`**：移动脚本时必须连同原 `.meta` 一起移动，保持脚本 GUID 不变。
4. **不修改玩法**：本轮允许为可测试性增加接口或测试入口，但不改变玩家可见行为。
5. **每阶段独立提交**：任一阶段失败时可以单独回滚。
6. **CI 不使用真实密钥**：DeepSeek API Key、签名密码和许可证信息不得提交到仓库。

---

## 3. 目标目录与程序集

第一轮完成后的目标结构：

```text
Assets/
├── Scripts/
│   ├── BrushSystem/
│   │   └── PDollarGestureRecognizer/
│   │       └── Game.Brush.Recognition.asmdef
│   │
│   ├── MainScene/
│   │   └── Core/
│   │       └── Story/
│   │           ├── StoryProgressionManager.cs
│   │           ├── StoryConstants.cs
│   │           └── Game.Story.asmdef
│   │
│   └── Editor/
│       ├── Game.Editor.asmdef
│       └── Build/
│           ├── BuildCommand.cs
│           └── BuildValidation.cs
│
├── Tests/
│   ├── EditMode/
│   │   ├── Game.Tests.EditMode.asmdef
│   │   ├── GestureRecognizerTests.cs
│   │   ├── StoryProgressionTests.cs
│   │   └── StoryConditionTests.cs
│   │
│   └── PlayMode/
│       ├── Game.Tests.PlayMode.asmdef
│       └── BuildScenesSmokeTests.cs
│
└── _Docs/
    └── asmdef自动化测试与CI三项工程化实施计划.md

.github/
└── workflows/
    └── unity-ci.yml
```

### 3.1 第一轮依赖方向

```text
Game.Tests.EditMode ──→ Game.Brush.Recognition
                    └─→ Game.Story

Game.Tests.PlayMode ──→ Game.Story

Assembly-CSharp ──────→ Game.Brush.Recognition
                   └─→ Game.Story

Game.Editor：仅 Editor 平台
```

`BrushGameManager`、`NPCInteraction`、`DialoguesModern` 等集成代码本轮继续留在 `Assembly-CSharp`，避免为了赶工制造循环引用。

---

## 4. 三至四个工作日排期

## 第 1 天：建立基线与最小 asmdef

### 上午：基线和阻塞项

1. 保存当前 Git 状态并建立工程化功能分支。
2. 确认唯一主仓库和目标集成分支。
3. 记录当前 18 个编译警告，建立“允许旧警告、禁止新增警告”的初始基线。
4. 运行人工冒烟流程：
   - MainScene 启动；
   - NPC 对话；
   - 笔业进入与退出；
   - Bomb、Line、Horizontal_line；
   - MainScene 与子场景往返。
5. 处理 Newtonsoft.Json 的绝对路径依赖，使其能在新机器恢复。

### 下午：最小程序集拆分

1. 为 `PDollarGestureRecognizer` 创建 `Game.Brush.Recognition.asmdef`。
2. 将 `StoryProgressionManager.cs`、`StoryConstants.cs` 连同 `.meta` 移入 `Core/Story/`。
3. 创建 `Game.Story.asmdef`。
4. 为 `Assets/Scripts/Editor` 创建仅限 Editor 平台的 `Game.Editor.asmdef`。
5. 创建 EditMode、PlayMode 两个测试程序集。
6. 等待 Unity 重编译，检查所有场景与 Prefab 的 Missing Script。

### 当日验收

- Unity 无新增编译错误。
- 四个 Build Settings 场景仍可打开。
- `StoryProgressionManager` 场景引用未丢失。
- 笔业手势模板仍可加载。
- Unity Test Runner 能识别两个测试程序集。

### 回滚点

```text
build: 建立最小程序集与测试目录
```

---

## 第 2 天：核心自动化测试

### 上午：手势识别 EditMode Tests

实现以下测试：

1. 空训练集返回 `No match`。
2. 模板与自身匹配时返回正确类别。
3. 平移后的相同手势仍能识别。
4. 缩放后的相同手势仍能识别。
5. 明显不同的 Line 与 Bomb 不应得到相同高分。
6. 识别结果分数不得为 `NaN` 或无穷大。
7. 固定采样点数量的输入可以稳定重复执行。

注意：当前识别器内部使用固定 32 点缓冲区，测试输入必须遵守现有归一化约束；如果发现越界或异常，应先记录为缺陷，不在测试中掩盖。

### 下午：剧情测试与场景冒烟测试

实现剧情测试：

1. 未注册 Flag 默认返回 `false`。
2. `SetFlag` 后可以读取新值。
3. 重复设置相同值不会重复触发 `OnFlagChanged`。
4. 值变化时事件只触发一次。
5. `SetProgress`、`AddProgress`、`GetProgress` 结果正确。
6. `flag=true/false` 条件解析正确。
7. `progress=整数` 条件解析正确。
8. 空条件保持当前兼容行为。
9. 格式错误条件先锁定当前行为，不在本轮擅自改变。

实现轻量 PlayMode 冒烟测试：

1. 依次加载四个 Build Settings 场景。
2. 验证场景加载过程没有抛出未处理异常。
3. MainScene 中可以找到关键对象：
   - `GameFlowManager`
   - `StoryProgressionManager`
   - `GameStateManager`
   - `BrushSystem`
   - `EventSystem`
4. 测试结束后恢复 `Time.timeScale = 1`，清理测试创建的对象和 PlayerPrefs 测试键。

由于笔业运行时代码本轮仍在 `Assembly-CSharp`，强类型的 `BrushGameManager` PlayMode 测试延后；本轮只做识别算法测试和场景级冒烟验证。

### 当日验收

- EditMode 测试连续运行两次全部通过。
- PlayMode 冒烟测试连续运行两次全部通过。
- 测试不访问真实网络。
- 测试之间没有静态事件、GameObject、PlayerPrefs 或 `Time.timeScale` 污染。
- 可以生成 XML 测试结果和覆盖率报告。

### 覆盖率目标

- `Game.Brush.Recognition`：核心路径不低于 60%。
- `Game.Story`：核心状态和条件逻辑不低于 60%。
- 不设置全项目覆盖率硬门槛。

### 回滚点

```text
test: 添加手势识别与剧情核心测试
test: 添加四场景运行冒烟测试
```

---

## 第 3 天：CI 与自动构建闭环

### 上午：Unity 命令行入口

在 `Assets/Scripts/Editor/Build/` 实现：

- `BuildValidation`：
  - 检查四个正式场景是否存在且启用；
  - 检查产品版本和输出目录；
  - 检查关键构建依赖；
  - 验证失败时令 Unity 进程返回非零退出码。
- `BuildCommand`：
  - 构建 Windows x86_64 Development Build；
  - 输出到 `Builds/Windows/`；
  - 在日志中写入版本号、Commit SHA 和构建时间。

本地依次验证：

```text
Unity BatchMode 编译
Unity EditMode Tests
Unity PlayMode Tests
Unity Windows Development Build
```

### 下午：GitHub Actions

第一版优先使用 Windows 自托管 Runner，避免 2.36 GiB 项目反复下载 Unity 和大型资源。

PR 或普通 Push 执行：

```text
Checkout + Git LFS
  ↓
包依赖恢复和编译
  ↓
EditMode Tests
  ↓
PlayMode Tests
  ↓
上传 XML、Coverage 和 Editor.log
```

手动或夜间任务额外执行：

```text
全部测试
  ↓
Windows Development Build
  ↓
压缩构建目录
  ↓
上传构建产物
```

CI 必须保留：

- EditMode XML；
- PlayMode XML；
- 覆盖率报告；
- Unity Editor.log；
- Windows 构建；
- Commit SHA 和版本信息。

### 分支门禁

首轮只设置这些硬门禁：

- 编译成功；
- EditMode 全部通过；
- PlayMode 全部通过；
- 不允许新增本地绝对路径依赖；
- 不允许缺失 `.meta`；
- 不允许新增编译警告。

现有 18 个警告先作为基线记录，不要求在本轮全部清零。

### 当日验收

- 本地命令行可以执行测试。
- CI 可以被 Push 或手动触发。
- CI 失败时能返回明确的错误步骤和日志。
- 成功时可以下载测试报告。
- 夜间/手动任务可以生成可启动的 Windows Development Build。

### 回滚点

```text
ci: 添加Unity自动编译与测试流水线
ci: 添加Windows开发包自动构建
```

---

## 第 4 天：完整回归与缓冲（建议保留）

如果前三天全部顺利，第 4 天用于稳定化；如果出现 asmdef 引用、Unity 序列化或 CI 环境问题，第 4 天作为修复缓冲。

### 工作内容

1. 在干净工作目录重新克隆仓库。
2. 恢复 Git LFS 和 Unity 包。
3. 不依赖开发机额外目录打开项目。
4. 连续运行两次 EditMode 和 PlayMode 测试。
5. 运行完整 Windows 构建。
6. 人工回归四场景和笔业流程。
7. 检查：
   - Missing Script；
   - 丢失 UnityEvent；
   - 丢失 Prefab 引用；
   - 新增 Console Error；
   - 测试残留状态；
   - CI 产物是否可下载、解压和启动。
8. 补充维护说明和已知限制。

### 最终验收

只有同时满足以下条件，才视为本轮完成：

1. Unity 编辑器打开后无编译错误。
2. 四个正式场景均可加载。
3. 原有核心流程人工回归通过。
4. EditMode 和 PlayMode 测试连续两次通过。
5. CI 可在干净检出环境执行。
6. CI 可生成并保存 Windows Development Build。
7. 没有新增 Missing Script、丢失引用或编译警告。

---

## 5. CI 安全规则

以下内容不得写入仓库或 CI 日志：

- DeepSeek API Key；
- Unity 许可证内容；
- Android Keystore 密码；
- Meta App Secret；
- 开发者个人访问令牌。

本轮测试不调用真实 DeepSeek。`AIConfig.example.json` 只作为字段示例，真实配置继续保持 Git 忽略。以后需要正式构建时，通过 CI Secrets 或后端服务注入环境信息。

---

## 6. 主要风险与处理

| 风险 | 可能表现 | 处理方式 |
|---|---|---|
| asmdef 引用缺失 | Unity 出现类型或命名空间错误 | 只拆低耦合目录，逐个添加引用 |
| 脚本 GUID 改变 | Scene/Prefab 出现 Missing Script | 移动脚本时保留原 `.meta` |
| UnityEvent 类型迁移 | Bomb/Slash 事件不再触发 | 每次拆分后检查 MainScene 持久化事件并实测 |
| 静态单例污染测试 | 单独通过、一起运行失败 | TearDown 中销毁对象并清理静态事件 |
| `Time.timeScale` 残留 | 后续测试全部暂停 | 每个 PlayMode Test 强制恢复为 1 |
| 本地包路径 | CI 无法恢复依赖 | 第 1 天先移除绝对路径依赖 |
| 仓库和资源过大 | CI 检出、导入时间过长 | 首轮使用自托管 Runner 和缓存，资源治理另开任务 |
| 第三方脚本仍在预定义程序集 | 不能直接全量拆 `Game.Runtime` | 本轮不做全量拆分，后续逐插件处理 |

---

## 7. 本轮完成后的后续任务

本轮建立闭环后，再安排第二轮工程化：

1. 建立 `Game.Contracts`，加入 `IPlayerControlGate`、`IDialogueState`、`IStoryFlagService`、`IBrushState`。
2. 解除 `BrushSystem` 与 `MainScene` 的双向引用。
3. 建立完整的 `Game.Brush.asmdef`。
4. 为 `BrushGameManager`、场景切换和单例生命周期增加强类型 PlayMode Tests。
5. 拆分 `Game.UI`、`Game.SceneFlow`、`Game.Chat`。
6. 清理现有 18 个警告。
7. 在 Quest 3 接入后扩展 Android IL2CPP/ARM64 构建和真机测试。

这些内容不计入本轮 3～4 个工作日。

---

## 8. 建议提交顺序

```text
chore: 固定工程化改造前基线
build: 拆分手势识别与剧情程序集
test: 添加手势识别和剧情核心测试
test: 添加四场景运行冒烟测试
ci: 添加Unity自动编译与测试流水线
ci: 添加Windows开发包自动构建
docs: 添加三项工程化实施与维护说明
```

每项独立提交，禁止把 asmdef、测试、CI 和业务功能修改混入同一次提交。

---

## 9. 工期结论

- **3 天版本**：完成最小 asmdef、核心 EditMode Tests、轻量 PlayMode 冒烟测试和 CI 主流程。
- **4 天版本（推荐）**：在 3 天版本基础上增加干净克隆验证、完整 Windows 构建、人工全流程回归和问题缓冲。

因此本项目建议按 **4 个工作日**排期，对外承诺结果为“最小工程化闭环已建立”，而不是“整个项目已经完成企业级重构”。
