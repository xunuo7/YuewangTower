# 阶段 2：Unity Editor 手动操作指南

> **核心原则**：所有操作在 Unity Editor 的 Project 窗口中拖拽完成，绝不用 Windows 文件管理器。

---

## 准备工作

1. 打开 Unity，等待编译完成（Console 无报错）
2. Project 窗口切换到 **Two Column Layout**（Project 面板右上角三个点 → One/Two Column Layout）

---

## 一、创建目标目录骨架

先在 Project 窗口中依次创建以下空目录（右键 → Create → Folder）：

```
Assets/Art/Models/Characters/
Assets/Art/Models/Environments/
Assets/Art/Models/Props/
Assets/Art/Sprites/
Assets/Art/Effects/
Assets/Audio/BGM/
Assets/Audio/SFX/
Assets/Audio/Voice/
Assets/Audio/Ambient/
Assets/Prefabs/UI/
Assets/Prefabs/Characters/
Assets/Prefabs/Effects/
```

---

## 二、Models/ → Art/Models/（按类型归类）

### 角色模型 → Characters/

| 源（Assets/Models/） | 拖到（Assets/Art/Models/Characters/） |
|-----------------------|--------------------------------------|
| `ChatScene/水墨人物/` | `ChatNPC/` |
| `ChatScene/灵雨.fbx` | `LingYu/` |
| `HM/` | `HorseMaster/` |
| `越王/` | `YueWang/` |
| `制陶师/` | `PotteryMaster/` |
| `马场主人/` | `RaceHost/` |

### 建筑/场景模型 → Environments/

| 源（Assets/Models/） | 拖到（Assets/Art/Models/Environments/） |
|-----------------------|----------------------------------------|
| `MainScene/model/` 下所有 `.glb`（亭子等5个） | `Buildings/` |
| `Tower3/第三层.glb` | `YueWangTower/` |
| `越王楼/` | `YueWangTowerBuilding/` |
| `展馆/展馆.glb` | `ExhibitionHall/` |
| `诗馆/` | `PoetryHall/` |
| `YuScene/`（跑酷场景、马、障碍物等） | `YuScene/` |
| `SubTwo/` | `SubScenes/` |

### 道具 → Props/

| 源（Assets/Models/） | 拖到（Assets/Art/Models/Props/） |
|-----------------------|----------------------------------|
| `Props/` | 保持原名 |

### 其他杂项 → Art/ 对应目录

| 源（Assets/Models/） | 拖到 |
|-----------------------|------|
| `RenderTexture/` | `Assets/Art/RenderTextures/SceneRT/` |
| `shader/` | `Assets/Art/Shaders/Custom/` |

> 全部拖完后，`Assets/Models/` 应为空目录。右键 Delete 删除。

---

## 三、Art/ 内部整理

### 3.1 源素材 → Sprites/

| 源 | 目标 |
|----|------|
| `Art/Sources/BG/` 全部 | `Art/Sprites/Backgrounds/` |
| `Art/Sources/Picture/`（除 Opening.mp4） | `Art/Sprites/Pictures/` |
| `Art/Sources/UI/` 全部 | `Art/Sprites/UI/` |
| `Art/UI/ImportedFromNestedAssets/` 全部 | `Art/Sprites/UI/Imports/` |
| `Art/CommonTextures/Picture/` 全部 | `Art/Textures/Shared/` |

### 3.2 Opening.mp4 单独处理

```
Art/Sources/Picture/Opening.mp4 → StreamingAssets/Videos/Opening.mp4
Art/Sources/Picture/Opening.renderTexture → Art/RenderTextures/
```

### 3.3 VFX 整理（修正拼写 Vefects → Effects）

| 源 | 目标 |
|----|------|
| `Art/Vefects/Free Fire VFX/` | `Art/Effects/Fire/` |
| `Art/VFX/Fire/` | `Art/Effects/VFX/Fire/` |
| `Art/VFX/Rain/` | `Art/Effects/VFX/Rain/` |

### 3.4 删除空目录

确认以下目录已空，右键 Delete：

```
Art/Sources/
Art/UI/
Art/CommonTextures/
Art/Vefects/
Art/VFX/
```

---

## 四、RainVFX/ → Art/Effects/ + Audio/

| 源 | 目标 |
|----|------|
| `RainVFX/Prefab/` | `Art/Effects/Rain/Prefabs/` |
| `RainVFX/Audio/` | `Audio/Ambient/` |
| `RainVFX/Demo/` | `_Sandbox/RainDemo/` |
| `RainVFX/Documentation/` | `_Docs/RainVFX/` |

> 拖完后删除空的 `Assets/RainVFX/`。

---

## 五、Audio/ 子目录化

| 源 | 目标 |
|----|------|
| `Audio/Rain_Ambient.mp3` | `Audio/Ambient/` |
| `Audio/SFX_FireSmall_L.wav` | `Audio/SFX/` |

---

## 六、Prefabs/ 子目录化

| 源 | 目标 |
|----|------|
| `Prefabs/ChatScene/` | `Prefabs/Chat/` |
| `Prefabs/MainScene/Button.prefab` | `Prefabs/UI/` |
| `Prefabs/MainScene/Canvas.prefab` | `Prefabs/UI/` |
| `Prefabs/MainScene/ReturnButton.prefab` | `Prefabs/UI/` |
| `Prefabs/MainScene/TestPanel.prefab` | `Prefabs/UI/` |
| `Prefabs/MainScene/XButton.prefab` | `Prefabs/UI/` |
| `Prefabs/MainScene/YuSceneButton.prefab` | `Prefabs/UI/` |
| `Prefabs/MainScene/SceneManager.prefab` | `Prefabs/UI/` |
| `Prefabs/MainScene/Player.prefab` | `Prefabs/Characters/` |
| `Prefabs/MainScene/TestNPC.prefab` | `Prefabs/Characters/` |
| `Prefabs/MainScene/Tower1.prefab` | `Prefabs/Characters/` |
| `Prefabs/MainScene/WaterBasicDaytime.prefab` | `Prefabs/Props/` |
| `Prefabs/VFX/` | `Prefabs/Effects/` |
| `Prefabs/YuScene/` | `Prefabs/Yu/` |
| `Prefabs/MainScene/Broadleaf_Mobile Materials/` | `_Sandbox/BroadleafMaterials/` |

---

## 验证清单

完成后确认 `Assets/` 一级目录应符合：

```
Assets/
├── _Docs/
├── _Sandbox/
├── Animations/
├── Art/
│   ├── Models/          ← Characters/Environments/Props
│   ├── Textures/
│   ├── Materials/
│   ├── Shaders/
│   ├── Sprites/         ← 新增
│   ├── Effects/         ← 新增（替代 Vefects/VFX）
│   └── RenderTextures/
├── Audio/               ← BGM/SFX/Voice/Ambient
├── Fonts/
├── Plugins/
├── Prefabs/             ← UI/Characters/Effects/Yu
├── Resources/
├── Scenes/
├── Scripts/
├── Settings/
├── Standard Assets/
├── StreamingAssets/
└── TextMesh Pro/
```

**已消除目录**：`Models/`、`RainVFX/`、`Art/Vefects/`、`Art/VFX/`、`Art/Sources/`、`Art/CommonTextures/`、`Art/UI/`。

---

操作完成后告诉我，我执行 git commit。
