# 北境盟友维护与欠薪实施 Plan

## 1. 需求明确

1. 采用流程log验收，与贡品收入、实际盟友招募、经验死亡共享正式CrownBattleStageEntry入口的回合链；美术ART-01独立检查资产编排。
2. 固定草案可执行口径：收入入库后，其他回合开始效果与恢复前，按单位加入序号Id升序逐一全额付费；不足该单位不扣款、施加欠薪并继续后续单位。只结算当前拥有者存活单位。
3. 欠薪当次损失ceil(最终最大HP×20%)，最低1，绕过攻击/护甲/护盾但不派发伤害或死亡事件。下次付足清除，无债务追讨/回血；新兵下次己方回合开始缴费。
4. 一本两盟友维护25/30；另外40/60参数通过实际通用结算轻量输入验证，本批不提前开放二三本。维护属于统一经济规则，不由展示被动再次扣费。

## 2. 数据部分

### 2.1 原有数据类新增字段

| 类 | 字段/枚举 | 归属 |
| --- | --- | --- |
| CrownUnitCsvData | GoldUpkeep非负整数 | 单位静态CSV，25/30/40/60；默认0 |
| CrownRulesData | UpkeepHpLossPercent=20 | 单例公共规则配置，通过Editor序列化赋值，校验1～100 |
| CrownBuffKind | Arrears追加于末尾 | 沿CrownUnitState.Buffs存状态，int.MaxValue保持到付费清除；序列化/回池沿原框架 |
| SettlementPreview | UpkeepGold应付、PaidUpkeepGold实付 | 原预测，不写第二资源账本；NetGold按毛收入-应付维护-修理可为负 |

无新Component；单位Id为实际加入时分配的稳定序号，读档不重排。使用现有对象池列表排序不改s.Units原排列。

## 3. 游戏逻辑部分

### 3.1 原有逻辑改动

| 入口 | 改动 |
| --- | --- |
| CrownEconomyRules.BeginTurn / SettleResources | 调整回合顺序为据点收入→统一维护及欠薪→现有Buff/恢复/修理与订单完成；维持首回合不领收入，但预置存活盟友仍只在所属回合维护一次 |
| CrownEconomyRules公开维护预测入口 | 统一计算总应付、按Id的全额支付与欠薪预期；预览不写状态、不抽随机；实际只在BeginTurn调用一次；避免资源刷新再次扣费 |
| CrownBuffRules.DescribeScheduled | 增加欠薪说明，状态无叠层；付费移除指定种类，不移除其他Buff |
| CrownPresentation快照与复制 | 原Buff列表复制覆盖欠薪，防止演出读到不同状态 |

恢复治疗可正常进行，欠薪不阻塞行动；维护不消耗SP、人口和贡品。控制权转移后下次新拥有者回合正常支付，不在移交时即刻结算。

## 4. UI部分

### 4.1 原有页面表现改动

| View | 改动 |
| --- | --- |
| CrownBoardView与CrownSkillItemView | 沿现有单位技能列表、状态悬浮信息与黄金说明显示，不新增页面；贡品篇扩展资源栏悬浮引用 |

| Controller/文本入口 | 行为 |
| --- | --- |
| CrownBoardController.UnitInfo / CrownUiText / CrownSkillItemController | 展示盟约维护被动及欠薪图标/状态文本、剩余HP规则、按加入顺序优先；被动不可点击，说明动态费用来自同一单位定义 |
| CrownBoardController资源说明 | 黄金毛收入-应付维护与实际资金不足预警；借贡品篇既有资源监听，不新增裸订阅 |

欠薪沿原池化CrownSkillItemController新增BindStatus绑定：只设置图标、标题、只读说明，Select禁用，无技能身份/费用/技能选择回调；RefreshSkills在真实unit.Skills之后按Buff额外分配一个状态条目，移除欠薪后回收该项。对应Controller固定悬浮回调读取当前绑定字段，重绑/回池清空，不把状态加入永久Skills。

共享盟约描述由CrownSkillRules.Description(skill,unitId)读取同一个CrownUnitCsvData.GoldUpkeep；Bind增加可选unitId上下文供战场悬浮调用；CrownUiText.UnitAbility(d)沿同入口覆盖招募详情/单位详情，其他技能仍走原Description，不建立费用显示副本。

回合分成原经济域内三个阶段：SettleIncome→SettleUpkeep→原开始回合Buff/再生→SettleRepairs。只读Preview用同一收入和支付规划，局部预计HP先减欠薪（最低1），再加允许的再生，最后算修理与可负担资源；绝不写真实HP/状态。实际各阶段只提交一次。验证HP5降1的单位放在无据点修理且无再生的合法格；另单独回归欠薪→再生→修理顺序与预测一致。

沿贡品篇UiBuilder/编辑场景/Exporter步骤共同导出，重复开关/换绑回归；若无需新增控件仅文本更新，不改UiSceneAsset。

## 5. 美术部分

### 5.1 美术资产完整性检查

| 资产组 | 候选 | 结论与处理 |
| --- | --- | --- |
| 盟约维护被动与欠薪图标 | 现有技能图标没有准确经济语义 | 新增签约金币与破损钱袋两个透明图标，沿既有技能图标风格、实际UI显示尺寸导入；源在ArtSources/General/Originals/Crown/Art/Skills/，运行Assets/Resources/Crown/Art/Skills/ |
| 状态与说明组合 | CrownBoard.prefab、CrownSkillItem.prefab | 复用现有面板/悬浮/状态编排，主代理检查图标语义、被动不可选中和费用/欠薪文本清晰 |

盟约维护作为一个共享Passive技能，用已有CrownPassiveAttributes空变化一次性来源登记与身份展示，不新增监听图或重复执行经济逻辑；同技能按实际拥有单位GoldUpkeep解析动态文本。需要修改Task/技能声明时遵循task-workflow与技能skill，优先复用现图。

## 6. 实现顺序与 Todo

1. [x] 扩展预测字段与Arrears枚举，保持状态单一来源与回池清理。
2. [x] 添加GoldUpkeep列和公共HP损失比例，Editor序列化公共配置，补充技能/双语说明与图标引用。
3. [x] 接入收入后的统一结算及只读预测，调整开始回合顺序，核对原再生/修理/Buff/订单回归。
4. [x] 修改既有单位状态/黄金说明与技能动态文案，审计监听生命周期。
5. [x] imagegen生成图标并官方导入，随贡品篇更新Prefab/场景和导出索引，确认引用。
6. [x] refresh和独立代码审查，更新AutoDoc/Program/Gameplay/hero-progression/hero-progression.md仅相关死亡不触发说明，及AutoDoc/Program/northern-foundation-mechanics.md、AutoDoc/Design/northern-foundation-mechanics.md当前规则。
7. [x] 合并正式验收、清理临时脚本、Review和终态；未实施二三本身份不写成已完成。

## 7. 分类验收覆盖

### 7.1 美术资产case

| 原编号 | case | 主干 | 检视 |
| --- | --- | --- | --- |
| ART-01 | UPKEEP-ART | 是 | 检查共享被动/欠薪图标、实际引用、单位详情、黄金说明，费用可读、欠薪不同于普通伤害，无重复扣费提示 |

### 7.2 程序功能case

| 原编号 | case | 主干 | 正式战斗操作与通过条件 |
| --- | --- | --- | --- |
| FUNC-01 | UPKEEP-ALL | 是 | 四种维护输入25/30/40/60的存活单位足额回合支付155，仅一次；两类未发布者用轻量内存配置经实际生成/结算链，还原后说明边界 |
| FUNC-02 | UPKEEP-ORDER | 是 | 收入结算后50黄金、加入顺序25/30/40，扣25，留25，后两欠薪；预览与实际一致 |
| FUNC-03 | UPKEEP-HP | 是 | 最终最大HP65、现HP5、盾>0，欠薪到1，盾不变且无攻击/反击/死亡经验 |
| FUNC-04 | UPKEEP-RECOVER | 是 | 下回合补足黄金后付费清状态，不补历史债务、不返HP，仍能行动 |
| FUNC-05 | UPKEEP-NEW | 是 | 实际贡品招募新兵当回合无维护，下次所属回合才扣，敌方回合不扣；存储往返/控制权转移回归 |

全部FUNC由主代理正式StageGroup的实际入口和回合日志；ART只判断编排品质，不能用数字日志代替。跨篇case与原编号映射保留，临时输入不作为未实施单位发布证据。

## 首轮代码审查修正

- 已有定时区域同一爆发同时处理友军治疗与敌军伤害，整体入口在收入/维护后、其他恢复前执行，避免满HP先吞治疗再欠薪。预测NextTurnHp只读投影已登记且下次己方到期的区域友军治疗，使用原ReceivedHealing修正及区域形状，再计算自然恢复和修理。回归一次爆发、不重复治疗、原事件/死亡边界。
