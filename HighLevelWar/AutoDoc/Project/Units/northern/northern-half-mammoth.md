# 半猛犸

## 1. 基本信息与一句话描述

`Northern_HalfMammoth`，北境之民三本神话单位：以巨型身躯和长矛稳住阵线。

## 2. 单位定位

永久人口的2×2巨型近战单位，通过首都仪式取得，使用三种神话共用的唯一名额。

## 3. 外观与武装

短吻、额前向上弯曲的巨角、厚重白毛与长矛，四足承重兽躯及覆毛双臂，无象鼻；灰色皮肤、巨角和金属保持中性色，腰布及绑带参与染色。

## 4. 攻击与特殊行为

`Northern_HalfMammoth_Spear`为长矛近战攻击，使用完整占地距离与通用物理结算；仪式出生满生命/SP并沿普通招募当回合行动规则。

## 5. 天生技能

天生主动技能：巨角抛物（northern-horn-toss）。消耗SP并占攻击行动，从一侧两格抓取区选一名友/敌单位，将完整占地沿半猛犸相应中轴线镜像到对侧，保持朝向；可抛飞行及多格。落地造成一次物理伤害，非法完整落点不消费。普通长矛不附加到技能。

溅射（`mammoth-splash`）：每次攻击命中后，按主目标本击税前伤害的一定比例伤害其周围其他敌军，各自计算护甲。以主目标占地中离自身完整占地最近的单格为中心，范围为十字正交邻格；多个格同样近时按固定占地顺序选取，排除斜角；多格副目标只结算一次，附带伤害不继续溅射。反击与连续攻击同样逐击触发。技能栏使用爆裂图标。

防守不周（`goblin-poor-defense`）：天生负面被动，降低自身发起反击时的伤害，沿用食人魔的同名能力；不改变主动攻击或反击资格。

## 6. 可获得技能

无已配置的后续技能来源。

## 7. 动画清单

正式动画位于`Assets/Resources/Crown/Data/Animations/Northern_HalfMammoth/`。

| 用途 | 实际动画ID | 条件与循环 |
| --- | --- | --- |
| 待机 | Northern_HalfMammoth_Idle | NotMoving，双帧2～3秒交替 |
| 疲劳 | Northern_HalfMammoth_Fatigue | NotMoving，独立双帧各0.8秒 |
| 移动 | Northern_HalfMammoth_Movement | Moving，双帧各0.6秒 |
| 长矛 | Northern_HalfMammoth_PrimaryAttack_A、B | NotMoving，两个单帧候选 |
| 巨角抛物 | Northern_HalfMammoth_HornToss | 单次抬角姿态，目标沿独立位移事件飞行 |
| 受击 | Northern_HalfMammoth_HitReaction_Light、Heavy | LightHit/HeavyHit，死亡复用Heavy |

## 8. 动画剧本

低头耸肩，一手扶接地长矛、另一手扶腿喘息；保留巨角、短吻、厚白毛、灰色皮肤、四足兽躯与蓝色腰布，不新增象鼻。两张完整姿态以胸肩的小幅变化构成呼吸，不缩放或平移整图；正式帧配准保持相对普通待机A的支撑基线和体型。行动/受击结束后按当前疲劳状态恢复，所属阵营回合开始恢复普通待机。

待机及移动保持头部、额角和长矛尺度；长矛候选分别前刺与不同角度发力，握点与直杆完整。程序动作与虚影由正式参数驱动；受击使用独立轻重姿态，致死复用重受击渐隐。本体布局统一，多格脚底按占地下缘配准。

移动各帧的支撑脚底或蹄底按本外观待机基准配准，换脚保留自然抬脚与屈膝；帧偏移保存在正式动画资产，播放时沿原模型布局及朝向中心应用。整套待机、移动、攻击、技能及受击共享放大的多格主体布局，主体充分占据逻辑范围并允许轮廓略微越界；落脚点保持占地下缘，全身预览与移动终点虚影沿同一配准。

死亡声音：致死时沿共用死亡表现时点播放一声象鸣，资源键为`Crown_Death_Mammoth`，由模型表`DeathSoundKeys`配置。只保留一次完整发声及自然尾音；非致死受击和撤离不触发死亡声，尾音沿原音频作用域自然结束。

## 9. 配置与资源索引

征募头像由单位表 `AvatarKey` 配置：`Crown_Avatar_Northern_HalfMammoth_Transparent`，采用当前待机参照的蓝底三头身无五官像素像；原PortraitKey继续承担模型图用途，详情使用当前普通Idle首帧预览。

单位/攻击/模型见同名CSV，仪式`northern-half-mammoth`见`CrownMythicRitualCsvData.csv`；不属于普通招募名单，SupportsFaction识别北境归属。主体`Crown/Art/Units/FlatFrames/Northern_HalfMammoth/`，头像`Crown_NOR_MAM_Portrait`、预览`Crown_NOR_MAM_Preview`，双语`CROWN_NOR_MAM_NAME/DESC`。


疲劳正式资产：Northern_HalfMammoth_Fatigue，位于同外观Animations目录；完整原图与运行图沿各自Fatigue子目录镜像保存。[疲劳双向采样](../../../media/art/fatigue/northern-half-mammoth-fatigue-native-frames.png)与[全部姿态镜像/染色](../../../media/art/fatigue/northern-half-mammoth-all-poses.png)均为固定镜头同尺度Edit Mode生产Controller证据，非游戏截图。[本轮完整源图与提示词](../../../../ArtSources/Animations/FrameBakeSources/fatigue-2026-11-08/northern-casters-beasts-prompts.json)仅作制作追溯，实际参数以正式动画资产为准。
