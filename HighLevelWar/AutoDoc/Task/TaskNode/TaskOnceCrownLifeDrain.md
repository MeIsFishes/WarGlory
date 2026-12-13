# TaskOnceCrownLifeDrain

## 1. 节点声明

TaskOnceCrownLifeDrain；HighLevelWar.TaskOnceCrownLifeDrain。

## 2. 节点功能

在 TaskContextCrownSkill 中同步发起单位到单位的生命汲取，成功设置 Resolved。后续由 Channel 规则按回合驱动。

## 3. 字段列表

无自定义图字段。Duration 和 BreakDistance 由效果黑板提供；DrainAmount 指定单次基础汲取量，GrowthInterval 指定每提高 1 点所需的个人敌军击杀数，GrowthCap 指定永久加成上限。
