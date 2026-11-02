# TaskOnceCrownDevelopmentWeight

## 1. 节点声明
TaskOnceCrownDevelopmentWeight；HighLevelWar.TaskOnceCrownDevelopmentWeight。

## 2. 节点功能
修改当前发展目标的预算权重，不更换目标、不推进回合、不提交订单。有效操作成功，未知操作失败。

## 3. 字段列表
- Operation，ECrownDevelopmentWeight；不可空，默认Add；Add增加Amount，Set设置为Amount，WaitingTurns增加Amount乘目标已等待的己方回合数，ClampMaximum限制当前权重不超过Amount。
- Amount，int；不可空，默认0；有符号调整值。Add或WaitingTurns的负值降低权重，零不增加；Set零清权重，ClampMaximum零将正权重限制至零。计算以长整数累计并限制至整数范围，最终预算另行限定百分比范围。
