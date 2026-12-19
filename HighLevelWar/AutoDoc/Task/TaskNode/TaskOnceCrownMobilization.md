# TaskOnceCrownMobilization

## 1. 节点声明
HighLevelWar.TaskOnceCrownMobilization，TaskOnceBase，绑定 TaskContextCrownAi。

## 2. 节点功能

已停用，仅供读取旧自定义图。执行返回 Failed，不计算候选，不写入编成或黑板。

## 3. 字段列表

PointScoreTask（string）、Temperature 和 MinimumScore（double）、MaximumAssemblyTurns 和 ObservationRadius（int）均为可空的历史序列化字段。缺省字符串为空，数值为零。节点忽略全部取值。
