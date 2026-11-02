## 1. 节点声明

TaskOnceCrownSquadTarget；HighLevelWar.TaskOnceCrownSquadTarget。

## 2. 节点功能

搜索小队目标候选，不修改小队命令。找到目标成功，未找到失败；每次搜索先清除旧候选。敌人只从可见观察中选择。

## 3. 字段列表

- Target，ECrownSquadTarget；不可空，默认RangedEnemy；RangedEnemy选择最近的远程或间接攻击敌人，WoundedRetreating选择其他小队或单位撤退任务中的伤员，WoundedAlly选择其他队伤员，FrontlineAlly选择其他队未撤退前排。伤员以缺血百分数减距离评分，前排以距离评分；平分保留遍历中的首个。
