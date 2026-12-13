# TaskContextCrownAttackBuild

## 1. TaskContext声明

类名：`TaskContextCrownAttackBuild`；全名：`HighLevelWar.TaskContextCrownAttackBuild`。

## 2. 使用场景

承载一次同步攻击数据构建，供预览、正式攻击与观察估算复用。只借用攻击数据；回池解除引用，不回收数据。

AttackData 的 TargetTerrainMask 表示具体目标全部占格的地形集合。正式攻击、预览缓存及有位置的观察投影携带该快照；无目标构建保留因素的地形条件，位置无关估算不假定任何地形。多格命中不重复叠加。重建和回池清理旧输入，Context不读取真实战局。

AttackData 的 TargetFromBehindFact 表示攻击者位于目标四向朝向后半平面；占格中心用于多格主体，侧向边界不算背后。外部构建提供事实，未知位置默认为false；因素中的TargetFromBehind声明保持独立，重建与回池清理旧事实。

## 3. 字段列表

攻击数据的Counter由调用方明确提供，本身不是新的Context注册字段；反击预览与正式反击共用。DependsOnTargetHealth标记动态构建对目标生命的依赖，供多击击杀概率在每个可能剩余生命状态重新构建，不能把首次比例加伤复用于后续命中。

- `AttackData`，`CrownAttackData`，不可空，默认null；注册的Object字段，保存本次构建的输入、结算因素及独立的本地化说明集合；说明含LocKey与提示颜色，不参与结算，重建及数据回池清空。
- `AttackData.Directional` 是可选构建输出，由方向攻击图提供深度、动作键和镜像标记。调用方从预计或实际占地解析方向和横扫范围，攻击侧两端各延伸一格。重建及回池清空。
