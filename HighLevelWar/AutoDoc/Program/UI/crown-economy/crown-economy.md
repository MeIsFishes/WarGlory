# 建筑详情

## 1. 核心数据来源

### 1.1 Component

CrownBuildingController 读取 CrownBattleComponent，显示/隐藏配对管理 UiBlockers，不保存第二份玩法状态。建筑页演出期间使用 VisualKnowledge.State，其余使用 State。DescribeBuilding 按建筑 ID 和观察者投影最后情报，所属、总部等级及已建建筑均使用 Intel，生产资格读取玩法模板的RecruitmentEnabled布尔值；仅当前可见且已知己方读取所展示状态的订单。敌军阻挡只统计存活、占地相交且 UnitVisible 的单位；部分视野不承诺整村无人。

筑筑效果列表读取Intel.Settlements的Completed、UsedBuilds与ConstructionStageId，按配置阶段生成名称、等级、完整资源与单位属性效果和筛选范围。据点建设提交后立即显示完成阶段与对应收益；旧施工订单仍列出目标与旧阶段收益；情报更新为拆除状态后来源说明消失，未观察到的拆除保持最后情报。效果描述由CrownSettlementEffectText按当前语言拼接，作者名称保留原文；正文关闭富文本，未知筑筑情报明确提示。

### 1.2 Csv和ScriptableObject配置项

DataApi 提供 CrownMapCatalogData、CrownRulesData 和 CrownUnitCsvData。建筑名称、占地、产量来自地图，订单名称来自兵种 CSV。Prefab 为 CrownBuilding，配置源为 CrownBuildingUiBuilder 及 CrownBattleUI 编辑场景。

## 2. UI界面

原独立UiBuilder经CrownUiEditor.Save对已有ScrollRect的Scrollbar应用共享CrownScrollbarSkin，静态保存轨道、滑块、两端箭头及引用。组件[UiScrollbarArrows](../../../UIItem/UiScrollbarArrows/UiScrollbarArrows.md)沿View初始化和销毁注册/移除点击，显示期间更新可滚动状态，仅无溢出或滚动条不可用时禁用；端点保持可点击与亮度，值通过Clamp01钳制；保留原ScrollRect方向和自动隐藏策略，不创建运行时静态层级。导入参数由CrownScrollbarSkin.ConfigureSampling接入公共ImportArt。

### 2.1 关联界面Controller列表
主城及带筑筑路线的普通据点详情显示“筑造与升级”入口，跳转战场VillageActions分栏菜单；菜单包含生产部队和筑造筑筑两个小栏，初筑/升级/取消行直接提交原Commands，悬停显示效果与费用。原CrownUpgrade独立页资产保留，当前入口不再打开。筑筑详情和单位详情中的驻地说明复用已知产出与主城等级；独立地形详情及左下地形卡已移除。


CrownBuildingController 配对 CrownBuildingView，展示能否生产单位、升级、生产、完成待部署及暂停原因，不展示据点生产等级；生产按钮按RecruitmentEnabled显示，正文按首选高度扩展，可滚动。OwnershipFlag 使用 ResourceApi.LoadSprite 与 CrownPlayerColors.Apply，按已知所属显示；中立/未知使用 OwnershipMark。组件静态引用经 Builder、Prefab 和 Connected 编辑场景维护，由 UiSceneExporter 导出。页面重开停止惯性并回到顶部。

CrownBoardController在CrownBoardView的静态VillageActions子面板呈现村庄操作；对应CrownBoardUiBuilder维护面板、文字及按钮引用。ShowVillageActions使用观察者情报与DescribeBuilding的manageable判定；招募入口打开已有生产页，筑造/升级由既有命令入口处理。鼠标坐标转换到画布局部坐标，面板按实际根矩形限位。关闭、隐藏和重入清理选中菜单ID；外部页面阻挡或不能行动时收起菜单。村庄摘要独立使用infoCell悬停位置，固定左下并保留底边与左右留白；不再依赖左下地形详情卡。

筑筑详情面板固定1200×850设计尺寸，按根矩形等比缩小并保留40像素总留白；正文570高视口，按文字首选高度扩展。右侧Scrollbar绑定原ScrollRect，长来源列表可滚动，底部操作区独立于正文。

### 2.2 每个Controller监听的Component变量

建筑详情通过 ModelWrapper 创建 Show 生命周期的 CrownBattleComponent.Changed 监听，显示时 RebindTarget；刷新保留滚动位置，不重复增加 UiBlockers。页面更新检测语言、队列有无变化和根尺寸，分别刷新文字、管理资格或布局；隐藏时解除自身阻挡。

### 2.3 不同Controller之间的跳转关系

建筑详情仅在建筑当前可见且已知己方、可控制、处于 Ready 且命令队列为空时开放管理；生产按钮先关闭当前页再打开 CrownProductionController，“建造与升级”先关闭再通过 CrownBoardController.ShowVillageActions 打开分栏菜单。

## 3. 所属GameStage

### 北境资源说明

北境据点说明使用阵营UsesTribute和实际BuildingIncome，区分基础食物/黄金、科技/筑筑来源与贡品转换。Board资源栏显示食物、黄金、贡品及人口，其他阵营隐藏贡品并重排；黄金预测扣除维护和修理。具体结算与确认生命周期见[北境基础机制](../../northern-foundation-mechanics.md)。

CrownBattleStage通过CrownBattleUI加载，依赖CrownBaseStage的Crown数据组。无新增Stage、Task、配置格式或运行时静态界面构筑。
