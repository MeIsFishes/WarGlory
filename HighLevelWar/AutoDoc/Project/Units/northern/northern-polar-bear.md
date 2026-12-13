# 北极熊

## 1. 基本信息与一句话描述

`Northern_PolarBear`，北境之民二本神话单位：以撕咬和利爪冲击阵线的大型白熊。

## 2. 单位定位

永久人口的2×2近战猛兽，由有效二本及以上首都仪式取得，与其他北境神话共用唯一名额。

## 3. 外观与武装

紧凑厚重四足、白色皮毛、圆耳黑鼻及深蓝围巾。围巾参与阵营染色，毛皮和阴影保持自然白灰，不配骑手、盔甲或武器。

## 4. 攻击与特殊行为

`Northern_PolarBear_Claws`为二连击普通物理攻击。胸前横向挥爪、半站起双爪下拍、低头张嘴啃咬为三个候选姿态，按每次命中抽选；候选数量不增加攻击次数。无召唤寿命、无盟友维护费，使用正常人口与出生行动规则。

## 5. 天生技能

二连击 `double-strike`：双剑图标提示普通攻击连续打击。该被动只提供提示，不增加属性或攻击次数，不能主动施放。

防守不周（`goblin-poor-defense`）：天生负面被动，降低自身发起反击时的伤害，沿用食人魔的同名能力；不改变主动攻击或反击资格。

## 6. 可获得技能

无单位专属后续技能配置。

## 7. 动画清单

正式动画位于`Assets/Resources/Crown/Data/Animations/Northern_PolarBear/`。

| 用途 | 实际动画ID | 条件与循环 |
| --- | --- | --- |
| 待机 | Northern_PolarBear_Idle | NotMoving，双帧2～3秒 |
| 疲劳 | Northern_PolarBear_Fatigue | NotMoving，独立双帧各0.8秒 |
| 移动 | Northern_PolarBear_Movement | Moving，四相换脚各0.3秒 |
| 咬/爪 | Northern_PolarBear_PrimaryAttack_A | NotMoving，同一正式资产中三个单帧候选 |
| 受击 | Northern_PolarBear_HitReaction_Light、Heavy | LightHit/HeavyHit，死亡复用Heavy |

召唤亮相使用 `Northern_PolarBear_RitualEntrance`。

横扫沿着前爪保留一道冷白弧，两爪下扑使用各自的浅蓝短弧。正式采样覆盖围巾染色、交替踏步和仪式出场咆哮。[双向动作对照](../../../media/art/unit-redraw-20261211/north-polar-bear.png)

## 8. 动画剧本

大本营四格内显形后抬头嘶吼。第 0.52 秒切入嘶吼帧，同时播放 `Crown_Death_Bear`，口前出现向外传播的折射波，随后回到待机。

四足静立，降低头颈、肩背微伏，略张嘴喘息；胸腹和肩背小幅起伏，保留自然白毛、爪掌、四足结构与深蓝围巾。两张完整姿态以胸肩的小幅变化构成呼吸，不缩放或平移整图；正式帧配准保持相对普通待机A的支撑基线和体型。行动/受击结束后按当前疲劳状态恢复，所属阵营回合开始恢复普通待机。

待机略微调整颈部，移动交替近远前后腿承重，低脚不跳跃。攻击01以前腿正常长度贴胸屈肘，在胸前横向挥爪，另一前腿与后腿支撑；02用后腿支撑半站起身，双前爪同时向前下方拍落；03低头前探、张大嘴啃咬。两张爪击均压低眉眼、皱鼻露齿，毛色与深蓝围巾配色一致，风痕分别沿水平横挥与双爪下拍路径；啃咬完整露出张开的上下颌，不绘口前吐息特效。

二连击沿既有攻击节奏逐次选取候选，多候选相邻不重复；每击使用完整单帧本体，通过正式动画的Motion/Echo配置呈现位移和虚影，零时刻命中并播放近战声音，结束回当前待机。三候选不作为三帧连续播放。轻受击缩颈偏肩，重受击明显屈肢后仰但不改体型，致死直接重受击渐隐。新姿态按现有布局与足底基准配准，半站起保留自然增高。

移动各帧的支撑脚底或蹄底按本外观待机基准配准，换脚保留自然抬脚与屈膝；帧偏移保存在正式动画资产，播放时沿原模型布局及朝向中心应用。整套待机、移动、攻击、技能及受击共享放大的多格主体布局，主体充分占据逻辑范围并允许轮廓略微越界；落脚点保持占地下缘，全身预览与移动终点虚影沿同一配准。

死亡声音：致死时沿共用死亡表现时点播放一次连续熊吼，资源键为`Crown_Death_Bear`，由模型表`DeathSoundKeys`配置。只保留一次完整发声及自然尾音；非致死受击和撤离不触发死亡声，尾音沿原音频作用域自然结束。

## 9. 配置与资源索引

征募头像由单位表 `AvatarKey` 配置：`Crown_Avatar_Northern_PolarBear_Transparent`，采用当前待机参照的蓝底三头身无五官像素像；原PortraitKey继续承担模型图用途，详情使用当前普通Idle首帧预览。

单位/攻击/模型及`northern-polar-bear`仪式见同名CSV。含疲劳双帧的主体十一帧位于`Crown/Art/Units/FlatFrames/Northern_PolarBear/`，攻击资源键为`Crown_Northern_PolarBear_PrimaryAttack_01`～`03`；完整源图按相对路径归档于`ArtSources/Animations/Originals/`。头像`Crown_NOR_PBR_Portrait`，预览`Crown_IdlePreview_Northern_PolarBear`，双语`CROWN_NOR_PBR_NAME/DESC`；二连击复用`CrownSkillCsvData.csv`中的`double-strike`及双剑图标。北境AI具有本单位战术，普通招募名单不包含本单位。


疲劳正式资产：Northern_PolarBear_Fatigue，位于同外观Animations目录；完整原图与运行图沿各自Fatigue子目录镜像保存。[疲劳双向采样](../../../media/art/fatigue/northern-polar-bear-fatigue-native-frames.png)与[全部姿态镜像/染色](../../../media/art/fatigue/northern-polar-bear-all-poses.png)均为固定镜头同尺度Edit Mode生产Controller证据，非游戏截图。[本轮完整源图与提示词](../../../../ArtSources/Animations/FrameBakeSources/fatigue-2026-11-08/northern-casters-beasts-prompts.json)仅作制作追溯，实际参数以正式动画资产为准。
