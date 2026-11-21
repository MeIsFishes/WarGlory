# 罗宾汉

## 1. 基本信息与一句话描述

英雄ID：`ROBINHOOD`；单位ID：`Empire_RobinHood`；阵营：帝国。称号：绿林神射手。

从乡野走出的绿林射手，远处以英式长弓射击，贴身拔剑应战。名称、称号及描述使用`CROWN_HERO_ROBINHOOD_*`双语本地化。

## 2. 英雄定位

轻装步行弓手英雄，具备远程长弓与相邻格佩剑两种普通攻击。以瞄准姿态牺牲机动换取射程并抵消对盾劣势；升级可强化优势攻击、收割残血目标、范围射击与近战反击。Archer标签参与既有适用科技，科技与成长后的实际属性由通用投影计算。

## 3. 外观与武装

成年绿林弓手，保留原帧的面部、头部尺度、衣料、描边与绯红袖裙染色区。普通待机侧身站立，前臂搭在竖直长弓上端，弓下梢撑地，一脚交叉在承重腿前点地，另一臂自然垂下。瞄准姿态使用原横弓半蹲双待机，另一手持待用箭；佩剑入鞘。两种姿态均保留弓弦、中央皮革握把与两端缠带。近战时长弓固定在背后，佩剑出鞘。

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

各级另有`Empire_RobinHood_LevelN_Aiming`模型，按瞄准技能状态及本级等级匹配，优先级高于普通模型；VisualId、移动、攻击、疲劳及受击组沿本级复用，只把IdleGroup切回原半蹲组。普通模型使用本级RelaxedIdle组。原图与正式参数决定身体尺度和脚底，站直比原半蹲自然更高。

## 5. 天生技能

- 英雄之路 `hero-road`：升级时提高生命、攻击、护盾与SP上限，在偶数等级增加SP恢复；成长百分比在共用乘区相加。
- 英雄坚韧 `hero-tenacity`：本人回合开始恢复生命，达到技能等级门槛后提高恢复量。


瞄准姿态（`robinhood-aim`）：消耗20SP，在包含施放当回合的两个本人回合内，远程射程+1，对持盾目标获得一层优势，移动力-2。不占攻击行动，期间不能重复施放刷新。

## 6. 可获得技能

狙击（`robinhood-snipe`，由`ROBINHOOD-SNIPE`授予）：消耗20SP，基础射程4，对一名敌人造成普通长弓攻击100%的伤害；目标每完整损失10%生命，伤害范围增加15%。

乱箭（`robinhood-volley`，由`ROBINHOOD-VOLLEY`授予）：消耗30SP，基础射程4，向中心与四个正交邻格各发一箭，造成普通长弓攻击70%的伤害，允许友伤。两技能均占攻击行动，瞄准状态可增加其远程射程；地图边缘保留实际存在的格子，多格单位同次只命中一次。

## 7. 动画清单

每级前缀为`Empire_RobinHood_LevelN_`，N取1～5；共40个正式动画资产、65张完整姿态图。

| ID后缀 | 条件 / 用途 | 图片 |
| --- | --- | --- |
| Fatigue | CrownAnimationNotMoving；疲劳请求 | 独立Fatigue A/B，各0.8秒 |
| Idle | CrownAnimationNotMoving；瞄准模型待机 | 原IdleA、IdleB |
| RelaxedIdle | CrownAnimationNotMoving；普通模型待机 | 独立RelaxedIdleA、RelaxedIdleB |
| Movement | CrownAnimationMoving | MoveA、MoveB |
| PrimaryAttack_Light | CrownAnimationNotMoving；PrimaryAttack组 | Ranged |
| MeleeAttack_Slash | CrownAnimationNotMoving；MeleeAttack组，由表现Task选择单姿态 | Thrust、Slash两张候选 |
| HitReaction_Light | CrownAnimationLightHit | HitLight |
| HitReaction_Heavy | CrownAnimationHeavyHit；致死复用 | HitHeavy |

## 8. 动画剧本

- 疲劳：本级瞄准半蹲待机基础上进一步俯身低头喘息，右前臂靠腿仍松握待用箭，箭杆斜向下；左手将单弧长弓放低横持于膝前，弓形、弦及握把保持，佩剑继续入鞘。两帧胸肩和头部小幅呼吸，各0.8秒；服装、体型、颜色、箭袋与本级帽羽/披风/扣饰/腰带沿普通A保持，按棕靴底及支撑中心配准。行动或受击结束后按疲劳状态恢复，所属阵营回合开始清除后恢复普通待机。

- 普通待机：侧身交叉脚站立，前臂搭弓上端、弓下梢接地；胸肩、颈部与衣褶细微变化形成独立双帧。瞄准待机：保留宽站距横弓半蹲双帧。两者沿同一待机时钟交替，不改变其他动作。
- 移动：两张低迈步姿态交替承重，各0.6秒；两帧起点播放脚步，弓、箭袋与佩剑随完整身体移动。
- 射击：抬弓拉满，弓弦形成V形，拉弦手锚在面颊。首帧通过既有CrownProjectileStyle发出独立箭矢；目标在箭矢抵达后反应。
- 近战：剑尖向前刺出或沿斜线挥砍，风痕沿剑刃路径；空鞘与背弓保留。位移、攻击虚影与目标受击沿既有表现Task。
- 受击：轻受击肩背回缩，重受击屈膝后仰；致死复用重受击并渐隐。结束后存活者恢复待机。

五级全姿态及镜像对照：[一级](../../../media/art/robinhood/empire-robinhood-level1-native-poses.png)、[二级](../../../media/art/robinhood/empire-robinhood-level2-native-poses.png)、[三级](../../../media/art/robinhood/empire-robinhood-level3-native-poses.png)、[四级](../../../media/art/robinhood/empire-robinhood-level4-native-poses.png)、[五级](../../../media/art/robinhood/empire-robinhood-level5-native-poses.png)。均为生产Controller同尺度Edit Mode采样，前两列为疲劳双帧，其后为瞄准半蹲双待机、休闲双待机及其余动作；各图行序为蓝色朝右、蓝色镜像、红色朝右、红色镜像，使用正式阵营材质，非游戏截图。

死亡声音：致死重受击渐隐过程中按共用死亡音效时点播放一次人类惨叫，资源键为`Crown_Death_Human`；当前所有模型变体均由模型表的`DeathSoundKeys`配置。非致死受击和撤离不播放该死亡声，尸体消失不截断已启动的音频尾段。

## 9. 配置与资源索引

单位简版头像由单位表 `AvatarKey` 配置：`Crown_Avatar_Empire_RobinHood_Transparent`，以当前5级正常待机帧为参考，采用透明背景、三头身、无五官像素全身像。招募身份头像由英雄表 `PortraitKey` 配置：`Crown_IMP_ROBINHOOD_Portrait`，透明手绘胸像以带白羽的绿帽和叶纹披肩为识别特征。

五级疲劳正式资产与媒体如下；完整源图/运行图分别位于本级FlatFrames/Fatigue镜像目录，[制作提示词、完整选稿与配准](../../../../ArtSources/Animations/FrameBakeSources/fatigue-2026-11-08/robinhood-prompts.json)保留来源。对照为固定镜头Edit Mode生产Controller采样，非游戏截图，普通、疲劳和全动作共用镜头。

| 等级 | 正式疲劳动画 | 疲劳A/B双向 | 普通/疲劳及全动作红蓝镜像 |
| --- | --- | --- | --- |
| 1 | [Level1_Fatigue](../../../../Assets/Resources/Crown/Data/Animations/Empire_RobinHood_Level1_Fatigue.asset) | [双帧](../../../media/art/fatigue/empire-robinhood-level1-fatigue-native-frames.png) | [全动作](../../../media/art/robinhood/empire-robinhood-level1-native-poses.png) |
| 2 | [Level2_Fatigue](../../../../Assets/Resources/Crown/Data/Animations/Empire_RobinHood_Level2_Fatigue.asset) | [双帧](../../../media/art/fatigue/empire-robinhood-level2-fatigue-native-frames.png) | [全动作](../../../media/art/robinhood/empire-robinhood-level2-native-poses.png) |
| 3 | [Level3_Fatigue](../../../../Assets/Resources/Crown/Data/Animations/Empire_RobinHood_Level3_Fatigue.asset) | [双帧](../../../media/art/fatigue/empire-robinhood-level3-fatigue-native-frames.png) | [全动作](../../../media/art/robinhood/empire-robinhood-level3-native-poses.png) |
| 4 | [Level4_Fatigue](../../../../Assets/Resources/Crown/Data/Animations/Empire_RobinHood_Level4_Fatigue.asset) | [双帧](../../../media/art/fatigue/empire-robinhood-level4-fatigue-native-frames.png) | [全动作](../../../media/art/robinhood/empire-robinhood-level4-native-poses.png) |
| 5 | [Level5_Fatigue](../../../../Assets/Resources/Crown/Data/Animations/Empire_RobinHood_Level5_Fatigue.asset) | [双帧](../../../media/art/fatigue/empire-robinhood-level5-fatigue-native-frames.png) | [全动作](../../../media/art/robinhood/empire-robinhood-level5-native-poses.png) |

配置位于`Assets/Resources/Crown/Data/`：CrownHeroCsvData、CrownUnitCsvData、CrownAttackCsvData、CrownFactionCsvData、CrownUnitModelCsvData与CrownPresentationData。

动画资产位于同目录`Animations/Empire_RobinHood_LevelN_*.asset`。运行图位于`Assets/Resources/Crown/Art/Units/FlatFrames/Empire_RobinHood_LevelN/`；完整原图在`ArtSources/Animations/Originals/`下同资源路径。精度映射沿`ArtSources/Animations/manifest.json`。

身份胸像为`Crown_IMP_ROBINHOOD_Portrait`，位于`Crown/Art/Heroes/RobinHood/`；完整原图归档至`ArtSources/General/Originals/`。IMP命名沿帝国红布源色规则。

[动作生成记录](../../../../ArtSources/Animations/FrameBakeSources/robinhood-2026-11-05/final-generation-prompts.json)与[半蹲呼吸帧生成记录](../../../../ArtSources/Animations/FrameBakeSources/robinhood-2026-11-07/idle-prompts.json)保留生成与修订输入。[配置验证记录](../../../Temp/2026-11-05-RobinHood-Validation.txt)与[呼吸帧导入验证](../../../Temp/2026-11-07-RobinHood-Idle-Import.txt)核对资源引用。

## 10. 升级项

所有选项均消费一个升级点，仅可购买一次，无前置与互斥；购买和初始预设沿同一来源登记。

| 名称 | 升级ID | 当前效果 |
| --- | --- | --- |
| 耐力训练 | ROBINHOOD-ENDURANCE | 生命上限+5，移动力+1 |
| 巨人杀手 | ROBINHOOD-GIANT_SLAYER | 每击增加目标当前生命6%的伤害，固定加伤向下取整后进入原伤害结算 |
| 正中眉心 | ROBINHOOD-BULLSEYE | 本击最终净优势成立时伤害+10 |
| 狙击 | ROBINHOOD-SNIPE | 授予狙击，见可获得技能 |
| 乱箭 | ROBINHOOD-VOLLEY | 授予乱箭，见可获得技能 |
| 对箭 | ROBINHOOD-COUNTER_ARCHERY | 攻击Ranged单位标签集合时获得一层优势 |
| 闪避 | ROBINHOOD-DODGE | 每个本人回合窗口受到的前两个完整攻击组具有一层劣势，组内多击不重复消费 |
| 剑术精湛 | ROBINHOOD-SWORDSMANSHIP | 每个本人回合窗口首个近战反击组伤害+8，主动近战攻击不触发 |

次数在本人回合开始重置；预览不消费真实次数。动态属性、已学升级与技能沿原序列化保存，计数保存在Buff。升级图标复用当前耐力、剑术、狙击与范围射击意象。

