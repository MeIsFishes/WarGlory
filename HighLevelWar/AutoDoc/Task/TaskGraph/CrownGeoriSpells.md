# 格奥里法术 Task 图集

## 1. Task图集概览

`CrownSkillFireblast`、`CrownSkillIgnite` 和 `CrownSkillBloodlust` 由主动技能的 EffectTask 进入，绑定 TaskContextCrownSkill 并在本次行动内同步完成。范围阶段复用 CrownSkillCastCells，法术射程修正由技能的选格黑板声明。主技能流程统一消费 SP、攻击行动和冷却。

## 2. 入口图与关联图

| 图 | 运行路径 | 目标与单重效果 |
| --- | --- | --- |
| CrownSkillFireblast | Assets/Resources/Crown/Task/CrownSkillFireblast.json | 对原目标结算火焰伤害及眩晕。 |
| CrownSkillIgnite | Assets/Resources/Crown/Task/CrownSkillIgnite.json | 首重原敌军，后续在初始选中格周围抽取敌军，登记灼伤。 |
| CrownSkillBloodlust | Assets/Resources/Crown/Task/CrownSkillBloodlust.json | 首重原友军，后续从同一中心周围本次被选次数最低的有效友军中随机抽取，登记本回合嗜血。 |

三图均为行为树。根连接顺序驱动，先判定多重，再执行四个独立的“选取目标 → 单重效果 → 傻人傻福”槽位。序号、目标策略及方形半径写在图中，伤害、移动力及持续回合由效果黑板注入。没有关联异步图。灼伤和眩晕的存续由权威状态保存，回合流程统一处理。

有效槽将重次、目标与命中后状态写入战斗表现事件。效果图返回后，技能规则封存日志窗口，战斗轨道按重次回放施法、命中和反馈。
