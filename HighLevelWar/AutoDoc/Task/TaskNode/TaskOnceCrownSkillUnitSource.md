# TaskOnceCrownSkillUnitSource

## 1. 节点声明

`HighLevelWar.TaskOnceCrownSkillUnitSource`

## 2. 节点功能

添加、替换或撤销施法者的属性来源，支持延至后续己方回合执行。可随技能动作播放摆摊表现。

## 3. 字段列表

无图字段。黑板 `SourceId` 为必填标识，`Remove` 决定移除，`DelayOwnTurns` 为非负延时，其余属性复用 `CrownTaskInputs.Source`。

配置技能动作时，可选字符串 Delivery 设为 Stall 表示落桌，省略时保留原技能动作。
