# 弓箭手

## 1. 基本信息与一句话描述

配置ID：`Empire_Archer`。阵营：帝国。

> 帝国的弓手多是林间射惯了飞鸟的猎手。<br>
> 他们能从后排放箭，对飞行单位造成额外伤害。近身时只能用小刀自卫。

名称键：`CROWN_UNIT_IMP_BOW_DISPLAYNAME`；描述键：`CROWN_UNIT_IMP_BOW_DESCRIPTION`。

## 2. 单位定位

后排物理射手，适合压制飞行目标；近身短刀作为补充，不能代替前排保护。

## 3. 外观与武装

钢盔、砖红罩衣与披肩、象牙白滚边、棕色皮革及背部箭囊。远程姿态抬弓向上瞄准，双手的棕皮手套包覆指尖。左手闭握中央握把，右手在面颊处拉开靠画面可见侧的弓弦，弦的两段形成清楚的 V 形；近战右手使用短刀，持弓手在身体前侧自然屈肘握住弓把，箭囊和肩带保持完整。

模型ID和VisualId均为`Empire_Archer`，默认Priority=0，无额外模型条件。预览资源为`Crown_IMP_BOW_Preview`，沿原第一待机展示。

## 4. 攻击与特殊行为

| 攻击 | 用途 | 请求动作组 | 实际差异 |
| --- | --- | --- | --- |
| 弓箭射击 `Empire_Archer_PrimaryAttack` | 远程物理射击 | Primary | 间接射击，对Flying有攻击加成；单张满弦抛射姿态，无剑风；箭矢从重配的弓把位置发出，普通与强力分支均抛射，真实命中后目标才受击并击退，射手不位移 |
| Shared_Dagger_MeleeAttack | 近战物理小刀 | Melee | 两种身体发力不同的持刀斜切姿态随机选择；MeleeA以转髋和前侧自然握弓配合下斩，沿现有近战同步受击、双方位移和虚影规则 |

攻击动画数量不固定。原模型动作映射和ConditionTask筛选符合条件的候选；只有一个通过时确定选择，多个通过时从池中随机选择，同一表现事件内保持稳定。动画ID的Light/Heavy为历史命名，不再强制对应轻重伤害；投射物Task仍按原伤害分支选择弹道样式。

## 5. 天生技能

无。当前配置未声明此类技能。

## 6. 可获得技能

无。当前配置未声明此类技能。直接属性科技不在此虚构为独立技能。

## 7. 动画清单

| 用途 | 正式动画ID | 条件与循环 |
| --- | --- | --- |
| 双待机 | Empire_Archer_Idle | CrownAnimationNotMoving；两张待机交替，进入行动后重置 |
| 疲劳双待机 | Empire_Archer_Fatigue | CrownAnimationNotMoving；疲劳时自动选择独立双帧，所属回合开始恢复普通待机 |
| 移动 | Empire_Archer_Movement | CrownAnimationMoving；四帧低迈步，按移动表现时间循环 |
| 满弦抛射 | Empire_Archer_PrimaryAttack_Light | CrownAnimationNotMoving；单帧发射 |
| 近战候选 | Empire_Archer_MeleeAttack_Light、Empire_Archer_MeleeAttack_Light | CrownAnimationNotMoving；两候选随机，单次动作 |
| 轻受击 | Empire_Archer_HitReaction_Light | CrownAnimationLightHit；单次反应 |
| 重受击与致死复用 | Empire_Archer_HitReaction_Heavy | CrownAnimationHeavyHit；致死直接使用同一配置与图片 |

## 8. 动画剧本

疲劳待机低头前倾、略屈膝，空闲手扶在大腿膝上，持弓手把长弓放低，保留弓弦、背部箭筒与全部箭羽；胸肩和头部小幅吸气变化，双脚保持共同落地位置。模型Fatigue请求映射至Empire_Archer_Fatigue，原图位于ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/IMP-BOW-Fatigue/，运行图528方形，正式帧键为Crown_IMP_BOW_Fatigue_01/02。见[双向疲劳采样](../../../media/art/fatigue/empire-archer-fatigue-native-frames.png)和[含疲劳的全部姿态对照](../../../media/art/fatigue/empire-archer-all-poses.png)；自动切换、切帧及所属回合恢复已在Edit Mode生产Controller验证，非游戏内验收。

- 待机与移动：双待机保持同一体型与装备，移动以接触、过步、对侧接触、对侧过步四帧交换前后腿，双脚贴近地面，每帧0.3秒，循环仍为1.2秒；持弓手与另一手均为完整棕色皮手套，手指包握弓把；原图与正式帧共同决定脚底配准。原脚步声保留在0与0.6秒。[四帧双向对照](../../../media/art/unit-four-frame-movement/empire-archer.png)为Edit Mode生产Controller采样。
- 远程：触发Primary后显示抬弓满弦姿态，箭矢沿弓把发射口进入正式投射物流程；射手不前移，目标在实际抵达后才播放受击、位移与虚影。发射姿态没有剑风，声音来自该动作的正式事件。
- 近战：从两个合法候选中抽取同一事件内稳定的姿态；MeleeA闭握弓把并斜切，刀风沿实际刃尖路径；使用原近战位移、同步反应和扩大渐隐攻击虚影。
- 受击与结束：轻重按受创状态选择；致死强制使用同一重受击，在反应过程中渐隐并清除受击虚影。轻重受击分别播放统一反应声音，存活者回到待机，结束按原流程清理帧资源引用。

死亡声音：致死重受击渐隐过程中按共用死亡音效时点播放一次人类惨叫，资源键为`Crown_Death_Human`；当前所有模型变体均由模型表的`DeathSoundKeys`配置。非致死受击和撤离不播放该死亡声，尸体消失不截断已启动的音频尾段。

## 9. 配置与资源索引

征募头像由单位表 `AvatarKey` 配置：`Crown_Avatar_Empire_Archer_Transparent`，运行图位于 `Assets/Resources/Crown/Art/Units/Avatars/Crown_Avatar_Empire_Archer_Transparent.png`；以当前普通待机帧为身份参照，采用透明背景、三头身、无五官的像素全身像。

| 内容 | 当前来源 |
| --- | --- |
| 单位、攻击、模型 | Assets/Resources/Crown/Data/下CrownUnitCsvData.csv、CrownAttackCsvData.csv及CrownUnitModelCsvData.csv，ID见第1、4章 |
| 布局 | CrownPresentationData.asset中Empire_Archer |
| 当前姿态 | Crown_IMP_BOW_Idle_Flat_01、Crown_IMP_BOW_Single_IdleB、Crown_IMP_BOW_Movement_A/B、Crown_IMP_BOW_PrimaryAttack_01、Crown_IMP_BOW_Single_MeleeAttack_01、Crown_IMP_BOW_Single_MeleeAttack_02、Crown_IMP_BOW_Hit_Light_Flat_03、Crown_IMP_BOW_Hit_Heavy_Flat_03；Primary与MeleeA为本次重绘 |
| 原图 | ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/IMP-BOW/与IMP-BOW-Single/ |
| 运行图片 | Assets/Resources/Crown/Art/Units/FlatFrames/IMP-BOW/与IMP-BOW-Single/；精度记录为ArtSources/Animations/manifest.json |
| 本次提示词 | ArtSources/Animations/FrameBakeSources/archer-revision-2026-10-29/prompts.json；使用内置image_gen，记录制作输入及最终路径 |
| 箭矢 | Crown_FX_Arrow；CrownProjectileStyle和原ActionSettings.ProjectileTaskParameters |
| 受击声音 | Assets/Resources/Sound/UnitReactions/中的Crown_Hit_Light与Crown_Hit_Heavy；致死直接复用重受击事件 |
| 帧查看 | Crown/单位帧预览，输入弓箭手或Empire_Archer；可看全部姿态、独立动作、镜像和正式配准 |

移动完整原图：`ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/Empire_Archer/Movement/`；运行帧为对应`Assets/Resources/`目录。新增过步由完整人物生图提取整格，无肢体拼接；按头盔与实际支撑脚底设置新帧Scale/Offset，模型布局保留。
