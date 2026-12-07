# CrownTechCaptureSpawn

## 1. Task图集概览

入口图：CrownTechCaptureSpawn

配置位于 Assets/Resources/Crown/Task/CrownTechCaptureSpawn.json，绑定 TaskContextCrownBuff。游牧扩张读取已易主据点，先找合法空位，再从可部署候选中随机生成单位。候选为空时正常结束。

## 2. 入口图与关联图

### 入口图：CrownTechCaptureSpawn

- json 路径 `Assets/Resources/Crown/Task/CrownTechCaptureSpawn.json`。
- 驱动类型为行为树。
- 节点摘要为 Root → TaskOnceCrownTechnologyEffect。
- 字段来源为 Operation 为 CaptureSpawn。
- 运行输入由下列配置提供。SpawnUnitIds 来自科技 CSV，Settlement 来自 SettlementCaptured。
- 同步结束，无关联图。
