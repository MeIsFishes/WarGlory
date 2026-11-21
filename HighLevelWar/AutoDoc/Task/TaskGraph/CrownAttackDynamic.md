# 动态伤害攻击构建图集

## 1. Task图集概览

入口图为CrownAttackDynamicRanged及CrownAttackDynamicMelee，均在Assets/Resources/Crown/Task/下保存同名task.setting、json与editor.json，绑定TaskContextCrownAttackBuild。当前由罗宾汉普通长弓、佩剑和技能载荷的攻击CSV BuildTask选择；只构建攻击数据，伤害仍交给原攻击组处理。

## 2. 入口图与关联图

### 入口图：CrownAttackDynamicRanged

- json路径：Assets/Resources/Crown/Task/CrownAttackDynamicRanged.json；行为树。
- 结构：Root → Sequence → TaskOnceCrownAttackBuild、TaskOnceCrownAttackFactor、TaskOnceCrownAttackSourceFactors、TaskOnceCrownAttackDynamicDamage；每个节点只有一条入线，无关联图。
- 节点摘要：基础物理伤害及护甲 → 持盾目标远程劣势 → 有效来源因素 → 目标生命、最终优势与反击条件加伤。
- 字段来源摘要：各节点Data来自Context.AttackData；持盾劣势的Kind、Amount、TargetAllTags及说明键为固定值；末节点MissingHealthStepPercent及MissingHealthDamagePercent读取同名黑板字段。
- Blackboard来源摘要：CrownAttackCsvData.BuildBlackboard独立注入缺血阶梯参数；未配置时为零关闭。单位投影通过Changes来源保存动态伤害属性，目标当前生命、最高生命及Counter由攻击数据提供。

### 入口图：CrownAttackDynamicMelee

- json路径：Assets/Resources/Crown/Task/CrownAttackDynamicMelee.json；行为树。
- 结构：Root → Sequence → Build（TaskOnceCrownAttackBuild）、Sources（TaskOnceCrownAttackSourceFactors）、DynamicDamage（TaskOnceCrownAttackDynamicDamage）。
- 节点摘要：基础物理近战构建 → 来源优劣势 → 动态加伤，不声明远程持盾劣势，无关联图。
- 字段来源摘要：Data来自Context.AttackData，基础说明键为固定值，末节点两项缺血参数来自同名Blackboard。
- Blackboard来源摘要：同上，省略缺血参数不启用阶梯缩放；首次近战反击加伤必须同时满足Counter、Melee标签及未消费的所属回合计数。
