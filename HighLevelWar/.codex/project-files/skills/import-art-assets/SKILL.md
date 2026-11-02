---
name: import-art-assets
description: 导入美术前分流专项规则，约束目录、精度与场景纹理采样。
---

# 美术资产导入

每次新增、替换或重新导入美术资产前读取本 skill。当前资产属于其他专项 skill 明确负责的类别时，遵循对应 skill；其余资产按以下要求处理。

1. **源资产**：完整原图与制作源文件放在项目根目录 `ArtSources/General/Originals/`，不放入 `Assets/`。按运行资产相对 `Assets/Resources/` 的路径镜像归档。
2. **运行资产**：从源资产生成，放入 `Assets/Resources/` 下，参考同类资产沿用 `Crown/Art/UI/`、`Crown/Art/Effects/`、`Crown/Art/Terrain/` 等目录。例如运行图 `Assets/Resources/Crown/Art/UI/<name>.png` 对应源图 `ArtSources/General/Originals/Crown/Art/UI/<name>.png`。
3. **UI 图片**：只按实际使用位置的最大屏幕显示尺寸导入，计入布局和父级缩放，不额外放大。
4. **其他图片**：按场景 1× 显示像素的 **6 倍**导入；默认以 1920×1080 布局量测，已经计入 6× 的尺寸不重复乘倍率。
5. **共用图片与图集**：取全部用途的最大需求；图集按单元显示尺寸和 UV 换算整图需求，保持比例与单元边界。保留完整源图，原图不足时不插值放大。

导入后核对 Unity 实际纹理尺寸符合上述规格。

## 场景纹理规格

以下采样规则也适用于专项 skill 负责的彩色场景纹理；UI另按自身用途处理，地形状态、遮罩等数据纹理放在各自数据目录，不混入彩色地表目录。

- 草地、水面、浅滩、道路、桥面、地貌与阵营换皮统一启用完整 **Mipmap**、**Kaiser** 生成、**Trilinear** 过滤、**Mip Bias = 0**，关闭 CPU Read/Write；不固定最高精度层，缩小时按屏幕像素足迹选择 Mip。
- 彩色图片使用 sRGB；透明树群、岩石及图集保留原 Alpha、留白与单元边界。当前地表着色器在图内做补丁／图集采样，使用 Clamp；真正跨图边界重复的独立材质按其 UV 契约使用 Repeat。数据纹理使用线性空间，不套用彩色贴图规则。
- 尺寸按场景 1× 显示像素的 **6 倍**及实际 UV 密度量测，共用图取最大需求；不按“一格一张图”推算，不统一硬设1024，不放大不足原图。Importer上限不得再次压低已量测的运行图；只有已验收压缩格式的完整Mip链要求二次幂时，选满足需求且不超过源精度的二次幂画布。源精度不足时记录限制，不以插值放大补齐。Mipmap调整采样精度，不改变已分配的原图内存。
- 地表完整源图沿既有 `ArtSources/Animations/Originals/Crown/Art/Terrain/` 镜像归档，运行图位于 `Assets/Resources/Crown/Art/Terrain/`，阵营图均在各自 `Factions/` 子目录；其他纹理仍按上文对应资产目录处理。
- 地表导入调用 `CrownTerrainAssets.ConfigureTerrainSampling`，原通用导入及导出流程共用此入口。核对实际尺寸、完整 Mip 链、过滤、资源引用和图集低 Mip 边缘；保留已经验收的压缩格式，新增压缩另做画质核验。
