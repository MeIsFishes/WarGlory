# TaskOnceCrownSkillWeaponLoadout

## 1. 节点声明

`HighLevelWar.TaskOnceCrownSkillWeaponLoadout`

## 2. 节点功能

配置期限时按施法方回合计时，施放时计算延长量，重复换装刷新同一来源。

按单位和指定模型的映射，将模型的攻击组设置为目标单位的独立属性来源。换装成功后，可在施法动作结束时给该目标播放一段单位叠层，使用换装后的快照。

## 3. 字段列表

- AfterOverlay，string，可空，默认 null。有值时用作追加单位叠层的动画 ID。为空时，换装快照随技能动画在目标底层开始时应用，无底层则在动作开始时应用。精良武器使用同步方式。
- 黑板 `Models` 使用 `兵种ID=模型ID|兵种ID=模型ID`。
