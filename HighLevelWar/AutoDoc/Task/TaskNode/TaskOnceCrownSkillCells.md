# TaskOnceCrownSkillCells

## 1. 节点声明

TaskOnceCrownSkillCells；HighLevelWar.TaskOnceCrownSkillCells。

## 2. 节点功能

查询技能的施放范围、目标模式与悬停区域，不修改战局、不抽样。关联攻击的有效射程属性修正应用到配置距离；返回可见范围格并过滤召唤施工不可建造位置，区域裁切到地图边界。非法模式、距离、区域或颜色抛错；正常查询成功。

## 3. 字段列表

- TargetType，ECrownSkillTarget，Instant/Enemy/Friendly/Cell 目标模式；不可空，默认 Instant。
- MinRange，int，最小施放距离；不可空，默认零，必须非负。
- Range，int，最大施放距离；不可空，默认零，不小于 MinRange。
- AreaRadius，int，悬停方形区域半径；可空，默认零表示单格，不允许负值。
- GridColor，string，HTML 格式的提示颜色；不可空，默认 null，允许含 Alpha。
- OwnerOnly，bool，单位首目标仅同一玩家；可空，默认false保留原队伍范围。
- WoundedOnly，bool，单位首目标必须生命未满；可空，默认false不增加受伤限制。
- Shape，ECrownSkillAreaShape，范围几何；可空，默认HoverDistance保持距离范围与鼠标中心方块，SideRectangle为完整施法者占地四侧相邻固定矩形，选格决定侧边；未知值无效。
- AreaWidth，int，侧向矩形沿施法者侧边宽度；条件可空，默认1，SideRectangle必须正数，零及负数无效；居中对齐，奇数余量向较小坐标一侧。
- AreaDepth，int，侧向矩形向外深度；条件可空，默认1，SideRectangle必须正数，零及负数无效；边界外裁去，旧HoverDistance忽略。

类型化参数Requirement为可选long，缺省0无额外条件，1要求受伤，2要求行动已消耗，3要求八邻有可见合法敌人；不属于注册字段，不要求旧图配置补键。
