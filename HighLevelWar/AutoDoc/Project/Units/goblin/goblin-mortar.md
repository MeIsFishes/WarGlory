# 哥布林臼炮

## 1. 基本信息与一句话描述

单位ID：`Goblin_GoblinMortar`；中文名：哥布林臼炮；英文名：Goblin Mortar；阵营：哥布林。1×1占地的小型普通兵种，推着破木轮车，用不稳定的臼炮轰击远处阵地。

## 2. 单位定位

远程区域扰乱与火力支援。随机落点带来不稳定命中，脆弱的炮手需要保护；目标周围存在友军时有误伤风险。

## 3. 外观与武装

木轮底沿原有地面基线对齐。九张人物与炮车画稿共用正式布局，全身预览和移动终点虚影沿同一配准。

矮小成年绿皮哥布林，光头、尖耳、浅褐草裙式短裤和裸足。双待机、移动、发射与轻重受击全部九张姿态统一为与哥布林小子一致的草绿色皮肤、深橄榄绿阴影和成片明暗过渡，耳内保留暖桃色；头像和全身预览沿同一配色。炮手赤裸上身，俯身紧贴车后轮，屈肘以双掌直接抵住带木轮的紧凑木板车后缘；车架没有扶手、车把或长推杆，短粗锈铁臼炮由粗麻绳固定在三轮木板车上，车架带补丁铁片。炮尾、炮身与炮口沿同一直轴斜向前上方，保持短粗圆管、厚口沿、深灰锈色和补丁铁片；炮口椭圆与管身方向一致。金属细碎纹理简化为较大的绘画锈斑，木板、轮组与炮管跨姿态保持统一结构。

## 4. 攻击与特殊行为

攻击通过主动技能执行，没有独立的普通射击入口。发射时炮手离开木板，屈膝并用双手分别捂住两耳，炮弹沿既有抛射轨迹抵达已选落点，受击在弹丸抵达时播放。

## 5. 天生技能

**构装体**（`construct`，被动）：不会疲劳；由单位表的 `SkillIds` 天生授予，图标为扳手与齿轮。

**臼炮轰击**（`goblin-mortar`）：选择射程内的目标格。炮弹从目标格和周围八格中随机选取一个位于地图内的落点。落点上的己方、同盟和敌方单位均可受伤，空格落空。占用攻击行动，无技能冷却，不需要装填。

## 6. 可获得技能

当前无已配置的后续技能获取途径。

## 7. 动画清单

| 用途 | 动画ID | 条件与循环 |
| --- | --- | --- |
| 双待机 | `Goblin_GoblinMortar_Idle` | `CrownAnimationNotMoving`，双姿态随机停留 |
| 四帧移动 | `Goblin_GoblinMortar_Movement` | `CrownAnimationMoving`，炮手交替迈步，三轮轮辐同步推进，每帧0.3秒 |
| 发射 | `Goblin_GoblinMortar_PrimaryAttack` | `CrownAnimationNotMoving`，单姿态，Primary请求组 |
| 轻受击 | `Goblin_GoblinMortar_HitReaction_Light` | `CrownAnimationLightHit`，单姿态 |
| 重受击/致死 | `Goblin_GoblinMortar_HitReaction_Heavy` | `CrownAnimationHeavyHit`，致死复用并渐隐 |

## 8. 动画剧本

推炮移动时，木轮车随轮辐换相发出吱响或轻碰声。

本单位具有构装体被动，不会疲劳，沿用普通待机，行动和受击结束后恢复普通待机，不配置疲劳动画。

待机以俯身双掌抵木板的两张姿态交替，肩颈小幅变化，车轮与足底保持基线。移动交替改变炮手的支撑脚。三轮轮辐按四个角度依次推进，与炮手交接支撑脚的节奏同步。

发射触发时使用双手捂耳、闭眼咬牙的姿态，零时刻释放投射物；沿现有枪炮音效库的CannonFire播放炮击声。发射本体沿正式动作表现Task配置微小位移与向外消散的虚影；弹丸继续沿独立飞行时钟抵达落点，不由角色帧时长决定飞行速度。

轻受击缩肩弯膝，重受击后仰，双手撤离木板并摊开；轻重受击均使用原发射动作那组木质重撞击声，并从该组随机选择变体。位移、虚影与声音由对应正式资产及公共受击流程处理，存活回稳，致死使用重受击姿态渐隐。全部动作支持左右镜像，详情预览与终点虚影沿同一模型布局。

死亡声音：致死时沿共用死亡表现时点播放短金属崩落，资源键为`Crown_Death_Mortar`，由模型表`DeathSoundKeys`配置。保留完整的一次损毁过程；非致死受击和撤离不触发死亡声，尾音沿原音频作用域自然结束。

## 9. 配置与资源索引

征募头像由单位表 `AvatarKey` 配置：`Crown_Avatar_Goblin_GoblinMortar_Transparent`，以当前普通待机帧为身份参照，采用透明背景、三头身、无五官的像素全身像；运行图位于 `Assets/Resources/Crown/Art/Units/Avatars/Crown_Avatar_Goblin_GoblinMortar_Transparent.png`。

构装体被动配置为 `CrownSkillCsvData.csv` 的 `construct`，图标：[扳手与齿轮](../../../../Assets/Resources/Crown/Art/Skills/Crown_Skill_Construct.png)。[七张动作的固定镜头与双色对照](../../../media/art/unit-redraw-20261211/goblin-mortar.png)来自正式动画控制器的编辑模式采样。

- 单位/阵营：`CrownUnitCsvData.csv`、`CrownFactionCsvData.csv`；攻击：`Goblin_GoblinMortar_PrimaryAttack`；模型：`CrownUnitModelCsvData.csv`同名行及`CrownPresentationData.asset`布局。
- 技能：`CrownSkillCsvData.csv`的`goblin-mortar`；图：`CrownSkillCrossCells`、`CrownSkillAreaTargets`、`CrownSkillCatapult`。
- 动画：`Assets/Resources/Crown/Data/Animations/Goblin_GoblinMortar_*.asset`；运行帧：`Assets/Resources/Crown/Art/Units/FlatFrames/Goblin_GoblinMortar/`。
- 声音：发射事件使用`CannonFire`（共享库Gunshots Audio，来源许可见该目录License_CC0_Gunshots.txt）；轻重受击事件使用`impactWood_heavy_000`至`impactWood_heavy_004`随机变体。均由正式Sequence的CrownAnimationSound事件播放。
- 头像：`Crown_GOB_MORTAR_Portrait`；全身预览 `Crown_IdlePreview_Goblin_GoblinMortar`；技能图标：`Crown_Skill_GoblinMortar`。图标以局部炮口与爆裂火光构成。双语键：`CROWN_UNIT_GOB_MORTAR_*`、`CROWN_SKILL_GOBLIN_MORTAR_*`。
- 原图：`ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/Goblin_GoblinMortar/`；[七张逐帧画稿与提示词](../../../../ArtSources/Animations/Work/UnitFrameRedraw20261211/Goblin_GoblinMortar/generation-index.json)。
