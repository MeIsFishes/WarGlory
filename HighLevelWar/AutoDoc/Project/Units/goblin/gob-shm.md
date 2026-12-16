# 哥布林萨满

## 1. 基本信息与一句话描述

ID：`Goblin_GoblinShaman`；哥布林二本普通兵种，大王寨保留招募。弯背拄杖，以单道闪电普攻，并在连锁治疗与闪电链之间选择的羽饰萨满。

## 2. 单位定位

后方魔法支援，需保留射程与移动空间；无甲、佝偻，普攻仅命中指定单位，两种主动法术共用SP预算。

## 3. 外观与武装

绿色佝偻身体，头向前探；仅羽饰绳头带，无兜帽，棕破粗布、红前垂布、少量骨牙/串珠，赤脚。前伸手握同一笔直木杖，杖端在脚前抵地；杖头双叉/骨弧、绳绑与悬羽完整，非华丽祭袍。发射点以杖头实际位置登记。 成年矮小哥布林的头部相对躯干略大，尖耳向上；全套采用明显深色描边与简洁绘画明暗块，保留职业衣甲和装备识别。

地图主体保持矮小成年哥布林体型，不计高举武器与高羽饰，保留弯背和屈膝的自然姿态；脚底对齐占地底边属性条上方的共同基线。整套动作统一使用该模型布局，运行帧按最高三倍地图缩放导入。

## 4. 攻击与特殊行为

相邻时以法杖敲击造成物理伤害。距离两格时前伸法杖，从杖头释放一道蓝白闪电并用Shared_Effects_ArcaneImpact反馈。入场/上限20SP，己方回合开始恢复5，普攻不耗SP。

## 5. 天生技能

| 名称 / 技能ID | 当前效果与施放 |
| --- | --- |
| 治疗波 / `goblin-healing-wave` | 消耗20SP及主要行动，首目标2格内，可选受伤的自己；仅治疗同玩家控制的存活受伤单位，地空均可。每目标基础治疗9～13，后继从上一目标2格内优先选当前HP/有效最大HP比例最低者，再按距离；最多3个不同目标，不衰减、不超过最大生命 |
| 闪电链 / `goblin-chain-lightning` | 消耗20SP及主要行动，首目标3格内的存活敌人，地空均可；对每个目标造成6～11点基础魔法伤害。后继从上一目标2格内选最近敌人，再按当前HP；最多3个不同目标，各段独立取值、不衰减 |

两技能均无独立冷却，可先移动再施法，施法后不能移动或普攻；取消、SP不足或非法首目标不消费。治疗不含同队其他玩家单位，两者不作用于建筑、死者或中立。距离按占地最近正交格计算，2×2按单位Id去重；排序最终按Top、Left、Id稳定比较。悬停显示完整预计链及各目标区间，选择合法首目标后直接施放；实际每击及同步回调后重选后继，保存命中足迹，首目标死亡仍可续跳，无后继正常结束且不退费用。

## 6. 可获得技能

当前无已配置的后续技能获取途径。

## 7. 动画清单

当前外观的正式姿态如下；剧本见[动画剧本](#8-动画剧本)。

| 用途 | 实际动画ID | 条件Task及播放 |
| --- | --- | --- |
| 攻击候选 | `Goblin_GoblinShaman_PrimaryAttack_Light` | `CrownAnimationNotMoving`；单姿态候选 |
| 重受击与致死 | `Goblin_GoblinShaman_HitReaction_Heavy` | `CrownAnimationHeavyHit`；单姿态；致死复用并渐隐 |
| 轻受击 | `Goblin_GoblinShaman_HitReaction_Light` | `CrownAnimationLightHit`；单姿态 |
| 疲劳 | Goblin_GoblinShaman_Fatigue | CrownAnimationNotMoving；疲劳双帧各0.8秒 |
| 双待机 | `Goblin_GoblinShaman_Idle` | `CrownAnimationNotMoving`；双姿态按待机停留区间循环 |
| 移动 | `Goblin_GoblinShaman_Movement` | `CrownAnimationMoving`；四帧按移动表现时间循环 |
| 技能姿态 | `Goblin_GoblinShaman_ChainLightning` | `CrownAnimationNotMoving`；由对应技能表现入口选取姿态 |
| 技能姿态 | `Goblin_GoblinShaman_HealingWave` | `CrownAnimationNotMoving`；由对应技能表现入口选取姿态 |

[十四张正式姿态双向采样](../../../media/art/unit-redraw-20261211/goblin-shaman-native.png) · [逐帧原稿与提示词](../../../../ArtSources/Animations/Work/UnitFrameRedraw20261211/Goblin_GoblinShaman/generation-index.json)

## 8. 动画剧本

移动落脚时，从草地脚步声中随机取样。

贴身普攻使用 `Goblin_GoblinShaman_MeleeAttack`，从两张完整的持杖击打姿态中选取一张。

治疗波与闪电链共用 `Crown_GOB_SHM_HealingWave_05`。萨满双手扶着拄在身前的法杖，低头聚法，杖底与双脚共用地面基线。两个技能都从杖头骨环静音起手，在上一跳命中时立即续跳。闪电链沿原逐帧弹道播放。治疗波沿着连续的金白光带传递，每跳在目标身上闪亮、散出金色光粒，并播放带完整尾音的「水纹回响」。[施法原帧](../../../../ArtSources/Animations/Originals/Crown/Art/Units/Additional/GOB-SHM/Crown_GOB_SHM_HealingWave_05.png)

比普通佝偻待机更深地俯身低头，扶腿并倚接地骨弧木杖，张口喘息；保留破袍、羽饰与垂布，双帧各0.8秒。 每张均以本外观普通待机A核对衣装、体型、皮色、武装及深色轮廓；正式帧保留普通A倍率，以原脚底和支撑中心配准，俯身屈膝保留自然高度变化。所属阵营回合开始清除疲劳并恢复普通待机；行动、受击或施法结束按当前状态恢复。

[疲劳双向对照](../../../media/art/fatigue/goblin-shaman-fatigue-native-frames.png)及[普通、疲劳与全动作红蓝镜像](../../../media/art/fatigue/goblin-shaman-all-poses.png)为固定镜头Edit Mode生产Controller采样，非游戏截图。


移动整组生图重绘四张低迈步姿态，近远侧腿交换前后位置与承重关系；持杖手携杖前行，空闲手臂在身体外侧自然前后摆动，不扶腿或贴靠大腿。脚贴近地面，不高抬脚或高抬膝，保持同一体型、服装和武器。

闲置在双待机之间停留交替。移动以每帧0.3秒的四张完整姿态循环，总长仍为1.2秒。普通攻击使用条件允许的单姿态候选，静音出手，命中时播放闪电轻击音效。动作与受击结束后沿当前状态恢复姿态，致死复用重受击并渐隐。

移动各帧的支撑脚底或蹄底按本外观待机基准配准，换脚保留自然抬脚与屈膝；帧偏移保存在正式动画资产，播放时沿原模型布局及朝向中心应用。

死亡声音：致死重受击渐隐过程中按共用死亡音效时点播放一次哥布林叫声，资源键为`Crown_Death_Goblin`；当前所有模型变体均由模型表的`DeathSoundKeys`配置。非致死受击和撤离不播放该死亡声，尸体消失不截断已启动的音频尾段。

## 9. 配置与资源索引


征募头像由单位表 `AvatarKey` 配置：`Crown_Avatar_Goblin_GoblinShaman_Transparent`，运行图位于 `Assets/Resources/Crown/Art/Units/Avatars/Crown_Avatar_Goblin_GoblinShaman_Transparent.png`；参照当前普通待机帧制作透明背景、三头身、无五官的像素全身像。

- 单位/攻击/模型：`Assets/Resources/Crown/Data/CrownUnitCsvData.csv`的`Goblin_GoblinShaman`；普通攻击依次为 `Goblin_GoblinShaman_PrimaryAttack` 和 `Shared_Staff_MeleeAttack`。`goblin-healing-wave` 与 `goblin-chain-lightning` 分别引用 `Goblin_GoblinShaman_HealingWave` 和 `Goblin_GoblinShaman_ChainLightning`。CrownUnitModelCsvData默认Visual `Goblin_GoblinShaman`；名册来自CrownFactionCsvData。
- 双语表：`CROWN_UNIT_GOB_SHM_DISPLAYNAME`、`_DESCRIPTION`、`CROWN_ATTACK_GOB_SHM_PRIMARY_DISPLAYNAME`。
- 普攻特效：`Assets/Resources/Crown/Art/Units/Additional/Effects/Crown_GOB_SHM_Bolt.png`，普攻ActionSettings及Shared_Effects_ArcaneImpact。
- 法术配置：CrownSkillCsvData中`goblin-healing-wave`、`goblin-chain-lightning`，CastCells→ChainTargets→SkillCatapult沿公共结算；预览也用只读ChainTargets。两图标为`Assets/Resources/Crown/Art/Skills/Crown_Goblin_HealingWave.png`、`Crown_Goblin_ChainLightning.png`。
- 法术特效：Additional/Effects下`Crown_GOB_SHM_HealLink_*`、`LightningLink_*`、`HealHit_*`、`LightningHit_*`，各4帧，独立于人物主体姿态；正式asset为`Goblin_GoblinShaman_HealingLink_Projectile`、`LightningLink_Projectile`、`HealHit`、`LightningHit`，攻击组对应`HealingWave`/`ChainLightning`和`ShamanHealImpact`/`ShamanLightningImpact`。
- 法术双语键：`CROWN_GOBLIN_HEALING_WAVE_NAME/DESC`、`CROWN_GOBLIN_CHAIN_LIGHTNING_NAME/DESC`与共用`CROWN_CHAIN_*`；区间、费用、距离与跳数由真实配置展开。
- [二本兵种正式审查](../../../DesignPlan/Review/goblin-tier-two-roster-review.md)。
- [萨满两法术正式审查](../../../DesignPlan/Review/goblin-shaman-chain-spells-review.md)。

正式动画：`Assets/Resources/Crown/Data/Animations/Goblin_GoblinShaman_*.asset`；布局为`CrownPresentationData.asset`中的`Goblin_GoblinShaman`，预览键`Crown_GOB_SHM_Preview`。完整源图：`ArtSources/Animations/Originals/Crown/Art/Units/Additional/GOB-SHM/`；运行图：`Assets/Resources/Crown/Art/Units/Additional/GOB-SHM/`。精度映射：`ArtSources/Animations/manifest.json`。

移动原图与运行图分别位于`ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/Goblin_GoblinShaman/Movement/`及`Assets/Resources/Crown/Art/Units/FlatFrames/Goblin_GoblinShaman/Movement/`，与同外观其他动作共用模型布局和运行精度流程。


四帧移动对照（固定镜头、同尺度的 Edit Mode 生产 Controller 采样）：[Goblin_GoblinShaman](../../../media/art/unit-four-frame-movement/goblin-goblinshaman.png)。新增完整生图及提示词归档在 ArtSources/Animations/Originals/Crown/Art/Units/MoveFourFrames/，运行图与参数沿正式动画及精度导出流程维护。


疲劳正式配置：[动画资产](../../../../Assets/Resources/Crown/Data/Animations/Goblin_GoblinShaman_Fatigue.asset)。完整原图与运行图沿本外观FlatFrames/Fatigue子目录在Originals/Resources镜像保存，当前作者参数保存在正式资产。[成稿与提示词](../../../../ArtSources/Animations/FrameBakeSources/fatigue-2026-11-08/goblin-infantry-casters-prompts.json)。
