# 建筑详情

## 1. 核心数据来源

### 1.1 Component

CrownBoardController 读取 CrownBattleComponent 的战局与演出快照。CrownBuildingController.DescribeBuilding 接收展示状态、据点索引与观察者，计算说明和可管理性。命令权限取当前战局，显示内容遵循观察者可见性。已建效果按据点记录和建设阶段展示来源。

### 1.2 Csv和ScriptableObject配置项

地图和据点模板提供归属、占地、产量、招募权限和建设路线。订单通过兵种表取得名称，主城名称按阵营和等级展示。

## 2. UI界面

建筑说明、主城操作和建设菜单由棋盘展示。独立建筑和升级预制体未注册在 CrownBattleUI 中。

### 2.1 关联界面Controller列表

CrownBoardController 处理建筑选择、说明、悬停与操作。CrownProductionController 负责生产列表，CrownConstructionCardController 展示路线和阶段。旧建筑控制器只提供说明方法。

### 2.2 每个Controller监听的Component变量

棋盘显示时绑定战斗变化与资源观察对象。RefreshVillageOptions 按所选据点、当前状态、语言和命令队列刷新。隐藏时解除监听并关闭据点菜单。建筑说明本身不注册监听，也不占用 UiBlockers。

### 2.3 不同Controller之间的跳转关系

主城使用 RefreshHeadquartersOptions。可管理的据点按权限提供征召与建设操作。生产操作进入生产列表，升级和建设在棋盘菜单内完成。

## 3. 所属GameStage

北境据点说明使用阵营UsesTribute和实际BuildingIncome，区分基础食物/黄金、科技/建设来源与贡品转换。Board资源栏显示食物、黄金、贡品及人口，其他阵营隐藏贡品并重排；黄金预测扣除维护和修理。具体结算与确认生命周期见[北境基础机制](../../northern-foundation-mechanics.md)。

CrownBattleStage通过CrownBattleUI加载，依赖CrownBaseStage的Crown数据组。
