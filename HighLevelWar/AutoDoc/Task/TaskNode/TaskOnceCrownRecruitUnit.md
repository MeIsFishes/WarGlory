# TaskOnceCrownRecruitUnit

## 1. 节点声明
TaskOnceCrownRecruitUnit；HighLevelWar.TaskOnceCrownRecruitUnit。

## 2. 节点功能
尝试指定兵种，或在配置的建筑作用域内比较合规需求候选。校验角色白名单、正式生产资格、经济储备、选中补员小队的真实缺口、完成安全，并运行可选候选资格图。经济模式按当前可支配库存、净收入、成本及整批维护比较资源负担，返回全作用域的最佳候选；没有可负担需求时失败。成功只写生产候选，不扣款、不取消订单。兵种比例是候选图配置的策略，不是内置角色特判。

## 3. 字段列表
- UnitId，string；条件可空，默认null；ExactUnit必填，空、未配置或不在角色范围时失败；BudgetedDemand忽略。
- Selection，ECrownRecruitSelection；可空，默认ExactUnit；ExactUnit尝试指定兵种，BudgetedDemand比较当前角色白名单内真实编成需求。
- Scope，ECrownRecruitScope；可空，默认CurrentBuilding；经济模式中CurrentBuilding仅当前建设位，AllBuildings扫描己方可管理建筑，ThreatenedBuildings仅扫描已知受威胁建筑；精确模式忽略。
- Group，ECrownRecruitGroup；可空，默认Any；经济模式中Any不限制作战类别，Frontline限制近战非治疗非间接前排，Ranged限制远程单位；精确模式忽略。
- CandidateTask，string；可空，默认null/空表示不加候选图过滤，两种Selection均适用。非空时对每个正式生产资格通过的候选同步运行指定图，仅Succeeded继续经济、需求、安全与评分，Failed拒绝该候选；缺图、不兼容或未同步完成报错。配置者必须使用只读条件图，不在资格图提交订单、写生产结果、修改预算或编成。临时候选身份及过滤图作用域在正常、失败和异常退出后恢复，回池清除。

小队经济与残队规则：严重折损的小队在本代关闭补员，存活残队仍计入维护与单位上限。角色小队图通过独立名额分支选择已有补员队、已有成员队与候选模板，模板权重与优先次序由节点字段和连接配置；经济预算抵扣未编队兵员及整批订单，最终统一提交。发展图按稳定目标、等待回合与可见情势生成动态库存及净收入预留，编成和征募共用该预算，已付款项目不重复预留。生产动作仍由正式规则结算。
