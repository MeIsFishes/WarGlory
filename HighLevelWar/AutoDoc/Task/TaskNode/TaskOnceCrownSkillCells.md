# TaskOnceCrownSkillCells

## 1. 节点声明

TaskOnceCrownSkillCells；HighLevelWar.TaskOnceCrownSkillCells。

## 2. 节点功能

可按科技增加最大射程。自动落点模式剔除没有合法落点的敌军，并提示唯一落点。

查询技能的施放范围、目标模式与悬停区域，不修改战局、不抽样。关联攻击的有效射程属性修正应用到配置距离；返回可见范围格并按召唤控制模式过滤原施工位置或受控兵员完整占地非法位置，区域裁切到地图边界。同一步内通用距离查询可复用同一施法者、技能和筛选条件下的范围格，悬停提示与后继节点仍按本次具体选格执行。非法模式、距离、区域或颜色抛错；正常查询成功。

受控召唤以完整占地的几何中心到施法者占地的横纵距离之和判断射程；多格形状保留共享边的相邻落点保底，只有角接触不满足保底，配置的最小距离大于保底距离时不旁路该限制。候选格采用统一记录语义：存在中心单元格时记录中心格，否则记录左下格；提示区域从记录格还原完整占地。普通范围、侧向区域及施工召唤维持原选位语义。

可附加伤员区域或行动消耗条件。启用前者时只保留能覆盖受伤友军的中心格，启用后者时只保留可恢复行动的己方单位。关闭时沿用原候选。

## 3. 字段列表

- TargetType，ECrownSkillTarget，Instant/Enemy/Friendly/Cell 目标模式；不可空，默认 Instant。
- MinRange，int，最小施放距离；不可空，默认零，必须非负。
- Range，int，最大施放距离；不可空，默认零，不小于 MinRange。
- AreaRadius，int，悬停区域半径；可空，默认零表示单格，不允许负值；方形使用轴向边界，ManhattanDistance使用正交距离。
- GridColor，string，HTML 格式的提示颜色；不可空，默认 null，允许含 Alpha。
- OwnerOnly，bool，单位首目标仅同一玩家；可空，默认false保留原队伍范围。
- WoundedOnly，bool，单位首目标必须生命未满；可空，默认false不增加受伤限制。
- Shape，ECrownSkillAreaShape，范围几何；可空，默认HoverDistance保持距离范围与鼠标中心方块，SideRectangle为完整施法者占地四侧相邻的配置矩形，选格决定侧边；ManhattanDistance使用鼠标中心正交距离区域，半径为一时包含中心及四邻格；未知值无效。
- AreaWidth，int，侧向矩形沿施法者侧边宽度；条件可空，默认1，SideRectangle必须正数，零及负数无效；居中对齐，奇数余量向较小坐标一侧。
- 技能黑板的 `AdjacentLaneDepth` 为正值时，SideRectangle 允许选择占地四边的各个相邻格。提示和目标列表从选中格沿外法线逐格向外生成，遇地图边界截止。
- AreaDepth，int，侧向矩形向外深度；条件可空，默认1，SideRectangle必须正数，零及负数无效；边界外裁去，旧HoverDistance忽略。

友方单位授勋在距离和可见性查询时可通过 TargetUnitId 指定单位类型，通过 ExcludedTargetSourceId 排除已持指定来源的目标。两者为空时沿原范围语义。

自动施放时以施法者所在格为施放位置，并按配置区域半径生成提示格。技能的额外施放条件由独立的施放条件图判定。
邻域提示可用 CornerAreaModifier 指定英雄修正。启用后以可见目标的占地为中心生成四邻提示，该修正的范围字段启用斜角。

选格黑板可选 `SpellRangeModifier`，值是英雄升级的射程修正名。该修正仅叠加到当前技能最大射程。
