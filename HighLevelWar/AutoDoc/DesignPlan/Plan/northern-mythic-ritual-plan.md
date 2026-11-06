# 北境神话单位首都召唤仪式实施 Plan

## 1. 需求明确

1. 用户允许In Design纳入实施，2026-11-06切换In Progress；采用原第4章及验收表：每玩家三种神话存活与进行中仪式合计最多1；主动取消退已付食物50%向下取整，失守/摧毁不退，封锁暂停。
2. 有效北境首都承载发展订单，二本北极熊600食物/8人口，三本半猛犸800/10、冰霜巨龙1200/15。开始一次付费并预留人口；N+1为1/2、N+2完成，其他玩家回合不推进。
3. 只在首都或紧邻首都的完整合法2×2部署，阻塞则等待，禁止搜寻远方。出生满HP/按名册满SP，永久人口单位、无召唤寿命/盟友维护费、普通招募当回合行动规则。
4. 工具下拉“神话单位召唤”定位首都并打开候选/订单。实施偏差：项目既有工具位于右上，入口沿用此位置；不移动与左上阵营标识重叠的整套HUD。新增第七行纳入运行时菜单高度，禁用入口悬停解释阵营/首都限制。普通招募独立于发展订单但尊重预留人口；三神话不出现在普通招募。AI调用同一合法性、付款与完成入口。
5. 原6.1流程log验收覆盖FUNC-01～07；ART-01主代理实际菜单/订单各状态编排检查。与名册、总部/贡品/维护合并正式StageGroup验收；冬境领土不是本篇依赖，不纳入。

## 2. 数据部分

### 2.1 新增CsvData

| 类 | 字段与权威来源 |
| --- | --- |
| CrownMythicRitualCsvData | Id、UnitId、Turns=2；仅三行。等级/食物/人口均引用CrownUnitCsvData，不重复配置。GetDataGroup()=>"Crown"，通过DataApi及现有CSV加载注册/转换入口加载，复用CrownBaseStage已加载数据组 |

### 2.2 原有运行时数据改动

| 类 | 改动 |
| --- | --- |
| CrownOrderKind / CrownActionKind | 末尾追加Ritual及BeginRitual，保留既有数值 |
| CrownBuildingState | 复用Order、UnitId、SubmittedTurn、Remaining、PaidFood、PauseReason；增加SubmittedOwner记录原拥有者，Copy/清理兼容默认值；不另建仪式Component或计时器 |
| CrownBattleState / 资源统计 | CalculateSupplyUsed把进行中Ritual的UnitId.Supply计入；成功出生在同一资源批次订单预留转为单位实际人口。唯一数从存活三神话+Ritual派生，不保存永久解锁标记 |

### 2.3 原有配置新增行

| 配置 | 内容 |
| --- | --- |
| Unit/Attack/Model CSV | 名册中的PolarBear、HalfMammoth、FrostDragon，IsSummon=false；神话不加入普通Faction.UnitIds/普通AI招募列表。CrownUnitCsvData.SupportsFaction统一将Northern仪式候选计入归属；Recruit/RecruitProblems显式禁止仪式候选普通获取。审计所有UnitIds消费者：地图/Spawn及阵营科技属性使用SupportsFaction，普通获取使用排除仪式的名单，保持归属与取得资格明确；普通三本Streltsy/IceWitch由名册Plan处理 |
| Loc_zh_CN/Loc_en_US | 入口、三候选、费用/等级/人口/唯一原因、0/2和1/2、封锁/等待部署不同提示、取消50%确认 |

## 3. 游戏逻辑部分

### 3.1 原有规则整合及新增规则类

| 入口 | 确定职责 |
| --- | --- |
| CrownMythicRitualRules（新增规则类） | Problem/Start/Advance/Cancel/FindDeployment共用规则，引用DataApi候选、Headquarters及既有BuildingError；不持续tick，不新增System/StageListener；由现有动作/回合/据点变更钩子调用 |
| CrownActionRules.ExecuteCore | BeginRitual走现有权限/玩家/阶段/Revision/资源批次，取消订单按Ritual分派50%退款；开始原子验证首都、北境、等级、食物、发展槽、人口、唯一后扣费登记；非法请求无副作用 |
| CrownEconomyRules.BeginTurn / CalculateSupplyUsed / DeployCompleted | 仅所有者回合且SubmittedTurn已过推进；封锁不推进不部署；Remaining=0仅尝试本地合法出生。候选为完整2×2占地与首都实际占地任一格重叠或最小曼哈顿距离1；以候选占地距首都从0至1、再锚点Y/X升序稳定遍历，建筑是否允许重叠仍由既有SpawnFootprintError决定；不规则首都按实际格集合而非包围矩形，禁止全图扩张。锚点临近而占地不临近不能通过，合法2×2本身允许从相邻边向外延伸一格 |
| CrownSettlementChanges / ClearOrder / 据点摧毁与投降 | 所有权变更或失去有效首都时原仪式清除、无退款、释放预留/唯一，不向占领者转移；保留原升级/施工/招募取消语义 |
| CrownAiFiveLayers发展决策 | 在既有发展预算RecruitResources与行动规划插入同一Problem/Start，按合法可付最高等级候选；普通招募/升级仍用原预算和合法性，不另建调度器 |

必要框架增量为新订单/动作及有界完整占地出生查询，策划案流程默认授权；旧订单默认值与枚举数值兼容，回归普通招募独立性、升级/施工互斥、捕获、人口与资源批次，最终Review记录契约和回归。

## 4. UI部分

### 4.1 原有View与Controller改动

| View | 页面/新增控件 |
| --- | --- |
| CrownBoardView | ToolPanel新增静态MythicRitual按钮，由CrownBoardUiBuilder创建到正式Prefab与UI编辑场景 |
| CrownProductionView | 复用候选UiList、既有订单/开始/取消/说明区域，无第二页面 |

| Controller | 数据来源与监听响应 |
| --- | --- |
| CrownBoardController.Dropdowns | 按钮打开当前Headquarters并通过既有定位入口对焦；非北境/无首都有原因提示，沿既有Bind/Unbind管理事件，不加全局永久监听 |
| CrownProductionController | 将原普通/英雄模式明确为Normal/Hero/Mythic；Mythic列表来自新CSV，费用来自UnitStats，订单来自BuildingState；沿现有战局Revision/资源监听刷新候选和状态，0/2、1/2、封锁、等待部署与取消原因；BeginRitual/CancelOrder交ActionRules |

### 4.2 原有UiScene改动及完整性

| 编辑源 | 修改/导出 | 影响 |
| --- | --- | --- |
| Assets/Scenes/UI/CrownBattleUI.unity | BoardUiBuilder→Assets/Resources/Crown/UI/CrownBoard.prefab→场景Board组保持Prefab连接；Production沿Assets/Resources/Crown/UI/CrownProduction.prefab的Pages组；CrownUiSceneAssets既有流程以FullUiGroupType=HighLevelWar.CrownUiGroup、ExportPath=Assets/Resources/Crown/UI重新导出CrownBattleUI.asset | CrownStages.cs既有Crown/UI/CrownBattleUI注册保持，沿HighLevelWarGameEngine.EnterBattleStageGroup进入，不手写Asset |

完整性检查：View序列化引用、Prefab、场景实例连接、Exporter配置、导出Asset、GameEngine引用、GameStage注册逐项回读。保护原已打开场景，保存导出后恢复；Production Prefab无需新增静态层级。回归地图预置神话不会被替换起始兵、SupportsFaction及据点/科技属性正确且普通招募仍拒绝，AI遵守同一过滤。

## 5. 美术部分

### 5.1 美术完整性

| 资产组 | 实际候选/复用结论 | 缺失与处理 |
| --- | --- | --- |
| 菜单/卡片/进度/提示 | CrownBoardView工具下拉、CrownProductionView、CrownUnitCardController及既有UI框/按钮/字体 | 沿现有Crown UI风格直接复用，新增本地化文本及状态编排，不另造面板背景 |
| 半猛犸/巨龙 | Resources/Crown/Art/Units/FlatFrames/Northern_HalfMammoth、Northern_FrostDragon及正式动画/Preview | 已导入主体，头部头像仍需独立满足卡片规格，不把全身预览当最终头像 |
| 北极熊 | AutoDoc/DesignPlan/media/2026.11.06/northern-unit-roster/polar-bear-idle-v1.png仅参考 | 缺正式资产，作为仪式直接依赖补齐：待机2、移动2、爪/咬普通攻击2、轻重受击2完整透明帧，白熊自然毛色、蓝色可染项圈，保持体型/四肢/透视；源图ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/Northern_PolarBear/，正式Resources镜像及6组动画、布局/模型映射/独立头像 |

### 5.2 新增资产

| 资产 | 规格与路径 |
| --- | --- |
| 北极熊8帧、正式动画/布局/头像 | 正式Resources/Crown/Art/Units、Animations及既有Layouts目录；完整本体AI图像制作，官方Editor序列化、动画精度工具导出，所有左右姿态同尺度检查；独立头像原图归档ArtSources/General/Originals/ |
| 三神话候选头像 | 基于实际角色，透明头肩，UI实际精度，Resources/Crown/Art/Units/Portraits；不拉伸/放大不足源图 |

## 6. 实现顺序与Todo

1. [ ] 扩展订单/动作/SubmittedOwner，复制/清理及枚举兼容。
2. [ ] 新增仪式CSV与三候选Unit/Attack配置、资源索引/CSV加载及双语文本。
3. [ ] 实现统一Problem/Start/Advance/Cancel、本地完整出生、人口唯一及据点丢失钩子，接入AI发展预算。
4. [ ] 修改Board/Production View、Controller及BoardUiBuilder/Prefab，复用UiList与监听生命周期。
5. [ ] 补北极熊正式模型/动画/布局及三神话头像，导入、导出并回读映射；检查各UI状态编排。
6. [ ] 修改CrownBattleUI编辑场景，保持Board Prefab连接。
7. [ ] 核对既有Exporter/FullUiGroupType和Prefab分组归属。
8. [ ] 执行UiScene导出并回读序列化按钮与Asset。
9. [ ] 校验GameEngine/既有BattleStage引用导出Asset，无新增Stage。
10. [ ] 编译、独立代码审查、主代理正式StageGroup合并验收，更新Program/Design/Art现状文档及单位名册，删除临时验收脚本及专用附属文件。

## 7. 分类验收覆盖

### 7.1 美术主干

| 原编号 | case | 检视与通过条件 |
| --- | --- | --- |
| ART-01 | RITUAL-ART | 实际Board按钮→三候选卡→首都订单、0/2/1/2/封锁/等待部署/取消确认编排；头像身份、费用等级人口唯一可读，封锁与无空间提示不同，完整2×2出生预览 |

### 7.2 程序功能主干

| 原编号 | case | 正式流程log操作与通过条件 |
| --- | --- | --- |
| FUNC-01、02 | RITUAL-BEGIN | 实际菜单从二本首都开启北极熊，扣600预留8；三本800/10及1200/15；非首都/非北境/不足资源拒绝。N+1/2与他人回合对照，出生HP/SP/行动/永久人口正确 |
| FUNC-03、07 | RITUAL-UNIQUE | 有订单或任一活神话禁止另两种；普通招募列表与实际入口均不能获得神话；死后可重新付费，双方各自1名额，AI同样限制 |
| FUNC-04、05 | RITUAL-WAIT | 本地2×2部分占位/地形不可用进入等待，原费用/人口不丢且不远送；封锁冻结进度与部署，解除继续，普通招募仍可按剩余人口执行 |
| FUNC-06 | RITUAL-CANCEL | 主动取消退floor(PaidFood/2)；被占/毁/失去有效首都0退款，释放名额和人口且无转交；升级/施工槽互斥回归 |

正式入口GameStageEntryLauncher→CrownMenuStageEntry→CrownBattleStageGroup；跨篇证据共享但ART/FUNC及原编号分列，主代理实际操作并保留日志。未通过不标Completed。

验收修正趟次1：Remaining=0等待部署时，OrderLabel只显示一次相同原因；封锁等不同原因继续附加。实际合并验收出现重复文字，代码差异仅位于CrownMythicRitualRules.OrderLabel，随后独立round4复审与UI复验。
