# 共用悬浮窗

## 1. 核心数据来源

### 1.1 Component

共用窗口监听 CrownBattleComponent.Changed，刷新当前调用方提供的正文。科技卡根据当前行动玩家的资源显示费用是否足够。战场与征募界面分别使用当前选中单位和候选兵种的有效属性。战场格子预览由 Board 提供当前观察者的已知据点状态和地图规则。

单位卡状态图标通过 `Open` 传入标题、图标、正文读取函数和可选的 `beside` 面板。定位优先使用该面板右侧，宽度不够时尝试上方，两处均放不下时沿用图标附近的屏内定位。鼠标移出检测和 `CloseFor` 仍以原图标为准。

### 1.2 Csv和ScriptableObject配置项

科技卡从 CrownTechnologyCsvData 读取名称、图标、分类、效果和研究费用。普通攻击和常规治疗按当前 AttackIds 排列。技能悬停时，CrownAttackTooltipContent.SkillDetails 按对应技能读取攻击或治疗数据。两者共用 CrownAttributeRules.DescribeAttack 计算数值、修正来源及优劣势。技能的施放范围和目标数量由技能规则及说明提供。地图正文使用 CrownRulesData 的据点护甲和回合恢复，以及据点建设模板和地图实例配置的建筑路线。

## 2. UI界面

单位主动技能的范围图位于滚动正文顶部。战场入口传入施法者，征召入口传入候选属性。`CrownSkillRangePreview.Build` 将属性和已学升级复制到独立虚拟棋盘，复用 `CrownSkillRules.QueryCells` 查询朝右的最远格和作用格，按相对坐标取包含原点、目标和作用格的最小矩形。查询结束即回收上下文，不执行实际选靶抽样或效果。

`CrownSkillDiagram` 将格子和沿抛物线末端切向的箭头绘入同一张可复用纹理。自施法省略箭头。方向扫描按路径末端绘制，抛投取抓取边，林火使用连续森林，弹射只画初始目标。切换普通提示、地图卡片或关闭时清除技能绑定，销毁时释放纹理。

### 2.1 关联界面Controller列表

- CrownAttributeTooltipController.Open 接收锚点、可选标题、正文读取函数和可选标题图标。正文保持 TMP 富文本格式。字符串中的 `<page>` 开始右侧新页，页间显示竖线。`<hr>` 在当前页内添加横线。页首的 `<title>…</title>` 在该页上方显示标题，分页标题区和正文复用同一竖线样式。`CrownAttackTooltipContent.Format` 从 `CrownAttackCsvData.IconKey` 读取每条攻击的图标名，放在本地化名称前。`BindTitle` 使用共用的 `CrownMapHoverIcons` TMP 图集，图标随标题字号缩放。`CrownAttributeTooltipUiBuilder.BuildMapIcons` 将四张原画按透明度加权缩到 24×24，保留原有地图图标索引。全局标题与分页标题根据文字和图标测量高度。标题区竖线接近标题行上下沿，横向滚动时与正文分界对齐。
- `<row>标签<value>数值</row>` 生成属性行。调用 Open 时可用 `rowSpacing` 和 `columnGap` 设置行间距和最小列间距。窄栏会压缩列距，以留出两列的显示空间。
- CrownAttackTooltipColumnController 测量段落和属性行，布局正文及分隔线。共用窗口通过 UiList 复用条目，按内容和可用区域调整大小，内容超出时提供滚动。
- `Open` 和 `OpenMapPreview` 的可选参数 `frame` 默认为 `CrownTooltipFrame.Standard`。传入 `CrownTooltipFrame.Dropdown` 时，外框与左上角下拉菜单共用九宫格缩放倍率，纸面和标题同步调整内缩。地图卡片在绑定样式后计算首张卡的可见边缘，复用时切换样式会重新布局。
- CrownBoardController 沿用格子悬停延迟与定位，调用 `OpenMapPreview` 为整列指定下拉菜单薄框。CrownMapHoverContent 按地形、据点、可见区域效果顺序提供卡片，地形标题保留坐标，据点标题显示名称及已知归属。OpenMapPreview 用同一个公共窗口的 UiList 以 `MapCardGap` 为间距从上到下布局卡片，按内容测量高度，空间不足时缩放整列。每张卡复用公共底板、标题和段落布局，关闭射线接收以保留地图悬停。
- 据点正文读取当前战局或演出帧中的据点状态。占领与繁荣共用身份行，战斗数据与产出之间使用建筑分割线。攻击配置与回合自动攻击共用入口。Alt 展开时把原产出与零繁荣的产出比较，建筑效果按路线读取当前完成阶段。
- 城防数值后用 `<gauge=现值/上限>` 增加进度条。共享段落预制体按比例更新填充，底轨与攻击预览共用 CrownBattleInteractionUiLayout 的配色，填充使用 CrownShieldBar 的通用护盾色。零现值显示空底轨，复用条目显示普通文字时收起进度条。
- CrownTechnologyCardController 将名称、建筑与阶段组合为窗口标题，并拼接效果和费用正文。CrownAttackTooltipContent 为每种攻击设置分页标题和正文。它向 DescribeAttack 提供首行数值格式，沿用攻击预览的衬线字体、字号层级与配色，并为适用的攻击保留延迟伤害说明。属性基础值和修正按攻击力、射程、攻击次数等分组，排在各自数值行下面，基础值、目标加成及修正均以短横线开头。基础行和目标加成使用悬浮窗专用本地化模板。优劣势集中在页内横线之后，用正文标记设置箭头方向，由条目复用 UiCombatRollIcon。格式化回调分别接收条件、来源和层数，来源另起一行，无来源时仍显示多层数值。

### 2.2 每个Controller监听的Component变量

CrownAttributeTooltipController 通过 ModelWrapper 在 Show 生命周期监听 Changed，切换目标时立即读取当前内容。横向滚动同步回调在显示时注册，隐藏时解除。地图队列在可见期间读取 Alt 键变化，卡片和段落 Controller 只负责显示数据。

### 2.3 不同Controller之间的跳转关系

科技卡、战场及征募属性、技能和其他提示调用同一 Open。切换内容时滚动回到开头，同一内容更新时保留可用的滚动方向。普通提示允许指针从锚点进入窗口浏览。地图提示由 Board 跟踪格子悬停并更新位置，离开格子后用 CloseFor 收起。隐藏或关闭时释放读取函数，并由 UiList 回收卡片及段落。

## 3. 所属GameStage

CrownBattleUI 和 CrownMapEditorUI 的模态层各注册一个 CrownAttributeTooltip 页面。CrownAttributeTooltipUiBuilder 维护公共浮窗和图集，CrownMapTooltipCardUiBuilder 复用公共预制体结构并导出地图卡片，CrownAttackTooltipColumnUiBuilder 维护段落。地图卡片与段落通过 PreLoadUiData 注册。公共浮窗和地图卡片共用 CrownAttributeTooltipView，控制器的打开查询和对象池按各自的具体类型登记。
