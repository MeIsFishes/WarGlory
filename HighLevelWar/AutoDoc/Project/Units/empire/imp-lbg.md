# 长弓卫队

## 1. 基本信息与一句话描述

配置ID：`Empire_LongbowGuard`。阵营：帝国。

> 长弓卫队练箭，常把靶子立在一排旧头盔后面。<br>
> 他们身穿轻铁甲，以长弓压制敌方弓弩手和法师，近身时用小刀自卫。

名称键：`CROWN_UNIT_IMP_LBG_DISPLAYNAME`；描述键：`CROWN_UNIT_IMP_LBG_DESCRIPTION`。

## 2. 单位定位

精锐后排射手，针对弓弩手和施法者施压；被贴身时只能切换小刀，持盾目标优势由狙击科技补充。

## 3. 外观与武装

红白军服外覆轻铁甲与钢盔，双待机、攻击和受击均保持结实的肩胸、腰胯与腿部体格。待机、移动和受击均由外侧近手自然下垂，闭握普通长弓中部的皮革握把并横持，内侧手放松空置；拇指与其余手指形成完整包握，弓梢顺着单弧弓身收细，不反曲；近战时木弓贴在背部，由肩侧及腰侧皮革固定带承托，与箭囊、躯干形成明确遮挡。近战空手攥拳收在体侧，右手正握短刀斜向下劈或水平向前戳刺。远程姿态抬弓满弦，拉弦手锚在面颊，箭矢指向上方。

### 模型选择

| 模型ID | VisualId / 移动外观 | 条件 / 优先级 | 预览资源 |
| --- | --- | --- | --- |
| `Empire_LongbowGuard` | `Empire_LongbowGuard` | 默认；Priority=0 | [Crown_IMP_LBG_Preview](../../../../Assets/Resources/Crown/Art/Units/Previews/Crown_IMP_LBG_Preview.png) |

## 4. 攻击与特殊行为

| 攻击 | 用途 | 请求动作组 | 限制与差异 |
| --- | --- | --- | --- |
| 长弓射击 `Empire_LongbowGuard_PrimaryAttack` | 远程 / 物理 | `Primary` | 满弦抛射；对Flying、ArchersOrMages有攻击加成；箭矢从重配的弓把位置发出，普通与强力分支均保持弧线 |
| 小刀攻击 `Shared_Dagger_MeleeAttack` | 近战 / 物理 | `Melee` | 斜向下劈与水平前向戳刺两种候选，空手收拳配合身体发力 |

## 5. 天生技能

无。当前配置未声明此类技能。

## 6. 可获得技能

| 技能 | 类型 | 当前效果 | 来源与触发 |
| --- | --- | --- | --- |
| 狙击 `technology-empire-sniping` | 被动 | 长弓攻击持盾单位获得优势，可抵消持盾造成的劣势。 | 科技「狙击」`empire-sniping`研究完成，单位满足筛选条件；获得后自动挂载，不可点击选中 |

此处列出授予独立技能ID的已实现途径；直接属性科技、英雄升级附加参数和武器自带的装填限制不另虚构为技能。科技来源还受拥有者阵营与研究合法性约束。

## 7. 动画清单

| 用途 | 正式动画ID | 条件与循环 |
| --- | --- | --- |
| 双待机 | Empire_LongbowGuard_Idle | CrownAnimationNotMoving；两张完整站立姿态交替 |
| 疲劳待机 | `Empire_LongbowGuard_Fatigue` | 疲劳时双帧循环，每帧0.8秒 |
| 移动 | Empire_LongbowGuard_Movement | CrownAnimationMoving；独立低迈步四帧，按移动表现时间交替 |
| 满弦抛射 | Empire_LongbowGuard_PrimaryAttack_Light | CrownAnimationNotMoving；单帧发射 |
| 近战候选 | Empire_LongbowGuard_MeleeAttack_Light | CrownAnimationNotMoving；下劈与戳刺随机候选 |
| 轻受击 | Empire_LongbowGuard_HitReaction_Light | CrownAnimationLightHit；小幅受力反应 |
| 重受击与致死复用 | Empire_LongbowGuard_HitReaction_Heavy | CrownAnimationHeavyHit；致死使用同一配置、图片与事件 |

## 8. 动画剧本

疲劳时俯身扶腿喘息，另一手握持放低至近竖直的长弓，箭筒与副武器保留。独立双帧以头肩与胸部的小幅变化表达喘息，逐张沿普通待机A核对服装、体型、配色和装备；所属阵营回合开始恢复普通待机，行动及受击结束后按当前疲劳状态恢复。[疲劳双向对照](../../../media/art/fatigue/empire-longbow-guard-fatigue-native-frames.png)与[全部姿态对照](../../../media/art/longbow-melee-redraw/longbow-guard-native-poses.png)为固定镜头、同尺度Edit Mode生产Controller采样，含左右镜像及红蓝染色。 每帧0.8秒，正式帧偏移匹配普通待机支撑基线，不按每帧包围框缩放。

- 普通待机与移动：双待机按各自随机停留交替，小幅站姿变化保持同一头身和装备体积；移动使用独立低迈步四帧，近侧三扣靴由后侧移到前侧，大腿真实交换遮挡与支撑，双脚贴地、不高抬膝；移动按每帧0.3秒的四帧循环，总长仍为1.2秒，声音保留原触发时刻。待机与移动均由外侧近手下垂横握普通长弓中部，另一手放松。
- 远程：抬弓向上瞄准，握弓手闭握中央握把，另一手将弦拉至面颊，形成明显V形弓弦；箭矢在释放帧从箭杆穿过弓身的位置发出，沿原投射物Task飞行。目标只在抵达后反应，射手不随近战位移。
- 近战：右手正握短刀下劈或戳刺，空手收拳靠近腰肋；单一完整木弓贴背，由两处绑带固定，弓弦连接两端弓梢，箭囊独立。01刀尖朝右下，风痕由上向下收束至刀尖；02刀尖水平朝前，短促风痕只沿刀尖附近刺出路径，双方沿既有接触时钟出现位移与虚影。
- 受击与结束：轻重姿态各一张，外侧近手持续横握长弓中央握把，内侧空手配合平衡；致死直接使用重受击并渐隐，不生成受击虚影。声音、时长及资源引用沿同一反应配置，结束后恢复存活者或回收已消失目标。

死亡声音：致死重受击渐隐过程中按共用死亡音效时点播放一次人类惨叫，资源键为`Crown_Death_Human`；当前所有模型变体均由模型表的`DeathSoundKeys`配置。非致死受击和撤离不播放该死亡声，尸体消失不截断已启动的音频尾段。

## 9. 配置与资源索引

征募头像由单位表 `AvatarKey` 配置：`Crown_Avatar_Empire_LongbowGuard_Transparent`，运行图位于 `Assets/Resources/Crown/Art/Units/Avatars/Crown_Avatar_Empire_LongbowGuard_Transparent.png`；以当前普通待机帧为身份参照，采用透明背景、三头身、无五官的像素全身像。

| 内容 | 来源 |
| --- | --- |
| 单位、攻击、模型 | [CrownUnitCsvData.csv](../../../../Assets/Resources/Crown/Data/CrownUnitCsvData.csv)；[CrownAttackCsvData.csv](../../../../Assets/Resources/Crown/Data/CrownAttackCsvData.csv)；[CrownUnitModelCsvData.csv](../../../../Assets/Resources/Crown/Data/CrownUnitModelCsvData.csv) |
| 本地化 | [Loc_zh_CN.csv](../../../../Assets/Resources/Crown/Localization/Loc_zh_CN.csv)；[Loc_en_US.csv](../../../../Assets/Resources/Crown/Localization/Loc_en_US.csv) |
| 技能及科技授予 | [CrownSkillCsvData.csv](../../../../Assets/Resources/Crown/Data/CrownSkillCsvData.csv)；[CrownTechnologyCsvData.csv](../../../../Assets/Resources/Crown/Data/CrownTechnologyCsvData.csv) |
| 表现布局 | [CrownPresentationData.asset](../../../../Assets/Resources/Crown/Data/CrownPresentationData.asset) |
| 原图与运行图 | ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/IMP-LBG/及Empire_LongbowGuard/；Assets/Resources/Crown/Art/Units/FlatFrames/下同名目录；精度映射为ArtSources/Animations/manifest.json |
| 本次提示词 | ArtSources/Animations/FrameBakeSources/longbow-melee-redraw-2026-11-11/prompts.json； ArtSources/Animations/FrameBakeSources/archer-revision-2026-10-29/prompts.json；two-frame-movement-2026-11-01/longbow-all-outer-idle-a-prompt.txt及longbow-all-outer-prompts.json；内置image_gen完整重绘，参考原图保持角色与画风 |




四帧移动对照（固定镜头、同尺度的 Edit Mode 生产 Controller 采样）：[Empire_LongbowGuard](../../../media/art/unit-four-frame-movement/empire-longbowguard.png)。新增完整生图及提示词归档在 ArtSources/Animations/Originals/Crown/Art/Units/MoveFourFrames/，运行图与参数沿正式动画及精度导出流程维护。


疲劳正式动画：[配置](../../../../Assets/Resources/Crown/Data/Animations/Empire_LongbowGuard_Fatigue.asset)。完整原图位于`ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/IMP-LBG-Fatigue/`，运行帧位于对应`Assets/Resources/`目录；[完整生成记录](../../../../ArtSources/Animations/FrameBakeSources/fatigue-2026-11-08/flying-mounts-guard-assassin-prompts.json)保留八帧最终提示词、引用原图及修正来源。

