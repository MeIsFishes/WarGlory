## 1. 节点声明

TaskOnceCrownAnimationFrame；HighLevelWar.TaskOnceCrownAnimationFrame。

## 2. 节点功能

为当前动画主体提交一张候选帧并同步成功；重复提交、缺少动画或索引越界报错。可同时提交持帧时间，非末击和末击可分别配置。结果仅包含索引和时间，供本次表现缓存复用，不持有 UI、不自行随机。

## 3. 字段列表

- `Frame`，`int`，当前主体候选帧索引；不可空，默认0表示首帧；须在当前动画帧列表范围内。

- `HoldSeconds`，`float`，可空，默认0；正有限值指定本击保持时间，零使用FinalHoldSeconds。
- `FinalHoldSeconds`，`float`，可空，默认0；HoldSeconds为零时提供末击保持，零保留原姿态时长；有效输出不得为负数或非有限值。
