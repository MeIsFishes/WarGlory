# 北境三本单位像素来源

本目录是制作来源及版本追溯，不是运行动画参数。正式动画参数位于 `Assets/Resources/Crown/Data/Animations/Northern_*/`，布局位于 `CrownPresentationData.asset`。

生成工具：内置 image_gen。完整最终提示词位于 `../../Prompts/NorthernTierThree/` 同名 txt，原始生成输出已复制入本目录。没有使用 CLI。所有参考来自 `AutoDoc/DesignPlan/media/2026.11.06/northern-unit-roster/` 的四张对应 idle-v1 原画。

## 当前选用来源

| 外观 | 主制作表 | 移动双帧来源 | 选用数量 |
| --- | --- | --- | --- |
| Northern_Streltsy | streltsy-poses-v1.png，3×3，选1/2/5/6/7/8/9 | streltsy-move-pair-v2.png，2×1 | 9 |
| Northern_IceWitch | ice-witch-poses-v3.png，3×3，选1/2/5/6/7/8/9 | ice-witch-move-pair-v4.png，2×1 | 9 |
| Northern_HalfMammoth | half-mammoth-poses-v2.png，3×3，选1/2/5/6/7/8/9 | half-mammoth-move-pair-v3.png，2×1 | 9 |
| Northern_FrostDragon | frost-dragon-poses-v2.png，4×2，选全部8格 | 主表3/4格 | 8 |
| Northern_PolarBear | polar-bear-poses-v2.png，4×2，选1/2/5/6/7/8 | move-forward-v3为Move_01、move-reverse-v2为Move_02 | 8 |

格号从左上至右下。主表原3/4格未选用时不导入，不与补绘移动帧重复配置。

## 已导入帧键

运行完整帧位于 `Assets/Resources/Crown/Art/Units/FlatFrames/<外观>/`。完整原图镜像位于 `ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/<外观>/`。

| 前缀 | 帧号/用途 |
| --- | --- |
| Crown_NOR_STR_Pose_ | 01/02双待机；05火枪；06/07双手斧；08/09轻重受击 |
| Crown_NOR_STR_Move_ | 01/02换脚移动 |
| Crown_NOR_WIT_Pose_ | 01/02双待机；05远程施法；06/07双手冰杖；08/09轻重受击 |
| Crown_NOR_WIT_Move_ | 01/02换脚移动，第二帧后脚低位后摆 |
| Crown_NOR_MAM_Pose_ | 01/02双待机；05/06长矛两突刺；07/08轻重受击；09巨角上挑 |
| Crown_NOR_MAM_Move_ | 01/02四足步态，前肢支撑相位交换 |
| Crown_NOR_FDR_Pose_ | 01/02双待机；03/04抬翼与下压翼；05普通吐息；06/07轻重受击；08主动吐息 |

上表文件名均追加两位帧号及 `.png`。运行路由、技能效果与招募接入另行核验；有帧不代表单位已可招募。

## 像素处理与材质

使用现有 `CrownSpriteSheetComponents.Extract`，同套画布四周统一补48像素；使用 `CrownSpriteRepairAssets.CleanSpecks` 清理主体外低透明度散点，保留主体及附近抗锯齿原像素。中间完整清理候选存于 `ArtSources/Animations/Work/NorthernTierThree/Cleaned/`。

人形棉衣/裙装为蓝色；半猛犸只有腰布为蓝色，灰皮肤/角/钢铁使用中性灰；巨龙自然躯干为淡冰青、骨与翼膜为浅灰，独立翼膜带为蓝色。女巫晶体中性灰白，杖柄及支撑枝为暖棕。这样沿既有 SourceProfile 7 染色，无新增染色算法或修改旧单位阈值。

较早版本保留作源图追溯；尤其女巫 move-pair-v2 未解决真实换脚、早期三种单位蓝灰自然材质会被误染，不作为当前运行来源。

## 当前检查证据

- 35帧、27正式动画；双待机、移动每帧0.6秒、独立攻击候选、轻重受击，死亡复用重受击。
- 通用切帧审计 `AutoDoc/Temp/northern-*-palette-extraction.json` 及射击军原 extraction 记录均无 SourceEdgeFrames。
- 正式单位控制器最终采样：`AutoDoc/Temp/NorthernTierThree-ModelReview-PaletteFinal/`，27/27 clips、70张左右朝向采样图；同目录四张 `*-pose-overview.png` 为采样原像素的检查排版。
- 主代理已检查全部35姿态及先前完整镜像编排；红玩家色下自然材质保留，指定染色区域可辨。
- 正式精度导出最终核对：`AutoDoc/Temp/northern-tier-three-import-verification-final.txt`，35次采样配置与35次导入验证。实际尺寸/hash见正式 `ArtSources/Animations/manifest.json`。
- 这些是制作与静态编排证据；尚未完成正式战斗动态验收、独立代码审查和全策划案Review，不能据此标Completed。

## 续作：仪式依赖与独立特效

北极熊沿名册polar-bear-idle-v1原画制作，主表不选用未完成真实反相换脚的3/4格。最终移动两张完整重绘来源为`polar-bear-move-forward-v3.png`及`polar-bear-move-reverse-v2.png`，另存早期未选用move-pair-v1。完整原图与提示词分别归本目录及Prompts/NorthernTierThree。

极地熊8完整帧、6正式动画，统一原生红色/左右采样位于`AutoDoc/Temp/NorthernTierThree-PolarBear-Initial/`，根代理已检查全部六组16采样。围巾染色，白毛/灰影保持自然色；前后腿相反承重。首轮导出后未刷新就校验发生8失败，已刷新复核全部0失败，证据`northern-polar-bear-import-verification-final.txt`，旧失败日志保留。

`frost-breath-effects-v2.png`是6×3表，前12格冰霜流、末6格冰霜Impact；使用通用无损提取及散点清理，原始表的低alpha边缘噪点不作为特效组成。正式帧`Crown_NOR_FrostBreath_01～18`，清理后根代理检查04/06/15/18的原图。`ice-spear-projectile-v1.png`为女巫独立冰矛原图。19张运行图通过测量精度导出和逐项0失败验证，证据`northern-tier-three-effects-import-verification.txt`。

5张独立头肩头像、深蓝底双技能图标与透明Frozen图标的生成表、完整原图及提示词位于`ArtSources/General/ProductionSheets/NorthernTierThree/`、`General/Originals/Crown/Art/`和`General/Prompts/NorthernTierThree/`，不混入本体姿态。运行头像236²、技能与状态图标76²，按实际最大UI用途导入；Frozen同时用于54px最大地图状态槽与76px技能状态项。

上述续作资源为实际制作/接入事实，不代表正式ART/FUNC验收已通过。

## 头像 v2 纠正

冰女巫与半猛犸旧 v1 提示词分别误加兜帽和象鼻/象牙/铠甲，与本体不一致。本轮按正式 Pose_01 重绘；女巫披发、毛领和木质水晶杖，半猛犸短吻、白毛与单额角。v1 提取图保留为 ProductionSheets/NorthernTierThree/*-portrait-v1-extracted.png；完整新原图为同目录 *-portrait-v2.png，完整提示词归 General/Prompts/NorthernTierThree/。原始生成 SHA256：WIT 731a426c9658b8b8ef33bcc49f6b50163a423b2f5f0b6d5cb9aaa2cd101b68ee；MAM cfeea3da19349e675591d458a05d6becf224eb0f90fabbcb74677c2617bd4870。

经既有 CleanSpecks 清理后完整正式源保存在 General/Originals/Crown/Art/Units/Portraits/，运行导出236²。正式 manifest 保存源/派生 hash；资源键及GUID保持原值。刷新后两项实际导入验证0失败，均RGBA32、8Mip、不可读；原生运行PNG已逐图检视。其余三头像沿原版。详见 northern-portrait-v2-import-verification.txt；整名册同尺度检视见 northern-roster-art-final-evidence.md，不据此替代功能验收。

落地尘土独立6帧：horn-impact-v1.png为内置imagegen完整3×2源表，通用Extract无损分配237714像素、无SourceEdgeFrames，原始散点候选留Work/NorthernHorn/Unclean。CleanSpecks后标准源与运行图分离，运行432²来自72显示像素×6，无插值放大。正式动画Northern_HornToss_Impact由Editor直接序列化，6帧×0.1秒，EffectSize72/GroundAnchor(.5,.25)，通用源/导出/index/Verify6项0失败。图不是冰霜/魔法替代物；六姿态从压缩、扩张到消散，落地角色本体不烘入。
