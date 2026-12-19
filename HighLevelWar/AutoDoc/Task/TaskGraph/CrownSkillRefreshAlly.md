# 预知未来

## 1. Task图集概览

入口图：CrownSkillRefreshAlly

`Assets/Resources/Crown/Task/CrownSkillRefreshAlly.json` 绑定 TaskContextCrownSkill。恢复己方非英雄单位已用的移动和攻击机会，保留装填、SP 与冷却。必须已消耗行动且能接受指令。条件不符时失败。成功后可附加临时护盾和下次主动命中使敌人疲劳的效果。

## 2. 入口图与关联图

### 入口图：CrownSkillRefreshAlly

- 行为树 `Assets/Resources/Crown/Task/CrownSkillRefreshAlly.json` 由 Root（TaskBtRoot）同步执行 Effect（TaskOnceCrownSkillRefreshAlly，一次性效果）。
- 无节点字段。施法者、战场、选择的目标与中心格由本次技能上下文提供，成功写入 Resolved。
- CrownSkillCsvData.csv 的 `musa-foresight` 行由技能黑板注入 ShieldModifier、FatigueModifier。

没有后续效果图。
