# TaskContextCrownTechnology

## 1. TaskContext声明

TaskContextCrownTechnology；HighLevelWar.TaskContextCrownTechnology。

## 2. 使用场景

永久属性登记、来源描述、单位出生归属校验，以及 AI 开局永久效果登记。开局图使用 Complete 模式与本人玩家、稳定来源标识，可登记单位属性或普通据点持久收益；战局和单位引用为借用，不把 Context 保存为长期状态。

## 3. 字段列表

- State，CrownBattleState，战局；条件可空，Describe和Spawn可空，默认null。
- Player，int，所属玩家；条件可空，Describe不使用，默认0；其余须与业务目标一致。
- SourceId，string，来源标识；条件可空，Spawn可空，其余不可空，默认null。
- SourceName，string，来源显示名称；条件可空，Spawn可空，其余用于描述，默认null。
- Source，CrownAttributeSource，生成的属性来源，包含单位身份筛选、攻击标签筛选、数值/表现修正与条件伤害抽样规则；可空，默认null，Spawn不生成，Describe可为授予被动的来源声明，无属性声明的被动可返回null。
- DescribedSources，List<CrownAttributeSource>，Describe 模式依节点顺序记录只读来源，默认空；Context 回池时清除。
- Unit，CrownUnitState，出生单位；条件可空，仅Spawn不可空，默认null。
- Mode，ECrownTechnologyMode，执行模式；不可空，默认Complete；Complete登记并补足新增上限，Spawn核验单位归属，Describe仅构造来源。
