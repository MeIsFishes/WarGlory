# TaskOnceCrownPassiveAttributes

## 1. 节点声明

TaskOnceCrownPassiveAttributes；HighLevelWar.TaskOnceCrownPassiveAttributes。

## 2. 节点功能

一次性为被动拥有者登记属性及条件优势/劣势来源，按技能身份替换而不叠加；描述模式只输出可检查来源，不改变单位，成功后结束。复用标准单位/攻击筛选、Changes、RollRules与IncomingRollRules语义，不产生行动、随机数或回合监听。RollRules可声明目标背后条件，仍由攻击数据按位置事实匹配；空变更与空规则来源合法，可承载仅展示身份的提示被动。

## 3. 字段列表

当前无可配置字段。

节点另支持LevelChanges的同格式属性变化，以当前英雄等级乘Flat后同源替换；描述模式按一级输出，不写入。等级变化由技能的同步Task回调重算，同技能来源覆盖，保留其他技能监听与冷却。

支持GrowthChanges和UpgradeChanges按已升级次数线性累计，前者选择共用Growth层；IntervalChanges从FirstIntervalLevel起按LevelInterval累计；ThresholdChanges在ThresholdLevel达到后生效。同属性固定值与百分比增量合并。FillAddedLimits决定是否补新增生命/护盾上限差，描述模式只返回来源。所有Changes均使用标准属性变化结构，未配置的变化组不生效，间隔与阈值必须为正。
