# TaskContextCrownFactionAbility

## 1. TaskContext声明

TaskContextCrownFactionAbility，HighLevelWar.TaskContextCrownFactionAbility。

## 2. 使用场景

全局技能生效或到期的一次同步执行。两个阶段各自读取本次施放的目标和所属玩家，保留选定的单位身份或原始地格。

## 3. 字段列表

- State，CrownBattleState，不可空，默认 null，当前战局。
- Player，int，不可空，所属玩家索引，未绑定为 -1。
- Index，int，不可空，本次运行在玩家技能记录中的位置，未绑定为 -1。
- Cast，CrownFactionSkillState，不可空，当前技能记录，包含目标模式、回合与本来源的形态、地形变体、过渡操作锁选项及产出抑制效果。
- TargetId，int，条件可空，单位目标时为所选单位编号，其他模式为 -1。
- CellX，int，条件可空，地格或单位模式的横坐标，无目标时为零。
- CellY，int，条件可空，地格或单位模式的纵坐标，无目标时为零。
