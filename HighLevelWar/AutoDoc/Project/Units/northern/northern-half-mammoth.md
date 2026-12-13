# 半猛犸

## 1. 基本信息与一句话描述

`Northern_HalfMammoth`，北境之民三本神话单位：以巨型身躯和长矛稳住阵线。

## 2. 单位定位

永久人口的2×2巨型近战单位，通过首都仪式取得，使用三种神话共用的唯一名额。

## 3. 外观与武装

短吻、额前单根弯角、覆毛双臂和四足承重兽躯。暖象牙白毛皮以大毛束分组，背光侧和远侧腿用灰褐阴影。灰皮、象牙角、木杆和金属矛头保留材质色，深蓝腰布参与队伍染色。

## 4. 攻击与特殊行为

`Northern_HalfMammoth_Spear`为基础伤害18～26的长矛近战攻击，按完整占地计算距离，与持剑军士共用 `CrownAttackMammothSweep` 构建图，横扫覆盖正对自身的两格和两端各一格；仪式出生满生命/SP并沿普通招募当回合行动规则。

## 5. 天生技能

天生主动技能为巨角抛物（`northern-horn-toss`）。消耗 SP 和攻击行动，选定一侧后在原地抬角，同时抛起该侧抓取区内所有可抛单位。友军、飞行和多格目标均可抛投。每个目标保持朝向，完整占地沿中轴线镜像至对侧，落地各自受到一次物理伤害。首次点击目标侧时检查整批落点。任一落点不合法时整次施放取消，可见单位占据落点时，屏幕上方显示占位提示。

横扫（`mammoth-splash`）由普攻与长矛反击逐击触发。从半猛犸攻击侧的相邻一排取四格，正对自身占地两格，两端各延伸一格。主目标按普通近战规则选择，悬停预览高亮四格中的地图有效格。主目标与副目标同时受击。副目标各自计算护甲与防御，用该击全额税前伤害结算。多格敌军每击结算一次。技能栏使用 `Crown_Skill_MammothSweep` 图标。

防守不周（`goblin-poor-defense`）：天生负面被动，降低自身发起反击时的伤害，沿用食人魔的同名能力；不改变主动攻击或反击资格。

## 6. 可获得技能

无已配置的后续技能来源。

## 7. 动画清单

正式动画位于`Assets/Resources/Crown/Data/Animations/Northern_HalfMammoth/`。

| 用途 | 实际动画ID | 条件与循环 |
| --- | --- | --- |
| 待机 | Northern_HalfMammoth_Idle | NotMoving，双帧2～3秒交替 |
| 疲劳 | Northern_HalfMammoth_Fatigue | NotMoving，独立双帧各0.8秒 |
| 移动 | Northern_HalfMammoth_Movement | Moving，四帧各0.3秒 |
| 长矛横扫 | Northern_HalfMammoth_SweepUp_A、Northern_HalfMammoth_SweepDown_A、Northern_HalfMammoth_PrimaryAttack_A | 上、下、右各用一张单帧，左镜像右帧，每帧1.2秒 |
| 巨角抛物 | Northern_HalfMammoth_HornToss | 原地抬角，首帧播放「厚重挥动」，与该侧全部目标的飞行同刻开始 |
| 受击 | Northern_HalfMammoth_HitReaction_Light、Heavy | LightHit/HeavyHit，死亡复用Heavy |

召唤亮相使用 `Northern_HalfMammoth_RitualEntrance`。

## 8. 动画剧本

大本营四格内显形后抬头嘶吼。第 0.52 秒切入嘶吼帧，同时播放 `Crown_Death_Mammoth`，口前出现向外传播的折射波，随后回到待机。

疲劳时低头耸肩，一手扶接地长矛，另一手扶前腿。四蹄前后错开，远侧后蹄从腹下露出，两帧共用支撑姿势和矛尾落点。吸气时闭口，呼气时微张口并下沉胸肩。行动/受击结束后按当前疲劳状态恢复，所属阵营回合开始恢复普通待机。

待机及移动保持头部、额角和长矛尺度。横扫上向帧背对镜头，下向帧面向镜头，左右共享侧身帧。攻势结束恢复攻击前的朝向。受击使用独立轻重姿态，致死复用重受击渐隐。

巨角抛物由四蹄支撑、胸肩上提和头部上仰表现抬角。短吻、眼眉与角根沿用待机脸型，双手握住向前斜举的长矛。目标飞行与落地特效由独立事件表现。[巨角抛物完整帧](../../../../ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/Northern_HalfMammoth/Crown_NOR_MAM_Pose_09.png)

移动各帧的支撑脚底或蹄底按本外观待机基准配准，换脚保留自然抬脚与屈膝；帧偏移保存在正式动画资产，播放时沿原模型布局及朝向中心应用。整套待机、移动、攻击、技能及受击共享放大的多格主体布局，主体充分占据逻辑范围并允许轮廓略微越界；落脚点保持占地下缘，全身预览与移动终点虚影沿同一配准。

正式十二帧以躯干到支撑蹄的重心线做横向配准，镜像轴取占地中央。纵向沿各姿态原有的承重基线，长矛、弯角及挥击风痕随整张姿态一起显示。

死亡声音：致死时沿共用死亡表现时点播放一声象鸣，资源键为`Crown_Death_Mammoth`，由模型表`DeathSoundKeys`配置。只保留一次完整发声及自然尾音；非致死受击和撤离不触发死亡声，尾音沿原音频作用域自然结束。

## 9. 配置与资源索引

征募头像由单位表 `AvatarKey` 配置：`Crown_Avatar_Northern_HalfMammoth_Transparent`，采用当前待机参照的蓝底三头身无五官像素像；原PortraitKey继续承担模型图用途，详情使用当前普通Idle首帧预览。

单位/攻击/模型见同名CSV，仪式`northern-half-mammoth`见`CrownMythicRitualCsvData.csv`；不属于普通招募名单，SupportsFaction识别北境归属。主体`Crown/Art/Units/FlatFrames/Northern_HalfMammoth/`，头像`Crown_NOR_MAM_Portrait`、预览`Crown_IdlePreview_Northern_HalfMammoth`，双语`CROWN_NOR_MAM_NAME/DESC`。


疲劳正式资产：Northern_HalfMammoth_Fatigue，位于同外观Animations目录；完整原图与运行图沿各自Fatigue子目录镜像保存。[全帧同尺度预览](../../../media/art/northern-half-mammoth/redraw-frame-overview.png)与[疲劳双向采样](../../../media/art/northern-half-mammoth/redraw-fatigue-poses.png)来自编辑模式的正式单位控制器。[重绘制作记录](../../../../ArtSources/Animations/FrameBakeSources/northern-half-mammoth-redraw-2026-11-25.json)保存原图索引和绘制提示，帧时序由正式动画资产配置。
