# TaskOnceCrownAiScoreLog

## 1. 节点声明

类名：TaskOnceCrownAiScoreLog。全名：HighLevelWar.TaskOnceCrownAiScoreLog。

## 2. 节点功能

记录当前评分因素的实际增减、本地化说明与数值参数快照。放在每个因素的数值变更之后；不依赖行为树内部监听。缺少候选评分作用域、因素标识或本地化键报错，记录成功后返回成功。

## 3. 字段列表

- `ScoreKey`，`string`，当前累计分数名称；不可空，默认 null。
- `FactorId`，`string`，因素稳定标识；不可空，默认 null，空白无效。
- `LocKey`，`string`，因素说明的多语言标识；不可空，默认 null，空白无效。
- `ArgumentKeys`，`string`，说明所需数值参数名称，以分号分隔；可空，默认 null，空值表示无需参数。
