# 据点全军加成

## 1. 核心数据来源

### 1.1 Component

建筑状态保存拥有者与已完成的建设阶段。军队的属性来源按建筑和路线区分，同一玩家控制的多座建筑可同时提供效果。

### 1.2 Csv和ScriptableObject配置项

地图目录中的建设阶段以 `Effects` 指定属性、运算和幅度。`CrownSettlementEffectRules.BuildSource` 按 `SettlementMenu.BonusKind` 为铸剑所的属性来源排除治疗和技能攻击，保留全军的单位筛选范围。

## 2. 逻辑驱动

### 2.1 System

CrownBattleSystem 执行玩家及 AI 的建设命令。命令指定据点与阶段。

#### 2.1.1 重要的System顺序依赖

建设入口在扣费前验证归属、路线、阶段、资源及可达效果组合。地图校验、效果预览和实际建设共用属性来源的攻击筛选。没有普通伤害攻击的单位不会使铸剑所校验失败，只有技能攻击的单位也不会获得技能增伤。若筛选后没有任何适用单位，阶段校验仍会拒绝该效果。完成阶段后更新拥有者的属性来源和资源信息。

### 2.2 StageListener

当前无独立监听器。

### 2.3 关联Task启动入口

CrownSettlementEffectRules.ReplaceBuildingSources 通过 CrownAttributeSourceSet 及其同名任务上下文替换单座建筑的属性来源。加成据点的来源覆盖拥有者全军，保留各属性原有的费用取整、攻击过滤和生命钳制规则。

### 2.4 调用链路梳理

CrownSettlementConstructionRules.Start 完成阶段后按据点标识替换来源。升级沿用同一来源前缀，其他据点继续独立生效。Clear 在据点失去时移除其来源。征召预览与支付均读取玩家的最终兵种属性。

## 3. 所属GameStage

BattleStage。
