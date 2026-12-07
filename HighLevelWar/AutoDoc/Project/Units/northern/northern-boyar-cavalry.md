# 波耶铁骑

## 1. 基本信息与一句话描述

配置ID：`Northern_BoyarCavalry`；展示名：波耶铁骑 / Boyar Iron Cavalry；阵营：北境之民。

披精良铁甲、携长斧与背弓的贵族骑兵，以坚固防护和持续恢复承担正面作战。

## 2. 单位定位

高阶重装骑兵，以长斧近战为主，弓箭提供隔距攻击。物理防护与回合恢复适合持续交锋；魔法攻击不受其精良防护影响。招募消耗贡品，并持续占用黄金维护预算。

## 3. 外观与武装

银灰铁甲、钢盔、浅色毛领与深蓝披风，骑棕色战马。采用共和国手枪骑兵的清晰深描边、简洁明暗块和克制细节。长斧为直木柄、金属套筒与侧装双尖角月刃；刃面与柄轴正交。弓与箭袋背负，射箭时唯一一把斧头收在鞍侧。

横劈时斧柄横持，刃面翻成水平面，以压扁透视表现月刃；淡蓝白风痕从内侧经过，前景双手与斧柄保持清楚。

## 4. 攻击与特殊行为

`Northern_BoyarCavalry_Axe`造成 14～22 点贴身物理伤害，下劈和横劈作为同一攻击组的两个姿态候选。

`Northern_BoyarCavalry_Bow`造成 10～15 点远程物理伤害，对飞行单位额外造成 5 点伤害，使用独立满弓姿态与箭矢投射物。相邻目标使用长斧；更远目标不能攻击，弓不用于贴身反击。

## 5. 天生技能

| 技能 | ID | 效果与触发 |
| --- | --- | --- |
| 精良防护 | `fine-protection` | 来袭攻击具有Physical标签时给予攻击劣势，涵盖物理近战、远程与技能；魔法不受影响。图标为三把剑从不同方向刺向铁甲。 |
| 坚韧 | `tenacity` | 己方回合开始时恢复生命，不超过上限。图标为数个漂浮绿色十字。 |
| 盟友维护 | `ally-upkeep` | 说明既有北境盟友维护规则；实际费用沿统一回合结算，不额外注册重复扣费。 |

两种战斗被动复用`CrownPassiveAttributes`。效果参数以技能CSV为准。

## 6. 可获得技能

军营科技授予 `northern-crushing-charge`（碾压冲锋）。沿选定方向冲锋，撞上途经单位时短暂停顿并互相攻击，冲锋者存活则继续。

## 7. 动画清单

以下动画ID均以`Northern_BoyarCavalry_`为前缀；完整资产位于同名单元目录。全部采用原生完整姿态图，左右朝向由模型镜像。

| 动画ID后缀 | 条件Task | 姿态与循环 | 剧本 |
| --- | --- | --- | --- |
| `Idle` | `CrownAnimationNotMoving` | Pose_01/02双待机，间隔切换 | 第8章待机 |
| Fatigue | CrownAnimationNotMoving | 疲劳双帧各0.8秒 | 第8章疲劳 |
| `Movement` | `CrownAnimationMoving` | Pose_03/04，固定两帧各0.6秒循环 | 第8章移动 |
| `CrushingCharge` | `CrownAnimationAlways` | 四帧骑马奔跑循环 | 第8章碾压冲锋 |
| `MeleeAttack_A` | `CrownAnimationNotMoving` | Pose_05下劈/06横劈，动作选取一张保持 | 第8章近战 |
| `RangedAttack_Release` | `CrownAnimationNotMoving` | Pose_07，单发射姿态 | 第8章射击 |
| `HitReaction_Light` | `CrownAnimationLightHit` | Pose_08轻受击 | 第8章受击 |
| `HitReaction_Heavy` | `CrownAnimationHeavyHit` | Pose_09重受击；致死复用 | 第8章受击 |

## 8. 动画剧本

碾压冲锋时骑手在马的近侧双手正反握斧，近手在腰旁正握，远手在胸前反握。柄尾斜向前上方抬起，斧头垂在鞍侧下方。四帧的侧装月刃采用与熊骑兵重受击帧相同的刃形比例，双尖跨度约为刃腹深度的 1.7 倍。套筒贴合本单位的斧柄，刃腹中线与柄轴垂直。马蹄依次收拢、伸展、承重和蹬地，每帧 0.09 秒，四帧一轮共 0.36 秒。战马逐渐加速，马蹄后方扬起浅褐色粉尘。撞击时原地定格，双方立即结算伤害。骑手存活时沿当前步态续冲，阵亡时中断并播放死亡表现。技能帧前缀为 `Crown_NOR_BOY_CrushingCharge_`。

疲劳时保持骑乘，骑手俯身低头，装甲手扶腿，另一手扶直立长斧；背弓箭袋、双奶油横边披风和马具完整。胸肩小幅呼吸，每帧0.8秒；马四蹄支撑稳定。保留普通A的尖顶钢盔，未新增圆顶饰件；正式偏移对齐普通待机蹄底及支撑中心。 所属阵营回合开始清除疲劳并恢复普通待机；行动或受击结束按当前状态恢复，移动及攻击使用各自原动作。

[疲劳双向对照](../../../media/art/fatigue/northern-boyar-cavalry-fatigue-native-frames.png)及[全部动作、双向与红蓝染色](../../../media/art/fatigue/northern-boyar-cavalry-all-poses.png)为固定镜头Edit Mode生产Controller采样，非游戏截图。


待机：无移动时使用双待机，按配置的间隔更换呼吸姿态，保持马体、银甲、背弓及直立月刃身份。

移动：两张马步姿态交换近远侧前后蹄，各保持0.6秒；路线位移由既有移动表现驱动，帧内GroundMotion为零。两帧分别触发`footstep_grass_000`；停止后恢复待机。

近战：进入Melee动作组后在下劈与横劈之间选取姿态，保持至本次动作结束；不是把两张攻击连播。使用`CrownAnimationActionPresentation`，表现时钟1.2秒，零延迟前向位移至0.4，虚影由原尺寸放大并淡出，持续0.6秒；命中沿现有近战即时事件处理，音效为`knifeSlice2`。下劈风痕自上而下收至刃缘，横劈风痕位于内侧。结束恢复原动作状态。

射击：进入Ranged动作组保持Pose_07，手握弓把、拉弦手靠近脸侧，斧头收于鞍侧。沿同一动作表现Task及现有位移、虚影设置，音效`Crown_Sfx_BowRelease`；发射`Projectile_FX_Arrow`，发射偏移由ActionSettings配置，投射物抵达后处理命中。

受击与死亡：轻重受击分别使用独立姿态和`Crown_Hit_Light`、`Crown_Hit_Heavy`，经`CrownAnimationHitPresentation`处理退让与收敛虚影。持续1.2秒，虚影0.6秒；致死复用重受击并交由现有死亡流程收尾。物理防护与回合恢复没有另设施法动作。

死亡声音：致死重受击渐隐过程中按共用死亡音效时点播放一次马嘶，资源键为`Crown_HorseWhinny`；当前所有模型变体均由模型表的`DeathSoundKeys`配置。非致死受击和撤离不播放该死亡声，尸体消失不截断已启动的音频尾段。

## 9. 配置与资源索引

征募头像由单位表 `AvatarKey` 配置：`Crown_Avatar_Northern_BoyarCavalry_Transparent`，运行图位于 `Assets/Resources/Crown/Art/Units/Avatars/Crown_Avatar_Northern_BoyarCavalry_Transparent.png`；以当前普通待机帧为身份参照，采用透明背景、三头身、无五官的像素全身像。

- 单位、攻击、模型、技能、阵营：`Assets/Resources/Crown/Data/Crown{Unit,Attack,UnitModel,Skill,Faction}CsvData.csv`。
- 本地化：`Assets/Resources/Crown/Localization/Loc_zh_CN.csv`与`Loc_en_US.csv`，单位键前缀`CROWN_UNIT_NOR_BOY`，技能键前缀`CROWN_SKILL_FINE_PROTECTION`与`CROWN_SKILL_TENACITY`。
- 正式动画：`Assets/Resources/Crown/Data/Animations/Northern_BoyarCavalry/`；布局：`CrownPresentationData.asset`中的同名单元。
- 运行姿态：`Assets/Resources/Crown/Art/Units/FlatFrames/Northern_BoyarCavalry/Crown_NOR_BOY_Pose_01..09.png`；完整原图在`ArtSources/Animations/Originals/`镜像目录。
- 独立头像：`Crown_NOR_BOY_Portrait`；全身预览：`Crown_IdlePreview_Northern_BoyarCavalry`；技能图标：`Crown_Skill_FineProtection`、`Crown_Skill_Tenacity`。头像与图标完整源在`ArtSources/General/Originals/`镜像目录。
- [正式姿态双向与染色对照](../../../media/art/fatigue/northern-boyar-cavalry-all-poses.png)，为生产Controller的Edit Mode采样，非游戏截图。

疲劳正式配置：[动画资产](../../../../Assets/Resources/Crown/Data/Animations/Northern_BoyarCavalry/Northern_BoyarCavalry_Fatigue.asset)。完整源图与运行帧沿Originals/Resources的本外观Fatigue子目录镜像保存。[当前成稿与提示词](../../../../ArtSources/Animations/FrameBakeSources/fatigue-2026-11-08/northern-flyers-cavalry-prompts.json)，实际动画参数以正式资产为准。
