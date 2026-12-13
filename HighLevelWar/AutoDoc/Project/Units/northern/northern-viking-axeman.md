# 维京人斧战士

## 1. 基本信息与一句话描述

ID：`Northern_VikingAxeman`，北境之民一本盟友步兵。披毛皮的维京斧手双手挥动巨斧，以更高的贡品与维护成本换取近战输出。

## 2. 单位定位

装甲近战输出，伤害高于剑盾盟友；没有圆盾护盾，需要经济支持和前排配合。

## 3. 外观与武装

布甲随玩家换色，挥击时的浅蓝风痕和冷灰斧刃保留本色。

十张动作帧沿用维京人战士的手绘材质和色板，钢斧、锁甲、毛皮及旧皮革分别用成组明暗表现。冷灰斧面在刃口集中高光，金发辫和毛皮收在头肩附近，蓝灰布甲承担玩家染色。全身预览由普通待机原图生成。

钢盔、金发辫、毛皮披肩与蓝灰布甲、皮靴；双手握同一根长柄巨斧，完整斧刃与木柄透视一致。VisualId和模型`Northern_VikingAxeman`，蓝布参与玩家染色。

## 4. 攻击与特殊行为

`Northern_VikingAxeman_Axe`请求Primary，1格单次物理近战；水平横扫与斜向下劈为独立候选，双手握点沿柄分开，风痕跟随斧刃。

## 5. 天生技能

`ally-upkeep`：总部80贡品、异地120，每己方回合30黄金；欠费及恢复支付行为沿盟友维护公共规则。击败经验覆盖26。

## 6. 可获得技能

军营科技「维京狂暴」授予主动技能强力一击（`northern-power-strike`）。消耗 SP 和攻击行动，按攻击列表中第一项近战普攻对相邻敌军造成强化伤害。

## 7. 动画清单

动画ID前缀`Northern_VikingAxeman_`，位于同名Animations子目录。

| 后缀 | 条件与编排 |
| --- | --- |
| Idle | CrownAnimationNotMoving；双待机随机2～3秒 |
| Fatigue | CrownAnimationNotMoving；独立疲劳双帧，各0.8秒 |
| Movement | CrownAnimationMoving；四帧各0.3秒 |
| PrimaryAttack_A（内含两张候选） | CrownAnimationNotMoving；独立单姿态候选 |
| HitReaction_Light、HitReaction_Heavy | CrownAnimationLightHit / CrownAnimationHeavyHit；致死复用重受击 |

## 8. 动画剧本

疲劳时低头俯身，双手扶住竖直斧柄，斧刃接地支撑；两张完整姿态以头肩与胸部小幅变化表达喘息，双脚与斧刃接地点稳定。动作结束按疲劳状态恢复，所属阵营回合开始恢复普通待机。

双待机保持斧柄斜置，移动四张完整姿态交换近远腿与承重，斧柄始终经过双手，低膝迈步，四帧各0.3秒。普通攻击沿公共接触、姿态、虚影、声音与返回站位，风痕方向对应斧刃路径。轻受击后仰较小，重受击屈膝低身，致死使用重受击并渐隐。

死亡声音：致死重受击渐隐过程中按共用死亡音效时点播放一次人类惨叫，资源键为`Crown_Death_Human`；当前所有模型变体均由模型表的`DeathSoundKeys`配置。非致死受击和撤离不播放该死亡声，尸体消失不截断已启动的音频尾段。

强力一击先在施放者身上播放蓄力金光，随后复用战斧近战攻击帧，目标在接触时出现红白冲击光线。

## 9. 配置与资源索引

征募头像由单位表 `AvatarKey` 配置：`Crown_Avatar_Northern_VikingAxeman_Transparent`，运行图位于 `Assets/Resources/Crown/Art/Units/Avatars/Crown_Avatar_Northern_VikingAxeman_Transparent.png`；参照当前普通待机帧制作透明背景、三头身、无五官的像素全身像。

单位/攻击/模型/技能CSV位于`Assets/Resources/Crown/Data/`；本地化键`CROWN_UNIT_NOR_VKA_NAME/DESC`。主体`Crown_IdlePreview_Northern_VikingAxeman`，独立头像`Crown_NOR_VKA_Portrait`。含疲劳双帧的十张正式图`Crown/Art/Units/FlatFrames/Northern_VikingAxeman/`；完整原图位于`ArtSources/Animations/Originals/`对应路径。CrownPresentationData维护共同身高与脚底，未用武器包围框归一化身体。

[当前全姿态镜像与染色对照](../../../media/art/unit-redraw-20261211/northern-viking-axeman-native.png)取自正式控制器在编辑器中的固定镜头采样，覆盖十张动作及红、青玩家色。[逐帧原稿与提示词](../../../../ArtSources/Animations/Work/UnitFrameRedraw20261211/Northern_VikingAxeman/generation-index.json)。

[描边修正前后同尺度对照](../../../media/art/northern-outlines-2026-11-08/Northern_VikingAxeman-outline-before-after.png)：上排修正前、下排正式运行图，均为180视口、每世界单位3像素，含A/B双帧与左右朝向。
