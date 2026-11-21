# TaskOnceCrownSkillAnimation

## 1. 节点声明

TaskOnceCrownSkillAnimation；HighLevelWar.TaskOnceCrownSkillAnimation。

## 2. 节点功能

施放资格和目标合法时，请求施法者自身的指定技能动画，成功提交即结束；不等待播放、不标记技能实际生效，不修改属性、SP、冷却或攻击行动。图中后续效果节点负责实际生效，表现事件队列按提交顺序播放。资格失败返回失败且不提交动画；不提供任意后继节点失败时的事件回滚。

## 3. 字段列表

- `AnimationGroup`，string，施法者模型的动画请求组；不可空，默认null，空白时报配置错误。正式动画配置决定姿态、时长与独立特效，节点回收时清空引用。
