# 穆萨 · 先知

## 1. 基本信息与一句话描述

沙漠游牧民（DesertNomads）的英雄 MUSA 对应单位 DesertNomads_Musa。骑驼先知用权杖击敌、治疗伤员，也能让同伴再度行动。

## 2. 英雄定位

骑乘支援者，能跟上前线，在攻击、单体救治、群体补给和支援行动间取舍。甘露赐福依赖军费及伤员站位，预知未来依赖同伴行动顺序。升级可强化支援，也可补远程输出或魔法防护。

## 3. 外观与武装

白须、米白布袍、蓝紫衣饰和绿色宝石杖贯穿各级，浅沙色单峰驼配棕色缰绳。杖尾用于近战，远射从宝石出发。

### 每一级外形

| 等级 | 外形差异 | 模型及 VisualId | 预览键 |
| --- | --- | --- | --- |
| 1 | 白缠头、深蓝无袖外衣、素木杖和侧囊 | DesertNomads_Musa_L1 | Crown_IdlePreview_DesertNomads_Musa_L1 |
| 2 | 紫色缠头与围巾、铺卷、水囊和飘带 | DesertNomads_Musa_L2 | Crown_IdlePreview_DesertNomads_Musa_L2 |
| 3 | 银杖、镶边披肩、双旗和垂幅 | DesertNomads_Musa_L3 | Crown_IdlePreview_DesertNomads_Musa_L3 |
| 4 | 高缠头、月牙杖、斗篷和菱纹鞍毯 | DesertNomads_Musa_L4 | Crown_IdlePreview_DesertNomads_Musa_L4 |
| 5 | 金冠、宝石金杖、刺绣披风、驼首饰与流苏 | DesertNomads_Musa_L5 | Crown_IdlePreview_DesertNomads_Musa_L5 |

## 4. 攻击与特殊行为

- Musa_Staff 近身物理单击，双手推击或单手挥下，均以杖尾接触。
- Musa_Sand 远程魔法单击，举杖斜指目标，按投射物时序命中。飞沙可引发相邻弹射。
- Musa_Heal 以攻击机会治疗一名受伤友军，使用普通治疗判定和共享受疗光效，不消耗黄金或 SP，不触发甘露。

## 5. 天生技能

| 技能 | ID | 触发与效果 |
| --- | --- | --- |
| 甘露赐福 | musa-dew | 主动消耗黄金和攻击机会。可选择空格，十字内必须有伤员。己方及盟军伤员按单位去重，各按自己的科技免费结算 nomad-nectar。持有者刷新普通甘露冷却。 |
| 预知未来 | musa-foresight | 主动消耗 SP 和攻击机会。仅恢复本回合已移动或用过攻击行动、可接受命令的己方非英雄，含符合条件的受控召唤物。未用的攻击机会不叠加，装填、冷却和 SP 不刷新。 |
| 技巧娴熟 | morgan-proficiency | 被动提高初始 SP 上限，升级后提升生命、攻击、护盾、SP 上限与 SP 回复。 |
| 英雄坚韧 | hero-tenacity | 己方回合开始恢复生命，达到成长条件时提高恢复量。 |

## 6. 可获得技能

无额外授予的独立技能。升级直接修正已有能力，接受赐福不会习得普通甘露。

## 7. 动画清单

下表每格为独立动画 ID。双待机和疲劳循环、杖击、砂砾、治疗和技能使用 CrownAnimationNotMoving。移动循环使用 CrownAnimationMoving，轻重受击分别由 CrownAnimationLightHit 与 CrownAnimationHeavyHit 选取。杖击的两个候选同属 Melee 组，共用 Musa_StaffTrail 叠加动画。受击同属 Hit 组。死亡复用重受击。五级共用[动画剧本](#8-动画剧本)。

| 姿态 | 一级 | 二级 | 三级 | 四级 | 五级 |
| --- | --- | --- | --- | --- | --- |
| 待机 | DesertNomads_Musa_L1_Idle | DesertNomads_Musa_L2_Idle | DesertNomads_Musa_L3_Idle | DesertNomads_Musa_L4_Idle | DesertNomads_Musa_L5_Idle |
| 疲劳 | DesertNomads_Musa_L1_Fatigue | DesertNomads_Musa_L2_Fatigue | DesertNomads_Musa_L3_Fatigue | DesertNomads_Musa_L4_Fatigue | DesertNomads_Musa_L5_Fatigue |
| 移动 | DesertNomads_Musa_L1_Move | DesertNomads_Musa_L2_Move | DesertNomads_Musa_L3_Move | DesertNomads_Musa_L4_Move | DesertNomads_Musa_L5_Move |
| 推击 | DesertNomads_Musa_L1_Melee_A | DesertNomads_Musa_L2_Melee_A | DesertNomads_Musa_L3_Melee_A | DesertNomads_Musa_L4_Melee_A | DesertNomads_Musa_L5_Melee_A |
| 下劈 | DesertNomads_Musa_L1_Melee_B | DesertNomads_Musa_L2_Melee_B | DesertNomads_Musa_L3_Melee_B | DesertNomads_Musa_L4_Melee_B | DesertNomads_Musa_L5_Melee_B |
| 轻受击 | DesertNomads_Musa_L1_Hit_Light | DesertNomads_Musa_L2_Hit_Light | DesertNomads_Musa_L3_Hit_Light | DesertNomads_Musa_L4_Hit_Light | DesertNomads_Musa_L5_Hit_Light |
| 重受击及死亡 | DesertNomads_Musa_L1_Hit_Heavy | DesertNomads_Musa_L2_Hit_Heavy | DesertNomads_Musa_L3_Hit_Heavy | DesertNomads_Musa_L4_Hit_Heavy | DesertNomads_Musa_L5_Hit_Heavy |
| 发射 | DesertNomads_Musa_L1_Sand | DesertNomads_Musa_L2_Sand | DesertNomads_Musa_L3_Sand | DesertNomads_Musa_L4_Sand | DesertNomads_Musa_L5_Sand |
| 主动施法 | DesertNomads_Musa_L1_Cast | DesertNomads_Musa_L2_Cast | DesertNomads_Musa_L3_Cast | DesertNomads_Musa_L4_Cast | DesertNomads_Musa_L5_Cast |
| 权杖治疗 | DesertNomads_Musa_L1_Heal | DesertNomads_Musa_L2_Heal | DesertNomads_Musa_L3_Heal | DesertNomads_Musa_L4_Heal | DesertNomads_Musa_L5_Heal |

## 8. 动画剧本

- 常态在两张待机图间以 2～3 秒随机停留交替，疲劳改为每 0.8 秒轮换垂首的两张图。移动每 0.3 秒交替接地、过步、换侧接地、收步，路径起止缓动，循环内两次 Crown_HorseHoof。结束回到对应待机。
- 杖击开始时立即接触。前推双手横持，短风痕沿杖尾向前延伸。下劈近手持杖、远手控缰，浅金弧线向杖尾收拢。两种风痕均由 Shader 绘制，随姿态镜像和前移，在 0.3 秒内淡出。木击声 impactWood_medium_000 随动作开始。砂砾在发射姿态从杖头放出 Projectile_Musa_Sand，弹射从前一目标出发。普通治疗举杖伸掌，播放 Crown_Priest_Heal_HarpUp，受疗端沿当前姿态浮起绿光与叶片，Shared_Effects_HealingImpact 保留动画时序。上述攻击姿态均沿 1.2 秒动作时钟前移，前 0.6 秒叠加放大淡出的虚影。
- 两项天生主动由 MusaCast 路由到 Cast，复用治疗的举杖图。独立 0.65 秒姿态不前移，前 0.6 秒出现淡出虚影。甘露赐福从杖头亮起青绿星光，选中地格向四邻扩开十字光纹，并播放一次 DewChimes。各受益者分别播放甘露落滴、涟漪、接触音与绿叶。涌泉首次生效时有上升光纹，前定论在中心受益者头顶亮印，挡下致命伤时显现金印并播放 Ward。分甘的光点回流至穆萨并播放 Return。
- 预知未来以金色杖光、逆转星盘和回收的双重残影配合 Rewind。避祸在后段加盾纹。圣战实际施加疲劳时才显现金色闪光并播放 Strike，封印的先知免伤时显现青金印并播放 SealChime。
- 砂砾从聚沙到飞行拖尾再到落点散沙均由 Shader 呈现。首发用 SandCast，飞沙弹射用 Ricochet，两个落点各播放一次 SandHit，第二次音量较低。
- 受击采用 1.2 秒后撤，前 0.6 秒虚影由大收小。轻击后仰收肩，重击拉缰提蹄。按受力播放 Crown_Hit_Light 或 Crown_Hit_Heavy，存活者恢复常态，死亡沿重击姿态退场并用 Crown_Death_Human。

## 9. 配置与资源索引

- Assets/Resources/Crown/Data 下的 CrownHeroCsvData、CrownFactionCsvData、CrownUnitCsvData、CrownUnitModelCsvData、CrownHeroUpgradeCsvData、CrownAttackCsvData、CrownSkillCsvData 和 CrownProjectileCsvData 对应身份、阵营、单位、模型、升级、攻防、能力及弹道。成长沿用 CrownHeroProgression，布局见 CrownPresentationData。
- 同一资源根目录的 Task/CrownSkillShareRecovery 与 Task/CrownSkillRefreshAlly 负责两项主动效果。Localization 下的 Loc_zh_CN 和 Loc_en_US 使用 CROWN_MUSA_ 系列键。
- Data/Animations 的动画 ID 见第七章。Musa_Staff 通过 CrownAnimationOverlayPresentation 播放 Musa_StaffTrail。Art/Effects 下的 Crown_MusaStaffWind 材质使用 Crown_MusaStaffTrail.shader。Art/Units/FlatFrames 下按 VisualId 分目录，Crown_Musa_L 级别前缀区分原画。Art/Heroes/Musa 及 Icons 保存选将胸像和图标，Art/Units/Avatars 的 Crown_Avatar_DesertNomads_Musa_Transparent 为独立简版全身像。
- Art/Effects/Crown_MusaBlessingSurface 引用 Crown_MusaBlessings.shader。ElementalHit/Crown_ElementalHitSurface.shader 绘制受疗光与叶片。上述九条新音效位于 Audio 目录，文件名为 Crown_Musa_ 加音效名和 .wav 扩展名。

## 10. 升级项

每项消耗 1 点，限购一次，均无前置和互斥，不授予额外技能。

| 名称 | ID | 效果 |
| --- | --- | --- |
| 引泉 | MUSA-REACH | 延长甘露赐福施放距离，保持十字范围。 |
| 涌泉 | MUSA-SPRING | 先确定伤员，再提高上限并治疗。每单位每场一次，上限增长本身不恢复生命。 |
| 分甘 | MUSA-SHARE | 同次实际受疗人数达标时，施法者恢复 SP 和生命。 |
| 前定论 | MUSA-DESTINY | 中心受疗者移动后仍能抵御致命伤。到穆萨下回合开始时解除，仍在场且受伤则再结算免费普通甘露。 |
| 远见 | MUSA-VISION | 延长预知未来施放距离。 |
| 避祸 | MUSA-SHELTER | 受术者获得临时护盾，至己方下回合开始。 |
| 圣战 | MUSA-JIHAD | 本回合下次主动命中让敌人疲劳，神话和免疫单位除外。 |
| 禁绝偶像 | MUSA-BAN | 降低预知未来的 SP 消耗。 |
| 飞沙 | MUSA-SAND | 延长砂砾射程，命中后向相邻的当前生命最低敌人弹射一次。 |
| 封印的先知 | MUSA-SEAL | 免疫魔法攻击伤害。 |
