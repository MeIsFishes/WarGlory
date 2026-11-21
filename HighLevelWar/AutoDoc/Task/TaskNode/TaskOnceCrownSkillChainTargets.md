# TaskOnceCrownSkillChainTargets

## 1. 节点声明

TaskOnceCrownSkillChainTargets；HighLevelWar.TaskOnceCrownSkillChainTargets。

## 2. 节点功能

为一个固定首目标生成确定性的单位链规格与足迹值预览。按当前有效生命比例或距离选择后继，每个Id最多一次，距离采用占地最近距离，最终按Top/Left/Id稳定排序。不抽随机数、不改生命/SP/行动；首目标类别或范围不合法时返回原因并失败，不能改换首目标。没有后继时仍可返回一目标链。保存的足迹与来源是值，不持有可回收单位引用。

## 3. 字段列表

- MaxTargets，int，包含首目标的最多不同单位数；不可空，默认3，必须为正。
- BounceRange，int，每次后继相对上一目标足迹的最大正交距离；不可空，默认2，必须非负。
- Policy，ECrownSkillChainPolicy，合法对象与确定性后继排序；不可空，默认NearestEnemy。NearestEnemy为非中立敌人，依距离/当前HP/Top/Left/Id；LowestHealthOwned为同玩家受伤存活单位，依HP/有效最大HP比例/距离/Top/Left/Id，含自己。策略必须与攻击或治疗类别相符。
- Policy 另支持 LowestCurrentHealthOwned，首目标是同队活单位，后跳仅限同所有者，按绝对当前 HP 优先，允许满血单位。
- MaxTargetsModifier、BounceDecayModifier，字符串，可空，分别读取后继目标数和衰减百分点的升级修正。BounceDecayPercent，整数，可空，默认零，累计倍率按每跳衰减计算。
