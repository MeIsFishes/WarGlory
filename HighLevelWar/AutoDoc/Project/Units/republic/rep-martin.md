# 马丁 · 布道者

`MARTIN` 对应可征募的共和国步兵英雄 `Republic_Martin`。基础生命 40、护甲 0、移动 4、视野 4，起始 SP 上限 40，每回合恢复 5 SP。初始技能为 `martin-healing-wave`、`hero-proficiency`、`hero-tenacity`。完整规则和升级见[玩家设计说明](../../../Design/martin.md)。

| 等级 | 模型 | 学者服饰 |
| --- | --- | --- |
| 1 | Republic_Martin_Level1 | 棕色短袍、系带肩披和素色软帽 |
| 2 | Republic_Martin_Level2 | 深蓝学士袍和短垂尾学术兜帽 |
| 3 | Republic_Martin_Level3 | 橄榄绿硕士袍、浅色内衬和单侧长垂襟 |
| 4 | Republic_Martin_Level4 | 深灰讲师长袍、象牙色衣袖和折叠帽 |
| 5 | Republic_Martin_Level5 | 深蓝博士礼袍、酒红衣襟、金色滚边和博士帽 |

五级沿用成人中等体型、棕皮靴和打开的圣经。每级各有双待机、四帧移动、双疲劳、轻重受击、高位与低位前踢和一张施法姿态，共 65 张。移动以四张各 0.3 秒的姿态交替迈步，提踵时屈膝、落脚时前腿承重，跨格延续相位，抵达后回到待机。疲劳时双手把书稳在腰前，以头肩起伏表现喘息。二级施法保留圣经右侧的白书签，五级疲劳沿用扁平金边博士帽。

一至五级各有十三张独立姿态。各级袍服以成组暗部、受光褶皱和布纹区分。四级讲师袍保留象牙色衣袖与前开襟，五级博士袍保留酒红衣襟和窄金边。施法采用单手开掌、另一手托书的动作，二级白书签随书保留。[一级采样](../../../media/art/unit-redraw-20261213/martin-1.png) · [二级采样](../../../media/art/unit-redraw-20261213/martin-2.png) · [三级采样](../../../media/art/unit-redraw-20261213/martin-3.png) · [四级采样](../../../media/art/unit-redraw-20261213/martin-4.png) · [五级采样](../../../media/art/unit-redraw-20261213/martin-5.png)

近战使用 `Kick` 组，远程普攻（`Republic_Martin_PrimaryAttack`）使用牧师的圣光弹，基础魔法伤害独立配置为 6～12。五级模型均将 `Holy` 映射到本级施法姿态，使用牧师的圣光弹体与命中效果。治疗波、曳光弹、传送和辩经沿本级施法姿态调用各自的动画组及效果。远程普攻、曳光弹与治疗波首跳的投射物从本级伸出的掌心发射，随朝向镜像。致死复用重受击并沿人类死亡渐隐。

青绿色兜帽和肩披进入阵营染色。布袍、帽、皮靴、圣经和金边保留原材质色。五级棋盘画布尺寸依次为 62、63、65、63、64，动作以脚底配准。棋盘预览使用各级待机 A，独立招募胸像使用五级学袍。

- [单位](../../../../Assets/Resources/Crown/Data/CrownUnitCsvData.csv) · [英雄身份](../../../../Assets/Resources/Crown/Data/CrownHeroCsvData.csv) · [五级模型](../../../../Assets/Resources/Crown/Data/CrownUnitModelCsvData.csv)
- [攻击](../../../../Assets/Resources/Crown/Data/CrownAttackCsvData.csv) · [技能](../../../../Assets/Resources/Crown/Data/CrownSkillCsvData.csv) · [升级](../../../../Assets/Resources/Crown/Data/CrownHeroUpgradeCsvData.csv)
- [全身原图目录](../../../../ArtSources/Animations/Originals/Crown/Art/Units/Republic/Martin/) · [招募胸像](../../../../Assets/Resources/Crown/Art/Heroes/Martin/Crown_Martin_Portrait.png)
