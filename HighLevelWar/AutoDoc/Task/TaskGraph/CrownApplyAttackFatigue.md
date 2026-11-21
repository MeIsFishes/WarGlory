# 普攻疲劳 Task 图集

## 1. Task图集概览

入口图：CrownApplyAttackFatigue

`Assets/Resources/Crown/Task/CrownApplyAttackFatigue.json` 绑定 `TaskContextCrownBuff`。原罪沿 `CrownPassiveDamage` 监听角色的完成伤害事件，由本图同步应用一次疲劳。

## 2. 入口图与关联图

### 入口图 · CrownApplyAttackFatigue

- json 路径为 `Assets/Resources/Crown/Task/CrownApplyAttackFatigue.json`。
- 驱动类型为行为树。
- `Apply` 通过 `TaskOnceCrownAttackFatigue` 检查绑定攻击、事件归属与敌军关系，再借现有疲劳状态写入。
- Context 提供本次伤害和事件对象。原罪 PassiveBlackboard 提供 `AttackId`，限定约翰普通攻击。

