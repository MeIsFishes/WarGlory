# 摩根 · 大魔导师

## 1. 基本信息与一句话描述

英雄身份 `MORGAN` 对应帝国飞龙法师 `Empire_Morgan`。摩根一手握橡木杖，一手托魔法书，施展未经帝国明文允许的黑魔法。

## 2. 英雄定位

摩根借飞行越过地形，在中近距离维持生命汲取。维持连接可恢复生命，击杀敌军可永久增强汲取。敌军可以用走位脱离。升级可强化汲取，也可为她增加主动法术、临时防护和法术伤害。

## 3. 外观与武装

飞龙为帝国骑兵同种坐骑。五级共用银发老年面容、骑乘体型、皮鞍和打开的魔法书。飞龙以深棕描边、层叠的灰橄榄鳞片和暖棕翼膜表现低平头颈与翼展。上拍与下拍的近翼根都在鞍座后沿。下拍时，翼骨沿龙身外侧向下，经过脚蹬高度后折向后下方，两只后爪从翼骨下方露出。远翼从胸颈下方展开，翼膜位于挂旗后方。二级的绯红短肩饰沿用一级形制，随阵营换色。五级的金边与书角保留本色。[下拍遮挡对照](../../../media/art/fatigue/morgan-downstroke-layering.png)

| 等级 | 模型 | 外形 | 预览键 |
| --- | --- | --- | --- |
| 1 | Morgan_Level1 | 绯红短肩饰、炭灰袍、素木叉杖 | Crown_Morgan_Level1_Preview |
| 2 | Morgan_Level2 | 奶白滚边低兜帽、绯红短肩饰、窄袖深紫灰骑袍、双钢箍紫晶叉杖 | Crown_Morgan_Level2_Preview |
| 3 | Morgan_Level3 | 暗紫宽檐帽、单道绯红滚边窄袍、开放式紫晶叉杖 | Crown_Morgan_Level3_Preview |
| 4 | Morgan_Level4 | 暗紫软尖宽檐帽、外展宽肩、双绯红袍尾、椭圆环悬晶木杖 | Crown_Morgan_Level4_Preview |
| 5 | Morgan_Level5 | 沿用四级软尖宽檐帽，绯红立领、单片披风、暗紫细金边骑袍、黄铜包角书本与窄环紫晶杖 | Crown_Morgan_Level5_Preview |

## 4. 攻击与特殊行为

相邻时由坐骑执行「飞龙啃咬」（`Empire_Morgan_Bite`），造成物理伤害。距离两格时，摩根以 `Empire_Morgan_Primary` 释放黑魔法弹。飞龙使用横向双格占地与既有飞行规则。火球术、燃烧术、雷电术和天雷滚滚由各自的升级项授予，学会后在对应技能中查看伤害。摩根的普通攻击始终只有黑魔法弹和飞龙啃咬。

## 5. 天生技能

- 生命汲取 `morgan-life-drain`。连接一名敌军并进入持续施法。从施放当回合起，在每个己方回合结束时消耗行动，按目标实际损失的生命治疗自身；主动移动、攻击或改施其他技能会打断引导，双方血条与飘字在同一命中帧更新。超距、死亡或持续结束时断开。摩根每击杀 2 名敌军，单次汲取量永久提高 1 点，最多提高 5 点。击杀进度在断开连接和复活后保留。
- 技巧娴熟 `morgan-proficiency`。提供固定 SP 上限加成，成长加成随英雄等级重算。
- 英雄坚韧 `hero-tenacity`。在自身回合提供生命恢复。

## 6. 可获得技能

| 技能 | 技能 ID | 升级 | 效果 |
| --- | --- | --- | --- |
| 魔法屏障 | morgan-barrier | MORGAN-BARRIER | 成功施放摩根的法术后获得按等级计算的临时护盾。 |
| 火球术 | morgan-fireball | MORGAN-FIREBALL | 发射火球伤害一个敌方单位，命中后火花向外散开。 |
| 燃烧术 | morgan-burn | MORGAN-BURN | 点燃树林并向相邻或斜邻树林传播。火焰到格即命中，同层同步受伤。伤害逐层衰减，多格单位只在首次触及的格子结算一次。 |
| 雷电术 | morgan-lightning | MORGAN-LIGHTNING | 释放闪电伤害一个敌方单位。 |
| 天雷滚滚 | morgan-thunder | MORGAN-THUNDER | 从占地边缘向一个正方向释放直线闪电。 |

## 7. 动画清单

动画 ID 前缀为 `Morgan_Level1` 至 `Morgan_Level5`。

| 动画后缀 | 姿态与候选 |
| --- | --- |
| _Idle | 两张普通飞行待机，未移动候选，各帧停留区间与飞龙骑士一致 |
| _Move | 移动候选复用本级两张普通待机翼姿，每帧 0.6 秒 |
| _Fatigue | 两张低头收肩拍翼姿态，未移动候选 |
| _Primary | 伸杖释放普通魔法弹 |
| _Hit_Light / _Hit_Heavy | 轻、重受击分别一张，致死复用重受击 |
| _Cast / _Fireball / _Lightning / _Thunder | 本级共用举杖托书姿态，各法术读取各自的表现配置 |
| _Drain | 两张持续伸杖姿态，使用持续施法表现图 |

## 8. 动画剧本

五级模型各自映射到同级的 `Morgan_LevelN_MeleeAttack`。每级使用一张飞龙前扑张口、双腿并收的啃咬帧，接触时结算，骑手仍持书和法杖。

待机保持悬停并在上拍和下拍间交替。移动沿用本级待机的骑手姿势和展收翼配准。疲劳时低头收肩，飞龙降颈并继续拍翼。普攻用伸杖帧和独立魔法弹，普攻与法术投射物的发射位置对准本级动作的杖头。火系举杖播放杖尖火苗，雷系举杖闪过电流；举杖可以延续到投射物出手或树林开始传播之后。生命汲取在本级两张伸杖姿势间交替，绿色连线逐帧跟随当前等级的杖头，并随单位朝向镜像。轻受击收肘收颌，重受击由骑手后仰表现，飞龙头颈维持向前。死亡使用重受击与飞龙死亡声音。

## 9. 配置与资源索引

- [英雄目录](../../../../Assets/Resources/Crown/Data/CrownHeroCsvData.csv) · [单位及攻击配置](../../../../Assets/Resources/Crown/Data/) · [正式动画](../../../../Assets/Resources/Crown/Data/Animations/Morgan/)
- [招募胸像与图标](../../../../Assets/Resources/Crown/Art/Heroes/Morgan/) · [透明全身头像](../../../../Assets/Resources/Crown/Art/Units/Avatars/Crown_Avatar_Empire_Morgan_Transparent.png) · [火球材质](../../../../Assets/Resources/Crown/Art/Effects/Morgan/Crown_FireballSurfaceMaterial.mat) · [生命汲取连线材质](../../../../Assets/Resources/Crown/Art/Effects/Morgan/Crown_ChannelFilaments.mat)

## 10. 升级项

| 升级 | ID | 效果 |
| --- | --- | --- |
| 生命精华 | MORGAN-ESSENCE | 被连接目标死亡时刷新生命汲取。 |
| 虚弱不堪 | MORGAN-FRAIL | 被连接目标减速并具有攻击劣势，移动力保留最低值。 |
| 法力汲取 | MORGAN-MANA | 汲取时转移目标已有的 SP。 |
| 魔法屏障 | MORGAN-BARRIER | 授予魔法屏障。 |
| 火球术 | MORGAN-FIREBALL | 授予火球术。 |
| 燃烧术 | MORGAN-BURN | 授予燃烧术。 |
| 雷电术 | MORGAN-LIGHTNING | 授予雷电术。 |
| 天雷滚滚 | MORGAN-THUNDER | 授予天雷滚滚。 |
| 火焰精通 | MORGAN-FIRE_MASTERY | 强化火球术、燃烧术。 |
| 雷电精通 | MORGAN-LIGHTNING_MASTERY | 强化雷电术、天雷滚滚。 |
| 戏法精通 | MORGAN-TRICK_MASTERY | 强化火球术、雷电术。 |
| 巫术精通 | MORGAN-WITCH_MASTERY | 强化燃烧术、天雷滚滚。 |

各项限购一次。升级无需关联法术前置，精通只作用于对应载荷。
