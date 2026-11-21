# TaskOnceCrownLifeDrain

## 1. 节点声明

TaskOnceCrownLifeDrain；HighLevelWar.TaskOnceCrownLifeDrain。

## 2. 节点功能

在 TaskContextCrownSkill 中同步发起单位到单位的生命汲取，成功设置 Resolved。后续由 Channel 规则按回合驱动。

## 3. 字段列表

无自定义图字段。Duration 和 BreakDistance 由效果黑板提供；同一效果黑板的 DrainAmount、GrowthInterval、GrowthCap 由权威状态在结算时读取。
