# TaskContextCrownFactionCells

## 1. TaskContext声明

TaskContextCrownFactionCells，HighLevelWar.TaskContextCrownFactionCells。

## 2. 使用场景

表达一次无施法单位的全局技能预览或正式落点复核。候选格交还调用者，不与效果阶段共享。

## 3. 字段列表

- State，CrownBattleState，不可空，默认 null，当前战局。
- Player，int，不可空，当前施放方索引，未绑定时为 -1。
- Aim，CrownCell?，可空，默认 null，无指向时地格模式不返回候选。
- Cells，List<CrownCell>，不可空，初始为空列表，借用的候选格输出。
- TargetType，ECrownSkillTarget?，条件可空，初始 null，查询完成时必须返回目标模式。
