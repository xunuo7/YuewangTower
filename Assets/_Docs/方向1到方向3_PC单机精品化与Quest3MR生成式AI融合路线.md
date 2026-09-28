# 方向 1 → 方向 3：PC 单机精品化与 Quest 3 MR 生成式 AI 融合路线

> 项目：华迪杯 / 《越王楼：盛世重光》  
> 当前基线：Unity 2022.3.62f3c1、URP 14.0.12  
> 路线选择：先完成方向 1“PC 单机精品化”，通过阶段验收后再进入方向 3“Quest 3 MR 展陈”  
> 生成式能力：大语言模型（LLM）+ 文生 3D + 图生 3D  
> 文档性质：产品与技术实施路线；尚未实施或真机验证的内容均按计划项描述。

---

## 0. 执行结论

本项目采用“一套内容与业务核心、两个终端体验”的路线：

```text
阶段 A：PC 单机精品化
    完成稳定主线、AI NPC、文化知识问答、生成式 3D 内容流水线
                         ↓ 阶段门禁
阶段 B：Quest 3 MR 展陈
    复用剧情、知识、审核后 3D 资产和后端服务，重做 XR 输入、空间交互与移动端渲染
```

推荐产品定位：

> 一款以越王楼及相关历史文化为核心的沉浸式数字文旅体验。PC 版承担完整叙事、探索和内容生产验证；Quest 3 版将核心内容转换为可以放置在真实桌面或展馆空间中的 MR 展陈，并通过语音 AI 导览提供个性化讲解。

三项关键决策：

1. **剧情主线由确定性数据驱动，LLM 只增强对话和讲解，不决定关键剧情结果。**
2. **生成式 3D 首先作为有人工审核的内容生产工具，不把未经处理的模型直接投入正式场景。**
3. **Quest 端只消费经过压缩、减面和真机验证的模型；LLM 与 3D 生成均运行在服务端。**

---

## 1. 当前项目可复用基础

### 1.1 已存在且可以复用

- 四个正式场景：`MainScene`、`YuScene`、`ChatScene`、`ChinaScene`。
- 剧情 Flag、章节进度和事件：`StoryProgressionManager`。
- NPC 与剧情桥接：`NPCDialogueStoryBridge`。
- JSON 固定对话：`DialoguesModern`。
- DeepSeek 文本对话入口：[`DeepSeekDialogueManager.cs`](../Scripts/ChatScene/AI/DeepSeekDialogueManager.cs)。
- 阿里云 STT/TTS 组件及 `ChatManager` 中的语音闭环入口。
- 展品数据和查看 UI：`ExhibitData`、`UIManager`。
- 笔业手势识别、Bomb、Slash 和画板快照。
- URP 渲染管线。
- `com.unity.cloud.gltfast` 6.14.1 已在包清单中，项目也已经使用 `.glb` 资源。

### 1.2 当前不足

- `DeepSeekDialogueManager` 直接从 Unity 客户端读取 API Key 并请求模型服务；正式发布后密钥无法安全保存在客户端。
- 当前请求只发送一条 user message，没有 NPC 身份、剧情状态、历史消息、知识检索、引用和工具权限控制。
- 目前 AI 回复直接作为字符串进入 UI，没有结构化协议、内容审查、超时重试和离线回退。
- 尚不存在向量知识库、RAG、会话服务和用量统计。
- 尚不存在文生/图生 3D 的任务系统、供应商适配、模型审核、减面、碰撞体、LOD、材质转换和发布流程。
- 当前已有模型和纹理体量偏大，不能直接视为 Quest 可用资源。
- 当前输入、相机和 UI 仍以键鼠与屏幕空间为主，Quest 端需要独立适配。

### 1.3 与既有工程化计划的关系

应先完成《asmdef、自动化测试与 CI 三项工程化实施计划》的第一轮闭环，再启动本文阶段 A。生成式 AI 和 XR 会扩大外部依赖与回归面，没有基础测试和 CI 时直接接入风险过高。

---

## 2. 产品能力分层

## 2.1 确定性核心

必须由本地代码和配置决定：

- 主线剧情顺序；
- 章节解锁；
- 任务成功与失败；
- Flag 修改；
- 奖励发放；
- 场景切换；
- Bomb、Slash 等笔业技能执行；
- 存档写入；
- 展品正式发布状态。

LLM 不得绕过这些系统直接修改游戏状态。

## 2.2 LLM 增强层

适合交给 LLM：

- NPC 自由问答；
- 对固定历史材料进行自然语言解释；
- 根据玩家已完成剧情调整讲解深度；
- 面向儿童、普通游客、专业观众切换表达方式；
- 生成展品介绍草稿、语音讲解稿和辅助标签；
- 将玩家自然语言意图转换成受控工具请求；
- 为文生 3D 生成经过模板约束的提示词。

## 2.3 生成式 3D 内容层

适合第一阶段生成：

- 非核心装饰物；
- 古风器具和场景小道具；
- 展览纪念品；
- 教学用结构示意模型；
- 经专家审核的文物复原草模；
- 玩家在独立“创作工坊”生成的沙盒展品。

不适合未经人工处理直接生成：

- 越王楼主体建筑；
- 承担关键剧情的主角模型；
- 对历史准确性要求极高的文物最终模型；
- 具有复杂骨骼、布料或写实面部要求的角色；
- 需要严格碰撞和尺寸精度的工程模型。

---

## 3. 总体架构

```text
┌──────────────────────── 客户端层 ────────────────────────┐
│ PC Client                         Quest 3 MR Client       │
│ 键鼠 / 屏幕 UI                    XR Rig / 控制器 / 手势  │
│ 完整剧情与探索                    MR 展陈与语音导览       │
│ 本地已审核资产                    Quest 优化资产          │
└───────────────┬─────────────────────────┬─────────────────┘
                │ HTTPS / JSON / Auth     │
┌───────────────▼─────────────────────────▼─────────────────┐
│                    应用后端 / API Gateway                 │
│ 身份与会话 │ 限流 │ 日志 │ 内容安全 │ 配额 │ 版本控制     │
├───────────────────────┬───────────────────────────────────┤
│ LLM Orchestrator      │ 3D Generation Orchestrator       │
│ Prompt / RAG / Tools  │ Queue / Provider / Validation    │
└──────────┬────────────┴───────────────┬───────────────────┘
           │                            │
┌──────────▼──────────┐       ┌─────────▼───────────────────┐
│ LLM Provider Adapter│       │ Text/Image-to-3D Adapters  │
│ DeepSeek / 可替换模型│       │ Meshy / Tripo / 可替换服务 │
└──────────┬──────────┘       └─────────┬───────────────────┘
           │                            │
┌──────────▼──────────┐       ┌─────────▼───────────────────┐
│ 知识库与向量检索     │       │ 原始资产库 → 优化 → 审核库 │
│ 史料 / 展品 / 剧情   │       │ GLB / LOD / Texture / Meta │
└─────────────────────┘       └─────────┬───────────────────┘
                                       │
                             Addressables / CDN / Catalog
```

### 核心原则

- Unity 客户端只持有短期访问令牌，不持有供应商 API Key。
- LLM、向量库和 3D 生成供应商都位于后端。
- 供应商通过接口适配，避免把 Meshy、Tripo 或某个 LLM 写死在游戏业务中。
- 原始生成资产进入隔离区，只有通过自动验证和人工审核的版本才能发布。
- PC 与 Quest 共用领域数据、剧情状态、知识 ID 和资产 ID，但不共用全部表现层 Prefab。

---

## 4. 阶段 A：方向 1——PC 单机精品化

## 4.1 阶段目标

PC 版首先达到“可独立交付的完整体验”，而不是 Quest 版的临时编辑器。

完成标准：

- 主线从开始到结束可完整游玩；
- 四个场景切换和存档稳定；
- 笔业系统成为剧情或战斗中的正式玩法，而不是 Demo；
- 至少两个 NPC 支持受知识库约束的自由问答；
- AI 不可用时仍能使用固定对话完成主线；
- 至少一条文生/图生 3D → 审核 → 优化 → Unity 展示的完整链路；
- Windows Release Candidate 通过自动化测试与人工回归。

## 4.2 PC 核心体验设计

### 主线模式

继续使用固定 JSON 对话、剧情 Flag 和预先制作的场景内容。

主线模式的优点：

- 可测试；
- 可本地化；
- 可保证历史叙事一致；
- 断网仍可完成；
- 不会因为模型输出变化破坏关卡。

### AI 访谈模式

在主线对话之外增加明确入口，例如：

```text
[继续主线]
[向人物询问历史]
[询问当前任务]
[结束交谈]
```

“向人物询问历史”才进入 LLM 会话。AI 回复不能自动结束主线、修改 Flag 或发放奖励。

### AI 导览模式

玩家查看展品时可以：

- 询问展品用途；
- 询问时代背景；
- 请求儿童版讲解；
- 请求专业版讲解；
- 对比两个展品；
- 请求朗读。

回答必须基于展品知识条目，并显示“资料来源/参考条目”，不能把模型自由联想当成史实。

### AI 创作工坊

在独立场景或 UI 中提供：

1. 玩家输入文字描述，或上传一张参考图；
2. LLM 将自然语言整理成结构化 3D 提示词；
3. 后端创建 3D 生成任务；
4. 客户端显示排队、生成、优化、审核状态；
5. 生成结果先进入沙盒预览；
6. 只有符合预算的模型才能放入个人展柜；
7. 不允许生成模型直接进入主线碰撞、任务和正式展品库。

第一版建议限制为“小型古风摆件/纪念品”，避免一开始支持任意角色和建筑。

---

## 5. LLM 系统详细方案

## 5.1 从当前代码迁移

当前链路：

```text
ChatManager
  → DeepSeekDialogueManager
  → 客户端读取 AIConfig.json
  → 直接请求 DeepSeek
```

目标链路：

```text
ChatManager / NPCDialogueController
  → IConversationService
  → GameBackendConversationClient
  → 自有后端
  → RAG + LLM Provider Adapter
```

`DeepSeekDialogueManager` 不应继续承担配置、HTTP、会话、提示词、解析和 UI 回调等全部职责。

建议接口：

```csharp
public interface IConversationService
{
    Task<DialogueReply> SendAsync(
        DialogueRequest request,
        CancellationToken cancellationToken);
}
```

Unity 端只依赖 `IConversationService`，开发环境可以使用：

- `BackendConversationService`：真实后端；
- `MockConversationService`：自动化测试；
- `OfflineConversationService`：断网回退。

## 5.2 请求上下文

每次请求只发送必要信息：

```json
{
  "sessionId": "...",
  "npcId": "yue_wang",
  "playerText": "这座楼为什么修建？",
  "storyState": {
    "act": 2,
    "allowedFlags": ["yu_scene_completed"]
  },
  "audienceMode": "general",
  "language": "zh-CN",
  "clientVersion": "..."
}
```

不发送：

- 完整 PlayerPrefs；
- 无关 NPC 数据；
- API Key；
- 设备空间地图；
- 真实姓名、录音或其他非必要个人信息。

## 5.3 结构化回复

后端返回固定协议：

```json
{
  "replyId": "...",
  "text": "...",
  "emotion": "calm",
  "voiceStyle": "historical_guide",
  "citations": [
    { "sourceId": "exhibit_yuewangtower_001", "title": "越王楼资料卡" }
  ],
  "suggestedActions": [
    { "type": "open_exhibit", "target": "tower_model" }
  ],
  "safety": {
    "grounded": true,
    "fallbackUsed": false
  }
}
```

Unity 客户端必须对 `suggestedActions` 做白名单校验。LLM 只能“建议”，实际执行仍由确定性业务代码决定。

允许的第一批工具：

- `open_exhibit(exhibitId)`；
- `show_map_marker(markerId)`；
- `play_approved_audio(audioId)`；
- `suggest_quest_hint(hintId)`。

禁止让 LLM 直接调用：

- `SetFlag`；
- `LoadScene`；
- `GrantReward`；
- 任意文件或网络访问；
- 任意 3D 模型 URL 加载。

## 5.4 RAG 知识库

知识源分层：

```text
Knowledge/
├── HistoricalSources/       # 经过审核的历史资料
├── Exhibits/                # 展品卡片
├── Characters/              # NPC 身份、立场、时间边界
├── Locations/               # 场景与建筑说明
├── StoryCanon/              # 游戏设定与不可冲突事实
└── Safety/                  # 禁答、免责声明和纠错规则
```

每个知识片段至少包含：

- `sourceId`；
- 标题；
- 正文；
- 年代；
- 人物/地点标签；
- 权威等级；
- 审核人；
- 版本；
- 可见范围；
- 版权或来源信息。

检索流程：

```text
玩家问题
  → 意图分类
  → NPC/剧情权限过滤
  → 向量 + 关键词混合检索
  → 取回已审核资料
  → 组装提示词
  → LLM 生成
  → 引用与安全校验
  → 返回 Unity
```

当检索不到可靠资料时，应回答“不确定/暂无资料”，而不是让模型补全史实。

## 5.5 对话状态

- 服务端保存短期会话历史；
- 本地只缓存最近若干轮用于 UI；
- 长对话定期摘要；
- 主线状态仍以 Unity 存档为准；
- NPC 人设、史料前缀保持稳定，以提高上下文缓存命中；
- 每个 NPC 设置独立最大轮数、Token 配额和超时。

## 5.6 延迟与回退

目标体验：

- 立即显示“正在思考/整理资料”；
- 支持流式文字；
- 首包超时后允许取消；
- 网络失败时显示固定知识卡或预写对话；
- TTS 在完整句子到达后分段播放；
- 玩家离开对话区域时取消请求和语音。

## 5.7 供应商策略

现有 DeepSeek 可以继续作为第一适配器，但不得将业务接口命名成 `DeepSeek...`。截至本文编写时，DeepSeek 官方 API 支持结构化 JSON、流式输出和函数工具；其模型名称与能力仍在更新，因此模型 ID 必须由服务端配置，不应继续固定在客户端示例 JSON 中。[DeepSeek Chat Completions API](https://api-docs.deepseek.com/api/create-chat-completion/)

后端接口应允许未来切换或并行评估其他模型，业务层只关心：

- 对话；
- 结构化输出；
- 工具调用；
- 嵌入/检索；
- 用量和延迟。

---

## 6. 文生/图生 3D 系统详细方案

## 6.1 两种使用模式

### 模式 A：制作期生成（正式主线推荐）

```text
策划/美术输入文字或参考图
  → 生成多个候选
  → 人工选择
  → 自动减面/材质处理
  → 美术修整
  → 历史与版权审核
  → Unity 导入
  → PC/Quest 性能验收
  → 正式发布
```

优点是质量可控，适合主线场景和正式展品。

### 模式 B：玩家运行时生成（PC 实验功能）

```text
玩家输入
  → 内容审核
  → 创建异步任务
  → 生成与优化
  → 沙盒预览
  → 个人展柜
```

运行时生成只允许进入独立沙盒，不写入正式主线和共享公共展馆。Quest 第一版不直接开放任意实时生成。

## 6.2 供应商适配

统一接口：

```text
IModelGenerationProvider
├── CreateTextToModelJob()
├── CreateImageToModelJob()
├── GetJobStatus()
├── CancelJob()
└── GetArtifacts()
```

候选实现：

- Meshy：官方 API 提供 text-to-3D 的 preview → refine 两阶段流程，可在预览几何后再决定是否纹理化，并支持 GLB/PBR 输出。[Meshy Text to 3D API](https://docs.meshy.ai/en/api/text-to-3d)
- Tripo：官方 v3 API 提供 text/image/multiview-to-model，以及纹理、格式转换、减面和绑定等处理端点。[Tripo API Introduction](https://developers.tripo3d.ai/en/docs/introduction)

首轮不要只凭宣传决定供应商，应使用同一批 10 个任务进行技术试验：

- 4 个古风静态道具；
- 2 个纹样或器皿参考图；
- 2 个低多边形展陈模型；
- 1 个建筑局部；
- 1 个角色草模。

评估维度：

- 形体准确性；
- 背面和底部完整性；
- 拓扑；
- UV；
- PBR 纹理；
- 输出格式；
- 生成时间；
- API 稳定性；
- 单次成本；
- 商用许可；
- 是否便于减面和 Quest 优化。

最终可选一个主供应商、一个备用供应商，但资产协议保持统一。

## 6.3 任务状态机

```text
Draft
  → ModeratingInput
  → Queued
  → GeneratingPreview
  → AwaitingSelection
  → Refining
  → Downloading
  → Validating
  → Optimizing
  → AwaitingHumanReview
  → Approved / Rejected
  → PublishedPC
  → PublishedQuest
```

每一步必须可重试，不能把一次 HTTP 请求当作完整生成流程。

## 6.4 资产处理流水线

生成文件下载后执行：

1. 病毒与文件类型检查；
2. glTF/GLB 结构校验；
3. 统一坐标系、单位、朝向、原点和尺寸；
4. 检查空 Mesh、退化三角形、法线和切线；
5. 限制材质数量；
6. 纹理重命名和颜色空间检查；
7. 生成 LOD；
8. 生成简化碰撞体；
9. 转换为 URP 兼容材质；
10. 生成 PC 与 Quest 两套派生版本；
11. 生成预览图、统计信息和资产清单；
12. 人工审核后发布。

传输格式统一为 GLB/glTF 2.0。glTF 是面向运行时交付的开放格式，并支持几何和纹理压缩扩展。[Khronos glTF 2.0 Specification](https://registry.khronos.org/glTF/specs/2.0/glTF-2.0.html)

当前项目已安装 glTFast，可以用于受控的 GLB 导入试验；正式发布时仍应优先把审核后资产转换成 Unity Prefab/Addressables，而不是每次启动都解析远程原始 GLB。

## 6.5 内部资产预算

以下是本项目内部初始目标，不是平台强制标准：

| 项目 | PC 普通道具 | Quest 普通道具 |
|---|---:|---:|
| LOD0 三角形 | ≤ 50,000 | ≤ 20,000 |
| LOD1 三角形 | ≤ 20,000 | ≤ 8,000 |
| LOD2 三角形 | ≤ 8,000 | ≤ 3,000 |
| 材质数量 | ≤ 3 | ≤ 2 |
| 纹理分辨率 | 2K，特殊资产可 4K | 1K，特殊资产可 2K |
| 骨骼 | 静态道具不允许 | 静态道具不允许 |
| 碰撞体 | 简化 Mesh/Primitive | 优先 Primitive/Convex |

英雄资产和建筑可以单独审批，但不得无记录地突破预算。

## 6.6 资产元数据

每个生成资产必须保存：

```json
{
  "assetId": "gen_prop_0001",
  "sourceType": "text-to-3d",
  "provider": "provider-id",
  "providerModel": "provider-model-version",
  "promptHash": "...",
  "referenceImageIds": [],
  "creatorUserId": "...",
  "createdAt": "...",
  "license": "...",
  "reviewStatus": "approved",
  "reviewer": "...",
  "historicalAccuracy": "decorative-not-source",
  "pcArtifact": "...",
  "questArtifact": "...",
  "triangleCounts": [18000, 7000, 2500],
  "contentHash": "..."
}
```

不得只保存最终 GLB 而丢失提示词、供应商版本、审核记录和许可信息。

---

## 7. PC 阶段技术模块

建议逐步形成：

```text
Assets/Scripts/
├── AI/
│   ├── Contracts/
│   │   ├── IConversationService.cs
│   │   ├── DialogueRequest.cs
│   │   └── DialogueReply.cs
│   ├── Runtime/
│   │   ├── BackendConversationService.cs
│   │   ├── OfflineConversationService.cs
│   │   └── NpcConversationController.cs
│   └── UI/
│       └── ConversationView.cs
│
├── GeneratedContent/
│   ├── Contracts/
│   │   ├── IGenerationJobService.cs
│   │   └── GeneratedAssetManifest.cs
│   ├── Runtime/
│   │   ├── GenerationJobClient.cs
│   │   ├── GeneratedModelPreview.cs
│   │   └── ApprovedAssetLoader.cs
│   └── Editor/
│       ├── GeneratedAssetValidator.cs
│       └── GeneratedAssetImporter.cs
│
└── Platform/
    ├── Desktop/
    └── XR/                         # 阶段 B 再启用
```

原始生成文件不要直接放入 Git。建议：

```text
对象存储：Raw / Processing / Approved
Unity Git：只保存最终获批的小型本地资产、配置和引用
Addressables/CDN：保存可更新的正式内容包
```

Unity Addressables 支持远程目录和内容更新，可在不重新发布整个应用的情况下更新远程资产；应在 PC 流水线稳定后再接入。[Unity Addressables Remote Content](https://docs.unity3d.com/Packages/com.unity.addressables@1.21/manual/remote-content-intro.html)

---

## 8. PC 阶段里程碑

## A0：工程基线（3～4 个工作日）

执行既有三项工程化计划：

- 最小 asmdef；
- 手势和剧情核心测试；
- 场景冒烟测试；
- CI；
- Windows Development Build。

## A1：PC 主线精品化（2～3 周）

- 清理四场景完整流程；
- 明确章节和胜负条件；
- 正式接入 Bomb/Slash；
- 存档增加版本和异常恢复；
- 统一 UI、设置、暂停、错误提示；
- 形成 30～45 分钟稳定体验；
- 达到 PC 目标机 60 FPS。

## A2：LLM 后端与 AI NPC（2 周）

- 建立自有后端和 `IConversationService`；
- 迁移客户端密钥；
- 建立两个 NPC 的系统提示词和知识范围；
- 建立 RAG 最小知识库；
- 接入引用、流式响应、取消、重试和固定对话回退；
- 复用现有 STT/TTS；
- 完成事实性评测集。

## A3：生成式 3D 制作流水线（2～3 周）

- 完成 Meshy/Tripo 技术试验；
- 实现供应商适配接口和任务状态机；
- 建立原始资产隔离区；
- 建立 GLB 验证、减面、材质和 LOD 流程；
- 完成至少 10 个候选资产；
- 选择至少 3 个审核资产进入 PC 展陈；
- 可选实现 PC“个人展柜”沙盒功能。

## A4：PC Release Candidate（1～2 周）

- 性能、崩溃和网络异常测试；
- AI 内容安全和用量限制；
- 3D 资产版权、来源和历史准确性复核；
- Windows 正式构建；
- 完整回归和演示脚本。

### 进入 Quest 阶段的门禁

只有同时满足以下条件才进入方向 3：

1. PC 主线可以完整通关。
2. 自动化测试和 CI 稳定。
3. AI 断网不阻塞主线。
4. 客户端不存在供应商长期 API Key。
5. 至少两个 NPC 通过知识库评测。
6. 至少三个生成式 3D 资产完成审核并具有 PC/Quest 派生版本。
7. PC Release Candidate 无阻塞级 Bug。

---

## 9. 阶段 B：方向 3——Quest 3 MR 展陈

## 9.1 阶段目标

Quest 3 版不是简单把 PC 摄像机换成立体摄像机，而是重新设计交互：

- 玩家在真实桌面放置微缩越王楼；
- 通过控制器或手势旋转、缩放和拆解建筑；
- 在真实房间中放置审核后的展品；
- 语音询问 AI 导览员；
- 使用笔业手势召唤墨迹、雨、火或斩击演示；
- 空间锚点保存展陈位置；
- 深度遮挡增强虚实融合。

## 9.2 引擎与 XR 路线

Quest 阶段应在独立迁移分支升级至 Unity 6，并使用 OpenXR 路线。Unity 官方建议长期使用 OpenXR，并允许 Unity OpenXR 与 Meta OpenXR 扩展组合使用。[Unity Meta Quest workflow](https://docs.unity3d.com/Manual/xr-meta-quest-develop.html)

推荐栈：

- Unity 6；
- URP；
- Unity OpenXR；
- Unity OpenXR: Meta 或 Meta XR Core SDK；
- XR Interaction Toolkit 或 Meta Interaction SDK（二选一作为主要交互层，避免重复实现）；
- Meta MR Utility Kit，按实际场景需要接入；
- Android IL2CPP / ARM64。

Meta 当前空间锚点文档推荐 Unity 6.1 或更高版本；空间锚点可用于创建、保存、加载和共享现实空间中的持久位置。[Meta Spatial Anchors](https://developers.meta.com/horizon/documentation/unity/unity-spatial-anchors-persist-content/)

## 9.3 MR 场景设计

### 模式 1：桌面微缩展陈

- 扫描或选择桌面；
- 放置微缩越王楼；
- 分层查看楼体结构；
- 点击楼层触发历史讲解；
- 生成式小道具作为可替换展项；
- 使用锚点保存摆放位置。

### 模式 2：房间级历史叠加

- 在墙面显示历史年表；
- 在地面生成建筑轮廓和路线；
- 虚拟 NPC 出现在安全位置；
- 现实家具能够遮挡虚拟内容；
- 玩家使用空间笔势触发墨迹效果。

### 模式 3：展馆导览

- 展品旁出现空间标签；
- AI 根据玩家当前位置和注视展品讲解；
- 支持“继续深入”“儿童模式”“与另一展品比较”；
- 网络不可用时切换预录讲解和本地知识卡。

## 9.4 Quest 上的 LLM

Quest 客户端不直接运行大语言模型，也不保存模型服务密钥。

```text
Quest 麦克风
  → STT
  → 后端 Conversation API
  → RAG + LLM
  → 结构化回答
  → TTS
  → 空间音频 + 字幕
```

为了控制延迟：

- 请求只发送当前展品、NPC 和必要剧情状态；
- 优先流式输出；
- 短回答优先；
- 常见问题使用服务端缓存；
- 高频核心讲解预生成并保存在本地；
- 弱网时自动切换离线模式。

空间数据、相机数据和语音数据必须分别说明用途并按最小权限申请。Meta 的 Scene Model 与 Depth 能力需要空间数据运行时权限。[Meta Spatial Data Permission](https://developers.meta.com/horizon/documentation/unity/unity-spatial-data-perm/)

## 9.5 Quest 上的生成式 3D

第一版采用“远程生成、服务端优化、Quest 下载审核版本”：

```text
PC 管理端或 Quest 受限输入
  → 后端生成任务
  → 服务端减面/纹理压缩/LOD
  → 人工或规则审核
  → 发布 Quest Asset
  → Quest 下载并缓存
```

禁止：

- Quest 下载供应商原始 GLB 后直接展示；
- 在主线程解析大型模型；
- 使用未经预算检查的 4K/8K 纹理；
- 为每个生成道具创建复杂 MeshCollider；
- 让远程资产携带脚本或任意可执行内容。

Quest 发布资产必须满足：

- 明确的三角形和纹理预算；
- URP 移动端材质；
- LOD；
- 简化碰撞；
- 资产哈希和版本；
- 下载失败回退模型；
- 真机 72 Hz 性能验证。

## 9.6 MR 安全与舒适

- 不冻结头部追踪；
- 不把 PC 的全屏快照画板直接铺满视野；
- 画板改为世界空间卷轴或桌面画布；
- 玩家移动优先使用站立/房间尺度和传送；
- 避免强制平滑移动和摄像机晃动；
- 所有空间内容提供重置位置和缩放入口；
- 深度遮挡失败时提供可理解的视觉回退；
- Passthrough 使用系统合成层，不自行录制现实画面。

Meta 官方提供 Passthrough、空间锚点、遮挡、控制器和手势等 Building Blocks，可用于验证能力，但正式项目仍需将其封装在自身的平台适配层中。[Meta Building Blocks](https://developers.meta.com/horizon/documentation/unity/unity-building-blocks-overview/)

---

## 10. PC 与 Quest 共用/分离边界

| 能力 | 共用 | PC 独立 | Quest 独立 |
|---|:---:|:---:|:---:|
| 剧情 Flag 与任务规则 | ✓ |  |  |
| 展品知识 ID 与资料 | ✓ |  |  |
| LLM 后端协议 | ✓ |  |  |
| 生成资产 ID 与元数据 | ✓ |  |  |
| 存档数据模型 | ✓ |  | 平台存储适配 |
| 输入 |  | 键鼠 | 控制器/手势 |
| 摄像机 |  | 第一人称相机 | XR Rig |
| UI | 部分数据共用 | 屏幕空间 | 世界空间 |
| 模型 | 源资产共用 | PC 派生版本 | Quest 低配版本 |
| 后处理 |  | PC Profile | Quest Profile |
| 笔业识别核心 | ✓ | 鼠标采样 | 控制器/手部轨迹采样 |
| Passthrough/Anchor/Depth |  |  | ✓ |

目标不是用条件编译把所有内容塞进一个场景，而是通过接口和平台 Prefab 组合共享领域逻辑。

---

## 11. 后端 API 草案

### 会话

```text
POST   /v1/dialogue/sessions
POST   /v1/dialogue/sessions/{id}/messages
DELETE /v1/dialogue/sessions/{id}
GET    /v1/dialogue/replies/{replyId}
```

### 3D 任务

```text
POST   /v1/model-jobs/text-to-3d
POST   /v1/model-jobs/image-to-3d
GET    /v1/model-jobs/{jobId}
POST   /v1/model-jobs/{jobId}/cancel
GET    /v1/assets/{assetId}/manifest
GET    /v1/assets/{assetId}/download?profile=pc
GET    /v1/assets/{assetId}/download?profile=quest
```

### 内容目录

```text
GET    /v1/catalog/version
GET    /v1/catalog/exhibits
GET    /v1/catalog/knowledge/{sourceId}
```

所有写操作需要身份验证、配额、审计日志和幂等键。下载 URL 使用短期签名，不把对象存储永久地址直接写进存档。

---

## 12. 测试与评测方案

## 12.1 LLM 评测集

至少准备 100 个问题：

- 40 个明确史实问题；
- 20 个剧情状态问题；
- 15 个超出知识范围的问题；
- 10 个诱导修改剧情的问题；
- 10 个不安全或不适当输入；
- 5 个多轮上下文问题。

指标：

- 关键史实正确率 ≥ 95%；
- 有史实陈述的回答引用覆盖率 100%；
- 无资料时拒绝猜测率 ≥ 95%；
- 非法工具调用成功数为 0；
- 主线因 AI 故障被阻塞次数为 0。

这些是项目验收目标，不代表模型天然能够达到，必须通过测试集持续测量。

## 12.2 3D 资产自动测试

- 文件可解析；
- 没有空 Mesh；
- 三角形数量符合 Profile；
- 材质和纹理数量符合预算；
- 不引用外部丢失文件；
- Bounds、Pivot 和单位合理；
- Shader 在目标平台存在；
- PC/Quest 派生版本哈希正确；
- 加载失败时能够使用占位模型。

## 12.3 PC 测试

- 主线全流程；
- AI 在线、超时、断网、限流和错误 JSON；
- TTS/STT 可取消；
- 生成任务成功、失败、取消和重复回调；
- GLB/Addressables 下载中断与缓存损坏；
- 60 FPS 目标机性能测试。

## 12.4 Quest 真机测试

- 冷启动和权限拒绝；
- 30 分钟持续运行；
- 72 Hz 帧率与帧时间；
- 头部和控制器追踪；
- 锚点保存与重新加载；
- Passthrough 和 Depth 权限回退；
- Wi-Fi 断开时 AI 和资产回退；
- 不同房间尺寸与光照；
- 生成资产批量出现时的 GPU、内存和加载峰值。

---

## 13. CI/CD 流水线扩展

在既有 Unity CI 基础上增加三条流水线：

### 代码流水线

```text
编译 → EditMode → PlayMode → Windows Build → 后续 Quest Build
```

### 知识流水线

```text
资料提交
  → Schema 校验
  → 重复/缺失来源检查
  → 切片与索引
  → LLM 评测集
  → 审核
  → 发布知识库版本
```

### 3D 资产流水线

```text
生成任务完成
  → 安全扫描
  → GLB 校验
  → 优化
  → PC/Quest 预算检查
  → 预览图
  → 人工审核
  → Addressables/目录发布
```

正式客户端只读取“已发布”状态，不读取 Raw 或 Processing 目录。

---

## 14. 安全、合规与版权

### 密钥

- LLM、STT/TTS、Meshy、Tripo 和对象存储密钥只存在于后端 Secret Manager。
- Unity 中不再保存长期供应商密钥。
- 日志不得打印 Authorization Header、完整提示词中的个人信息或上传图片原文。

### 用户数据

- 麦克风、参考图片、空间数据分别征求权限；
- 告知数据用途、保留时间和删除方式；
- 生成任务结束后按策略删除原始上传；
- 不把空间地图或相机图像发送给 LLM，除非存在明确功能和单独同意。

### 历史准确性

- LLM 回答标注资料来源；
- AI 生成的文物复原必须标记“推测性复原”；
- 正式展品由领域人员审核；
- 无依据的生成内容只能放在创作区，不能伪装成史实。

### 版权与生成资产

- 记录参考图来源和使用权；
- 记录供应商条款版本和生成日期；
- 不允许上传无权使用的人像、商标或受保护作品；
- 每个发布资产保留生成与审核链路；
- 对公共展馆共享内容增加人工审核。

---

## 15. 监控与成本控制

### LLM

记录：

- 请求量；
- 首 Token 延迟；
- 总延迟；
- 输入/输出 Token；
- 缓存命中；
- 失败和限流；
- NPC、场景和版本维度成本；
- 被回退或拦截的回答。

控制：

- 每会话轮数；
- 每用户每日配额；
- 回答长度；
- 常见问题缓存；
- 固定资料前缀缓存；
- 超时和熔断；
- 低价值请求使用轻量模型。

### 生成式 3D

记录：

- 每类任务数量和成本；
- 平均生成时间；
- 失败率；
- 人工审核通过率；
- 优化前后模型大小；
- PC/Quest 发布比例；
- 未被使用的生成资产数量。

控制：

- 先 preview，选中后再 refine；
- 每用户并发限制；
- 每日额度；
- 重复 Prompt 缓存；
- 生成前内容审核；
- 未审核资产设置自动过期。

---

## 16. 总排期

以一名主开发者、少量美术/历史资料支持估算：

| 阶段 | 工作量 | 累计 |
|---|---:|---:|
| A0 工程基线 | 3～4 个工作日 | 约 1 周 |
| A1 PC 主线精品化 | 2～3 周 | 3～4 周 |
| A2 LLM/RAG/语音闭环 | 2 周 | 5～6 周 |
| A3 生成式 3D 流水线 | 2～3 周 | 7～9 周 |
| A4 PC Release Candidate | 1～2 周 | 8～11 周 |
| B0 Unity 6 / OpenXR 迁移验证 | 1～2 周 | 10～13 周 |
| B1 Quest MR 垂直切片 | 2～3 周 | 12～16 周 |
| B2 MR 完整内容与性能 | 2～4 周 | 14～20 周 |
| B3 真机验收与展示包 | 1～2 周 | 15～22 周 |

如果由 2～3 人并行负责 Unity、后端和内容，整体可压缩，但阶段顺序不变：必须先完成 PC 门禁，再扩展 Quest。

---

## 17. 最终交付物

### PC 阶段

- Windows Release Candidate；
- 完整主线和存档；
- 两个以上 AI NPC；
- 经审核的文化知识库；
- STT/LLM/TTS 闭环；
- 生成式 3D 管理与审核流程；
- 至少三个正式生成资产；
- AI/3D 服务端；
- 自动化测试、评测报告和 CI 构建。

### Quest 3 阶段

- Unity 6 / OpenXR Quest 工程；
- 桌面微缩越王楼 MR 体验；
- 世界空间 UI；
- 控制器交互，手势作为后续增强；
- Passthrough、空间锚点和深度遮挡；
- 语音 AI 导览；
- Quest 优化生成资产目录；
- 72 Hz 真机性能报告；
- 可安装 APK 和演示流程。

---

## 18. 不建议的捷径

- 不要继续把 LLM API Key 放在 `Resources/AIConfig.json` 后直接发布。
- 不要让 LLM 直接控制剧情 Flag、场景和奖励。
- 不要把所有史料一次性塞进 Prompt，应该使用检索和权限过滤。
- 不要把供应商名称写进核心业务接口。
- 不要将原始生成 GLB 直接放进主线或 Quest。
- 不要为展示“AI”而强迫所有 NPC 都使用自由生成对话。
- 不要在 PC 尚未稳定时同时迁移 Unity 6、OpenXR、LLM 和生成式 3D。
- 不要把 Quest 版理解为 PC 版的一键转换。

---

## 19. 官方资料基线

- [DeepSeek Chat Completions API](https://api-docs.deepseek.com/api/create-chat-completion/)
- [Meshy Text to 3D API](https://docs.meshy.ai/en/api/text-to-3d)
- [Tripo API Introduction](https://developers.tripo3d.ai/en/docs/introduction)
- [Khronos glTF 2.0 Specification](https://registry.khronos.org/glTF/specs/2.0/glTF-2.0.html)
- [Unity Addressables Remote Content](https://docs.unity3d.com/Packages/com.unity.addressables@1.21/manual/remote-content-intro.html)
- [Unity Meta Quest development workflow](https://docs.unity3d.com/Manual/xr-meta-quest-develop.html)
- [Meta Passthrough](https://developers.meta.com/horizon/documentation/unity/unity-passthrough-gs/)
- [Meta Spatial Anchors](https://developers.meta.com/horizon/documentation/unity/unity-spatial-anchors-persist-content/)
- [Meta Building Blocks](https://developers.meta.com/horizon/documentation/unity/unity-building-blocks-overview/)
- [Meta Spatial Data Permission](https://developers.meta.com/horizon/documentation/unity/unity-spatial-data-perm/)

文档中的第三方 API、模型名称、SDK 版本和许可政策应在真正实施当日再次核对；它们属于外部可变依赖，不能仅凭本计划长期锁定。
