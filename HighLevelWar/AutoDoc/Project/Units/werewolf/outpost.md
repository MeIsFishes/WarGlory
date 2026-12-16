# 前哨站

## 1. 基本信息与一句话描述

ID 为 Werewolf_Outpost。狼人阵营召唤物。

> 木匠搭起的临时岗楼。每个己方回合开始时随机攻击射程内一名敌军，对飞行单位伤害更高。

## 2. 单位定位

驻守要道的静态构装体，不能手动选敌或移动。

## 3. 外观与武装

高脚木架撑起木瓦斜顶，顶部悬挂月牙旗，窗口向外射箭。

## 4. 攻击与特殊行为

人形木匠通过建造前哨站直接建成。站体有 30 HP 和 30 SP。建成后的四个己方回合开始时，从 1～3 格内的合法敌军中随机选一名，造成 8～13 点物理伤害，对飞行额外增加 4 点。射击不消耗 SP。没有目标时跳过，最后一个回合结束时撤离。

## 5. 天生技能

无。自动攻击由召唤行为触发。

## 6. 可获得技能

无。按非狼形单位享受攻防科技。

## 7. 动画清单

Werewolf_Outpost_Idle、Werewolf_Outpost_TowerShot、Werewolf_Outpost_Hit_Light、Werewolf_Outpost_Hit_Heavy。出现时使用 GrizzikSummonSmoke。

## 8. 动画剧本

烟尘退去，木楼现身。两帧待机中，月旗轻轻飘动。发射时窗口亮起，箭矢飞向目标。轻击溅出细小木屑，重击崩裂木梁，致死沿用重受击后淡出。

## 9. 配置与资源索引

Assets/Resources/Crown/Data/ 中的单位和模型为 Werewolf_Outpost，召唤定义 WerewolfOutpost，建造技能 werewolf-outpost，攻击 Werewolf_Outpost_Shot。本地化键为 CROWN_WOLF_OUTPOST_NAME 和 CROWN_WOLF_OUTPOST_DESC。头像 Crown_Avatar_Werewolf_Outpost_Transparent，全身预览 Crown_IdlePreview_Werewolf_Outpost。动作引用 Animations 下对应的 CrownAnimationData，地图布局登记在 CrownPresentationData。
