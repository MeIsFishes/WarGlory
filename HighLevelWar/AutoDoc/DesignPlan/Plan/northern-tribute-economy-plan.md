# 北境贡品经济与多资源界面实施 Plan

## 1. 需求明确

1. 流程log验收；与维护、阵营和一本单位共享正式 `CrownBattleStageEntry.asset` 经 GameStageEntryLauncher 启动后的经营/招募/回合/死亡链，分类记录本篇 ART-01 与 FUNC-01～05。
2. 北境繁荣不加食物黄金，每据点在全部毛收入修正后计算 floor(繁荣×(食物×0.1+黄金×0.2))，食物黄金全额保留。固定零初始贡品；其他阵营原经济规则不变。
3. 招募费用从同一入口取得：有效首都基础贡品，其他地点ceil(1.5倍)，不改人口及维护。玩家与AI共同校验、扣费和失败边界。贡品余额与支付记录使用原战斗状态序列化；不新增独立账本或存档UI。
4. 本次发布一本两盟友；四类贡品60/80/120/180及异地90/120/180/270使用实际费用入口验证，未发布二三本只用还原式轻量输入验证通用能力，不提前开放未完成单位。

## 2. 数据部分

### 2.1 原有数据类新增字段

| 承载 | 新增内容 | 来源与消费者 |
| --- | --- | --- |
| CrownFactionCsvData | UsesTribute、TributeFoodPercent、TributeGoldPercent、OutsideTributePercent | CSV阵营经济策略；北境10/20/150，其他默认关闭；UI和结算共享 |
| CrownUnitCsvData | Tribute | CSV基础单体费用；非负；通过DataApi读取 |
| CrownPlayerEconomy | Tribute、IncomeTribute | 唯一运行余额及上回合收入，随原状态序列化 |
| CrownResourceTotals、SettlementPreview、BuildingYield | 贡品及预测字段 | 原资源发布/预测链；Equals与哈希覆盖新数据 |
| CrownResourceChange | Tribute | 悬浮扣费预览 |
| CrownBuildingState | PaidTribute | 沿原订单支付/清除/取消路径持有实际已付值，不改原PaidFood/Gold |

不把维护另算进贡品。本篇使用下一篇公开维护总额预览，尚未接入前为0，不在此重复扣费。配置源CSV字段说明和关联同步。

## 3. 游戏逻辑部分

### 3.1 原有逻辑改动

| 入口 | 改动 |
| --- | --- |
| CrownEconomyRules.BuildingIncome / KnownBuildingIncome / ProjectBuildingIncome | 阵营选择基础繁荣分支；在科技、据点效果、永久收入来源完成后按每据点毛收入合计转贡品；情报预测不偷读敌方实时资料 |
| CrownEconomyRules.RecruitProblems / Recruit | 引入公开 RecruitTributeCost(s,b,unitId)，通过 CrownTechnologyRules.Headquarters 确认当前有效首都；先校验/规划完整部署再扣三资源，扣费失败不产生单位 |
| SettleResources / BeginTurn / CrownResourceRules | 逐点汇总、封顶库存、真实与预测相同、首回合库存规则不变；原批处理原子发布 |
| CrownPresentation.KnowledgeSnapshot.Capture | 手工复制Tribute/IncomeTribute/PaidTribute等新增字段，回收重置；沿现有快照消费，不读取实时余额冒充演出数据 |
| 取消订单、清除与生产路径 | 对PaidTribute沿原ClearOrder清零；原普通订单没有通用退款，本次不新增退款规则。即时生产不写发展订单Paid字段、不遗留支付字段或虚构订单 |
| CrownAiFiveLayers / CrownAiRecruitment / CrownAiSquadEconomy | 检查实际三资源费用；贡品兵不因Food/Gold为0无限招募；共用实际Recruit入口，经营估值考虑贡品及黄金维护净额 |

已有玩家经济ECS绑定、资源监听、对象池、Task收入响应继续使用，不另建System。必要扩展现有BuildingYield契约需回归所有构造点（第三参数默认0）。

## 4. UI部分

### 4.1 原有 View 与 Controller 改动

| View | 页面 | 静态控件变化 |
| --- | --- | --- |
| CrownBoardView | 资源栏 | 原Food/Gold/Supply之外增加Tribute组、图标与悬浮事件引用；有效资源均分，人口独立容量信息 |
| CrownProductionView / CrownUnitCardView | 招募详情与卡片 | 增加贡品费用图标/值；维持池化列表，展示异地盟约+50%及支付不足理由 |

| Controller | 监听与行为 |
| --- | --- |
| CrownBoardController | 原Show生命周期资源监听与RebindTarget复用；刷新三库存与净变化，说明黄金毛收入-维护、各据点贡品；按当前观察阵营显示有效组 |
| CrownProductionController / CrownUnitCardController | 同一费用入口刷新卡片、详情、预览，实际生产地传入；换绑/重开不遗留旧费用 |
| CrownConfirmationController / CrownUiText / 据点详情 | 全面费用与收入字符串加入贡品，不以颜色单独表达不足和异地加价 |

生产按钮与卡片双击统一进入CrownProductionController.Send的确认分支，用同一费用入口构建三资源确认文字；确认回调只提交一次原Recruit命令，取消不扣费。绑定Player/Revision/Building/RecruitId并在确认时复核目标和当前Revision；陈旧确认拒绝提交并刷新。CrownBuildingController.Refresh的食物黄金与繁荣增幅说明同步改为北境贡品贡献，其他阵营维持原说明。

### 4.2 原有UiScene配置与导出

| 编辑场景 | 修改归属 | 导出资产 | 影响 |
| --- | --- | --- | --- |
| Assets/Scenes/UI/CrownBattleUI.unity | CrownBoard、CrownProduction等Prefab保持原Group及默认显隐 | Assets/Resources/Crown/UI/CrownBattleUI.asset（执行前核对Exporter实际ExportPath） | CrownBattle GameStage现有注册；保持原场景与Prefab连接 |

通过各自 UiBuilder 同步源码与Editor序列化Prefab；检查编辑场景Exporter、重连/更新Prefab、实际执行ExportUiScene并验证Resources加载及可重复导出。禁止手写导出资产和Controller新建静态GameObject。每个受影响Controller审计固定回调、ModelWrapper生命周期、显示/隐藏/回池和目标换绑。

CrownBoardController.LayoutHud 的固定三组计算改为当前有效资源+人口组数量，列数/行数/宽度随数量计算；将有效资源数量纳入布局缓存，切阵营或观察者即使分辨率相同也重新编排。实际Exporter.FullUiGroupType=HighLevelWar.CrownUiGroup，CrownStages沿Crown/UI/CrownBattleUI加载，保持此注册。

## 5. 美术部分

### 5.1 美术资产完整性检查

| 资产 | 现有候选 | 结论与处理 |
| --- | --- | --- |
| 资源栏背景/文字/粮金币/人口 | CrownBoard.prefab、Crown_ResourceIcons.png、Crown_SupplyIcon.png | 直接复用既有UI风格，保持可读字号 |
| 贡品图标 | 无准确语义图 | 新增银盘与皮毛束透明图，区别金币，原图ArtSources/General/Originals/Crown/Art/UI/Crown_TributeIcon.png，运行同路径镜像Assets/Resources；UI按真实显示尺寸导入 |
| 多资源状态组合 | 上述Prefab | 主代理检查北境三资源等宽、其他两资源、人口容量、费用不足/异地加价、全部界面组合；不以文件存在代替编排验收 |

使用imagegen skill生成缺失位图，通过官方Editor导入并更新既有资源索引。

## 6. 实现顺序与 Todo

1. [x] 扩展运行经济/资源预览/订单状态，保存当前相关文件基线。
2. [x] 扩展CSV及加载校验，北境策略由后续阵营注册赋值，不硬编码独立经济系统。
3. [x] 修改统一收入、费用、支付/退款和AI读取，复用原资源批处理及公开首都入口。
4. [x] 修改View/Controller与各自UiBuilder，完成生命周期审计。
5. [x] 生成贡品图标、导入Prefab与资源索引，核对显示精度。
6. [x] 更新UI编辑场景Prefab实例与Exporter归属。
7. [x] 实际导出UiScene并验证资源与原Stage注册；恢复原活动场景。
8. [x] refresh编译及独立代码审查；同步AutoDoc/Program/Gameplay/resource-loading/resource-loading.md、AutoDoc/Program/UI/crown-economy/crown-economy.md与AutoDoc/Design/northern-foundation-mechanics.md的实际变化。
9. [x] 与维护/阵营/一本合并正式验收，写分类Review；临时轻量脚本清理；全部主干通过才Completed。

## 7. 分类验收覆盖

### 7.1 美术资产case

| 原编号 | case | 主干 | 检视范围与通过条件 |
| --- | --- | --- | --- |
| ART-01 | TRIBUTE-ART | 是 | 实际资源栏、卡片、详情、确认和据点收入的图标/数字/净变化/不足及加价状态；三资源在相同可用宽度等分、无遮挡且贡品可辨，人口单独清晰 |

### 7.2 程序功能case

| 原编号 | case | 主干 | 正式战斗操作与输出 |
| --- | --- | --- | --- |
| FUNC-01 | TRIBUTE-INCOME | 是 | 当前100食物40黄金繁荣2据点，推进己方回合；日志实际增加100/40/36且只一次；多个据点分别取整 |
| FUNC-02 | TRIBUTE-ZERO | 是 | 同据点繁荣0再推进，增加0贡品；其他阵营繁荣原加成回归 |
| FUNC-03 | TRIBUTE-RECRUIT | 是 | 首都与非首都实际招募60基础盟友，显示/扣款60与90，不足拒绝；与维护后死亡共享经验篇日志 |
| FUNC-04 | TRIBUTE-UI | 是 | 玩家与AI实际费用入口一致，切阵营/观察者/招募地点后核对所有收入、费用、库存数据及等分编排 |
| FUNC-05 | TRIBUTE-SAVE | 是 | 付费后完整CrownBattleState序列化到文本再恢复并绑定，继续一回合；余额与已付费用无丢失/重复发放；不声称提供新玩家存档UI |

本篇等待阵营/维护/一本实现后合并验收；不将待验收当已完成依赖。所有FUNC由主代理实际操作及日志，ART独立检视资产编排；必要框架契约扩展记录到最终Review并回归原三阵营。

## 首轮代码审查修正

- NextHolding只读投影下一己方繁荣、安全增长、受压衰退/中立化及可完成占领，沿既有可见性，不推进状态；实时与预测繁荣共用SettledProsperity。NextTurnBuildingIncome用于资源预测和逐据点贡品说明，失去建设的投影不继续加其产出。修理所属地也采用同一预期归属。
- 明确区分结算时繁荣2的100/40/36，与当前繁荣2安全点下次变3的100/40/54；当前繁荣1时下次2=36。原100/40/0的零繁荣输入仍通过BuildingIncome验证，回合case须明确结算后繁荣。
- 招募卡使用共享本地化异地盟约+50%标签，与详情/确认同义。
# 验收修正趟次1：完整JSON继续对局的空研究

60贡品已付款招募库存0保存后，JsonUtility把空研究ID从null转为空串，BeginTurn误调用Complete报不存在。三个研究空闲判断（StatusLabel/Problems/Advance）统一IsNullOrEmpty，保留非空未知科技错误。共享出生SP继续回合证据，同趟针对性代码复审与正式重验，不改生产或贡品计算。
