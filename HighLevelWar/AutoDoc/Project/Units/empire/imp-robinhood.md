# 罗宾汉

## 1. 基本信息与一句话描述

英雄ID：`ROBINHOOD`；单位ID：`Empire_RobinHood`；阵营：帝国。称号：绿林神射手。

从乡野走出的绿林射手，远处以英式长弓射击，贴身拔剑应战。名称、称号及描述使用`CROWN_HERO_ROBINHOOD_*`双语本地化。

## 2. 英雄定位

轻装步行弓手英雄，具备远程长弓与相邻格佩剑两种普通攻击。沿用正式英雄招募、经验与基础成长规则；没有专属技能或升级选择。Archer标签参与既有适用科技，科技与成长后的实际属性由通用投影计算。

## 3. 外观与武装

紧凑成年比例、粗深轮廓、绿林服饰与绯红袖裙染色区。双膝弯曲半蹲，腰前横握单弧英式长弓，另一手持待用箭；佩剑入鞘。近战时长弓由肩腰带固定在背后，佩剑出鞘。

一级为软布帽、补丁粗布衣、绑腿；二级猎装更整洁并加领巾；三级有短披风、短羽饰和绳扣；四级增加自然舒展的长披风、圆扣与象牙色腰带；五级保持四级披风舒展程度，增加少量叶纹、镶边、叶扣和绯红腰带。各级均为轻装，不以增厚盔甲成长。

| 等级 | 模型ID / VisualId | 匹配规则 | 预览 |
| --- | --- | --- | --- |
| 1级 | `Empire_RobinHood_Level1` | 默认；Priority=0 | [预览](../../../../Assets/Resources/Crown/Art/Units/Previews/Crown_IMP_ROBINHOOD_L1_Preview.png) |
| 2级 | `Empire_RobinHood_Level2` | 等级2；Priority=2 | [预览](../../../../Assets/Resources/Crown/Art/Units/Previews/Crown_IMP_ROBINHOOD_L2_Preview.png) |
| 3级 | `Empire_RobinHood_Level3` | 等级3；Priority=3 | [预览](../../../../Assets/Resources/Crown/Art/Units/Previews/Crown_IMP_ROBINHOOD_L3_Preview.png) |
| 4级 | `Empire_RobinHood_Level4` | 等级4；Priority=4 | [预览](../../../../Assets/Resources/Crown/Art/Units/Previews/Crown_IMP_ROBINHOOD_L4_Preview.png) |
| 5级 | `Empire_RobinHood_Level5` | 等级5；Priority=5 | [预览](../../../../Assets/Resources/Crown/Art/Units/Previews/Crown_IMP_ROBINHOOD_L5_Preview.png) |

## 4. 攻击与特殊行为

| 攻击 | 用途 | 请求组 | 表现 |
| --- | --- | --- | --- |
| `Empire_RobinHood_PrimaryAttack` | 远程物理 | Primary | 满弦抛射，独立箭矢飞行 |
| `Empire_RobinHood_MeleeAttack` | 相邻格近战物理 | Melee | 随机选择剑刺或挥砍 |

基础数值以攻击与单位CSV为唯一来源；共享成长、科技与其他合法来源参与最终属性计算。

## 5. 天生技能

无；当前SkillIds为空。

## 6. 可获得技能

没有专属技能授予或英雄升级项。适用的通用科技直接沿现有规则计算，不另虚构技能。

## 7. 动画清单

每级前缀为`Empire_RobinHood_LevelN_`，N取1～5；共35个正式动画资产、45张完整姿态图。

| ID后缀 | 条件 / 用途 | 图片 |
| --- | --- | --- |
| Idle | CrownAnimationNotMoving | IdleA、IdleB |
| Movement | CrownAnimationMoving | MoveA、MoveB |
| PrimaryAttack_Light | CrownAnimationNotMoving；PrimaryAttack组 | Ranged |
| MeleeAttack_Thrust | CrownAnimationNotMoving；MeleeAttack组 | Thrust |
| MeleeAttack_Slash | CrownAnimationNotMoving；MeleeAttack组 | Slash |
| HitReaction_Light | CrownAnimationLightHit | HitLight |
| HitReaction_Heavy | CrownAnimationHeavyHit；致死复用 | HitHeavy |

## 8. 动画剧本

- 待机：横弓半蹲，第二张略展膝髋，装备及脚位保持；沿现有待机切换流程。
- 移动：两张低迈步姿态交替承重，各0.6秒；两帧起点播放脚步，弓、箭袋与佩剑随完整身体移动。
- 射击：抬弓拉满，弓弦形成V形，拉弦手锚在面颊。首帧通过既有CrownProjectileStyle发出独立箭矢；目标在箭矢抵达后反应。
- 近战：剑尖向前刺出或沿斜线挥砍，风痕沿剑刃路径；空鞘与背弓保留。位移、攻击虚影与目标受击沿既有表现Task。
- 受击：轻受击肩背回缩，重受击屈膝后仰；致死复用重受击并渐隐。结束后存活者恢复待机。

五级全姿态及镜像对照：[一级](../../../media/art/robinhood-2026-11-05/level-1-poses.png)、[二级](../../../media/art/robinhood-2026-11-05/level-2-poses.png)、[三级](../../../media/art/robinhood-2026-11-05/level-3-poses.png)、[四级](../../../media/art/robinhood-2026-11-05/level-4-poses.png)、[五级](../../../media/art/robinhood-2026-11-05/level-5-poses.png)。均为生产Controller同尺度Edit Mode采样，非游戏截图。[五级蓝色染色](../../../media/art/robinhood-2026-11-05/level-5-player2-poses.png)使用正式阵营材质。

## 9. 配置与资源索引

配置位于`Assets/Resources/Crown/Data/`：CrownHeroCsvData、CrownUnitCsvData、CrownAttackCsvData、CrownFactionCsvData、CrownUnitModelCsvData与CrownPresentationData。

动画资产位于同目录`Animations/Empire_RobinHood_LevelN_*.asset`。运行图位于`Assets/Resources/Crown/Art/Units/FlatFrames/Empire_RobinHood_LevelN/`；完整原图在`ArtSources/Animations/Originals/`下同资源路径。精度映射沿`ArtSources/Animations/manifest.json`。

身份胸像为`Crown_IMP_ROBINHOOD_Portrait`，位于`Crown/Art/Heroes/RobinHood/`；完整原图归档至`ArtSources/General/Originals/`。IMP命名沿帝国红布源色规则。

[生成记录](../../../../ArtSources/Animations/FrameBakeSources/robinhood-2026-11-05/final-generation-prompts.json)保留生成与修订输入。[验证记录](../../../Temp/2026-11-05-RobinHood-Validation.txt)核对配置及全部姿态引用。

## 10. 升级项

当前UpgradeIds为空；等级外形与基础属性成长沿通用英雄系统生效，没有专属升级项。

