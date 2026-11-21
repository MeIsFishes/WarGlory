# TaskOnceCrownScan

## 1. 节点声明

TaskOnceCrownScan；HighLevelWar.TaskOnceCrownScan。

## 2. 节点功能

只读沿单一正交方向逐格扫描，按可通行地形、显式停止地形、单位标签和队伍关系停止，将距离、终点和命中事实写入黑板。不移动、不抽随机、不设置Resolved。每次覆盖全部输出，无命中也写默认值；预览受Context.ScanPreview约束，隐藏格不会输出地形，隐藏单位不影响终点或身份。

显式停止地形先于通行限制和单位判定，触发停止的地形/单位格计入Distance，End保留前一格；普通不可通行地形、边界和不可见格不计入Distance。忽略某类单位时可以穿过它继续扫描，但不保证输出终点可用于移动，位移提交仍须复核占位。

OutputPrefix下输出均为double黑板族：Valid、Distance、TravelDistance、OriginX/Y、EndX/Y、DirectionX/Y、HitCellX/Y、HitId、HitEnemy、HitMatchesTags、HitTags、UnitHit、TerrainHit、Terrain、StopReason。整数事实保持int32精确范围，后续节点以double读取；HitId无命中为-1，布尔事实为0/1。TravelDistance为起点至End的距离。StopReason依次为Range=0、Boundary=1、Visibility=2、BlockedTerrain=3、Terrain=4、Unit=5、Impassable=6、InvalidOrigin=7；Terrain为当前CrownTerrain枚举值。无效路线仍成功写出Valid=0，配置无效时报错。

## 3. 字段列表

- Range，double，扫描上限；不可空，默认5，非负有限，向下取整并按地图尺寸收敛；零只返回起点，负数报错。
- UnitId，double，扫描主体ID；可空，默认-1表示施放者；否则须非负int32整数，找不到主体输出无效路线，不保存对象引用。
- UseSelectedDirection，bool，可空，默认true；true要求选格相对主体起点正交相邻，false使用DirectionX/Y。
- DirectionX、DirectionY，double，显式方向；条件可空，UseSelectedDirection=false时须int32整数且绝对值和为1，默认0；不合法方向输出Valid=0。
- AllowedTerrains，List<CrownTerrain>，允许通过的基础地形；可空，默认空表示不限制，非空时不在集合内即停止且不计碰撞。
- StopTerrains，List<CrownTerrain>，显式停止地形；可空，默认空，命中集合时计入碰撞距离并输出TerrainHit=1。地形项须有效枚举。
- RequireAllowedOrigin，bool，可空，默认false；true要求起点位于AllowedTerrains内，false不检查起点地形；空集合不限制。
- RequireSingleCell，bool，可空，默认false；true拒绝多格主体起步，false允许多格主体。
- RespectPassability，bool，可空，默认false；true额外检查主体完整占地的地图边界和通行成本，按完整占地找占位者；false按射线单格读取地形/单位，不代替位移合法性。
- StopOnUnits，bool，可空，默认true；true遇到符合标签和队伍条件的存活单位即停止，false忽略单位。
- StopUnitTags，ECrownUnitTag，可空，默认None表示任意单位；其他值按TagMatch筛选停止单位。
- TestUnitTags，ECrownUnitTag，可空，默认None使HitMatchesTags为0；否则对本次停止命中的单位计算标签事实，不影响停止规则。
- TagMatch，ECrownTagMatch，可空，默认Any；Any任一位匹配，All所有位匹配；无效枚举报错。
- UnitRelation，ECrownScanRelation，可空，默认Any；Any任意关系，Enemy相对施放者敌对，Friendly相对施放者同队；无效枚举报错。
- OutputPrefix，string，输出键前缀；不可空，默认null，空白时报错。调用者用独立前缀隔离多次扫描。
