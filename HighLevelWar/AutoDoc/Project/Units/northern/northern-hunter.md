# 猎人

## 1. 基本信息与一句话描述

ID：`Northern_Hunter`，北境之民一本步兵。披着厚实冬衣的猎人以弓箭远射，遭遇贴身敌人时改用短斧。

## 2. 单位定位

基础远程兵与开局单位，兼具视野和贴身自卫；弓有最小射程，近战保护有限。

## 3. 外观与武装

全部姿态以帝国剑士与威尔为画风参照：清晰黑色外轮廓及衣甲、手部、武器结构描边、适度渐层的体积明暗，布料褶皱、成束毛皮、皮革和钢铁具有明确材质，细节密度保持中等。普通待机、疲劳、移动、攻击和受击沿同一体型与色板；独立头像沿原配置，全身Preview从新普通待机原图生成。受击通过表情及身体倾斜表达，无惊叹号、星星或漫画符号。

毛皮帽、蓝灰菱形绗缝冬衣、奶油毛边、三枚黄铜衣扣、皮靴与腰带。十一张姿态均为完整重绘，长反曲弓参照边防军的长度与结构，保留连续木质弓臂、皮革握把、钢质弓梢及单根弓弦。常态背弓与独立箭袋由皮带承托，射击时双手持弓、短斧挂于腰侧；下劈帧的弓贴近肩背，皮扣连接背带，箭袋固定在上背。短斧木柄比原稿延长约15%，保留原有宽钢刃。VisualId和默认模型均为`Northern_Hunter`，服装源蓝色参与玩家染色。

## 4. 攻击与特殊行为

`Northern_Hunter_Bow`请求Primary：有最小射程的单次物理间接射击，对飞行目标额外造成 4 点伤害。`Northern_Hunter_Axe`请求Melee：贴身单次物理近战，两种独立挥斧候选；候选不按伤害轻重区分。

## 5. 天生技能

无。

## 6. 可获得技能

无已配置的授予途径。

## 7. 动画清单

全部动画ID前缀`Northern_Hunter_`，位于`Assets/Resources/Crown/Data/Animations/Northern_Hunter/`。

| 后缀 | 条件与编排 |
| --- | --- |
| Idle | CrownAnimationNotMoving；两张待机，随机停留2～3秒 |
| Fatigue | CrownAnimationNotMoving；疲劳时独立双帧各0.8秒 |
| Movement | CrownAnimationMoving；双帧各0.6秒循环 |
| PrimaryAttack_Release | CrownAnimationNotMoving；单发射姿态 |
| MeleeAttack_A（内含两张候选） | CrownAnimationNotMoving；两张独立近战候选 |
| HitReaction_Light、HitReaction_Heavy | CrownAnimationLightHit / CrownAnimationHeavyHit；致死复用重受击 |

## 8. 动画剧本

俯身低头，扶腿喘息并将短斧放低，背弓与箭袋保留。两张完整姿态以头肩与胸部的小幅变化表达呼吸，每帧0.8秒；逐张对照普通待机A核对衣甲、身体比例、配色和武装，正式帧偏移匹配普通待机的靴底与支撑中心，不按各帧包围框缩放。行动/受击结束按当前疲劳状态恢复待机；所属阵营回合开始清除疲劳并恢复普通待机。[疲劳与受击对照](../../../media/art/hunter-bow-redraw-20261112/reactions.png)采用正式生产Controller的固定镜头、同尺度Edit Mode采样，非游戏截图。

待机保持双脚稳定，微调身体与持械；移动保持低膝低脚，近远腿交换前后与支撑，事件帧0/1触发脚步声。远射抬弓向斜上方拉弓，释放点对准箭尖，沿既有高弧箭投射物`Projectile_FX_Arrow_02`抵达后命中，无剑风。近战为前踏横挥与斜向下劈两种完整姿态，风痕沿实际斧刃轨迹收束，单姿态沿公共接触位移与虚影演出，结束恢复站立；轻重受击区别受力幅度，死亡沿重受击渐隐。[待机与攻击对照](../../../media/art/hunter-bow-redraw-20261112/attacks.png)展示当前持械和背挂关系。

死亡声音：致死重受击渐隐过程中按共用死亡音效时点播放一次人类惨叫，资源键为`Crown_Death_Human`；当前所有模型变体均由模型表的`DeathSoundKeys`配置。非致死受击和撤离不播放该死亡声，尸体消失不截断已启动的音频尾段。

## 9. 配置与资源索引

征募头像由单位表 `AvatarKey` 配置：`Crown_Avatar_Northern_Hunter_Transparent`，运行图位于 `Assets/Resources/Crown/Art/Units/Avatars/Crown_Avatar_Northern_Hunter_Transparent.png`；参照当前普通待机帧制作透明背景、三头身、无五官的像素全身像。

单位、攻击、模型分别见`Assets/Resources/Crown/Data/CrownUnitCsvData.csv`、`CrownAttackCsvData.csv`、`CrownUnitModelCsvData.csv`；名称/描述键`CROWN_UNIT_NOR_HUN_NAME/DESC`。主体预览`Crown_NOR_HUN_Preview`，独立头像`Crown_NOR_HUN_Portrait`。含疲劳在内十一张完整姿态位于`Assets/Resources/Crown/Art/Units/FlatFrames/Northern_Hunter/`；原图镜像位于`ArtSources/Animations/Originals/`。布局由CrownPresentationData维护，正式帧使用手工人体与脚点配准。

[当前双向与染色姿态对照](../../../media/art/hunter-bow-redraw-20261112/Northern_Hunter-native-poses.png)：正式生产Controller的固定镜头Edit Mode采样，覆盖十一张姿态的红蓝及左右镜像，非游戏截图。[采用原稿和精确提示词索引](../../../../ArtSources/Animations/FrameBakeSources/hunter-bow-redraw-20261112/selected.json)记录内置imagegen的逐帧整绘、下劈修订和透明边处理；实际动画参数以正式资产为准。


疲劳正式配置：[动画资产](../../../../Assets/Resources/Crown/Data/Animations/Northern_Hunter/Northern_Hunter_Fatigue.asset)。完整源图位于ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/Northern_Hunter/Fatigue/，运行帧位于对应Resources镜像目录。全身Preview由本次待机A完整原图重建；地图布局保持原值，帧倍率与偏移按人体和脚底重新配准。

[历史描边修正对照](../../../media/art/northern-outlines-2026-11-08/Northern_Hunter-outline-before-after.png)保留前次制作过程；当前全部姿态以本次全帧重绘对照为准。
