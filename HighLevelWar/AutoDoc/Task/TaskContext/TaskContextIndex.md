# TaskContext 总文档

## 1. TaskContext索引

| Context文档 | Context类全名 | 是否抽象 | 用途分类 | 说明 |
| --- | --- | --- | --- | --- |
| TaskContextCrownFactionCells.md | HighLevelWar.TaskContextCrownFactionCells | 否 | 全局技能 | 承载施放玩家、指向格及只读候选集。 |
| TaskContextCrownFactionAbility.md | HighLevelWar.TaskContextCrownFactionAbility | 否 | 阵营能力 | 为起止图提供施放玩家、战局、目标及独立技能记录。 |
| TaskContextFrameAnimationEvent.md | BbxCommon.TaskContextFrameAnimationEvent | 否 | 通用动画事件 | 承载源动画、事件帧和可配置音频输出，也用于实例及提示音效，可派生业务扩展。 |
| TaskContextCrownPassive.md | HighLevelWar.TaskContextCrownPassive | 否 | 单位被动 | 单位被动参数、等级回调、战斗监听及独立移动表现输出，支持只读来源声明。 |
| TaskContextCrownIncomingDamage.md | HighLevelWar.TaskContextCrownIncomingDamage | 否 | 受击响应 | 承载攻击来源标签和本次减伤查询结果，不持有战局引用。 |
| TaskContextCrownAi.md | HighLevelWar.TaskContextCrownAi | 否 | AI规划 | 承载可见事实、发展预算、小队选择临时状态与行动候选。 |
| TaskContextCrownBuff.md | HighLevelWar.TaskContextCrownBuff | 否 | 战斗Buff | 承载技能、攻击、治疗、创建时和创建后、移动完成和所属回合事件及其同步效果。 |
| TaskContextCrownUnit.md | HighLevelWar.TaskContextCrownUnit | 否 | 战棋单位AI | 借用单位与战略输入，保存本次合规候选及选择索引 |
| TaskContextCrownAttack.md | HighLevelWar.TaskContextCrownAttack | 否 | 战斗结算 | 同步攻击组、受击对象去重及死亡值快照。 |

| TaskContextCrownTechnology.md | HighLevelWar.TaskContextCrownTechnology | 否 | 永久效果 | 承载属性描述、登记、出生、恢复及 AI 开局永久效果。 |
| TaskContextCrownTagEffect.md | HighLevelWar.TaskContextCrownTagEffect | 否 | 标签效果 | 承载一次标签派生能力重建结果。 |
| TaskContextCrownAnimation.md | HighLevelWar.TaskContextCrownAnimation | 否 | 动画筛选 | 承载重攻击、重受击及移动状态；致死按重受击筛选。 |
| TaskContextCrownVillageIncome.md | HighLevelWar.TaskContextCrownVillageIncome | 否 | 村庄经济 | 承载单村庄本次两种产出与预览标识。 |

| TaskContextCrownGlobalIncome.md | HighLevelWar.TaskContextCrownGlobalIncome | 否 | 玩家经济 | 承载玩家本次全局收入增量。 |
| TaskContextCrownModifier.md | HighLevelWar.TaskContextCrownModifier | 否 | 修正查询 | 承载目标、种类及只读查询结果。 |

| TaskContextCrownAnimationEvent.md | HighLevelWar.TaskContextCrownAnimationEvent | 否 | 动画事件 | 承载区域炸裂、主体、互动方、候选帧范围及选择输出、事件帧/音频出口、发射布局与朝向、投射物与位移、虚影、独立特效样式。 |
| `TaskContextCrownAttributeSourceSet.md` | `HighLevelWar.TaskContextCrownAttributeSourceSet` | 否 | 属性来源 | 承载一次玩家命名空间与完整属性来源集合替换输入。 |
| TaskContextCrownSkill.md | HighLevelWar.TaskContextCrownSkill | 否 | 单位技能 | 承载技能施放格查询、区域或确定性链目标、足迹值快照、效果输入与同步回调。 |
| TaskContextCrownUnitModel.md | HighLevelWar.TaskContextCrownUnitModel | 否 | 模型条件 | 只读单位与军队事实及独立候选条件黑板。 |
| TaskContextCrownSummon.md | HighLevelWar.TaskContextCrownSummon | 否 | 召唤行为 | 每次回合行动的召唤物、攻击档案与临时目标。 |
| TaskContextCrownAttackBuild.md | HighLevelWar.TaskContextCrownAttackBuild | 否 | 攻击构建 | 借用并注册统一攻击数据，纯构建后解除引用。 |
| TaskContextCrownChannelAnimation.md | HighLevelWar.TaskContextCrownChannelAnimation | 否 | 持续施法表现 | 承载施法者、已准备双姿态及当前帧输出。 |
