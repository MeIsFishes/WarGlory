# 被动与所有权

## 被动定义

在技能CSV配置Activation=Passive、一个PassiveTask和PassiveBlackboard，身份/图标/说明字段照常，主动范围/目标/效果、攻击、消耗、冷却及主动动画字段留空。

| 模式 | 图与节点 | 语义 |
| --- | --- | --- |
| 一次性参数注册 | CrownPassiveAttributes / TaskOnceCrownPassiveAttributes | 用Changes、RollRules、IncomingRollRules及标准筛选登记skill:<id>单位来源；Succeeded后图回收，技能去重记录保留 |
| 单位监听 | CrownPassiveBattleExample / TaskCrownPassiveListener | Event与EffectTask指定事件及同步效果；入口TaskContextCrownPassive保持Running，回调TaskContextCrownBuff借用本次事件 |
| 移动外观监听 | CrownPassiveMovementModel / TaskCrownMovementModel | 沿同一单位被动作用域监听独立移动表现通道，按当前操作启用模型表的移动外观；不借用战斗Buff事件，不轮询 |

参照一次性配置：

```text
Id = technology-republic-armor-shred
Activation = Passive
PassiveTask = CrownPassiveAttributes
PassiveBlackboard = UnitId,String,REP-HAM;RollRules,String,REP-HAM-PRIMARY:Armored|ShieldBearer:::1:0
```

数值仅为当前参照。RollRules六段为`AttackIds:TargetAnyTags:TargetAllTags:TargetExcludedTags:Advantage:Disadvantage`，多规则用`/`，集合用`|`，Any多身份只贡献一次；Changes用既有属性来源语法，不为未消费字段编造效果。监听参照elliott-battle-example，EffectTask=CrownKillAura，奖励与升级修正键来自PassiveBlackboard。

等级相关属性被动仍复用CrownPassiveAttributes，通过LevelChangedTask配置在每次升级时同步重算；GrowthChanges、UpgradeChanges、IntervalChanges与ThresholdChanges均按当前等级生成完整来源，不逐次累积历史值。普通英雄的英雄之路与英雄坚韧、格里兹克的技巧纯熟、卡尔护甲沿同一回调，百分比统一作用于基础值加所有固定加成。

## 生命周期与展示约束

- TaskApi.AttachTask的allowCompleted=true允许一次性成功返回null，表示图已回收而非技能未拥有；默认false要求Running。两类入口都不驱动按时等待或每帧轮询。
- 技能身份和已登记单位来源保存/复制；监听对象不序列化，首次正式事件前重建；来源重挂按相同skill:Id替换。重复Grant不重置冷却或重复监听，回池解除挂载，事件引用不跨回调。
- 移动外观监听在移动开始前重建，晚授予同步当前操作；停止/取消只撤回同一移动输出，快照和单位回收清理。WILL-CARAVAN通过既有Attributes/CrownTechnologyApply授予will-caravan，移动类型与属性仍由原升级配置决定。
- Describe只返回来源，不能改单位或订阅事件；预览不得重复初始化数值。TaskOnceCrownAttackSourceFactors将skill:映射NameKey，属性/攻击预览消费真实因素，不只显示图标。
- 被动图标可悬停，不能点击、选中、查询施放格或进入AI主动候选，不产生主动SP资格。

链路：单位获得被动后一次性注册参数或持有事件监听，相关状态随单位保存与清理。

关键代码入口：

- `Assets/Scripts/HighLevelWar/Gameplay/CrownSkillRules.cs`的Grant / DispatchPassives。
- `Assets/Scripts/HighLevelWar/Gameplay/TaskContextCrownPassive.cs`。
- `Assets/Scripts/BbxCommon/Api/TaskApi.cs`的AttachTask / DetachTask。

## 获得方式

| 来源 | 唯一配置说明 |
| --- | --- |
| 天生拥有 | 单位CSV的SkillIds，参照elliott-battle-example；未解锁技能不提前写入 |
| 科技完成及以后出生 | [科技配置](../edit-technology/configuration-and-tasks.md#挂载可见被动)，包括筛选、SkillId和复合效果职责 |
| 英雄购买/预设升级 | [英雄升级](../edit-hero/upgrades.md)，包括Attributes声明契约及重复来源限制 |
| 其他永久授予 | 在权威结算确认条件后调用Grant，结果保存于单位技能集合 |

链路：其他授予来源在权威结算确认条件后，将技能所有权登记到指定单位。

关键代码入口：`Assets/Scripts/HighLevelWar/Gameplay/CrownSkillRules.cs`的Grant。

Grant只处理永久授予和去重；装备撤销/来源追踪不是现成的任意解锁字段，RequiredBuff和隐藏按钮也不能代替所有权。普通属性/科技响应归[科技职责](../edit-technology/SKILL.md#效果归属)，英雄奖励归英雄升级；临时状态沿原Buff，不把所有能力都新增成技能行。

身份来源可用AddedTags；CrownTagEffectCsvData与TaskContextCrownTagEffect只派生现有标签标志，不能代替任意事件被动。

专项回归参照`Assets/Scripts/HighLevelWar/Editor/CrownTechPassiveVerification.cs`及`Assets/Scripts/HighLevelWar/Editor/CrownPassiveSkillVerification.cs`。
