## 1. 节点声明

- 类名：`TaskOnceCrownSkillTimedAttributes`
- 全拓展名：`HighLevelWar.TaskOnceCrownSkillTimedAttributes`

## 2. 节点功能

为施法者自身登记标准临时属性来源，并保存同来源ID的所属回合期限。来源ID为技能身份对应的`skill-status:`命名空间；不同技能期限分别持有。来源使用原属性、攻击投骰及受击投骰声明，不复制战斗计算。

死亡施法者或相同技能效果仍在持续时返回Failed，不刷新期限。合法生效后记录技能动画请求并标记Resolved，返回Succeeded。所属回合结束时由原Buff事件入口同时撤回到期来源与记录；节点本身不保持跨回合运行。

非法非正持续回合数或属性声明抛出异常。SP、冷却及攻击行动由调用方统一技能结算入口提交。

## 3. 字段列表

- `DurationOwnTurns`，`int`，包含施放当回合的己方攻击窗口数；不可空，默认2，必须大于0；到期为当前所属回合加该值减1，并在该回合结束撤回。
