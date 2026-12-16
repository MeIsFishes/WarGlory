# 马丁 · 布道者

## 1. 基本信息与一句话描述

`MARTIN` 对应可征募的共和国步兵英雄 `Republic_Martin`。基础生命 40、护甲 0、移动 4、视野 4，基础 SP 上限 40，每回合恢复 5 SP。计入技巧娴熟后，一级默认以 50 SP 出场。

## 2. 英雄定位

马丁用治疗波维持多名友军的生命，升级后可以转移友军、削弱敌人或消耗敌方 SP。完整规则见[玩家设计说明](../../../Design/martin.md)。

## 3. 外观与武装

### 各级外形

| 等级 | 模型 | 学者服饰 |
| --- | --- | --- |
| 1 | Republic_Martin_Level1 | 棕色短袍、系带肩披和素色软帽 |
| 2 | Republic_Martin_Level2 | 深蓝学士袍和短垂尾学术兜帽 |
| 3 | Republic_Martin_Level3 | 橄榄绿硕士袍、浅色内衬和单侧长垂襟 |
| 4 | Republic_Martin_Level4 | 深灰讲师长袍、象牙色衣袖和折叠帽 |
| 5 | Republic_Martin_Level5 | 深蓝博士礼袍、酒红衣襟、金色滚边和博士帽 |

青绿色兜帽和肩披进入阵营染色。布袍、帽、皮靴、圣经和金边保留原材质色。五级棋盘画布尺寸依次为 62、63、65、63、64，动作以脚底配准。棋盘预览使用各级待机 A，独立招募胸像使用五级学袍。

## 4. 攻击与特殊行为

近战使用 `Kick` 组，远程普攻（`Republic_Martin_PrimaryAttack`）使用牧师的圣光弹，基础魔法伤害独立配置为 6～12。五级模型均将 `Holy` 映射到本级施法姿态，使用牧师的圣光弹体与命中效果。治疗波、曳光弹、传送和辩经沿本级施法姿态调用各自的动画组及效果。远程普攻、曳光弹与治疗波首跳的投射物从本级伸出的掌心发射，随朝向镜像。致死复用重受击并沿人类死亡渐隐。

## 5. 天生技能

- 技巧娴熟 `morgan-proficiency` 提高初始 SP 上限，每次升级提高生命、攻击、护盾、SP 上限和 SP 恢复量。
- 英雄坚韧 `hero-tenacity` 在己方回合开始时恢复生命，达到等级门槛后恢复量提高。
- 治疗波 `martin-healing-wave` 治疗指定友军，随后逐次弹向附近尚未接受本次治疗且当前生命最低的友军，治疗量逐跳衰减。

## 6. 可获得技能

- 传送 `martin-teleport` 将友军移到其周围能容纳整支单位的空地。
- 曳光弹 `martin-tracer` 造成魔法伤害，使后续攻击该目标的单位获得优势。
- 辩经 `martin-debate` 消耗敌人的 SP。

## 7. 动画清单

五级沿用成人中等体型、棕皮靴和打开的圣经。每级各有双待机、四帧移动、双疲劳、轻重受击、高位与低位前踢和一张施法姿态，共 65 张。

## 8. 动画剧本

移动以四张各 0.3 秒的姿态交替迈步，提踵时屈膝、落脚时前腿承重，跨格延续相位，抵达后回到待机。疲劳时双手把书稳在腰前，以头肩起伏表现喘息。二级施法保留圣经右侧的白书签，五级疲劳沿用扁平金边博士帽。

一至五级各有十三张独立姿态。各级袍服以成组暗部、受光褶皱和布纹区分。四级讲师袍保留象牙色衣袖与前开襟，五级博士袍保留酒红衣襟和窄金边。施法采用单手开掌、另一手托书的动作，二级白书签随书保留。[一级采样](../../../media/art/unit-redraw-20261213/martin-1.png) · [二级采样](../../../media/art/unit-redraw-20261213/martin-2.png) · [三级采样](../../../media/art/unit-redraw-20261213/martin-3.png) · [四级采样](../../../media/art/unit-redraw-20261213/martin-4.png) · [五级采样](../../../media/art/unit-redraw-20261213/martin-5.png)

## 9. 配置与资源索引

- [单位](../../../../Assets/Resources/Crown/Data/CrownUnitCsvData.csv) · [英雄身份](../../../../Assets/Resources/Crown/Data/CrownHeroCsvData.csv) · [五级模型](../../../../Assets/Resources/Crown/Data/CrownUnitModelCsvData.csv)
- [攻击](../../../../Assets/Resources/Crown/Data/CrownAttackCsvData.csv) · [技能](../../../../Assets/Resources/Crown/Data/CrownSkillCsvData.csv) · [升级](../../../../Assets/Resources/Crown/Data/CrownHeroUpgradeCsvData.csv)
- [全身原图目录](../../../../ArtSources/Animations/Originals/Crown/Art/Units/Republic/Martin/) · [招募胸像](../../../../Assets/Resources/Crown/Art/Heroes/Martin/Crown_Martin_Portrait.png)

## 10. 升级项

每项消耗 1 点升级点，限购一次，彼此不互斥。

| 升级 | ID | 效果 | 前置 |
| --- | --- | --- | --- |
| 布道 | `MARTIN-SERMON` | 降低治疗波和曳光弹的 SP 消耗 | 无 |
| 恩典 | `MARTIN-GRACE` | 提高治疗波的治疗量 | 无 |
| 上帝的羔羊 | `MARTIN-LAMB` | 治疗波多弹射一次 | 无 |
| 心向光明 | `MARTIN-LIGHT` | 减少治疗波逐跳衰减 | 无 |
| 传送 | `MARTIN-TELEPORT` | 学会传送 | 无 |
| 指引之光 | `MARTIN-GUIDANCE` | 传送成功后治疗友军 | 传送 |
| 曳光弹 | `MARTIN-TRACER` | 学会曳光弹 | 无 |
| 信仰的苦修 | `MARTIN-PENANCE` | 曳光弹降低目标移动力 | 曳光弹 |
| 辩经 | `MARTIN-DEBATE` | 学会辩经 | 无 |
| 信心拷问 | `MARTIN-QUESTION` | 按敌方实际损失的 SP 恢复自身 SP | 辩经 |
| 耐力训练 | `ELLIOTT-ENDURANCE` | 提高生命上限和移动力 | 无 |
| 蒙上帝庇护 | `MARTIN-BLESSING` | 每轮免疫首次近战伤害 | 无 |
