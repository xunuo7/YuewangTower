<div align="center">

# 越王楼：盛世重光

**一款以中国传统文化记忆为主题的三维交互叙事游戏**<br>*Remember the hardship. Keep living.*

[![Unity](https://img.shields.io/badge/Unity-6000.3.17f1-111111?logo=unity&logoColor=white)](https://unity.com/)
[![Platform](https://img.shields.io/badge/Platform-Windows%20PC-0078D4?logo=windows&logoColor=white)](#开发环境)
[![Language](https://img.shields.io/badge/Language-C%23-512BD4?logo=csharp&logoColor=white)](#技术栈)
[![Pipeline](https://img.shields.io/badge/Render-URP%2017.3-465C88)](#技术栈)
[![Status](https://img.shields.io/badge/Status-Active%20Development-C49A52)](#项目状态)

</div>

<img src="./Docs/ReadmeAssets/hero-main-menu.jpg" alt="越王楼：盛世重光主菜单" width="100%">

## 项目概览

《越王楼：盛世重光》是一款以盛唐绵州越王楼为空间原型的 Windows 三维交互叙事游戏。玩家以“执笔人”身份步入被墨雨笼罩的越王楼城，在御马试炼、三序制陶、修碑寻访与墨魇对决之间穿梭，用同一套书画笔法连接探索、文化与战斗。

游戏围绕 **“遗忘与记住”** 展开：旧盏裂纹、陶灯明灭和临水石碑上的普通人名字，会在雨散天晴之后真实留存。玩家在完成主线时所作的选择，也会成为世界的一部分。

> **“记住苦难，仍然继续生活。”**

当前仓库包含 Unity 6 工程、可运行玩法原型、核心交互实现、高保真界面设计、实机取景及华灿奖参赛交付材料。项目仍在持续开发与验收中。

---

## 核心体验

### 1. 一笔贯通的探索与战斗

玩家在石碑上使用的书画手势，同时构成战斗中的破墨手段：

| 笔式 | 手势 | 探索用途 | 战斗用途 |
| --- | --- | --- | --- |
| **一闪** | 单笔直线 | 拨开褪字碑残墨，显露被遮蔽的文字 | 近距削减墨壳 |
| **墨爆** | 闭合圆圈 | 墨迹扩散与范围表现 | 范围墨震伤害 |
| **复笔** | 连成双金端的一笔 | 修复祈雨纹样与金色断口 | 破防、回血并制造硬直 |

按住 `C` 定格画境，以鼠标书写手势，松开后恢复世界并结算。玩家可以在暂停弹幕、雨幕与时间变化的画境中从容落笔，也能在未命中时立即重新尝试。

<table>
<tr>
<td><img src="./Docs/ReadmeAssets/world-exploration.jpg" alt="主场景探索"></td>
<td><img src="./Docs/ReadmeAssets/brush-combat.jpg" alt="笔法战斗"></td>
</tr>
<tr>
<td align="center"><b>山雨越王楼 · 探索与目标引导</b></td>
<td align="center"><b>笔业画境 · 观察、定格与破墨</b></td>
</tr>
</table>

### 2. 选择会留在天晴之后

- **御马试炼“青骢”**：在街市驰道上避让障碍，完成前行与取得信物的闭环。
- **三序制陶**：依次完成塑形、择纹施釉与入窑烧制；既可以保留旧盏裂纹，也可以另塑完整新盏，两种选择都等价推进主线。
- **修碑寻访**：通过拨墨、旧信、人物旧事与再次探访，逐步解锁普通人的姓名与故事。
- **天晴留痕**：战胜墨魇后，旧痕、陶灯状态与石碑姓名继续保留在晴天场景中。

<table>
<tr>
<td><img src="./Docs/ReadmeAssets/narrative-choice.jpg" alt="NPC对话与剧情选择"></td>
<td><img src="./Docs/ReadmeAssets/horse-trial.jpg" alt="御马试炼"></td>
</tr>
<tr>
<td align="center"><b>对话选择 · 聆听后决定</b></td>
<td align="center"><b>御马试炼 · 青骢驰道</b></td>
</tr>
<tr>
<td><img src="./Docs/ReadmeAssets/pottery-workshop.jpg" alt="三序制陶"></td>
<td><img src="./Docs/ReadmeAssets/memory-stele.jpg" alt="临水记名碑"></td>
</tr>
<tr>
<td align="center"><b>三序制陶 · 保留裂纹或重塑新盏</b></td>
<td align="center"><b>三维石碑 · 为普通人记名</b></td>
</tr>
</table>

### 3. 灵雨书阁：与剧情进度同步的伴读智能体

“灵雨”是游戏内的唐宋古风伴读侍女，也是操作、典故与剧情信息的交互入口：

- 支持文字、语音与常问典故快捷入口；
- 操作类问题可以依据本地键位配置即时回答；
- 剧情问答遵循“只讲已亲历之事”的渐进开放规则；
- 亮灯与静候等互斥分支只呈现玩家实际经历的状态；
- 静音、无麦克风或网络暂不可用时，文字与本地操作问答仍可继续。

---

## 游戏流程

```mermaid
flowchart LR
    A["启程 · 雨锁越王楼"] --> B["御马试炼 · 取得旧信"]
    B --> C["三序制陶 · 选择留痕"]
    C --> D["执笔修碑 · 显形记忆"]
    D --> E["墨魇对决 · 笔法破防"]
    E --> F["墨散重光 · 晴日留痕"]
```

<table>
<tr>
<td><img src="./Docs/ReadmeAssets/dawn-ending.jpg" alt="雨霁晴天与墨魇消散"></td>
<td><img src="./Docs/ReadmeAssets/world-map.jpg" alt="全区舆图与章节导航"></td>
</tr>
<tr>
<td align="center"><b>雨霁晴天 · 世界发生真实变化</b></td>
<td align="center"><b>全区舆图 · 主线与可选支线</b></td>
</tr>
</table>

---

## 笔法视觉预览

<table>
<tr>
<td align="center"><img src="./Docs/Previews/BrushVfx/Slash.gif" width="240" alt="一闪笔法"></td>
<td align="center"><img src="./Docs/Previews/BrushVfx/Repair.gif" width="240" alt="复笔修复"></td>
<td align="center"><img src="./Docs/Previews/BrushVfx/BombArc.gif" width="240" alt="墨爆弧线"></td>
<td align="center"><img src="./Docs/Previews/BrushVfx/BombCloud.gif" width="240" alt="墨爆云雾"></td>
</tr>
<tr>
<td align="center"><b>一闪</b></td>
<td align="center"><b>复笔</b></td>
<td align="center"><b>墨爆 · 弧线</b></td>
<td align="center"><b>墨爆 · 云雾</b></td>
</tr>
</table>

---

## 技术栈

| 模块 | 实现 |
| --- | --- |
| 游戏引擎 | Unity `6000.3.17f1` |
| 渲染管线 | Universal Render Pipeline `17.3.0` |
| 编程语言 | C# |
| 输入系统 | Unity Input System `1.19.0` |
| 时间线 | Unity Timeline `1.8.12` |
| 数据与网络 | Newtonsoft.Json、UnityWebRequest |
| 资源管理 | Unity 资源目录 / Git LFS |
| AI 与语音 | DeepSeek、百度语音、阿里云语音能力，凭据通过本地配置注入 |

工程以 `StoryProgressionManager` 等现有基础设施管理剧情状态，场景交互、HUD、笔法识别、角色控制与 UI 共用统一的输入和进度条件。

---

## 开发环境

### 环境要求

- Windows 10 / 11（64 位）
- Unity Hub
- Unity Editor **6000.3.17f1**
- Git LFS

### 获取项目

```powershell
git clone https://github.com/xunuo7/YuewangTower.git
cd YuewangTower
git lfs pull
```

随后在 Unity Hub 中添加项目目录，并使用 `6000.3.17f1` 打开。

Quest 3 的 Android OpenXR 配置、Touch Plus 按键、APK 构建入口及验证边界见 [Quest 3 接入说明](./Docs/Quest3适配方案.md)。

### 配置 AI 与语音服务

仓库只保留不含凭据的配置模板。首次运行前，在本机创建私有配置：

```powershell
Copy-Item Assets/Resources/AIConfig.example.json Assets/Resources/AIConfig.json
```

按需填写本地 `AIConfig.json`。该文件已被 `.gitignore` 排除，请勿将真实 API Key、Secret Key 或 Access Key 提交到仓库。

---

## 操作说明

| 按键 | 功能 |
| --- | --- |
| `W` `A` `S` `D` | 游历广场与场景移动 |
| `V` | 切换人称视角 |
| `F` | 与执事、NPC 交谈 |
| `E` | 登楼 / 场景交互 |
| 按住 `C` + 鼠标左键 | 进入画境并书写笔式 |
| `M` | 打开全区舆图 |
| `B` | 打开随身行囊 |
| `A` / `D` | 御马试炼中控制左右闪避 |
| `Space` | 御马试炼中暂停 |
| `Esc` | 返回、退出或关闭当前界面 |

---

## 高保真设计总览

<img src="./Docs/ReadmeAssets/design-overview.jpg" alt="15 屏桌面端高保真界面设计总览" width="100%">

完整设计资料：

- [设计说明文档（V6）](./Docs/高保真设计图/设计说明文档.md)
- [核心交互流程说明](./Docs/高保真设计图/交互流程说明.md)
- [核心交互流程图](./Docs/高保真设计图/00_核心交互流程图.png)
- [高保真界面设计目录](./Docs/高保真设计图/桌面端)
- [华灿奖参赛展板合集](./Docs/高保真设计图/竞赛展板/《越王楼_盛世重光》华灿奖参赛展板合集_A3.pdf)

---

## 项目结构

```text
YuewangTower/
├─ Assets/
│  ├─ Art/               三维模型、材质、贴图与特效
│  ├─ Audio/             音乐与音效
│  ├─ Fonts/             项目中文字体
│  ├─ Prefabs/           场景与 UI 预制体
│  ├─ Scenes/            Unity 场景
│  ├─ Scripts/           输入、剧情、玩法、UI 与编辑器工具
│  └─ Resources/         AI 配置模板及运行时数据
├─ Docs/                 设计、交互、素材来源与验收资料
├─ Packages/             Unity Package Manager 配置
├─ ProjectSettings/      Unity 工程设置
└─ README.md
```

参与开发前，请先阅读 [项目工作区规则](./AGENTS.md) 与 [代码规范](./Docs/代码规范-禁止屎山代码.md)。

---

## 项目状态

- **当前目标**：稳定 Windows 演示版本，完成主流程回归与素材许可整理；
- **持续开发**：剧情推进、场景表现、笔法交互、伴读系统与 UI 状态隔离；
- **交付成果**：15 屏桌面端高保真界面、5 张竞赛展板、核心交互流程图、全流程实机截图与验证文档。

后续更新以实际可运行版本、回归结果和素材授权记录为准。

---

## 素材与许可

本项目包含原创设计、第三方字体、模型、贴图、音效及特效资源。第三方素材遵循各自目录中的许可证；完整来源见：

- [UI 纸墨风格与资源来源](./Docs/UI纸墨风格改版与资源来源.md)
- [笔业特效与免费素材](./Docs/笔业特效与免费素材.md)

仓库公开可见不代表项目角色、美术资产、文本和设计稿已开放再许可。复用、发布或商业使用前，请确认对应素材的授权范围。

---

<div align="center">

**越王楼：盛世重光**<br>*A story written in ink, remembered after the rain.*

</div>
