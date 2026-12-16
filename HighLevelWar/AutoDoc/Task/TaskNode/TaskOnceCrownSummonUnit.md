# TaskOnceCrownSummonUnit

## 1. 节点声明

TaskOnceCrownSummonUnit；HighLevelWar.TaskOnceCrownSummonUnit。

## 2. 节点功能

读取技能的零工期受控或自动召唤定义，重新查询本次技能范围及完整空间合法性，再将统一记录格还原为单位左下占地锚点并调用正式生成入口，登记到期回收和表现事件；实际生成成功才设置Resolved。费用、冷却与行动不在节点重复扣除。绑定TaskContextCrownSkill，借用本次上下文，不保存长期引用。

## 3. 字段列表

无可配置字段。
