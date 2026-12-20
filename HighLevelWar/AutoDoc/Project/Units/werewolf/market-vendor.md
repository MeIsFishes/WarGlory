# 市场摊主

## 1. 基本信息与一句话描述

ID 为 Werewolf_MarketVendor。狼人阵营兵种。

> 收市后，摊主常拄着扫帚和街坊闲聊。<br>
> 他分发水果，为附近友军疗伤、提高攻击力。化狼后可摆摊卖药，暂时无法移动，药水效果不分敌我。

## 2. 单位定位

唯一补给单位，在常态与药水支援之间切换。

## 3. 外观与武装

人形持扫帚，狼形带三色药剂，摆摊后使用药桌。

## 4. 攻击与特殊行为

常态分发库存。狼形摆摊后可向十字区域投药。

## 5. 天生技能

- 行当竞争（`werewolf-trade-competition`）。在场时提高铁匠、市场摊主、厨师和酒馆老板的招募金价。每名在场者各提供一份加价，离队时撤回自己的加价。
- 清理库存（werewolf-clear-stock）。回合开始时给范围内一名友军苹果治疗，再给随机友军香蕉强化本回合攻击。
- 摆摊（werewolf-stall）。原地摆摊并获得 6 点护甲，接下来 3 回合无法移动。
- 治疗药水（werewolf-heal-potion）。十字范围内所有单位恢复 8～12 点生命。
- 力量药水（werewolf-power-potion）。十字范围内所有单位攻击力 +30%，持续 1 回合。
- 疲劳药水（werewolf-fatigue-potion）。十字范围内所有单位受到疲劳。

## 6. 可获得技能

新鲜到货使苹果恢复 10～15 HP，香蕉提高 40% 攻击。巨力投掷使摆摊后的三种药水最远可投至 5 格。

## 7. 动画清单

- Werewolf_MarketVendor · Werewolf_MarketVendor_Idle（CrownAnimationNotMoving）、Werewolf_MarketVendor_Move（CrownAnimationMoving）、Werewolf_MarketVendor_Hit_Light（CrownAnimationLightHit）、Werewolf_MarketVendor_Hit_Heavy（CrownAnimationHeavyHit）、Werewolf_MarketVendor_Primary（CrownAnimationNotMoving）、Werewolf_MarketVendor_Fatigue（CrownAnimationNotMoving）。
- Werewolf_MarketVendor_Wolf · Werewolf_MarketVendor_Wolf_Idle（CrownAnimationNotMoving）、Werewolf_MarketVendor_Wolf_Move（CrownAnimationMoving）、Werewolf_MarketVendor_Wolf_Hit_Light（CrownAnimationLightHit）、Werewolf_MarketVendor_Wolf_Hit_Heavy（CrownAnimationHeavyHit）、Werewolf_MarketVendor_Wolf_Primary（CrownAnimationNotMoving）、Werewolf_MarketVendor_Wolf_Fatigue（CrownAnimationNotMoving）、Werewolf_MarketVendor_Wolf_Stall（CrownAnimationNotMoving）。
- Werewolf_MarketVendor_Stall · Werewolf_MarketVendor_Stall_Idle（CrownAnimationNotMoving）、Werewolf_MarketVendor_Stall_Hit_Light（CrownAnimationLightHit）、Werewolf_MarketVendor_Stall_Hit_Heavy（CrownAnimationHeavyHit）、Werewolf_MarketVendor_Stall_Primary（CrownAnimationNotMoving）、Werewolf_MarketVendor_Stall_Fatigue（CrownAnimationNotMoving）、Werewolf_MarketVendor_Stall_Potion（CrownAnimationNotMoving）。

- [Werewolf_MarketVendor_Wolf_TossLanding](../../../../Assets/Resources/Crown/Data/Animations/CrownAnimation_Werewolf_MarketVendor_Wolf_TossLanding.asset)（CrownAnimationNotMoving），狼形落地单帧。

- [Werewolf_MarketVendor_Stall_TossLanding](../../../../Assets/Resources/Crown/Data/Animations/CrownAnimation_Werewolf_MarketVendor_Stall_TossLanding.asset)（CrownAnimationNotMoving），摆摊形态落地单帧。

## 8. 动画剧本

人形弓步前击时，后手从上压柄，前手从下托杆，把帚头送到前脚之外。另一招斜向上挑，风痕沿帚梢的轨迹扬起。狼形随身挂着三色药瓶，挥爪下抓或上撩。摆摊时一爪撑桌，另一爪越过桌沿，三道爪风跟随爪尖。投药动作和飞出的药瓶均无爪风。

待机的两张姿态按配置间隔交替。移动使用四张姿态，每帧 0.3 秒。 轻伤与重伤使用各自姿态，致死沿用重受击姿态。行动选择当前外观的姿态，近战按接触时间结算，使用投射物的动作在发射后由投射流程处理命中。

清理库存沿用人形姿态，苹果和香蕉分别飞向该次选中的单位。投出时有破风声，飞行 0.44 秒，苹果翻转一圈又四分之一，香蕉翻转一圈半。苹果命中伴随清脆的短音与治疗泛音，暖光转绿，叶片随光带绕过肩侧。香蕉命中时拍击声接上扬的和音，两道金弧从腰侧先后升起，余下的火星向上淡出。没有伤员时不播放苹果。两次投送可落在同一友军身上。

摆摊使用 Werewolf_MarketVendor_Wolf_Stall。木桌与当前可用的药瓶一起在摊主身前落下，0.42 秒触地并发出木头撞击声，扬尘后轻微回弹，0.94 秒结束并切入摆摊外观。

三种药水共用 Werewolf_MarketVendor_Stall_Potion。摊主近侧爪撑住桌角，远侧肘抬到眼侧，前臂越过鼻尖上方，手腕前扣。三种药水均从同一爪尖位置旋转飞向目标格。脱手时响起与投出水果相同的破风声。力量、治疗和疲劳药瓶分占红、绿、蓝三个位置，投出时对应瓶位留空，冷却结束后在摆摊状态下恢复显示。0.54 秒时玻璃破碎，角色收手，地面药液铺开。中心先于四邻升起符号，治疗、力量、疲劳依次用绿加号、红加号、蓝减号。加减号的笔画末端略微外展，玻璃切面与瓶身同色，深棕色细边勾出轮廓，上升时大小不变。符号和药液在本次演出结束前淡出。

狼形被投石机抛出后，双脚重踏，单爪撑地，腰间挂着三瓶药剂。落地姿态保持 0.32 秒，随后恢复待机。致死时沿用重受击。

摆摊形态被投石机抛出后，双脚分开重踏，屈膝用双爪压住摊桌。落地姿态保持 0.32 秒，随后恢复待机。致死时沿用重受击。

## 9. 配置与资源索引

单位、攻击、模型及技能表位于 Assets/Resources/Crown/Data/。显示名称及描述键为 CROWN_WEREWOLF_MARKETVENDOR_NAME 与 CROWN_WEREWOLF_MARKETVENDOR_DESC。征募头像键为 Crown_Avatar_Werewolf_MarketVendor_Transparent。动作使用 CrownAnimationData 资产，地图与全身预览共用 CrownPresentationData 中的外观布局。

投掷帧使用 market-vendor-stall-potion，出手点由动画的 SpellFocusPoint 指定。桌上不绘制固定药瓶。特效使用 Crown/Art/Effects/Market 下的 Crown_MarketSurface 和 Crown_MarketDelivery，木桌、苹果、香蕉和瓶身分别使用 Crown_Market_Table、Crown_Market_Apple、Crown_Market_Banana 和 Crown_Market_Bottle。摆摊与碎瓶音效使用 Crown_Market_StallDrop 和 Crown_Market_Glass。苹果、香蕉和三种药瓶投出时均沿用哥布林炸弹兵的 Crown_Sfx_BombRelease，音量为 0.65。苹果和香蕉命中分别使用 Crown_Market_AppleHit 和 Crown_Market_BananaHit。

[狼形落地帧](../../../../Assets/Resources/Crown/Art/Units/FlatFrames/Werewolf_MarketVendor/market-vendor-wolf-toss-landing.png) 由模型动作组 `TossLanding` 引用。

[摆摊形态落地帧](../../../../Assets/Resources/Crown/Art/Units/FlatFrames/Werewolf_MarketVendor/market-vendor-stall-toss-landing.png) 由模型动作组 `TossLanding` 引用。
