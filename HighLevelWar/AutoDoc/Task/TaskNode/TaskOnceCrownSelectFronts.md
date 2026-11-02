## 1. 节点声明

TaskOnceCrownSelectFronts；HighLevelWar.TaskOnceCrownSelectFronts。

## 2. 节点功能

按评分依次选择战线，对已选路线的重合比例和过近支点施加配置惩罚；同分按目标标识稳定选择。保存选定路线、支持点与支点供军事决策使用。空候选成功并清空旧路线。

## 3. 字段列表

- Count，int；不可空，默认0；选择上限，非正数不选择活动目标；仅KeepAllCandidates=false时清空路线。
- Separation，int；可空，默认0；支点距离小于该值时额外施加重合惩罚，非正数不产生近距惩罚。
- OverlapPenalty，double；可空，默认0；路线重合和近距支点的扣分，正数鼓励分散，0无影响，负数鼓励重合。

- KeepAllCandidates，bool；默认false；true保留所有可达候选的完整排序，Count仅控制ActiveFrontCount，不截断战略点目录；false最多保存Count条。每次选择重写活动数量。
