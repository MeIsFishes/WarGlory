# 冰霜巨龙

## 1. 基本信息与一句话描述

`Northern_FrostDragon`，北境之民三本神话单位：飞行巨龙以魔法吐息压制并冰冻邻近敌军。

## 2. 单位定位

永久人口的2×2巨型飞行单位，首都仪式取得，与北极熊和半猛犸共用唯一名额。

## 3. 外观与武装

双足双翼、长颈长尾、浅冰青鳞甲与灰白角膜；翼带参与阵营染色，鳞甲与骨质保持自然材质，不增加前肢。

## 4. 攻击与特殊行为

`Northern_FrostDragon_Breath`为单体魔法普通吐息；`Northern_FrostDragon_FrostBreath`是独立SkillOnly区域载荷，不能被普通攻击或反击选作武器。两者分别使用动作组，独立冰霜流与命中特效不烘入本体。

## 5. 天生技能

`northern-frost-breath`：选择完整占地一侧的固定相邻2×2区域，消耗SP并占用攻击，对相交敌军去重结算魔法伤害与冰冻。冻结持续到目标下个己方回合结束，限制移动、攻击、反击和主动技能并中断持续施法；受攻击时攻击者获得一层优势。

防守不周（`goblin-poor-defense`）：天生负面被动，降低自身发起反击时的伤害，沿用食人魔的同名能力；不改变主动攻击或反击资格。

## 6. 可获得技能

无单位专属后续技能来源。

## 7. 动画清单

正式动画位于`Assets/Resources/Crown/Data/Animations/Northern_FrostDragon/`。

| 用途 | 实际动画ID | 条件与循环 |
| --- | --- | --- |
| 待机 | Northern_FrostDragon_Idle | NotMoving，独立重绘Pose_01上拍、Pose_02下拍，2～3秒随机停留 |
| 疲劳 | Northern_FrostDragon_Fatigue | NotMoving，疲劳时上下拍双帧各0.4秒 |
| 飞行 | Northern_FrostDragon_Movement | Moving，上下翼双帧各0.6秒 |
| 普通吐息 | Northern_FrostDragon_PrimaryAttack_Release | NotMoving，单施放姿态 |
| 冰霜吐息 | Northern_FrostDragon_FrostBreath | 独立SkillAction单姿态 |
| 受击 | Northern_FrostDragon_HitReaction_Light、Heavy | LightHit/HeavyHit，死亡复用Heavy |

## 8. 动画剧本

普通待机使用图像生成整张重绘的独立Pose_01/02，双翼A上拍、B下拍，保持头部、躯干与骨盆悬空配准；按其他阵营普通待机的随机停留节奏交替。两帧均为完整人物画稿，不拼接身体与翅膀。移动仍使用原Pose_03/04。[当前重绘普通双待机与镜像](../../../media/art/northern-flying-idle-redraw-20261110/Northern_FrostDragon_Idle-native-frames.png)为固定镜头、统一尺度的Edit Mode生产Controller采样；全身预览已按上拍待机重建。[四张重绘提示词与生成记录](../../../../ArtSources/Animations/FrameBakeSources/northern-flying-idle-redraw-20261110/generation.json)。

疲劳时低头张口喘息，躯干维持既有悬空锚点；双翼A下拍、B上拍持续维持飞行，每帧0.4秒。保持冰白青鳞、白色翼膜与深蓝外翼带、两只后足和长尾，不增加前肢。上拍帧按躯干比例补偿横向画布，未用翼尖定高。 所属阵营回合开始清除疲劳并恢复普通待机；行动或受击结束按当前状态恢复，移动及攻击使用各自原动作。

[疲劳双向对照](../../../media/art/fatigue/northern-frost-dragon-fatigue-native-frames.png)及[全部动作、双向与红蓝染色](../../../media/art/fatigue/northern-frost-dragon-all-poses.png)为固定镜头Edit Mode生产Controller采样，非游戏截图。


移动以相反翼相位飞行，保持既定悬空高度。普通吐息叠加Northern_FrostBreath_Stream十二帧，朝捕获目标方向。主动吐息保持前探张口、展翼稳身的单姿态2.4秒；独立Northern_FrostDragon_IceWind采用十二张新绘完整透明喷流，每帧0.15秒，共1.8秒。窄流从已配准的龙口喷出，前沿逐帧推进并展开，最终席卷捕获的完整2×2区域；左侧镜像同一正序喷流，上下目标保持巨龙原左右朝向，由喷口导向该区域。原序列后保持末帧额外1秒渐隐；主体仍按独立配置在2.4秒恢复待机，完整独立特效跨度2.8秒。出伤、伤害数字与受击反馈在施放后约1.2秒开始；首帧触发Crown_Sfx_IceWind寒风与冰晶碎响；不重复倒放声音。主动技能暂不叠加独立冰冻命中动画或战场冻结图标，冰冻规则与详情状态说明仍保留。普通攻击及女巫共享冰霜命中特效不变。暂停、跳过和清理沿共用表现生命周期。

[冰风右向喷流全帧](../../../media/art/ice-wind/frost-dragon-ice-wind.png)与[左向喷流全帧](../../../media/art/ice-wind/frost-dragon-ice-wind-left.png)使用固定镜头和生产Controller在Edit Mode采样。前十二格为连续喷出过程，末四格为渐隐起点、中点、结束前与清理；网格仅标记目标2×2范围，不是游戏运行截图。

死亡声音：致死重受击渐隐过程中按共用死亡音效时点播放一次龙叫，资源键为`Crown_Death_Dragon`；当前所有模型变体均由模型表的`DeathSoundKeys`配置。非致死受击和撤离不播放该死亡声，尸体消失不截断已启动的音频尾段。

## 9. 配置与资源索引

征募头像由单位表 `AvatarKey` 配置：`Crown_Avatar_Northern_FrostDragon_Transparent`，采用当前待机参照的蓝底三头身无五官像素像；原PortraitKey继续承担模型图用途，详情使用当前普通Idle首帧预览。

单位/攻击/模型/技能及仪式见对应CSV。主体`Crown/Art/Units/FlatFrames/Northern_FrostDragon/`，特效`Crown/Art/Effects/Northern_FrostBreath/`，头像`Crown_NOR_FDR_Portrait`，预览`Crown_NOR_FDR_Preview`，双语`CROWN_NOR_FDR_NAME/DESC`。仪式`northern-frost-dragon`，普通招募排除，北境AI具有独立战术与技能候选。

主动吐息冰风运行帧位于`Crown/Art/Effects/Northern_IceWind/`，正式作者资产为`Crown/Data/Animations/Northern_FrostDragon_IceWind.asset`，音频为`Crown/Audio/Crown_Sfx_IceWind.wav`。完整透明帧归档于`ArtSources/Animations/Originals/Crown/Art/Effects/Northern_IceWind/`，当前完整源帧和最终提示词见`ArtSources/Animations/ProductionSheets/NorthernIceWind/BreathSweep/`。

疲劳正式配置：[动画资产](../../../../Assets/Resources/Crown/Data/Animations/Northern_FrostDragon/Northern_FrostDragon_Fatigue.asset)。完整源图与运行帧沿Originals/Resources的本外观Fatigue子目录镜像保存。[当前成稿与提示词](../../../../ArtSources/Animations/FrameBakeSources/fatigue-2026-11-08/northern-flyers-cavalry-prompts.json)，实际动画参数以正式资产为准。

巨龙全姿态对照使用260世界单位宽视口、1.5像素/世界单位，以容纳全部翼尖；疲劳原生双向图使用360视口、3像素/世界单位，所有姿态各自镜头固定。
