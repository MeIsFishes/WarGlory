# 地图单元格与寻路缓存

## 1. 核心数据来源

### 1.1 Component

`CrownBattleComponent.State.Navigation` 持有本局独立的 `CrownNavigationCache`，其 `MapInfo` 按以下层级组织静态派生信息：

| 结构 | 当前职责 |
| --- | --- |
| `CrownMapRuntimeInfo` | 地图尺寸、单元格数组、移动层与据点信息索引 |
| `CrownCellRuntimeInfo` | 坐标、基础地形、正交邻格、所属据点索引、最近可用陆地索引、绘制排序键和局部遮挡候选据点索引 |
| `CrownCellNavigationLayer` | 单格步行、骑乘和忽略地形三种基础通行代价、最近可用锚点与连通分区；步行层另存军团平均代价 |
| `CrownSettlementNavigationInfo` | 据点身份与占地、唯一的单格步行反向 G 场和有向据点连接距离行 |
| `CrownSettlementConnections` | 到达该据点的距离数组及按距离排列的据点索引 |

单位占位、预留格、据点归属和观察者知识不写入静态单元格或磁盘。实时归属继续读取 `State.Buildings`；可见单位与完整占地由当前寻路查询投影。UI 的单元格占用、可见性数组是观察者表现临时数据，不充当地图权威状态。建筑查询、战场格子说明和建筑索引复用 `MapInfo.Cells`。

`DrawOrder` 为按地图行列预计算的稳定排序键，同一行在单位位置之前保留建筑排序位置。`OcclusionSettlements` 从本格所在行及下方两行、左右各两列的格子读取 `SettlementIndex` 后去重，地图边界外不参与；这里保存据点索引，不保存 Unity 模型或动态可见性。界面通过同一索引直接取得当前据点模型。大占地单位汇总其所有占用格的候选，避免只检查锚点遗漏边缘。

`State.FrontTopology` 保存派生的战略据点图。其静态连接、路径、接触据点与 G 值可持久化；随本局归属改变的 `MarchRoutes`、观察者前线和行军备选不持久化。地图卸载清除本局引用，不跨战局共享可变数组。

### 1.2 Csv和ScriptableObject配置项

地图读取 `CrownMapCatalogData` 的活动地图快照；基础层直接按正式地形成本规则生成，不枚举兵种。实际单位查询才读取其移动类别、占地与地形豁免，通过值类型 `CrownNavigationQuery` 传入；多格单位按覆盖格的最高成本通行，任一格阻挡或越界则整个锚点不可通行，不生成或序列化多格专用层。多格单位不获得地形增益。AI 连接固定使用单格步行，与角色名册、阵营起始单位和科技无关；接触范围、军团平均代价设置来自已登记的 `CrownAiFrontPolicyData`，据点可建设潜力参与战略图校验。

缓存目录为 `%LOCALAPPDATA%/BbxStudio/Crown/Cache/Maps/<地图内容SHA-256>/`。`CrownMapCacheStorage.ContentFingerprint` 在独立快照中排除地图 ID 后计算内容指纹，不改动源地图；匿名地图、空 ID 和重复 ID 均可使用。相同内容仅 ID 不同时共用目录，地图内容不同则隔离；文件夹名不包含地图 ID。`navigation.bin` 保存地图、单元格、移动层与据点 G 数据；`front-topology.bin` 保存 AI 静态有向连接；地图缩略图 PNG 使用同一目录，文件名由内容指纹前缀和绘制版本组成。旧 `Cache/SetupPreviews` 的可用 PNG 会被读取并复制到新目录，不删除旧文件。

`CrownMapCacheStorage.LogicVersion` 是缓存逻辑与二进制格式版本。修改单元格派生、最近格选择、移动层、G 场、战略图算法或文件结构时递增该版本。不含地图 ID 的内容指纹与当前地形成本规则组成导航校验键；战略图进一步校验接触规则、军团设置与据点潜力。兵种名册、移动类型或占地配置变化不会使 AI 静态预计算失效。当前内容目录内的版本或校验键不同、长度或校验和不符时重建并原子写入。改为内容目录前的二进制缓存不再命中，首次使用新目录时重新生成；旧目录不自动删除。磁盘写入失败保留有效的内存结果；磁盘缓存仅包含地图静态派生结果。

当前缓存逻辑版本为 4；`navigation.bin` 保存三种基础层、单元格绘制数据，以及每个目标据点的一份步行 G 场和距离行。`front-topology.bin` 每个有向据点对只存一条步行连接，不再存模板标识。旧版本在首次加载时重新生成并覆盖，后续直接恢复；模型尺寸、材质、归属和表现可见性仍从当前运行实例读取。

## 2. 逻辑驱动

### 2.1 System

`CrownBattleSystem` 和 `CrownAiSystem` 通过既有规则读取本局缓存。立即移动与预览使用池化 B* 工作区；战略 A*、G 场和完整 B* 查询继续用于战略规划与距离评估。

#### 2.1.1 重要的System顺序依赖

`InitializeBattle` 在活动地图确定后、初始单位部署前准备导航缓存；`PrepareFrontTopology` 在此后恢复或生成战略图。相关 System 保留 `StageGroupReady` 门槛，加载完成后才推进战局。

### 2.2 StageListener

当前无。

### 2.3 关联Task启动入口

本模块不新增 Task 入口。AI 继续通过既有规划入口读取缓存距离和连接，控制器继续提交正式单位指令。

### 2.4 调用链路梳理

`CrownNavigationCache.Prepare` 在地图加载时恢复或生成三种基础静态层；单格最近可用锚点通过多源距离变换准备，后续直接索引。多格单位仅在不可通行目标需要投影时按完整占地寻找最近合法锚点，并用池化搜索核对足迹连通性；狭窄的单格通道不会被误判为多格单位可通过。普通落点成本直接汇总基础层，不预先扫描整图生成体型模板。

`CrownBoardRules.Path` 对不可通行目标借用同一连通分区的最近可用锚点；当目标超过本次移动范围时，在找到合法移动边缘后停止继续搜索其余可达区域。单位占位和预留完整占地仍在查询中检查。近距离目标仍尝试到达精确位置，正式移动继续复核路径；`PathBStarQuery` 与 `MeasureBStar` 保留完整战略查询语义。

`CrownFrontTopology.Build` 只准备一套单格步行数据：每个据点目标一份 G 场和距离行、步行军团成本，以及所有有向据点对的 A* 路径与接触关系。加载结束通过现有地图目录保存新增 G 数据与连接；有效缓存热读不进行 G 或 A* 搜索，导航文件单独缺失或损坏时可以保留有效拓扑并补齐导航。日常悬停不会触发文件读写；普通战局修订不重建静态数据，地图地形或据点占地改变才重新准备。卸载保存本局新增的静态步行数据后清除引用。

## 3. 所属GameStage

`CrownBattleStage` 的既有初始化和拓扑加载项负责准备及释放。Editor 验证使用 `CrownNavigationPersistenceVerification` 和 `CrownNavigationVerification` 的独立配置作用域，不进入 Play Mode，也不建立额外运行时 Stage。
