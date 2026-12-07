# 正教牧师

## 1. 基本信息与一句话描述

配置ID：`Northern_OrthodoxPriest`，北境之民二本普通单位。以延迟单体祷告支援友军，同时保留近远自卫攻击。

## 2. 单位定位

以延迟单体祷告支援友军，同时保留近远自卫攻击。

## 3. 外观与武装

画风参照帝国剑士与威尔：保留清楚的深色外轮廓和内部结构线，以大块手绘明暗表现体积，衣袍只保留主要褶皱，不绘织物颗粒、细碎纹样或密集金属高光。配色参照北境边防军与战僧，采用低饱和灰蓝布、奶油白披带、少量旧黄铜与棕皮革。全部动作及独立头像沿用同一体型、装备和色板；全身Preview从正式待机原图生成。人物体型以剑士与威尔为参照，当前展示比例由正式布局统一维护；主体高度量测取头顶到支撑脚，武器和透明留白不参与身高比较，左右朝向共用脚底基线。

高冠、灰蓝长袍、奶油白窄黄铜边披带、三横十字直杖与棕靴；布料、旧黄铜和皮革独立分色。

## 4. 攻击与特殊行为

`Northern_OrthodoxPriest_HolyBolt` 沿 Primary 释放弧形圣光弹，命中在目标模型中心播放圣轻受击和圣光绽放。`Northern_OrthodoxPriest_Staff` 沿 Melee 近战。`Prayer` 按 SkillOnly 作为祷告专用治疗。

## 5. 天生技能

祷告（northern-prayer）：消耗20SP，占攻击并锁移动，选择3格内存活友军（含自身），到下一己方回合开始恢复20～30生命。目标离距、牧师位移/失控或任一死亡会中止，存活牧师按已付费用和当前上限退款；仅受伤不中断。吟唱与完成当次不自然恢复SP。

## 6. 可获得技能

所属玩家在王廷研究圣愚后，具有正教标签的本单位获得被动技能「圣愚」（`technology-northern-holy-fool`）。受到致死伤害时保留 1 点生命值，独立冷却 10 个己方回合。

所属玩家研究圣水后，正教牧师还会获得主动技能「圣水」（`northern-holy-water`），可保护另一名友军。

## 7. 动画清单

正式路径`Assets/Resources/Crown/Data/Animations/Northern_OrthodoxPriest/`；含疲劳双帧的完整人物帧共12张。

| 动画ID（统一前缀`Northern_OrthodoxPriest_`） | 条件、循环与姿态 |
| --- | --- |
| Idle | CrownAnimationNotMoving；双待机，2～3秒随机停留 |
| Fatigue | CrownAnimationNotMoving；独立疲劳双帧，各0.8秒 |
| Movement | CrownAnimationMoving；两不同完整帧各0.6秒，连续移动保持相位 |
| PrimaryAttack_Release；MeleeAttack_A（内含两张候选）；PrayerChannel | 普通攻击CrownAnimationNotMoving；近战两候选、远程单发射姿态；PrayerChannel为CrownAnimationAlways、SkillAction单帧 |
| HitReaction_Light / HitReaction_Heavy | CrownAnimationLightHit / CrownAnimationHeavyHit；死亡复用重受击 |

## 8. 动画剧本

低头俯身，一手扶接地旧黄铜三横十字直杖，另一手扶腿喘息；保留高冠、灰蓝长袍、奶油白窄黄铜边披带与棕靴。两张完整姿态以胸肩的小幅变化构成呼吸，不缩放或平移整图；正式帧配准保持相对普通待机A的支撑基线和体型。行动/受击结束后按当前疲劳状态恢复，所属阵营回合开始恢复普通待机。

待机在同一角色双姿态间小幅交替。移动为前后腿交替的完整步态，沿公共移动时钟与脚步事件运行，结束或中断释放旧序列。近战在动作零时刻结算接触，按 `CrownAnimationActionPresentation` 表现前探与虚影。远程发射金白圣光 Shader 弹与金色尾迹，抵达后在目标身上绽放并附加 0.9 秒圣轻受击。受击按轻重条件切换，沿 `CrownAnimationHitPresentation` 配置位移和虚影，致死复用重受击渐隐。

祷告开始时播放一次衣袖轻拂（`cloth3`），由 `CrownChannelAnimation` 保持单张持续姿态。下个己方回合实际恢复生命时播放竖琴上行（`Crown_Priest_Heal_HarpUp`），并在受疗者体表播放帝国牧师同款 1.2 秒绿色治疗 Shader。

死亡声音：致死重受击渐隐过程中按共用死亡音效时点播放一次人类惨叫，资源键为`Crown_Death_Human`；当前所有模型变体均由模型表的`DeathSoundKeys`配置。非致死受击和撤离不播放该死亡声，尸体消失不截断已启动的音频尾段。

## 9. 配置与资源索引

征募头像由单位表 `AvatarKey` 配置：`Crown_Avatar_Northern_OrthodoxPriest_Transparent`，运行图位于 `Assets/Resources/Crown/Art/Units/Avatars/Crown_Avatar_Northern_OrthodoxPriest_Transparent.png`；以当前普通待机帧为身份参照，采用透明背景、三头身、无五官的像素全身像。

单位、攻击、模型和技能表位于`Assets/Resources/Crown/Data/`的CrownUnitCsvData、CrownAttackCsvData、CrownUnitModelCsvData、CrownSkillCsvData。双语名称/描述键`CROWN_UNIT_NOR_OPR_NAME/DESC`。

运行帧`Assets/Resources/Crown/Art/Units/FlatFrames/Northern_OrthodoxPriest/`，完整原图在`ArtSources/Animations/Originals/`镜像目录；旧姿态表仅保留为制作历史。独立头像`Crown_NOR_OPR_Portrait`位于Units/Portraits，全身预览`Crown_IdlePreview_Northern_OrthodoxPriest`位于Units/Previews。正式布局由CrownPresentationData维护，原图与运行精度关系由既有导出manifest记录。

[当前全姿态双向与染色对照](../../../media/art/northern-scale-20261110/Northern_OrthodoxPriest-native-poses.png)来自正式生产Controller的固定镜头Edit Mode采样，非游戏截图。整套地图模型已放大10%，围绕脚底基线同步校正布局；十二张运行帧从完整Originals重新导出并导入，全身预览同步重建。全姿态列序为疲劳双帧、普通双待机、移动双帧、近战两候选、远程发射、祷告、重受击、轻受击；行序为蓝右、蓝左、红右、红左。[此前剑士、威尔同尺度画风对照](../../../media/art/orthodox-priest-2026-11-09/style-comparison.png)保留为画风参考。完整新画稿已作为正式Originals原图导入，[提示词与来源](../../../../ArtSources/Animations/FrameBakeSources/orthodox-priest-2026-11-09/prompts.json)仅作追溯，实际动画参数以正式资产为准。
