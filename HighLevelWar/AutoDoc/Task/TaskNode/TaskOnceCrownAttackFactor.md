# TaskOnceCrownAttackFactor

## 1. 节点声明

类名：`TaskOnceCrownAttackFactor`；全名：`HighLevelWar.TaskOnceCrownAttackFactor`；基类：`TaskOnceBase`。

## 2. 节点功能

向攻击数据追加条件优势或劣势及其本地化键。适用攻击由图入口选择，不检查攻击标签或射程。具体目标只保留匹配因素，无目标快照保留目标条件。无效Data、负层数或非优劣势Kind失败。

## 3. 字段列表

- Data，CrownAttackData，不可空，默认null；借用的攻击数据。
- Kind，ECrownAttackFactorKind，默认DamageBonus；此节点仅接受Advantage或Disadvantage。
- Amount，int，默认0；非负层数。
- LocKey，string，默认null；追加因素时必填的本地化模板键。
- TargetAnyTags、TargetAllTags、TargetExcludedTags，ECrownUnitTag，默认0；目标任一、全部、排除标签条件，0表示无限制。
- `TargetTerrains`，`List<CrownTerrain>`，目标占格地形条件；可空，默认空集合不限制；非空时任意占格地形命中任意配置项即满足，与标签条件同时成立，同一因素不按占格数叠加。支持Plain、Road、Forest、Hill、Mountain、Shoal、Water和Bridge；未知枚举无效。无目标构建保留条件，位置无关估算不假定地形收益。
