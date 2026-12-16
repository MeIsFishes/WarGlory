# CrownTechnologyModifier

## 1. Task图集概览

入口图：CrownTechnologyModifier

运行配置Assets/Resources/Crown/Task/CrownTechnologyModifier.json，绑定TaskContextCrownModifier。返回匹配单位与请求种类的只读修正。 同步成功返回结果，非法输入失败或抛错。配置源为同名.task.setting，经官方转换生成json/editor.json。

## 2. 入口图与关联图

### 入口图：CrownTechnologyModifier

- json路径：Assets/Resources/Crown/Task/CrownTechnologyModifier.json。
- 驱动类型：行为树。
- 图内职责：返回匹配单位与请求种类的只读修正。
- 节点摘要：Root（BbxCommon.TaskBtRoot）→ Apply（HighLevelWar.TaskOnceCrownModifier）。
- 字段来源摘要：无节点配置字段；运行输入提供Requested与Unit。
- Blackboard来源摘要：TaskBlackboard提供Kind、Amount、SecondaryAmount、Multiplier、Count、EffectTurns、Range及通用单位身份筛选键、AttackAllTags/AttackAnyTags/AttackExcludedTags。攻击筛选只检查是否拥有符合条件的攻击，事件响应仍须再检查实际AttackId。草药学（`werewolf-herbalism`）用 UnitId 限定修女，Kind 为 `MissingHealthHealing`，Multiplier 提供按缺失生命计算的治疗倍率。
- 可能打开的关联图：无。
