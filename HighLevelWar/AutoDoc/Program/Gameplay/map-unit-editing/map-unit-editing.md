# 地图单位编辑

## 1. 核心数据来源

### 1.1 Component

`CrownMapEditorComponent.Draft`保存`CrownMapDefinition.Units`及`Buildings.Guards`。每项`CrownUnitPlacement`保存UnitId、Owner、左下锚格Cell、Hp和Shield；负值默认标记沿用兵种配置。编辑工具和选择属于会话状态，单位直接作为地图内容维护。

### 1.2 Csv和ScriptableObject配置项

`CrownUnitCsvData`提供占地宽高、移动类型及属性上限，`CrownTagEffectCsvData`和关联Task提供地形豁免。`CrownMapCatalogData`提供地图和据点模板，原有出生点及裁切规则继续使用该配置。错误文本经LocApi读取`CROWN_EDITOR_Unit*`中英文条目。

## 2. 逻辑驱动

### 2.1 System

当前无新增System。地图编辑按界面操作执行`CrownMapUnitEditingRules`静态规则。地形通行复用`CrownBoardRules.FootprintCost`及`CrownBattleSystem.TerrainMovementCost`，不建立第二套通行表。

#### 2.1.1 重要的System顺序依赖

当前无新增System顺序依赖；所属基础Stage的数据加载先于编辑器交互。

### 2.2 StageListener

当前无。会话Changed变量由编辑器Controller的ModelWrapper监听。

### 2.3 关联Task启动入口

单位通行检查间接调用既有`CrownTagEffectRules.Resolve`：从标签效果CSV读取TaskKey，使用`TaskContextCrownTagEffect`经TaskApi即时执行。新增编辑规则不创建独立Task入口。

### 2.4 调用链路梳理

目录选兵种、点地图 → `CrownMapEditorController.HandleUnitClick` → `Place`；属性应用、移动与确认删除分别进入`Update`、`Move`、`Delete`。`At`按CrownUnitFootprint检索地图单位及全部守军，`Count`同时计入两类单位。

`PlacementProblem`检查兵种存在、Owner范围、每玩家单位数量上限、完整占地越界、通行、地图单位及守军重叠、异主据点占地。移动和更新传入当前单位作为ignore，从冲突和原归属数量中排除自身。中立可在没有出生点的草稿上放置；玩家归属必须在当前MaxPlayers范围内。

放置、移动及属性更新先完成验证，再调用`CrownMapEditingRules.Change`提交，非法操作不增加修订或历史。属性更新检查默认标记、生命值合法范围及护盾上限。删除按锚点找到原列表并移除。新单位加入地图Units；已有守军在父据点内移动保留Guards关系，完整占地无法放入父据点或归属改变时移至地图Units，仍需通过位置与归属检查。

现有Change事务、Undo/Redo、Clone及CrownCustomMapStorage负责历史与文件；不引入额外持久化。单位模型和放置虚影由占地几何中心叠加美术偏移绘制，选中与放置框覆盖所有占格，点击任一占格仍回到同一左下锚点。Resize按单位完整占地裁切，出生点重排统一重映射玩家单位与守军，失去玩家出生点的单位随现有规则移除。

开局仍使用现有InitializeBattle.Spawn：玩家单位若不支持所选阵营，使用其初始步兵；AI角色可能进一步限制兵种并替换。中立单位保留原配置兵种。编辑器提示该边界，不修改开局替换规则。

## 3. 所属GameStage

`CrownMapEditorStage`拥有编辑会话和界面，`CrownBaseStage`加载Crown配置及资源。卸载沿现有InitializeMapEditor清理RawComponent；单位规则没有独立Stage或长期订阅。
