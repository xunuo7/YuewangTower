# 越王楼模型资源追溯

本文记录当前场景中 Tower1、Tower2、Tower3 的资源引用链、源模型位置和校验值，便于从 Unity 引用反向追溯到原始模型。

## Tower1

### Unity 引用链

- 场景：`Assets/Scenes/MainScene.unity`
- Tower1 可视模型 Prefab：`Assets/Art/Models/Environments/Tower1_Optimized/Tower1_Optimized.prefab`
  - GUID：`c74db58287731b54086a96fa7c871f23`
- 网格：`Assets/Art/Models/Environments/Tower1_Optimized/Tower1_Optimized_Detail_Mesh.asset`
  - GUID：`2a12e7aee38adbf4fb3e17e2652209f8`
  - 241 万三角面 / 199 万顶点
- 材质：`Assets/Art/Models/Environments/Tower1_Optimized/Materials/`
- 贴图：`Assets/Art/Models/Environments/Tower1_Optimized/Textures/`（57 张 2K PNG）

### 源模型

- 原始 GitHub 仓库：`https://github.com/happyoooooo0/yuewanglou.git`
- 原始文件：`展馆.glb`，915,498,824 字节
- 原始 LFS SHA-256：`3504dc5ecefb2eef8be97b057c906c68a5fea198553a2d81f519397672a0a286`
- 本地外置源：`D:\project\越王楼_ArtSource\Tower1_Optimized\Original_展馆.glb`
- 当前减面源：`D:\project\越王楼_ArtSource\Tower1_Optimized\Tower1_Optimized_Detail.glb`
  - 122,622,712 字节
  - SHA-256：`be4de04cdf6d5b9306021812398a7b2ee52698c59651623c3cb57207c82b4bcf`
- 减面脚本：`D:\project\越王楼_ArtSource\Tower1_Optimized\decimate_per_object.py`
- 规则：大结构保留 20%，门窗/小构件保留 40%

## Tower2 楼梯

### Unity 引用链

- 场景：`Assets/Scenes/MainScene.unity`
- 对象：`离图塔内空间/Tower2/node_0.004`
- 网格：`Assets/Art/Models/Environments/Tower2_Stairs/Tower2_Stair_FromTower1.asset`
  - GUID：`102e6200659a7d14ba8c4fe5be2478e8`
  - 302,534 三角面
- 材质：`Assets/Art/Models/Environments/Tower1_Optimized/Materials/05_Material.009.mat`

### 源模型

- 来源：Tower1 原始 `node_0.004`（雕花木楼梯）
- 本地外置源：`D:\project\越王楼_ArtSource\Tower2_Stairs\Tower1_Stair_node_0.004.glb`
  - 16,629,488 字节
  - SHA-256：`c8766a5119fc7ade72456a2895a0e060b0763b8c17a7c9c625d46e954df53e05`
- 对齐说明：Tower2 优化网格使用 0.01 单位比例并做 Y/Z 轴互换，替换后世界包围盒与 Tower2 原楼梯一致。

## Tower3

### Unity 引用链

- 场景：`Assets/Scenes/MainScene.unity`
- 原始模型：`Assets/Art/Models/Environments/Tower3/Tower3.glb`
  - GUID：`8137c8ad4dbdd5740b4bdd645e9f6beb`
  - 场景仍有部分原始子网格引用，因此该文件目前不能移出 `Assets`
- 压缩材质：`Assets/Art/Models/Environments/Tower3_Optimized/Materials/`（14 个）
- 压缩贴图：`Assets/Art/Models/Environments/Tower3_Optimized/Textures/`（14 张 2K PNG，BC7/BC5）
- 映射记录（工程外）：`D:\project\越王楼_ArtSource\Tower3_Optimized\texture_manifest.json`

## 已删除的旧资源

- `Assets/Art/Models/Environments/Tower1/Tower1.glb`（681 MB，场景未引用）已删除
- 旧 300K 网格 `Tower1_Optimized_Mesh.asset`（41.6 MB，未引用）已删除
- 旧 300K 源模型和旧预览已删除

这些删除不影响当前场景引用；原始模型和当前优化源均在外置 `ArtSource` 目录保留。

## 校验方法

```powershell
# 查看 Unity 资源 GUID
Select-String -Path "Assets/Art/Models/Environments/Tower1_Optimized/Tower1_Optimized_Detail_Mesh.asset.meta" -Pattern '^guid:'

# 校验源模型
Get-FileHash "D:\project\越王楼_ArtSource\Tower1_Optimized\Original_展馆.glb" -Algorithm SHA256
Get-FileHash "D:\project\越王楼_ArtSource\Tower1_Optimized\Tower1_Optimized_Detail.glb" -Algorithm SHA256
Get-FileHash "D:\project\越王楼_ArtSource\Tower2_Stairs\Tower1_Stair_node_0.004.glb" -Algorithm SHA256
```
