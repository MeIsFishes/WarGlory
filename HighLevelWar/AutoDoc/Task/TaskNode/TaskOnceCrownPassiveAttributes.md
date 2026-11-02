# TaskOnceCrownPassiveAttributes

## 1. 节点声明

TaskOnceCrownPassiveAttributes；HighLevelWar.TaskOnceCrownPassiveAttributes。

## 2. 节点功能

一次性为被动拥有者登记属性及条件优势/劣势来源，按技能身份替换而不叠加；描述模式只输出可检查来源，不改变单位，成功后结束。复用标准单位/攻击筛选、Changes、RollRules与IncomingRollRules语义，不产生行动、随机数或回合监听。

## 3. 字段列表

当前无可配置字段。

节点另支持LevelChanges的同格式属性变化，以当前英雄等级乘Flat后同源替换；描述模式按一级输出，不写入。等级变化由技能来源重新挂载刷新，技能冷却保留。
