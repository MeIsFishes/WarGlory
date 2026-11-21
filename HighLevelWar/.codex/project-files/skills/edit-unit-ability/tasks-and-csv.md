# 技能CSV与主动Task

## 配置源与字段

技能独立配置于`Assets/Resources/Crown/Data/CrownSkillCsvData.csv`，约束见`Assets/Scripts/HighLevelWar/Config/Csv/CrownSkillCsvData.cs`；单位/攻击关联归[单位配置](../edit-unit/implementation.md)。

| 字段 | 含义与约束 |
| --- | --- |
| Id / NameKey / DescriptionKey / IconKey | 唯一身份、双语键与资源键；普通技能图源在Assets/Resources/Crown/Art/Skills/，升级/科技共享图沿原位置 |
| IconUv | 可选归一化x;y;width;height，空值全图；按Sprite区域计算，只移除留边，不裁主体；不假定其他显示入口共享此裁剪 |
| Activation | Active或Passive，空值沿用Active |
| LevelChangedTask | 被动可选同步等级变化入口，使用同一PassiveBlackboard与TaskContextCrownPassive；主动不得配置；按当前等级重算并替换来源，不拆装其他监听 |
| PassiveTask / PassiveBlackboard | 被动唯一初始化入口和参数，详见[被动](passives-and-unlocks.md)；不同时配置主动字段 |
| CastCellTask / CastCellBlackboard | 主动只读施放格入口与参数，必须有图 |
| CastConditionTask / CastConditionBlackboard | 可选的同步只读施放资格图及独立参数；图失败时拒绝施放 |
| CastMode | Default 沿施放格图选择目标；Self 直接以施法者为目标；SelfCell 直接以其所在格为目标 |
| SkillType / AttackId | Attack、Heal或Other；前两类需相应载荷，Other不得配AttackId/TargetTask |
| TargetTask / TargetBlackboard | 攻击/治疗可选目标筛选；空值走既有单目标逻辑 |
| EffectTask / EffectBlackboard | 同步实际效果图及独立黑板，必须有图 |
| SpCost / Cooldown / UsesAttackAction | 非负费用、按所属回合的冷却、是否占攻击行动 |
| RequiredBuff | 使用所需Buff，如reload的AttackBlocked，不是解锁机制 |
| AnimationGroup / SummonId / SpCostModifier / CancelChannel | 动画、施工/引导、费用修正等真实节点输入，不能只填字符串而无消费方 |
| ChannelTask / ChannelAnimationGroup | 持续施法Task及双姿态请求组，必须同时填写或同时留空；施工技能必填，被动技能禁止配置。请求组由当前模型ActionGroups映射，不与即时AnimationGroup混用 |

AttackId须匹配现有载荷选择；专用载荷核对SkillOnly，按普通攻击缩放核对DamageSourceAttackId/DamageMultiplier。含参数描述沿CrownTechnologyText解析，不复制可调数值。

## 主动阶段

各阶段绑定TaskContextCrownSkill，分别注入自己的黑板。

| 职责 | 参照图/节点 | 必要语义 |
| --- | --- | --- |
| 条件 | CrownSkillRequireWounded / CrownSkillRequireSpentAction / CrownSkillFindUnits | 独立判定施放资格；范围预览可以单独运行 |
| 范围 | CrownSkillCastCells / TaskOnceCrownSkillCells | TargetType、MinRange、Range、AreaRadius、GridColor；只读、不抽随机 |
| 目标 | CrownSkillAreaTargets / TaskOnceCrownSkillTargets | 正式执行抽样，不能放进范围预览 |
| 效果 | CrownSkillCatapult / TaskOnceCrownSkillAttack；CrownSkillReload / TaskOnceCrownSkillRemoveBuff | 复用既有结算；成功设置Resolved，不重复扣费 |
| 同步局部回调 | CrownSkillFlyingHammer | 用EffectBlackboard参数处理本次DeathsSettled；订阅随图回收，不跨回合持有 |

链路：主动技能经范围、目标及效果图完成施放，并统一结算消耗与冷却。

关键代码入口：

- `Assets/Scripts/HighLevelWar/Gameplay/CrownSkillRules.cs`的QueryCells / Execute / AiAction。
- `Assets/Scripts/HighLevelWar/Gameplay/TaskContextCrownSkill.cs`。
- `Assets/Scripts/HighLevelWar/Gameplay/TaskContextCrownBuff.cs`的TaskOnceCrownListenCombatEvent。

阶段图须通过TaskApi.ValidateImmediateDefinition，不能使用跨帧等待；AI不保证自动使用新增Other技能。动画路由及检查归[单位](../edit-unit/SKILL.md)。

角色动作保持单姿态时，动态特效仍独立采样。主体叠层通过正式动画的PresentationTaskKey/PresentationTaskParameters配置CrownAnimationOverlayPresentation的动画、延迟、速度与透明度；治疗继续走攻击的目标Impact动画，不在即时效果图加入等待或重复播放。资源、跨度、暂停及清理沿原表现事件生命周期。

持续施工的即时效果仅登记含SkillId的单位持续施法状态；跨回合动画沿ChannelTask独立挂载到施法者，以TaskContextCrownChannelAnimation运行。当前CrownChannelAnimation图用FrameInterval控制举锤、落锤轮换；姿态为无事件、无投射物、无程序效果的SkillAction双帧。暂停和交战遮挡停止时间推进；取消、完成、死亡、换次施法及战局回收释放图、Context与资源。UI只显示Task输出，不启动另一份图。入口与生命周期见[持续施法图集](../../../../AutoDoc/Task/TaskGraph/CrownChannelAnimation.md)。
