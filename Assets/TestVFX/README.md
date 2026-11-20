# 笔业特效保留依赖

本目录已从素材候选库整理为四个选定效果的源依赖目录：墨爆（墨团、墨弧）、一闪和修复。运行入口为 `Assets/Scripts/BrushSystem/BrushInkEffect.cs`；改编预制体与材质在 `Assets/Resources/BrushVfx`。

墨爆样式在 MainScene 的 `BrushActions` 对象、`BombAction` 组件的 `Effect Style` 中选择。退出画境后立即播放并结算命中，已取消旧两秒引线和炸弹实体。正式预览与使用说明见 [笔业特效与免费素材](../../Docs/笔业特效与免费素材.md)。

## 保留来源

- `KenneySplatPack`：仅保留使用中的 `splat33.png` 及 `License.txt`。作者官方页面：https://kenney-assets.itch.io/splat-pack ，授权 CC0 1.0。
- `FreeSlashVFX`：仅保留实际引用的一闪网格、烟雾网格与噪声贴图。作者官方 Fab 页面：https://www.fab.com/listings/192cfced-5884-4104-98ec-adf39fd2a88f ，本次适用 Fab Standard License：https://www.fab.com/eula 。
- `MagicCircle`：仅保留实际引用的圆形纹样、粒子材质、Shader 与作者 Readme。作者官方页面：https://wangray0110.itch.io/unity-game-vfx-magic-circlefree ，本次经作者 itch.io 页面免费取得，页面允许商用。

作者其他示例场景、特效预制体、演示脚本、未用纹理以及 `SourcePackages` 原始下载包已从项目清理。原始素材包、导入清单及完整备份保留在项目外 `D:\CodexAudit\BrushVfxFinal-20261118\Backup\Assets\TestVFX`，不参与 Unity 导入或仓库提交。源资产 `.meta` GUID 保持不变。
