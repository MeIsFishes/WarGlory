---
name: animation-resolution
description: 制作、导入或优化动画时，规范源图目录与运行精度。
---

# 动画源图与运行精度

动画参数的唯一配置源是正式 `CrownAnimationData.asset`：直接维护候选条件、完整帧键、Scale/Offset、UV、时长、事件和 ActionSettings。布局维护在 `CrownPresentationData.asset`。不要为某个单位、等级或动作新建 Editor 脚本来生成、修正或覆盖这些参数；通用图片工具只处理像素和导入设置。

动画画质以 1920×1080 为参考，战场 Board 最大缩放取 `CrownMapZoom.Maximum`。单位完整画布在战场 1× 的显示像素乘最大缩放，作为运行帧需要的像素；最大缩放时约一纹理像素对应一屏幕像素。原图不足时保留原尺寸，不插值放大冒充精度。4K 的相同缩放需要额外像素，不能宣称本规则同时保证 4K 原生精度。地图编辑器另以适配画布的相对倍率缩放，并使用独立预览图，不把它的倍率直接代入本公式。

## 目录与单一来源

以下路径均相对项目根目录：

- `ArtSources/Animations/Originals/`：原始完整 PNG，位于 `Assets/` 外；子路径保持原文件相对 `Assets/Resources/` 的路径，例如 `Originals/Crown/Art/Units/FlatFrames/<visual>/...png`。
- `ArtSources/Animations/FrameBakeSources/`：保留的历史制作描述，仅作来源追溯；当前导入、预览与播放不读取它，也不把它作为参数配置源。
- `ArtSources/Animations/manifest.json`：现有导出器生成的原图/运行图映射、SHA256、尺寸、GUID、需求和保留原因。它是派生导出记录，不是另一份动画作者配置。
- `Assets/Resources/Crown/Art/Units/FlatFrames/`、`Assets/Resources/Crown/Art/Units/Additional/`：沿用当前单位运行帧路径；共用特效及图集仍留在各自原 Resources 目录。保留资源文件名、GUID和 SpriteKey。
- `Assets/Resources/Crown/Data/Animations/`：正式动画作者资产，仍通过 Bbx/FrameAnimation 的现有公开流程保存、导出与加载。

原图不放回 `Assets/`、`StreamingAssets/` 或 `Resources/Editor/`；后者虽然不进 Player，仍会产生导入缓存。当前其他美术模块的历史制作源不属于本 skill 的自动迁移范围。

## 导出规则

- 单位画布长边需求为 `MapSize × Frame.Scale × 最大地图缩放`；长边向上取整至四像素，保持比例到像素精度，不裁透明边、不按 alpha 包围框归一化。帧的 Scale、Offset、GroundMotion、UV、时长和事件不随分辨率变化。
- 同一图片被多个动作、外观或界面使用时取最大需求。预览生成读取高精度原图；不要从已经缩小的地图帧反复生成预览或制作下一版。
- 当前导出器对非单位动画、非完整 UV、缺少布局、显式 Sprite 依赖以及静态 UI/模型/材质共用图保留原精度，并在 manifest 记录原因。只有需要进一步缩小这些共用图片时，读取[共用图片与图集](shared-images.md)；不能按单位公式直接套整张图集。
- 每次从 `Originals/` 生成，原图与运行图分别校验 hash，`OutputSourceHash` 将输出绑定到生成它的源版本；原图同尺寸改画也必须重新生成。已登记原图缺失时停止，不把缩小运行图补成原图。运行图存在未登记改动时停止覆盖并核对来源。重做美术时交付完整 PNG，使用通用 `CrownAnimationResolutionAssets.ImportSprite` 捕获新原图；不得将已登记的运行派生图覆盖为新原图。
- 导入沿现有 TextureImporter/资源索引流程；保留透明度和适用的 Mipmap，关闭不需要的 CPU 可读副本。不同缩放共用一套运行图与 Mipmap，不导出多套倍率版本。GPU 压缩须另做画质验收，不因执行本规则自动更改压缩格式。
- 地图加减按钮按 `CrownMapZoom` 的倍率档位切换，滚轮连续缩放；全图适配和战斗取景共用相同边界。不要在素材导出器另存一套不同的最高倍率。

## 执行入口

通过 [编辑器与官方MCP规则](../../../agents/MainAgent/MAIN_AGENT.md#团结编辑器与官方-mcp) 发现并使用团结官方 MCP。以下入口属于 `HighLevelWar.Editor.CrownAnimationResolutionAssets`：

1. `Plan()`：按当前动画、布局和共用引用生成 manifest；状态 `planned` 后核对保留原因与源图路径。调用较慢时以本次进度和新 manifest 验证实际完成状态，不凭旧文件继续执行。
2. 自动化使用 `Start(false)`，重复调用 `Continue(count)`，每次受时间预算限制，从原图生成运行 PNG。前台 Editor 能稳定推进 update 回调时也可使用 `Start()`；已启动却不推进时，先 `Cancel()` 再用受控批处理。查看 `AutoDoc/Temp/2026-10-25-AnimationResolution-Progress.json` 的状态。状态 `generated` 才表示图片阶段结束，`failed` 或 `interrupted` 不能视为完成。
3. 等 Unity 完成刷新/导入，分批执行 `ConfigureImports(start,count)` 和 `VerifyImports(start,count)`，再执行 `Finish()`，沿 `ResourcesDictionaryBuilder` 和 `ResourceApi.EditorOperation.RefreshResourcesIndex` 更新两种索引。必要时 `Cancel()` 结束本导出任务，不操作用户的 Editor 进程。

同一通用工具的 `SourcePath` 返回外部完整原图，已登记原图缺失时拒绝回退缩小图；`RuntimePath` 返回 Resources 中的运行资产路径；需要作者像素尺寸时使用 `ReadSize(SourcePath(key))`。`ImportSprite` 配置单张完整 PNG，`ConfigureUnitSampling` / `ConfigureSettlementSampling` 复用现有采样规则。它们不写动画资产。`CrownUnitPreviewAssets.Build` 从完整原图和正式配置生成预览；动作变化后显式调用需要更新的外观，不借导入清单重写动画。

制作主体或修改动作继续遵循 [单位 skill](../edit-unit/SKILL.md) 与其动画检查项；通过 Unity Editor 的正常资产编辑与序列化入口维护 `.asset`，沿 BbxScriptableObject 和 FrameAnimation 的公开流程导出。仅更改精度时不重写剧本、姿态或时序。

## 验收

- 全量核对原图存在、hash、运行尺寸、GUID和帧键可解析；清楚区分已缩小与保留原精度的图片。
- 全帧检查透明边缘、共同画布/配准与缩小前的对应关系；同尺度预览覆盖待机、攻击、轻重受击及循环接缝，致死直接复用重受击并渐隐。纯分辨率导出不重新设计动作。
- 对地图缩放边界、按钮档位、滚轮、全图适配与战斗取景做回归；未获进入游戏授权时在 Edit Mode 验证并记录实机验证限制。
- 复跑应从同一原图得到相同产物，不累积降采样。检查 Console/编译及资源索引，按项目清单流程同步美术、程序和玩家文档。
- 汇报 PNG 实际字节、纹理数据估算/实测和 Library 实际占用时分别注明；历史 Artifact 未回收前，不能把理论缩减量当作已释放磁盘空间。
