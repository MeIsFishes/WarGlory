# 约翰 · 圣骑士

## 1. 基本信息与一句话描述

英雄身份 `JOHN` 对应帝国步兵 `Empire_John`。约翰挥舞双手方锤，在前线治疗友军并震慑周围的敌人。

## 2. 英雄定位

约翰适合紧贴近战前线，借助方锤削弱重甲目标。洗礼的伤害取决于实际治疗量，队友的站位、缺血和邻近敌军决定其收益。成长可强化洗礼、提升自疗，或以疲劳和劣势保护队友。

## 3. 外观与武装

灰白发须、象牙色十字罩袍与方头双手锤贯穿各级。浅钢锤面的中央镶有一枚暖金四向十字，两端以深色铁箍收束。十字随锤面透视转动，暖金保留材质色。胸前十字、袖布、罩袍滚边和披风采用绯红源色，随玩家换色。

| 等级 | 模型 | 甲胄与布料 | 锤头 | 预览键 |
| --- | --- | --- | --- | --- |
| 1 | John_Level1 | 锁甲、十字罩袍、皮护腕和皮靴 | 素铁箍与细金线 | Crown_John_Level1_Preview |
| 2 | John_Level2 | 金边肩甲、胸甲和护胫 | 细金箍边、小圆铆钉 | Crown_John_Level2_Preview |
| 3 | John_Level3 | 短肩披、单片腰甲、钢护腕和护膝 | 深铁箍、窄铜金镶边和小铆钉 | Crown_John_Level3_Preview |
| 4 | John_Level4 | 大块板甲、细镶边、半披风和铁战靴 | 深灰铁箍配窄金边及旧金铆钉 | Crown_John_Level4_Preview |
| 5 | John_Level5 | 金边大板甲、象牙里衬长披风和铁战靴 | 加宽深铁箍、金边和圆铆钉 | Crown_John_Level5_Preview |

五级战场外形共用同一主体展示尺寸。全套动作沿已登记的支撑脚基线展示，运行帧按各动作画布的显示尺寸从透明原图重新导出。各级动作依据本级待机绘制绯红布料和分层甲片，方锤保留同级原图的锤面和柄长。洗礼的施法圣光以各级举锤帧的四向十字为挂点，随朝向镜像。

## 4. 攻击与特殊行为

普通近战 `Empire_John_PrimaryAttack` 可下砸或平扫，沿既有破甲攻击忽略目标一半护甲。洗礼通过独立治疗载荷 `Empire_John_Baptism` 以及共同的区域魔法伤害入口完成治疗与溅射。

## 5. 天生技能

- 洗礼 `john-baptism`。消耗 SP 和攻击行动，治疗一名受伤友军，可对约翰自身施放。实际恢复量决定对目标四邻格敌军的魔法伤害。
- 英雄之路 `hero-road`。随等级成长。
- 英雄坚韧 `hero-tenacity`。在本人回合提供生命恢复。
- 破甲随普通攻击载荷生效，采用 `CrownAttackArmorPiercing` 的通用护甲折算。

## 6. 可获得技能

原罪 `john-original-sin` 来自 `JOHN-ORIGINAL_SIN`。普通攻击命中敌军后立即追加疲劳，沿目标本人回合的既有清除规则。其余已学效果由升级属性和单位修正提供。

## 7. 动画清单

下面的前缀分别是 `John_Level1` 至 `John_Level5`。各级使用自身装备绘制的同组姿态。

| 每级动画 ID 后缀 | 用途 | 候选 |
| --- | --- | --- |
| _Idle | 双普通待机 | CrownAnimationAlways |
| _Movement | 双步行帧，按现有表现时钟交替 | CrownAnimationAlways |
| _Fatigue | 双疲劳帧 | CrownAnimationNotMoving |
| _PrimaryAttack | 下砸和平扫两张单姿态候选 | CrownAnimationNotMoving |
| _HitReaction_Light | 轻受击 | CrownAnimationLightHit |
| _HitReaction_Heavy | 重受击与致死复用 | CrownAnimationHeavyHit |
| _Baptism | 本级独立举锤姿态，圣光贴合锤面 | CrownAnimationAlways |

## 8. 动画剧本

待机由双手稳持斜举方锤并轻微换气，步行在持锤姿态下轮流由近腿和远腿领步。疲劳时锤头接地，一手扶住腰间高度的短柄，另一手撑腿，两帧以肩背和头部轻微起伏表现喘息。近战在接触时切换下砸或平扫，细风痕沿锤头路径收束，回收复用通用位移、虚影与碰撞声。轻受击时肩头后撤，重受击时后仰屈膝，致死继续沿重受击和人类死亡渐隐。洗礼切换为本级双手举锤专用姿态，金色圣光从锤面十字绽放，随朝向一起镜像。治疗命中使用 `John_BaptismTargetLight`。浅金光柱以八帧在 1.2 秒内收束，横向薄光对齐脚底稍下方。按占地短边调整覆盖，2×2 目标使用 1×1 的 1.6 倍尺寸。治疗命中同时播放 1.2 秒的天使合唱《Angel Reveal》剪辑。邻格受害单位在治疗命中时同时受击，保持原位置与朝向，各自显示区域伤害反馈。洗礼静音受击声，保留独立死亡音效。

## 9. 配置与资源索引

- [当前五级红方待机与蓝方洗礼](../../../media/art/desert-style-18/john-ranks.png)。
- [身份](../../../../Assets/Resources/Crown/Data/CrownHeroCsvData.csv) · [单位](../../../../Assets/Resources/Crown/Data/CrownUnitCsvData.csv) · [模型](../../../../Assets/Resources/Crown/Data/CrownUnitModelCsvData.csv)
- [攻击](../../../../Assets/Resources/Crown/Data/CrownAttackCsvData.csv) · [技能](../../../../Assets/Resources/Crown/Data/CrownSkillCsvData.csv) · [升级](../../../../Assets/Resources/Crown/Data/CrownHeroUpgradeCsvData.csv)
- [正式动画资产](../../../../Assets/Resources/Crown/Data/Animations/John/) · [招募胸像](../../../../Assets/Resources/Crown/Art/Heroes/John/Crown_John_Portrait.png)，采用透明手绘头肩构图。约翰低头祈祷，右手在胸前划十字，保留银发、红色高领和金边肩甲。另见[简版像素头像](../../../../Assets/Resources/Crown/Art/Units/Avatars/Crown_Avatar_Empire_John_Transparent.png)
- [简体中文](../../../../Assets/Resources/Crown/Localization/Loc_zh_CN.csv) · [English](../../../../Assets/Resources/Crown/Localization/Loc_en_US.csv)

## 10. 升级项

| 升级 | ID | 效果 | 前置 |
| --- | --- | --- | --- |
| 虔诚Ⅰ | JOHN-PIETY_1 | 提高洗礼治疗区间 | — |
| 虔诚Ⅱ | JOHN-PIETY_2 | 再提高洗礼治疗区间 | 虔诚Ⅰ |
| 惩戒 | JOHN-PUNISHMENT | 提高洗礼伤害系数 | — |
| 驱散黑暗 | JOHN-DISPEL | 将洗礼扩大到八邻格，提高 SP 消耗 | — |
| 修道会 | JOHN-MONASTIC_ORDER | 降低洗礼 SP 消耗 | — |
| 医院骑士团 | JOHN-HOSPITALLER | 扩大射程，额外治疗濒危的其他友军 | — |
| 自我救赎 | JOHN-REDEMPTION | 自疗时按八邻格敌单位数量提高治疗 | — |
| 原罪 | JOHN-ORIGINAL_SIN | 授予 `john-original-sin`，见第 6 节 | — |
| 信心考验 | JOHN-FAITH | 提高自身受到的治疗量和生命上限 | — |
| 异端审判 | JOHN-INQUISITION | 邻近敌军攻击其他目标时具有劣势 | — |

各项消耗一个升级点，限购一次。升级无互斥关系。

