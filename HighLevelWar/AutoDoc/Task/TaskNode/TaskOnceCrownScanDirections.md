# TaskOnceCrownScanDirections

## 1. 节点声明

TaskOnceCrownScanDirections；HighLevelWar.TaskOnceCrownScanDirections。

## 2. 节点功能

枚举可见正交相邻方向格，调用共享扫描子图过滤路线并生成悬停提示。自身不定义地形或单位停止条件。执行期间借用Context.Cell和ScanPreview，结束即恢复；最终再扫描原选格，保留该方向的黑板事实。查询不写战局、不抽随机；无合法候选写Problem，不设置Resolved。可按配置将扫描的敌军命中方向输出为通用AI候选名单。

## 3. 字段列表

- ScanTaskKey，string，只读扫描子图；不可空，默认null，须与TaskContextCrownSkill兼容；子图失败时报错。
- OutputPrefix，string，读取扫描结果的前缀；不可空，默认null，须与子图一致。
- MinDistance，double，最小有效碰撞距离；可空，默认1，非负有限，零允许原点结果，负数报错。
- AiRequireEnemy，bool，可空，默认false；false不额外限制AI，true将HitEnemy为正的方向放入AiCells并启用FilterAiCells。不会影响玩家候选集合。
- ProblemLocKey，string，无合法路线的提示键；可空，默认CROWN_SKILL_INVALID_TARGET，冲锋图配置专用提示；未配置到有效本地化时沿原本地化行为。
