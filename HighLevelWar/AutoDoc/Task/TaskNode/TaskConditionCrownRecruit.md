# TaskConditionCrownRecruit

## 1. 节点声明
TaskConditionCrownRecruit；HighLevelWar.TaskConditionCrownRecruit。

## 2. 节点功能
判断生产阶段、等级、含订单数量、比例或可观察高级兵用途；不提交订单，成立成功，否则失败。

## 3. 字段列表
- Condition，ECrownRecruitCondition；不可空，默认Emergency；Emergency为紧急扫描阶段，Peaceful为普通扫描阶段（不表示无全局危机），CapturerShortage为占领数量不足，FrontlineShortage为近战占领前排不足，UnitShortage为指定兵数量不足，Tier为大本营等级相等，BelowTarget为指定兵低于目标百分比，ArmorTarget为近处重甲或缺少高级破阵，SiegeTarget为已知目标有前排掩护和可见合法空射击区。
- UnitId，string；条件可空，默认null；UnitShortage/BelowTarget及小队缺口必填，旧数量条件不存在时数量0；CandidateIsUnit/ProspectiveRatioAtMost必须为有效兵种，否则报错；其它模式忽略。
- GroupIds，string；条件可空，默认null；BelowTarget为分号分隔的分母兵种组，空为全部活军与全部招募订单；ProspectiveRatioAtMost必须非空且全部为有效兵种，重复键只计一次；其它模式忽略。
- Threshold，int；条件可空，默认0；缺口模式为数量阈值，0或负数不产生缺口；Tier为1至3，范围外不命中；BelowTarget为1至100百分比，范围外失败；ProspectiveRatioAtMost为非负百分比，负数报错、零拒绝正比例、允许超过100；其它模式忽略。
- Invert，bool；可空，默认false；false返回原条件结果，true反转成功/失败；配置错误不反转。

Condition追加CandidateIsUnit与ProspectiveRatioAtMost。CandidateIsUnit要求UnitId为有效兵种，并在有效生产候选作用域内与当前候选比较；缺少作用域或无效UnitId报错，不能因Invert成功。ProspectiveRatioAtMost要求有效UnitId、非空分号分隔GroupIds以及非负Threshold百分比；组键去重、无效组键或负数报错，零表示不容许正比例，允许超过100表达相对另一组人数的上限。

ProspectiveRatioAtMost只读当前玩家存活单位与尚未部署的订单人数，不包含敌方、死亡单位或订单已经部署的部分；给指定兵种加入当前玩家属性计算的整批ProductionCount，若GroupIds含该兵种，分母也增加该批。比较为生产后指定兵种人数乘100不大于生产后分组人数乘Threshold，空分母且有新增兵时失败。当前ProductionCount取玩家和兵种属性，不依赖生产建筑。此条件不依赖生产统计预先填充，也不表示必须新生产；编成时不能用它阻止已有成员或订单即可满足的编队。

Condition还包括MinimumPhase、DevelopmentPhase、RecruitmentPhase，用于判断当前资源阶段；SquadMinimumShortage判断小队最低编成缺口，SquadShortage判断随机目标编成缺口，二者要求UnitId非空，忽略Threshold/GroupIds。仅查询统一选中的补员队伍，逐队扣除本队成员，再统一扣除未编队兵员和全部待部署批次；其他小队占用的成员不能抵扣，同一批次只计一次；未解锁兵种没有缺口。Regroup策略已出发小队不占补员名额，不在前线补满；重组阶段可恢复需求，但严重折损关闭补员的本代始终不产生需求。条件不修改订单或成员。

小队经济与残队规则：严重折损的小队在本代关闭补员，存活残队仍计入维护与单位上限。角色小队图通过独立名额分支选择已有补员队、已有成员队与候选模板，模板权重与优先次序由节点字段和连接配置；经济预算抵扣未编队兵员及整批订单，最终统一提交。发展图按稳定目标、等待回合与可见情势生成动态库存及净收入预留，编成和征募共用该预算，已付款项目不重复预留。生产动作仍由正式规则结算。
