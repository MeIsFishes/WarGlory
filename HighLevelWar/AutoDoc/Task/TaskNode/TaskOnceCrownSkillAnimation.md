# TaskOnceCrownSkillAnimation

## 1. 节点声明

TaskOnceCrownSkillAnimation；HighLevelWar.TaskOnceCrownSkillAnimation。

## 2. 节点功能

施放资格和目标合法时，请求施法者自身的指定姿态动画或独立叠层，成功提交即结束；不等待播放、不标记技能实际生效，不修改属性、SP、冷却或攻击行动。图中后续效果节点负责实际生效，表现事件队列按提交顺序播放。资格失败返回失败且不提交动画；不提供任意后继节点失败时的事件回滚。

## 3. 字段列表

- `AnimationGroup`，string，姿态模式读取施法者模型的动画请求组，叠层模式读取单位叠层动画 ID。不可空，默认 null，空白时报配置错误。
- `UnitOverlay`，bool，可空，默认 false。false 提交技能姿态事件，true 提交施法者叠层事件并保持人物当前姿态。原表现队列按动画跨度串行播放。
