# TaskOnceCrownDevelopmentGoal

## 1. 节点声明
TaskOnceCrownDevelopmentGoal；HighLevelWar.TaskOnceCrownDevelopmentGoal。

## 2. 节点功能
选择一个未完成的发展终点并计算未付款成本；缺钱或受威胁不会使目标失败，优先顺序由选择器决定。科技终点包含必要的升本前置；升本终点可指定先研究的科技。已付款订单不重复计费，目标身份不变时保留等待起始回合。完成或非法目标失败，不提交订单。

## 3. 字段列表
- TargetTier，int；条件可空，默认0；升本模式必填且须高于当前等级、不超过角色上限与支持等级；科技模式必须为0。
- TechnologyId，string；条件可空，默认null；非空表示科技终点，须为本阵营非占位科技；空表示升本模式。
- PrerequisiteTechnology，string；可空，默认null；仅升本模式允许，非空表示先研究这一项再升级；必须为当前等级可研究的本阵营科技，空表示没有额外研究前置。
- Weight，int；不可空，默认0；初始发展权重，后续权重节点可调整；最终预算限制为有效百分比区间，零及负值最终不预留资源。
