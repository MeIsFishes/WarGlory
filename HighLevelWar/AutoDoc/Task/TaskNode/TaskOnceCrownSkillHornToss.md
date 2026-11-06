## 1. 节点声明

TaskOnceCrownSkillHornToss；HighLevelWar.TaskOnceCrownSkillHornToss。

## 2. 节点功能

重新核验完整目标与轴对称落点，先提交目标位置与Position通知，再通过CrownCombatRules.SkillImpact/CrownAttackData结算一次配置伤害，不执行普攻资格过滤或反击。目标沿自身模型抛物表现，事件与棋盘结算分离；成功设置Resolved，SP和攻击行动由统一技能入口提交。

## 3. 字段列表

| 字段 | 类型 | 来源与含义 |
| --- | --- | --- |
| TossImpactAttackId | string | EffectBlackboard；必须为SkillOnly且非治疗的伤害载荷。此字段同时声明抛投交互能力，UI不按单位或技能Id特判。 |

回池清空TossImpactAttackId。非法落点返回Failed，不改变位置/HP/SP/行动；死亡处理沿技能入口finally。
