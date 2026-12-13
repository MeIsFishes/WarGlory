# 单位配置入口

## 配置源

| 内容 | 当前配置/解析器 | 核对重点 |
| --- | --- | --- |
| 单位 | `Assets/Resources/Crown/Data/CrownUnitCsvData.csv`；`Assets/Scripts/HighLevelWar/Config/Csv/CrownUnitCsvData.cs` | Id、DisplayName、DescriptionKey、PortraitKey、AvatarKey、Tags、AttackIds、移动/占格及当前必填属性；每行AvatarKey是简版头像（含英雄），PortraitKey仍用于模型，英雄招募头像另在英雄表PortraitKey |
| AI | `Assets/Resources/Crown/AI/` 下角色入口与关联 JSON | 角色兵种名单、编制、战术参数与行为图；战术 `Behaviors` 保存默认行为、赶路与赶路后攻击图，单位属性 CSV 不再保存 AI 入口 |
| 攻击 | `Assets/Resources/Crown/Data/CrownAttackCsvData.csv`；`Assets/Scripts/HighLevelWar/Config/Csv/CrownAttackCsvData.cs` | 攻击Id、目标/伤害分类、BuildTask/BuildBlackboard、AnimationGroupId及真实载荷字段 |
| 模型 | `Assets/Resources/Crown/Data/CrownUnitModelCsvData.csv`；`Assets/Scripts/HighLevelWar/Config/Csv/CrownUnitModelCsvData.cs` | UnitId、VisualId、预览、条件、优先级和动作映射 |

AttackIds顺序保留，攻击Id、组Id与VisualId不混用；IMP-BOW可参照多攻击模式，但不代表所有新单位都需副攻击。阵营/招募核对CrownFactionCsvData及真实消费单位ID的配置；英雄、召唤物或特殊AI仅补其需要的关联。

## 模型选择与动作路由

- 每单位仅一条Priority=0默认行，不配ConditionTask；其他行按条件选择最高Priority，最高匹配同优先级报歧义。
- VisualId须有CrownPresentationData布局；IdleGroup、MoveGroup、HitGroup及ActionGroups均有真实动画。致死直接选择HitGroup的重受击候选。
- ActionGroups用分号分隔`请求组=实际组`，覆盖所有攻击/技能请求；MoveGroup必须解析为Move类型的两不同图片，每帧及默认时长均为0.6秒，不允许指向Idle。移动展示速度统一取InfantryMoveSpeed。
- 英雄等级条件的额外输入见[英雄外形](../edit-hero/appearances.md)。
- 移动专属外观由自身被动Task监听移动表现起止启用，模型表MoveVisualId与MoveGroup保持唯一外观配置；运行时读取CrownAnimationRules.Movement/CrownUnitModelRules.MovementPoses，不在Controller检测升级。结束撤回当前操作输出并恢复当前等级身体；MovePresentation与战斗结算消息分离。大篷车使用四张完整车体姿态，车轮相位连续推进，车架/轮缘/轮心保持。
- 持续施法读取技能的ChannelTask和ChannelAnimationGroup，后者通过ActionGroups映射到该级SkillAction双姿态；Task维护切帧时钟，模型不再单设持续施法组字段。施工使用Construction请求组，各级只保留举锤、落锤两张完整图。

链路：攻击配置经当前模型动作映射选择符合条件的动画。

关键代码入口：

- `Assets/Scripts/HighLevelWar/Gameplay/CrownAttackProfile.cs`。
- `Assets/Scripts/HighLevelWar/Config/Csv/CrownUnitModelCsvData.cs`的Group。
- `Assets/Scripts/HighLevelWar/Gameplay/CrownAnimationRules.cs`的Select。

## 正式动画配置入口

动画事实源是`Assets/Scripts/HighLevelWar/Config/ScriptableObject/CrownAnimationData.cs`，资产在`Assets/Resources/Crown/Data/Animations/`；Id、GroupId、VisualId、ConditionTask、Kind、Script、Sequence和ActionSettings按当前Validate核对，Script对应文档演出摘要。姿态、时钟与验收规则只维护在[单位动画规范](animation-quality.md)。

配置Idle双帧；Move使用四张不同图片且各0.3秒；飞行外观可按顺序复用本外观的两张待机姿态且各0.6秒，沿既有表现时钟采样，不配置距离模式或程序摇晃；每个攻击候选单帧、零时刻命中或释放，通过同一模式组内的ConditionTask筛选；Hit分别配置轻重条件，致死输入直接视为重受击并复用同一配置、图片及声音事件。双待机、移动和致死渐隐沿共用控制器生命周期。攻击与Hit的视觉位移和虚影必须由正式资产PresentationTaskKey及PresentationTaskParameters配置，复用TaskOnceCrownAnimationMotion/Echo，控制器只采样；不在各单位脚本复制规则或自动补默认效果。

链路：完整 PNG 经通用精度/导入工具进入 Resources，正式动画参数直接维护在 `.asset`，再沿原资源与 FrameAnimation 流程加载。

关键代码入口：

- `Assets/Scripts/HighLevelWar/Editor/CrownAnimationResolutionAssets.cs`的ImportSprite与精度导出。
- `Assets/Scripts/HighLevelWar/Config/ScriptableObject/CrownAnimationData.cs`的Validate。

候选、配准、时长、事件和动作设置均由正式资产保存；不要新建角色专属 Editor 生成脚本、动画 CSV 或导入清单作为第二配置源。原图目录、共用图片与重导出规则见[动画精度](../animation-resolution/SKILL.md)。模型目录验证入口为`Assets/Scripts/HighLevelWar/Editor/CrownUnitModelAssets.cs`的Validate。

带弹道投射物的正式Action通过ActionSettings.ProjectileTaskKey与ProjectileTaskParameters接入独立投射物图；当前复用CrownProjectileStyle和TaskContextCrownAnimationEvent，参考[投射物图集](../../../../AutoDoc/Task/TaskGraph/CrownProjectilePresentation.md)。动画仅提供发射帧及配准，Task提交样式和可选端点弹道解，原飞行系统负责生命周期及抵达，不用动画时长缩放弹道速度。

## 参考图与风格

- `Assets/Resources/Crown/Art/Heroes/Elliott/Crown_Elliott_Level1.png`：剑盾人形、全身轮廓、武器与装备比例。
- `Assets/Resources/Crown/Art/Heroes/Elliott/Crown_Elliott_Portrait.png`：独立头肩胸像、深轮廓和简化块面。
- 风格与主体分类以`AutoDoc/Art/Modules/units/units.md`及`AutoDoc/Art/Style/art-style-overview.md`为准，选择结构相近参照，不复制其他单位身份或强制套用剑盾造型。

