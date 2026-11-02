# TaskContextCrownAttackBuild

## 1. TaskContext声明

类名：`TaskContextCrownAttackBuild`；全名：`HighLevelWar.TaskContextCrownAttackBuild`。

## 2. 使用场景

承载一次同步攻击数据构建，供预览、正式攻击与观察估算复用。只借用攻击数据；回池解除引用，不回收数据。

AttackData 的 TargetTerrainMask 表示具体目标全部占格的地形集合。正式攻击、预览缓存及有位置的观察投影携带该快照；无目标构建保留因素的地形条件，位置无关估算不假定任何地形。多格命中不重复叠加。重建和回池清理旧输入，Context不读取真实战局。

## 3. 字段列表

- `AttackData`，`CrownAttackData`，不可空，默认null；注册的Object字段，保存本次构建的输入、结算因素及独立的本地化说明集合；说明含LocKey与提示颜色，不参与结算，重建及数据回池清空。
