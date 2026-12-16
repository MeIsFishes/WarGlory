# TaskOnceCrownPassiveRandomAlly

## 1. 节点声明

`HighLevelWar.TaskOnceCrownPassiveRandomAlly`

## 2. 节点功能

允许按所属科技调整配对效果的治疗上下限和攻击倍率。

从周围存活友军中随机选择一个单位，可优先伤员，随后给予治疗或限时属性。按实际选中的友军播放可选的投送表现。

## 3. 字段列表

`InputPrefix` 指定黑板键前缀。带此前缀的参数包括 `Radius`、`HealingMin`、`HealingMax`、`DurationOwnTurns`、`PreferWounded` 及共用属性字段。

带前缀的 Delivery 是可选字符串。Apple 对应苹果，Banana 对应香蕉。省略时不追加投送事件。没有可治疗的伤员时跳过苹果。
