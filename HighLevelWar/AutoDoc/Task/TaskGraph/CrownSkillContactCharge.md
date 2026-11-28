# 碾压冲锋 Task 图集

## 1. Task图集概览

入口图：CrownSkillContactChargeCells / CrownSkillContactCharge

两张入口图均在 Assets/Resources/Crown/Task/，绑定 TaskContextCrownSkill。范围阶段提供可见方向和路线，效果阶段按实际占位结算交锋。费用、攻击行动和死亡回收由统一技能入口处理。

## 2. 入口图与关联图

### 入口图：CrownSkillContactChargeCells

- JSON 路径为 `Assets/Resources/Crown/Task/CrownSkillContactChargeCells.json`。
- 行为树 Root → Directions（TaskOnceCrownScanDirections）。
- 图内固定 ScanTaskKey 为 CrownSkillContactChargeScan，输出前缀为 ContactCharge。范围黑板由技能配置注入 Range。
- 关联图按正交候选方向进行通行扫描。

### 入口图：CrownSkillContactCharge

- JSON 路径为 `Assets/Resources/Crown/Task/CrownSkillContactCharge.json`。
- 行为树 Root → Execute（TaskOnceCrownSkillContactCharge），同步提交冲锋和接触交锋。
- 无节点字段。技能效果黑板提供 Range。位移通过模型的 `CrushingCharge` 动作组播放四帧循环。每次接触建立共享撞击时间，双方依各自可用攻击提交同一批反馈，冲锋者死亡时结束扫描和位移。

### 关联图：CrownSkillContactChargeScan

- JSON 路径为 `Assets/Resources/Crown/Task/CrownSkillContactChargeScan.json`。
- 行为树 Root → Scan（TaskOnceCrownScan）。
- Range 来自范围黑板。RespectPassability 开启，StopOnUnits 关闭，输出前缀为 ContactCharge。
- 扫描仅写路线事实，由方向入口消费。
