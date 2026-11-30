# TaskOnceCrownQueueImpact

## 1. 节点声明

HighLevelWar.TaskOnceCrownQueueImpact，继承 TaskOnceBase。

## 2. 节点功能

命中效果实际触发时，把表现图登记到本次命中记录。

## 3. 字段列表

PresentationTask（string），来自技能黑板的表现图 key；图绑定 TaskContextCrownAnimationEvent。只接受本次回调的 EffectTriggered，数值预测不产生表现请求。
