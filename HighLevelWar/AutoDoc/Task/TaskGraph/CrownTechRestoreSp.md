# 治疗恢复SP科技图集

## 1. Task图集概览

入口图：CrownTechRestoreSp

配置位于 `Assets/Resources/Crown/Task/CrownTechRestoreSp.json`，绑定 `HighLevelWar.TaskContextCrownBuff`。治疗完成后恢复主目标SP，仅拥有技能的存活目标受益，恢复不超过上限；实际增加生成SP恢复表现事件。错误事件或缺少目标失败，无可恢复量成功但不生成虚假反馈。

## 2. 入口图与关联图

### 入口图：CrownTechRestoreSp

- json路径：`Assets/Resources/Crown/Task/CrownTechRestoreSp.json`。
- 驱动类型：行为树。
- 图内职责：治疗回调恢复SP。
- 节点摘要：Root（TaskBtRoot）→ Restore（TaskOnceCrownTechnologyEffect）。
- 字段来源摘要：Operation ← Value.RestoreSp。
- Blackboard来源摘要：科技CSV的republic-justification行TaskBlackboard注入SpRestored（Int，恢复量）；UnitId及Kind/Amount提供对应目标筛选和治疗能力查询。
- 可能打开的关联图：无。
