# 乔治 · 骑士团团长

## 1. 基本信息与一句话描述

帝国持盾英雄单位 `Empire_George`，身份 `GEORGE`。乔治使用骑枪作战，并能授勋强化友方骑兵。

## 2. 英雄定位

乔治可沿骑兵阵线移动，使用 SP 改良已在战场上的斥候骑兵和骑士。升级可强化乔治本人的近战与恢复能力，也可强化授勋。

## 3. 外观与武装

乔治骑白马，采用绯红源色披风与象牙白服饰。左臂持钢边白盾，盾面十字随所属玩家染色。马缰松垂，右手独握圆护手后的骑枪握柄。前四级露出灰发短须，随等级增加身甲和马铠。前两级使用木制骑枪，三、四级使用包铁骑枪，五级使用钢色骑枪、厚重全身马铠和上弯板片大翼盔。骑枪按各级正式原图与同级待机核对，以单一直轴连接枪尖、锥形枪身、圆护手、握柄和柄尾。一级保留白色罩衣、薄锁甲和单片马胸护具；二级保留早期木骑枪、镀金铜马镫及叠层颈胸马甲。三级的尖端铁覆层沿木质枪身的锥度连续收尖。

乔治的透明手绘胸像采用完整头肩构图。胸像按五级外形描绘近方形银色面甲与宽展的分段双翼，保留绯红披风、银色肩甲和象牙白十字罩袍。[乔治招募胸像](../../../../Assets/Resources/Crown/Art/Heroes/George/Crown_George_Portrait.png)

扈从骑兵是 `Empire_ScoutCavalry` 的受勋外观 `Empire_SquireCavalry`，保留浅棕黑鬃马和年轻面孔，使用长剑、开放式头盔与轻马甲。受勋前后的待机、行进与疲劳姿态具有相近的人马比例，两张待机姿态的马蹄落在同一高度。骑士团骑士是 `Empire_Knight` 的受勋外观 `Empire_OrderKnight`，体型按普通骑士的对应动作配准。骑士团骑士戴无翼条顿式桶盔，左臂持钢边白底阵营色十字盾，右手持从圆护手到枪尖连续收细的纯木骑枪。象牙白马罩从躯干覆盖整段马颈与眼周，眼孔、耳朵和口鼻外露。披风、罩袍滚边和十字随阵营换色。普通待机两帧蹄底对齐。冲锋与推击共用长枪水平前伸的腾跃姿态。

### 每一级外形

| 等级 | 身甲与马铠 | 模型 | 预览 |
| --- | --- | --- | --- |
| 1 | 锁甲、白衣短披风与马匹轻甲 | `Empire_George_Level1` | `Crown_Empire_George_Level1_Preview` |
| 2 | 保留白衣红披风，增加半胸甲和马匹颈胸防护 | `Empire_George_Level2` | `Crown_Empire_George_Level2_Preview` |
| 3 | 重胸甲与护胫、包铁枪与马匹半甲 | `Empire_George_Level3` | `Crown_Empire_George_Level3_Preview` |
| 4 | 成套板甲、长披风与近全马甲 | `Empire_George_Level4` | `Crown_Empire_George_Level4_Preview` |
| 5 | 大翼盔、钢枪与完整马铠 | `Empire_George_Level5` | `Crown_Empire_George_Level5_Preview` |

## 4. 攻击与特殊行为

普通攻击 `Empire_George_PrimaryAttack` 使用骑枪突刺或上挑姿势。上挑时右手抬枪，左臂继续持盾。授勋可永久强化目标，并即时切换名称和战场外观。

## 5. 天生技能

- `george-knight-scout` 将友方斥候骑兵授勋为扈从骑兵。
- `george-knight-knight` 将友方骑士授勋为骑士团骑士。

## 6. 可获得技能

- 通过 `GEORGE-CHARGE` 获得「冲锋！」（`empire-charge`），与骑士共用技能，按乔治自己的近战普攻结算。
- `george-living-saint` 通过 `GEORGE-SAINT` 获得，随英雄等级更新恢复属性。

其余升级沿[乔治玩法说明](../../../Design/george.md)的已学属性与授勋强化处理。

## 7. 动画清单

乔治五级动作使用 `Empire_George_Level1` 至 `Empire_George_Level5` 前缀。两种授勋外观使用 `Empire_SquireCavalry` 与 `Empire_OrderKnight` 前缀。下表后缀接在相应前缀后。

| 后缀 | 条件 Task | 姿态 |
| --- | --- | --- |
| `_Idle` | `CrownAnimationNotMoving` | 两张待机交替 |
| `_Movement` | `CrownAnimationMoving` | 两张独立换足姿态，每帧 0.6 秒 |
| `_PrimaryAttack_Light` | `CrownAnimationNotMoving` | 前刺与上挑候选，扈从使用直刃长剑 |
| `_HitReaction_Light` | `CrownAnimationLightHit` | 轻受击 |
| `_HitReaction_Heavy` | `CrownAnimationHeavyHit` | 重受击，致死时复用 |
| `_Fatigue` | `CrownAnimationNotMoving` | 两张疲劳待机交替 |
| `_Charge`、`_ChargePush` | `CrownAnimationNotMoving` | 乔治与骑士团骑士的专门压身冲锋帧 |

## 8. 动画剧本

普通待机和疲劳待机各有两张交替姿态。骑手随马匹抬头、低头，疲劳待机沿用同级普通待机的落脚配准。乔治五级外形以普通骑士的马蹄基线登记，各动作及移动终点虚影共用对应等级的地图纵向偏移。前刺时，短风痕沿枪轴从尖端向前延伸。上挑时，浅色风痕从马头前方的低处向上收至枪尖。三级和四级的风痕在弧线中段展开，尾端渐淡。命中时选择单张完整攻击姿态并运行近战位移与虚影。轻、重受击使用独立反馈，致死复用重受击姿态并淡出。冲锋和推击共享本外观的低姿态平举冲锋帧。两种授勋成功时，受勋单位脚边播放共用金白光柱，响起一次「闪光施法」，光柱沿原轴线收窄淡出。

## 9. 配置与资源索引

- [模型与动作路由](../../../../Assets/Resources/Crown/Data/CrownUnitModelCsvData.csv)
- [英雄与升级配置](../../../../Assets/Resources/Crown/Data/CrownHeroUpgradeCsvData.csv)
- [战斗预测用像素头像](../../../../Assets/Resources/Crown/Art/Units/Avatars/Crown_Avatar_Empire_George_Pixel_Transparent.png)以五级普通待机为参考，保留翼盔、十字盾、骑枪及披甲白马。
- [当前乔治五级与授勋外观的红方待机、蓝方动作](../../../media/art/desert-style-18/george-ranks-and-honors.png)。
- 此前的乔治双阵营色和双向姿态：[一级](../../../media/art/george-shield-20261119/george-level-1-poses.png)、[二级](../../../media/art/george-shield-20261119/george-level-2-poses.png)、[三级](../../../media/art/george-shield-20261119/george-level-3-poses.png)、[四级](../../../media/art/george-shield-20261119/george-level-4-poses.png)、[五级](../../../media/art/george-shield-20261119/george-level-5-poses.png)。
- [斥候、扈从与骑士团骑士逐帧对照](../../../media/art/squire-20261119/cavalry-poses.jpg) · [普通骑士与骑士团骑士逐帧对照（双阵营、含冲锋）](../../../media/art/order-knight-20261120/poses.jpg)
- [升级与授勋图标](../../../media/art/george-redraw-20261118/icons-native.png)

## 10. 升级项

所有选项消耗一个升级点。枪术、体能、护甲的第二阶各依赖本类第一阶。

| 升级 | ID | 用途 |
| --- | --- | --- |
| 枪术训练两级 | `GEORGE-LANCE_1`、`GEORGE-LANCE_2` | 提高乔治攻击，增加受勋攻击加成。 |
| 体能训练两级 | `GEORGE-FITNESS_1`、`GEORGE-FITNESS_2` | 提高乔治最大生命，增加受勋生命加成。 |
| 精良护甲两级 | `GEORGE-ARMOR_1`、`GEORGE-ARMOR_2` | 提高乔治与受勋单位的护甲。 |
| 马术 | `GEORGE-RIDING` | 提高乔治与受勋单位的移动力。 |
| 天主之矛 | `GEORGE-HOLY_LANCE` | 授勋后双方的下一次攻击成为魔法攻击。 |
| 天主之盾 | `GEORGE-SHIELD` | 乔治和受勋单位受到魔法攻击时令对方处于劣势。 |
| 骑士传奇 | `GEORGE-LEGEND` | 乔治和受勋单位对巨型目标具有攻击优势。 |
| 冲锋 | `GEORGE-CHARGE` | 授予冲锋，见第 6 节。 |
| 冥想 | `GEORGE-MEDITATION` | 提高乔治的 SP 恢复。 |
| 活圣人 | `GEORGE-SAINT` | 按等级提高乔治恢复，并为受勋单位提供生命恢复。 |

