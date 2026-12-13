# 配置与道路

修改配置遵循[配置数据设计](../../../private-skills/config-data-design/SKILL.md)，Unity 资产编辑遵循 [编辑器与官方MCP规则](../../../agents/MainAgent/MAIN_AGENT.md#团结编辑器与官方-mcp)。本页只保留内容制作所需的配置入口与字段。

## 配置入口

| 配置 | 制作内容 |
| --- | --- |
| `Assets/Resources/Crown/Data/CrownMapCatalogData.asset` | 空间模型 `Footprint`、`ModelSize/ModelOffset` 及地图实例 |
| `CrownSettlementTemplateCsvData.csv` | 玩法模板、默认 `ModelId`、允许的 `VariantModelIds`、建设累计额度、路线数量上限、允许的 `VisualId` 及招募开关 |
| `CrownSettlementVisualCsvData.csv` | 建设阶段、`RouteId/Level`、`UpgradeFromVisualId` 及互斥组 |
| `CrownSettlementModelCsvData.csv`、`CrownSettlementTransitionCsvData.csv` | 完成组合的整体模型及建设/取消/拆除转场 |
| `CrownHeadquartersCsvData.csv` | 各阵营总部等级及静态模型键 |
| `CrownSettlementLayoutCsvData.csv` | `Id/MapId/TemplateId/JsonKey` 索引；地图精确匹配优先于 `*` |
| `Assets/Resources/Crown/Data/SettlementLayouts/CrownSettlementLayout_*.json` | `Version=2` 的完整外观、染色、建设区、地表过渡及道路配置 |

- `TemplateId` 是空间模型身份，`SettlementTemplateId` 是玩法模板身份。复用空间模型或 PNG 不合并逻辑 ID；总部单独按自身配置核对。
- 路线改动需枚举全部可达状态，包括双路线组合、二级升级及取消/拆除；核对 `BuildLimit`、`ConstructionRouteLimit`、互斥和升级前驱，避免只补菜单项而缺对应模型。
- 布局中的 `Models` 覆盖所需阵营和状态。空 `Models`、`Placeholder` 或共享旧图应明确标为占位，不算独立阵营美术完成。
- `DrawSize/DrawOffset` 可覆盖绘制范围，不改变逻辑 `Footprint`。按实际地图位置核对透视和比例，不按图片轮廓改占地。
- 四向模型通过 `VariantModelIds` 收录到同一玩法模板，变种 ID 以分号分隔。布局按空间模型分别索引。适合镜像共用的外观可设 `Models.MirrorX`，道路坐标须另行同步。

## 道路配置

道路点位只在布局 JSON 维护：

- `RoadNodes`：`NodeId/Position/ConnectExternal`；坐标相对据点锚点，以格为单位，**X 向右、Y 向下**。只有 `ConnectExternal=true` 的节点允许外接道路，内部节点通常为 false。
- `RoadLinks` 通过 `FromNodeId/ToNodeId` 连接内部节点。
- 对同一类型的不同阵营和等级逐图核对。中立图使用布局级路点。已占领外观在 `Models[].RoadNodes` 中按 `NodeId` 覆盖内门、院心和终点，节点不能覆盖外接点。逐图节点优先于 `FactionRoads`。需要收窄时在同一外观设置 `RoadWidth`，省略时沿用布局路宽。用实际路宽检查门口和终点两侧。
- `RoadPaths`：`Start/Commands/Width/Closed`；`L` 直线到 `To`，`Q` 使用 `Control1`，`C` 使用 `Control1/Control2`，各段从上一终点连续连接，宽度以格为单位。`Closed=true` 表示闭合道路，不表示农田或草皮填充。
- 矢量终点需要外接时仍须配置允许外接的节点。节点与矢量道路可组合，但不重复描画同一路段。
- 用少量连续控制点连接入口、门口、摊位和井边，避开脚点、围栏与菜地；道路与整图透明开口对齐，不另存一套 UV 点位。
- 同尺度叠加核对全部受影响的静态状态，确保外接点位于实际院门或其外侧延长线上，道路不穿围栏或建筑。先调整模型朝向和地图接入口，避免绕村落接路。
- 完整图内不画地图道路，开放区域保留透明或按地表标注处理。闭合矢量首尾连续并与节点道路衔接。

字段示例，按目标布局合并：

```json
{
  "RoadNodes": [
    {"NodeId":"courtyard","Position":{"x":0,"y":0},"ConnectExternal":false},
    {"NodeId":"south-entry","Position":{"x":0,"y":1},"ConnectExternal":true}
  ],
  "RoadLinks":[{"Id":"yard-entry","FromNodeId":"courtyard","ToNodeId":"south-entry"}],
  "RoadPaths":[{"Id":"well-curve","Start":{"x":0,"y":0},"Width":0.24,"Closed":false,
    "Commands":[{"Kind":"Q","Control1":{"x":0.25,"y":0.1},"To":{"x":0.5,"y":0.35}}]}]
}
```

## 染色与地表过渡

- `TintRegions/TintPalette` 配置静态玩家色。色板沿当前配置选择，区域 UV 为左下原点，道路格坐标的 Y 向下。遮罩限于小部件并避开自然材质和玻璃高光。
- `SharedGrassEdges` 控制完整图导出时是否应用地表标注。标注制作与检查统一见[逐图地表标注与前处理](art-pipeline.md#逐图地表标注与前处理)。作物和生活装饰随完整图绘制，不增设建筑槽位或植被生成表。
