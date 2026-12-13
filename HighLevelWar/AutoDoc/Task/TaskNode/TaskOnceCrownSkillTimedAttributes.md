## 1. 节点声明

- 类名：`TaskOnceCrownSkillTimedAttributes`
- 全拓展名：`HighLevelWar.TaskOnceCrownSkillTimedAttributes`

## 2. 节点功能

为施法者、命中敌军或选定友军登记标准临时属性来源，并保存同来源 ID 的所属回合期限、施法者单位 ID 和技能图标。命中敌军时标记为减益。来源ID为技能身份对应的`skill-status:`命名空间；不同技能期限分别持有。来源使用原属性、攻击投骰及受击投骰声明，不复制战斗计算。

自身模式遇到重复效果时返回 Failed。命中敌军和选定友军模式可按相同来源刷新期限。合法生效后记录技能动画请求并标记Resolved，返回Succeeded。目标回合结束或施法方回合开始时，由统一 Buff 事件入口撤回到期来源与记录；节点本身不保持跨回合运行。

非法非正持续回合数或属性声明抛出异常。SP、冷却及攻击行动由调用方统一技能结算入口提交。

## 3. 字段列表

- `DurationOwnTurns`，`int`，包含施放当回合的己方攻击窗口数；不可空，默认2，必须大于0；到期为当前所属回合加该值减1，并在该回合结束撤回。
- `InputPrefix`，`string`，标准来源参数前缀；可空，默认空字符串使用原来源，非空读取对应前缀的来源声明并在状态来源ID追加此前缀。允许同一效果图配对登记不同筛选的属性来源，期限一致、各自到期撤回。
- ApplyToHitTarget，可选布尔，默认 false 维持自身限时来源。true 时需位于已结算的攻击之后，为真实命中的存活敌军施加或刷新，按目标的自身回合末到期。
- ApplyToSelectedFriendly，可选布尔，默认 false。true 时对另一存活友方单位生效，可以刷新同来源。
- ExpireAtCasterTurnStart，可选布尔，默认 false。true 时按施法方回合数在回合开始撤回来源。
- MovePenaltyModifier，可选字符串，命中目标模式下查询移速减少，并在施加时保留至少一点移动力。
