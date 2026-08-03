# 阶段 2：Unity Editor 手动操作指南

> **核心原则**：所有操作在 Unity Editor 的 Project 窗口中拖拽完成，绝不用 Windows 文件管理器。
>
> **唯一例外**：`.mp4` 文件在 Unity 中有已知 Bug（NullReferenceException），必须关闭 Unity 用文件管理器操作。
>
> **分类原则**：原子资源（Models、Sprites、Audio）按类型分；组合资源（Prefabs）按功能/场景分。

---

## 准备工作

1. 打开 Unity，等待编译完成（Console 无报错）
2. Project 窗口切换到 **Two Column Layout**（Project 面板右上角三个点 → One/Two Column Layout）

---

## 一、已完成项（无需操作）

以下整理已在之前的操作中完成，**跳过**：

| 已完成 | 说明 |
|--------|------|
| Models → Art/Models | `Assets/Models/` 已清空，资源按 Characters/Environments/Props 归类 |
| Sources → Sprites | `Art/Sources/` 已清空，素材归入 `Art/Sprites/BackGrounds/Pictures/UI/` |
| CommonTextures → Textures/Shared | `Art/CommonTextures/` 已清空 |
| Vefects → Effects/Fire | Free Fire VFX 已归入 `Art/Effects/Fire/` |
| Art/VFX 清理 | `Art/VFX/` 已删除（Fire/Rain 子内容在 Effects/ 或其他位置） |
| 空目录删除 | `Art/Sources/`、`Art/UI/`、`Art/CommonTextures/`、`Art/Vefects/`、`Art/VFX/` 均已删除 |
| RenderTexture | `Opening.renderTexture` 已在 `Art/RenderTextures/` |

### 当前 Art/ 结构（参考）

```
Art/
├── Effects/              ← Fire/（Free Fire VFX 内容）
├── Materials/            ← Brush/ Ground/ Player/ Terrain/ YuScene/
├── Models/               ← Characters/ Environments/ Props/
├── RenderTextures/       ← MusicScene.renderTexture, Opening.renderTexture, ...
├── Shaders/              ← Concrete_Multi_layers, shuimo, 透明
├── Sprites/              ← BackGrounds/ Pictures/ UI/Imports/
└── Textures/             ← Concerte_Road/ Ground_facility/ Shared/
```

---

## 二、待处理

### 2.1 Opening.mp4 移动到 StreamingAssets（必须用文件管理器）

`Opening.mp4` 当前在 `Assets/Vedios/`（注意：目录名是拼写错误）。

> ⚠️ Unity Bug：Project 窗口内对 `.mp4` 的任何操作（拖拽/Cut/Paste）都触发 `NullReferenceException`。

1. **关闭 Unity**
2. 用 Windows 资源管理器操作：

| 源路径 | 目标路径 |
|--------|----------|
| `Assets\Vedios\Opening.mp4` | `Assets\StreamingAssets\Videos\Opening.mp4` |
| `Assets\Vedios\Opening.mp4.meta` | `Assets\StreamingAssets\Videos\Opening.mp4.meta` |

3. 删除空的 `Assets\Vedios\` 目录（及其 `.meta`）
4. **重新打开 Unity**

---

### 2.2 RainVFX/ → Art/Effects/ + Audio/

创建目标目录（Unity Project 窗口右键 → Create → Folder）：

```
Assets/Art/Effects/Rain/
Assets/Art/Effects/Rain/Prefabs/
Assets/_Sandbox/RainDemo/
Assets/_Docs/RainVFX/
```

拖拽移动：

| 源 | 目标 |
|----|------|
| `RainVFX/Prefab/` | `Art/Effects/Rain/Prefabs/` |
| `RainVFX/Audio/` | `Audio/Ambient/`（如不存在则先创建） |
| `RainVFX/Demo/` | `_Sandbox/RainDemo/` |
| `RainVFX/Documentation/` | `_Docs/RainVFX/` |

> 拖完后删除空的 `Assets/RainVFX/`。

---

### 2.3 Audio/ 子目录化

创建目标目录：

```
Assets/Audio/BGM/
Assets/Audio/SFX/
Assets/Audio/Voice/
Assets/Audio/Ambient/
```

拖拽移动：

| 源 | 目标 |
|----|------|
| `Audio/Rain_Ambient.mp3` | `Audio/Ambient/` |
| `Audio/SFX_FireSmall_L.wav` | `Audio/SFX/` |

---

### 2.4 Prefabs/ 按功能/场景归类

创建目标目录：

```
Assets/Prefabs/Main/
Assets/Prefabs/Chat/
Assets/Prefabs/Yu/
Assets/Prefabs/UI/
Assets/Prefabs/Effects/
```

拖拽移动：

| 源 | 目标 |
|----|------|
| `Prefabs/ChatScene/` 全部 `.prefab` | `Prefabs/Chat/` |
| `Prefabs/ChatScene/LingyuRT.renderTexture` | `Art/RenderTextures/`（不应在 Prefabs 目录） |
| `Prefabs/ChinaScene/VFX_Fire_Floor_01.prefab` | `Prefabs/Effects/` |
| `Prefabs/MainScene/SceneManager.prefab` | `Prefabs/Main/` |
| `Prefabs/MainScene/Player.prefab` | `Prefabs/Main/` |
| `Prefabs/MainScene/TestNPC.prefab` | `Prefabs/Main/` |
| `Prefabs/MainScene/Tower1.prefab` | `Prefabs/Main/` |
| `Prefabs/MainScene/WaterBasicDaytime.prefab` | `Prefabs/Main/` |
| `Prefabs/MainScene/Button.prefab` | `Prefabs/UI/` |
| `Prefabs/MainScene/Canvas.prefab` | `Prefabs/UI/` |
| `Prefabs/MainScene/ReturnButton.prefab` | `Prefabs/UI/` |
| `Prefabs/MainScene/TestPanel.prefab` | `Prefabs/UI/` |
| `Prefabs/MainScene/XButton.prefab` | `Prefabs/UI/` |
| `Prefabs/MainScene/YuSceneButton.prefab` | `Prefabs/UI/` |
| `Prefabs/YuScene/` | `Prefabs/Yu/` |
| `Prefabs/MainScene/Broadleaf_Mobile Materials/` | `_Sandbox/BroadleafMaterials/` |

> 拖完后删除空的旧目录：`Prefabs/MainScene/`、`Prefabs/ChatScene/`、`Prefabs/ChinaScene/`、`Prefabs/YuScene/`。

---

## 验证清单

完成后确认 `Assets/` 一级目录：

```
Assets/
├── _Docs/
├── _Sandbox/
├── Animations/
├── Art/
│   ├── Effects/         ← Fire/ Rain/
│   ├── Materials/
│   ├── Models/          ← Characters/ Environments/ Props/
│   ├── RenderTextures/
│   ├── Shaders/
│   ├── Sprites/         ← BackGrounds/ Pictures/ UI/
│   └── Textures/        ← Concerte_Road/ Ground_facility/ Shared/
├── Audio/               ← BGM/ SFX/ Voice/ Ambient/
├── Fonts/
├── Plugins/
├── Prefabs/             ← Main/ Chat/ Yu/ UI/ Effects/
├── Resources/
├── Scenes/
├── Scripts/
├── Settings/
├── Standard Assets/
├── StreamingAssets/
└── TextMesh Pro/
```

**已消除目录**：`Models/`、`RainVFX/`、`Vedios/`、`Art/Sources/`、`Art/UI/`、`Art/CommonTextures/`、`Art/Vefects/`、`Art/VFX/`、`Prefabs/MainScene/`、`Prefabs/ChatScene/`、`Prefabs/ChinaScene/`、`Prefabs/YuScene/`。

---

操作完成后告诉我，我执行 git commit。
