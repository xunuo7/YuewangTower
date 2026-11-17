# Poly Haven 地面纹理（2K）

仅下载资源，尚未替换场景地面或创建材质。

## 素材来源

- LargeGreyTiles：Large Grey Tiles，作者 Rob Tuytel。https://polyhaven.com/a/large_grey_tiles
- StonePavers：Stone Pavers，作者 Amal Kumar。https://polyhaven.com/a/stone_pavers
- 授权：CC0，可用于商业项目；无需署名。https://polyhaven.com/license
- CC0 说明：https://creativecommons.org/publicdomain/zero/1.0/
- 下载日期：2026-11-16。

每套均为 2048 × 2048，保留官方文件名：

| 文件标记 | 内容 | 格式 |
| --- | --- | --- |
| diff | 颜色 | JPG |
| nor_gl | OpenGL 法线 | PNG |
| rough | 粗糙度 | JPG |
| ao | 环境遮蔽 | JPG |
| disp | 高度／位移 | PNG |

## 后续在 Unity 中使用

- diff 用作 Base Map，保留 sRGB；nor_gl 应设为 Normal map。
- ao、rough、disp 是数据贴图，后续使用时关闭 sRGB。
- URP Lit 的 Smoothness 是光滑度；rough 是粗糙度，需要反相后按材质着色器要求打包，不能直接当作 Smoothness。
- 下载完整性已按官方 API 的字节数与 MD5 核对，图片已解码验证。原始记录保留在项目外 C:/Users/20586/AppData/Local/Codex/GroundTextures-20261116。
