# 单位加成强制选择与单位一览实施 Plan

## 1. 需求明确
### 1.1 需求对齐
1. 本地拥有者取得操作权且演出结束后，逐座处理 Pending 来源；强制页无关闭路径，只有合法确认会发送既有 AssignUnitBonus 动作。
2. 名单复用 FillRoster 的生产顺序，按真实总部等级分组，保留未解锁与非法候选，展示 CandidateProblem 原因；候选切换不改状态。
3. 一览是左侧查询下拉，入口在总部/英雄/科技之后，只有士兵群像图标；支持关闭、长名单和任意配置容量，不提供库存或改配。
4. 显示当前来源等级、效果、位置及前后槽位；升级/失去来源从 Changed 刷新，不在 UI 复制容量判定或属性规则。
5. 以两张原型图为布局依据，沿现有蓝金/羊皮纸/宋体及生产兵种资源，复核居中、超框与显示状态。前置机制和外围篇已完成 a-d、待本批合并验收；不假定已验收通过。

### 1.2 验收方式与分类覆盖
默认流程log验收；主代理经 CrownBattleStageEntry / GameStageEntryLauncher 进入安塞列岛，和机制/外围/建筑篇共享操作。所有编号均主干；资产编排由主代理检查，不另起截图验收趟次。用户要求的原画差异复核在 Editor/UI 渲染预览完成，实际运行另查文字边界。

| 美术 case | 原编号 | 资产落点、编排与检视 |
| --- | --- | --- |
| UI-A1 | ART-01 | CrownUnitBonusAssignment.prefab 的遮罩、标题、来源、滚动名单、羊皮详情/完整形象、前后槽、底部确认；对照 forced-assignment-ui.png 检查尺寸比例、无返回布局、合法/非法/未选状态 |
| UI-A2 | ART-02 | CrownBoard.prefab 单位图标；CrownUnitOverview.prefab、Group/Row/Slot 动态 Prefab 的分组模型、标题、滚动和任意容量，检查左侧边界和结束回合可见，对照 unit-overview-dropdown-unit-icon.png |
| UI-A3 | ART-03 | 复用四图标、灰空槽、外部等级、禁用原因及 CrownUnitBonusTooltip.prefab；检查长本地化/边缘定位/满槽与锁定态，无图内数字 |

| 功能 case | 原编号 | 实施与操作/证据 |
| --- | --- | --- |
| UI-F1 | FUNC-01、02、07 | Board 同步强制页；演出后完成两座，尝试取消/外点/结束/菜单，切候选后连点确认；log证明两来源各一次、逐项进度、最终解除阻挡；普通经济建造不弹 |
| UI-F2 | FUNC-03 | Row/Assignment 只调用 CandidateProblem；在未解锁、满、同类、预留四种状态点选，日志记录对应原因与确认禁用，再选合法目标 |
| UI-F3 | FUNC-04、05 | 顶部图标切换一览、取消/外点/换菜单关闭；三阵营、等级与名单末尾/超宽容量，日志证明同生产顺序及无选中单位变化/英雄/召唤物 |
| UI-F4 | FUNC-06、08 | Changed 刷新槽/Tooltip，完成升级再失去来源；观察 AI 及另一玩家完成，不替对手开窗；切回本地主人先处理 Pending，记录等级/效果/空槽更新 |

关联：UI-A1↔UI-F1/F2，UI-A2↔UI-F3，UI-A3↔UI-F2/F4。旧功能回归：生产、总部/英雄/科技互斥、回合演出、UIBlockers配对、Stage卸载与重入。临时验收脚本及附属文件每趟后删除，不新增测试框架。

## 2. 数据部分
### 2.1 涉及到的数据概览
复用 CrownBattleComponent.Changed/State/Commands/UiBlockers、NonPausingUiBlockers，CrownUnitBonusRules 容量快照和来源状态，CrownUnitCsvData、Faction、总部与布局配置。新增数据仅 Controller 本次显示的候选 ID、来源 ID、已确认数/总数、引用与监听；无玩法权威字段、无新 Component/CSV 类。
### 2.2 原有数据类新增字段
| 类 | 字段 | 用途 |
| --- | --- | --- |
| CrownBoardView | UnitOverview Button | 固定工具栏序列化入口 |
语言 CSV 追加 CROWN_BONUS_UI_* 中英显示键；效果使用 CrownSettlementEffectText.Summary，来源用 LocApi.GetLocText(definition.Name) 及 CurrentStage.DisplayName/Level（位置名来自地图实例），不硬编码效果值。

## 3. UI 部分
### 3.1 涉及到的 UI 部分概览
静态层级全部 Prefab，经一对一 Editor Builder 保存；动态组/行/槽全部 UiList 和预加载 View，禁止运行时拼装或直接池管理。Controller 通过 ModelWrapper Show 监听 Changed，隐藏/关闭清理 UiList/回调/tooltip 和 blocker，显示重绑当前战局。
### 3.2 新增 View 与 Controller
| View | 页面/条目 | 控件 |
| --- | --- | --- |
| CrownUnitBonusAssignmentView | 强制页 | 遮罩/Panel、标题/进度/来源图标效果、Roster ScrollRect+UiList、候选立绘、Before/After UiList横向滚动、原因、Confirm |
| CrownUnitOverviewView | 一览下拉 | Panel、标题、ScrollRect+Groups UiList |
| CrownUnitBonusGroupView | 一览等级分组 | 总部模型、等级名、Tier、Rows UiList，按行数设置内容高度 |
| CrownUnitBonusRowView | 名单/一览行 | Button、选中框、Portrait/Name/Reason、Slots UiList+横滚、数量；强制页收窄并隐藏槽区，一览模式展示槽 |
| CrownUnitBonusSlotView | 槽 | 蓝金/灰底、主体 Image、外部等级、空槽中性标记、UiEventListener、Button/Selectable 焦点 |
| CrownUnitBonusTooltipView | 来源说明 | 图标、名称等级、效果、来源、目标与生命上限非治疗说明 |

| Controller | 监听来源与响应 |
| --- | --- |
| CrownUnitBonusAssignmentController | Changed→重算当前 Pending/候选/进度；Confirm 复验 CandidateProblem 且 Commands 空，发送现有动作，重复保护以来源/Revision+队列控制；不因队列未消化提前解除阻挡；打开/候选/确认时输出 CrownFlow，包含来源、单位、原因、进度和实际容量 |
| CrownUnitOverviewController | Changed→按 FillRoster 重建分组、槽和数量，保留滚动；外部/取消/图标/别的菜单关闭；轻型 NonPausing blocker配对；开/收及刷新输出 CrownFlow，记录玩家、阵营、按组完整ID/容量/锁定和滚动范围 |
| CrownUnitBonusGroupController | 由父 Bind 传参刷新，不单独监听；复用行列表 |
| CrownUnitBonusRowController | 父 Bind 单位/模式/来源/候选，点击只通知候选，不直接改战场；槽从稳定地图顺序读取有效来源，容量来自快照 |
| CrownUnitBonusSlotController | Bind 来源或空位；UiEventListener 悬停、现有 Button 的 EventSystem 焦点状态打开 Tooltip，退出/失焦/回池关闭，不制造空槽生命图标；无需新组件 |
| CrownUnitBonusTooltipController | Changed→读取实际来源，失效隐藏；屏幕内限制，图标悬停与键盘焦点可打开，长说明自动布局高度；打开与变更记录 CrownFlow 的来源、等级、效果及目标，支持流程log直接复核 |

### 3.3 原有 View 与 Controller 改动
| View | 页面 | 新增 |
| --- | --- | --- |
| CrownBoardView | 战场 | 单位图标 Button，三个士兵轮廓用现有代码原语 Editor 组合 |
| Controller | 监听/行为改动 |
| --- | --- |
| CrownBoardController（含 Heroes 分部） | 演出/TurnBanner完成、CanControl、Ready 且 Movements/Presentations 均空后在任何下一次操作前同步 Pending；CanAct 与工具入口加 Pending 门槛；开强制页先关现有浮窗/菜单；同步在 AnimateBattle 后，避免自己的 blocker 暂停残余演出。一览与总部/英雄/科技相互关闭；资源/回合信息右移80设计像素并按可用宽度计算换行 |

### 3.4 UiScene 配置与导出
| 编辑场景 | Group/Prefab | 导出 | 原因/Stage |
| --- | --- | --- | --- |
| Assets/Scenes/UI/CrownBattleUI.unity | CrownUiGroup.Pages(1) 加 Overview；Modal(2) 加 Assignment、Tooltip，后者工具提示在强制页时可显示且不接收穿透操作 | Assets/Resources/Crown/UI/CrownBattleUI.asset | 既有 CrownUiScene；CrownStages 现有 BattleStage 使用同一路径，无新 Stage |
完整性检查：六 Prefab 一一 Builder，三类动态条目（Group/Row/Slot）Pre-UiInit、ExportPreloadedView。三个页面DefaultShow=false；场景位置Vector3.zero、Scale=one、Pivot=(.5,.5)，根按Canvas拉伸，内部Panel决定布局；条目由父UiList定位。场景保护原 Main、不保存无关场景；通过 PrefabUtility.InstantiatePrefab 放正确组并保存连接；Exporter FullUiGroupType=HighLevelWar.CrownUiGroup，ExportUiScene 实际导出，逐项 Resources.Load 验证；等价重导比对并恢复 Main、Console0error。Assignment 始终置 Modal 顶部，Tooltip只能查询，关闭其余可交互浮窗。

## 4. 美术部分
### 4.1 美术表现与资产完整性
| 资产组 | 用途 | 候选路径 | 复用结论/依据 | 缺失与处理 |
| --- | --- | --- | --- | --- |
| Panel/Parchment/PrimaryButton | 静态页面 | Assets/Resources/Crown/Art/UI/Crown_UI_*.png | 现有生产同风格，可复用 | 新页面和动态条目的布局由各自 Builder 组合 |
| 四加成图标 | 来源/槽 | Assets/Resources/Crown/Art/UnitBonus/Crown_Bonus_*.png | 机制篇已提供单主体无数字 | 复用并外置等级；空槽灰色加号 |
| 普通兵种与总部 | Portrait/完整立绘/分组 | 名单与详情均用同兵种 Unit.PortraitKey；总部配置 ModelKey | 复用现有插画立绘，避免名单小比例战场预览与原画风格不符 | 直接通过 ResourceApi 加载，完整立绘不用列表裁切 |
| 士兵群像 | 工具图标 | 现有工具按钮代码原语 | 拓展既有金色轮廓体系 | Editor 组合三名士兵剪影，保存在 CrownBoard prefab，无新位图 |
### 4.2 新增美术资产
六组 UI Prefab 位于 Assets/Resources/Crown/UI/，设计分辨率1920×1080：强制1390×940，顶部标题/来源与下部440左栏+900详情；一览约1000×860紧贴上栏，HQ模型约220宽，兵种行余区含容量；Tooltip约500×300并限制屏幕，长文本增高。文字用现有宋体、自动缩放底限与留白；横向槽超宽单独滚动，名字/数量固定。

## 5. Utils 新增函数
新增 CrownUnitBonusUiText：来源名/等级/效果摘要和槽来源稳定枚举，仅 UI 格式化，不实现候选合法性或属性计算。新增纯 Editor CrownUnitBonusUiParts 提供 Scroll/纸面/槽容器原语，供一对一 Builder 复用。同步 AutoDoc/Art/UI/unit-bonus、Program/Gameplay/unit-bonus、Design/unit-bonus 的已实现现状。

## 6. 实现顺序与 Todo
1. [x] Utils：UI 格式化和语言键。
2. [x] UI：六对 View/Controller 与一对一 Builder、Board 入口/门槛/互斥和资源自适应；复用 UiList/ModelWrapper。
3. [x] 美术：运行 Builder 保存六 Prefab，预加载条目，重建 Board 入口；对照原图及文本/禁用状态预览。
4. [x] 修改 UI 编辑场景：保护 Main，放置连接 Prefab。
5. [x] 配置 Exporter 与 Prefab 归属：核对 Pages/Modal 和 FullUiGroupType。
6. [x] 执行导出并校验 Asset：实际导出、精确 Resources 加载、等价重导、恢复原场景。
7. [x] 接入 GameStage：核对既有 CrownStages 的同一路径，无新注册；独立代码审查后加入合并验收队列。
8. [x] 主代理合并流程log与资产编排验收、原画差异/超框居中检查、临时脚本清理、现状文档/正式 Review。

### 首次验收后的UI修正趟次1
G1功能链路与三阵营名单/字体检查已经完成，UI ART-01～03因边饰、按钮和详情卡片层次与原画差异未通过，见initial attempt。修正仅涉及界面作者源和表现：

- Panel/Parchment沿原图九切片放大边饰，并用独立静态子背景补偿透明留边；逻辑内容、点击与屏幕限制边界不变，禁止只缩PPU导致文字出框。三页面共享Editor原语，静态层级仍由各自Builder保存，Controller不建节点。
- Assignment View增加SourcePreviewIcon/SourcePreviewTitle引用，Controller仅填当前来源；恢复效果卡/来源卡、分隔线和固定确认页脚。原确认/门槛/监听/池行为不改。
- 当前动态槽统一88px pitch，图标/外部等级放大，3默认槽恰好容纳264px一览槽区，更多容量仍横滚；名单改用现有正式插画立绘。
- Effects显示从实际Effect定义格式化相同费用百分比、伤害区间、生命和护甲，新增6对语言键；未知组合保留原逐项摘要，不硬编码数值和玩法。
- 通用Editor Save增加可选buttonPixelsPerUnit=0（默认沿用旧归一化），本页显式8以保留原按钮金边。仅作者工具可选表现参数，无运行生命周期/数据格式变更，既有调用缺省兼容。
- 经原Builder重建六Prefab、Preload及实际UiSceneExporter重导，Main保护和等价重导；必要编译与中/英文字、布局边界开发检查后，本篇round-2仅一次代码复审，再与G2容量/AI正式验收合并复验，无新增独立游戏趟次。
