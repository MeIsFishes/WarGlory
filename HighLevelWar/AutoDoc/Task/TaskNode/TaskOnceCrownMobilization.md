# TaskOnceCrownMobilization

## 1. 节点声明
HighLevelWar.TaskOnceCrownMobilization，TaskOnceBase，绑定 TaskContextCrownAi。

## 2. 节点功能
在现有队伍维护之后、小队命令之前调用 CrownAiSystem 动员规划。逐战略点及模板运行独立评分树，读取浮点黑板分数后 softmax 抽选；原始观察事实与硬资格由系统提供，偏好和数值权重由树配置。提交固定组成、主据点、集结点、预算和独立随机状态。没有合格候选正常成功且不创建计划、不消耗随机状态；缺前置、重复执行或已下达队伍命令时失败。有限数和配置错误报错。候选与分数容器回池。

## 3. 字段列表

Busy 事实统计建筑实际订单、本回合征募次数及仍有未覆盖生产缺口的小队预留；已满编但仍在集结的小队不占用生产据点。新计划可复用已释放的据点，原队集结点和预约订单归属保留。

NeutralVillage 事实只在明确已知中立且非大本营时成立，用于专属占村编队评分。模板 AssemblyPolicy 控制满员后是否仍需集结，实际成员与预约订单在出发判定中分别处理。

- PointScoreTask，string；必填，逐战略点评分树键；模板评分使用模板 CSV 的 DecisionTask。
- Temperature，double；必填，正有限 softmax 温度，来自角色黑板；高温增加选择分散程度。
- MinimumScore，double；必填，有限数，低于该值的候选不参加抽选。
- MaximumAssemblyTurns，int；必填，正数；用于资源可达性预测窗口，来自 AssemblyBudgetTurns。名称保留，但不是强制集结超时；协助生产的截止时间由主据点剩余队列预测。
- ObservationRadius，int；必填，非负；战略点附近可见军力统计的固定格距。

Mobilization.Fact.* 发布 Distance、HomeDistance、OwnerRelation、FoodIncome、GoldIncome、IncomeValue、Busy、FriendlyPower、EnemyPower、PowerRatio、EnemyCount、EnemyAttack、EnemyArmor、EnemyTag.<标签>；模板阶段发布 BudgetFood/Gold、CostFood/Gold、FoodBurden/GoldBurden/UpkeepBurden、BudgetAttainable、TierAllowed、MaintenanceAllowed、CapacityAllowed、RequiredUnits。事实均为 double。OwnerRelation 区分友方、敌方、中立或未知；合法性标志用真假数值。评分输出为 Mobilization.Score，临时算术为 Mobilization.Scratch。每点开始及规划结束清零，角色 Personality 黑板不受影响。

已派军力事实：AssignedPower 统计 FrontId 匹配当前战略点且未撤退的小队实际存活己方成员，以当前生命、护盾、有效护甲及完整属性计算，跨小队按单位标识去重；AssignedSquads 为含实际存活成员的小队数，集结中已生产成员也计入，未生产订单不计。GuardPower 只统计观察列表中占地与目标建筑相交的敌对驻军，不包含附近野战部队或隐藏单位。三个值均为 double，随逐点事实清理。Mobilization.RequiredPower/CaptureNeeded 是同步需求子图的临时输出，逐点及规划结束清零。
