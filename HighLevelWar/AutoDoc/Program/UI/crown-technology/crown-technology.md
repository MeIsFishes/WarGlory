# 科技面板

## 1. 核心数据来源

### 1.1 Component

CrownBoardController将当前CrownBattleComponent传入科技面板；面板读取State与Commands，提交带Player、Revision、Building、TechnologyId的Research或CancelOrder；CancelOrder 携带 TechnologyId 时只取消对应研究，不取消主城生产或升本订单。显示时增加UiBlockers和NonPausingUiBlockers，隐藏时配对释放。展开阻挡棋盘操作但不暂停演出。

### 1.2 Csv和ScriptableObject配置项

CrownTechnologyCsvData 提供阵营、等级、建筑归属、名称、说明、费用及 IconKey。每项科技只有一个 ID。`Factions` 与 `BuildingKeys` 按相同顺序列出可研究的阵营和建筑分区，用分号分隔。面板和悬浮说明均按当前查看的阵营选择分区及大本营等级名称。各玩家在自己的军队状态中记录研究队列、完成项和属性来源。Prerequisites 是分号分隔的前置科技 ID，要求同阵营、同建筑分区，前置等级可以等于后续等级，目录校验拒绝循环；研发前必须全部完成。Excludes 是分号分隔的被锁科技 ID，从开始研发起生效，并覆盖目标的所有后续科技。后续科技继承其前置的互斥选择；双向互斥在两条路线入口分别配置。共和国与北境之民的两条互斥路线各自按前置顺序逐项同价。当前配置中，每项科技的 Food 和 Gold 均不低于各自前置科技的对应费用。面板和研究扣费直接读取对应行的 Food 与 Gold，互斥关系只控制可用性。取消未完成研究后解除该选择，已完成选择继续生效。研究下单和 AI 候选共用 CrownTechnologyRules.Problems。科技目录保留 CSV 相对顺序，先安排有依赖的连通组，再排独立项。BuildingKeys 只控制视觉行，不要求玩家建造对应建筑。CrownFactionCsvData提供阵营名称，CrownHeadquartersCsvData提供等级标题。效果配置为ResponseTargets、TaskKeys、TaskBlackboard，详见科技Task图集；旧的专用效果列已移除。名称、建筑和描述列保存本地化 key，显示属性查询 LocApi。Description 与 Targets 通过 CrownTechnologyText.Get(key, Responses.Blackboard) 传入完整 TaskBlackboardInjection；译文中的 `{Food}`、`{Crown.AlchemyAmount}` 等直接匹配黑板 key，`{Changes.DamageMax.Flat}`、`{Changes.Hp.Multiplier}` 读取 Changes 内对应属性项。占位符可指定标准数字格式，TMP 的粗体和颜色标记原样保留；未知黑板 key 抛出格式异常。效果数值只在 TaskBlackboard 中维护，描述模板不重复录入。

Prefab为CrownTechnology、CrownTechnologyCard、共用的CrownAttributeTooltip及CrownBoard；各自由同名UiBuilder维护。卡片与连线通过PreLoadUiData和UiList复用。所有未完成研发的图标使用 CrownTechnologyGrayscale 材质及 Crown/UI Grayscale 着色器，已完成研发恢复彩色；灰度着色器支持 RectMask2D 的软裁剪。

科技卡在 Icon 下使用深蓝 IconBackground，透明科技插图与已有蓝底插图共用黄铜边框。科技继续沿用建筑分区和时代列布局；每条前置链在分区内独立占行，直线连接前后科技卡的边框，互不关联的科技按原紧凑布局排在链后。有分支时连通组按同列最大数量预留行高。内容高度由配置计算，可见窗口受资源栏与单位详情之间的可用高度约束；超出后上下滚动，短目录关闭滚动并隐藏滚动条及箭头。ScrollRect 使用征召列表相同的滚轮速度和 CrownScrollbarSkin 皮肤，箭头复用 UiScrollbarArrows。Panel 与 SlideClip 同步调整窗口高度，Paper 保留外框留边；Scroll.viewport 作为 Paper 的子节点伸展，上下内收并使用 RectMask2D.softness 渐隐，滚动内容不会越过羊皮纸进入蓝框。Content 首尾预留缓冲，保证首末卡片停在完整可见区域；滚动开关比较 Content 与实际视口高度。Content 承载分类、标题、分隔线、连线、卡片和等级遮罩。Builder 保存 typed View 引用；CrownTechnologyConnectionUiBuilder 维护独立连线 Prefab，并导出预加载映射；连线和卡片均使用 UiList 的 Controller 池。

Buildings按当前阵营返回分类。帝国使用王宫、铁匠铺、马厩和训练场，共和国使用市民广场、军械库、军营和兽栏，北境使用王廷、铁匠铺和军营，哥布林使用军械作坊、斗场和巫术棚，沙漠游牧民使用铁匠铺、军营和绿洲，狼人使用铁匠铺、军营和市集。狼人攻防前置链由 Prerequisites 分组，职业技按表内顺序使用独立卡位。面板根据分类数显示建筑标签与分割线。宗教科技合并到首行，同等级前置沿同一等级列连线，锥头箭、淬火、步兵护甲、骑兵护甲在铁匠铺或军械库各占分阶段卡片；骑兵护甲使用Crown_Tech_CavalryArmor，步兵护甲复用锁子甲插图。卡片数量和内容高度直接来自当前 CSV，不以旧目录数量作限制。吸血蝙蝠位于哥布林斗场二本列，科技卡和授予的被动共用图标及同一配置比例。攻防各级在同一装备分支内依次前置；共和国公民义务→战时条例和募兵制→职业军人互斥，城镇驻军、公民体育场、塔盾独立。

## 2. UI界面

### 2.1 关联界面Controller列表

CrownTechnologyController 按阵营表的 TechnologyBuildingKeys 排列建筑行，用科技的 BuildingKey 分组，绘制行标题时才本地化。控制器管理等级列、向下展开、离开后的收起和直接研发切换；建筑分区上下保留加大的留白，分区横线加粗。CrownTechnologyCardController管理悬停、点击、资源灰态、占位锁、前置未完成锁、互斥锁及灰色蒙板、研发沙漏及完成勾。CrownTechnologyConnectionController只根据端点定位前置连线，不监听玩法数据。悬停未完成且前置已满足的科技时，互斥目标及其后续使用与实际锁定相同的完整锁图标和蒙板。前置科技全部完成后，未受其他规则锁定的卡片解除锁定。CrownTechnologyCardController通过共用悬浮窗入口显示详情，标题包括名称、建筑与等级，正文横线分隔效果和粮金费用。指针移入详情时保持科技面板展开。

未解锁等级列使用一整块连续深灰蒙版，覆盖等级标题、纸面、分割线，蒙版位于科技卡片之上，连同图标整体压暗，上下随视口裁剪及渐隐，限制在羊皮纸内部并露出外侧蓝色边框，不拦截射线。首末列蒙版在纸面内的滚动视口边界裁剪。左上角“科技”标题由 Prefab 的 UiLocText 提供，固定在滚动区域上方绘制，三列等级标题的上沿偏移由 Builder 写入 Prefab。未完成的科技全部置灰，包括研发中；已完成科技显示彩色并保留金边。未完成且 CrownTechnologyRules.Problems 无阻碍、又未处于锁定或互斥预览的科技显示金边；资源、总部等级、前置、阶段或研究忙碌等条件不满足时取消金边。悬停与移出只控制预览，不再修改金边。完整面板和说明栏按Canvas共同缩放。

### 2.2 每个Controller监听的Component变量

卡片悬停目标变化时更新科技状态和费用预览。关闭面板先清空目标，再回收卡片，每张卡片正常收起自己的提示。

中英文科技描述按受益单位、攻击类型和目标条件说明效果。攻击与治疗的上下限分别读取黑板字段。授予技能并提高SP上限与恢复量的北境科技同时引用 Changes.SpMax.Flat 和 Changes.SpRecovery.Flat。研究费用由悬浮窗单独展示，改变招募价格、维护费或资源产出的效果保留在正文中。

主面板和详情在Show生命周期监听CrownBattleComponent.Changed；卡片由主面板刷新。主面板每帧更新展开位置及鼠标区域判断。事件回调由Prefab已有UiEventListener承接。科技卡悬停将费用写入CrownBattleComponent.ViewedResourceChange，由资源栏监听显示红色扣除；移出、提交命令或关闭面板按Source归属清理。完成、当前研发中、占位、互斥锁定及前置未满足的科技不预告再次扣费；存在模态阻挡时不覆盖其他面板的预览。

### 2.3 不同Controller之间的跳转关系

主城与科技下拉框按传入的 ResourcePanel 底边定位，并补偿共用边框素材透明留边，使可见上沿紧贴上边栏。科技 Prefab 不含独立退出按钮，移出收回与 Escape 仍生效。

Board左上角用城堡与尺规图标分别打开大本营升级和科技；科技支持悬停展开及点击打开。鼠标离开入口与面板后收起，Escape也收起。出现其他阻挡页面时隐藏。仅科技图标上的 UiEventListener 在悬停等待后打开右侧详情，离开图标通过 PointerExit 和 CloseFor 立即隐藏，详情自身不延长主面板悬停；详情更新还检查源图标的鼠标位置。图标点击转交原 Button.OnPointerClick，保留按钮的左键、可交互检查及卡片其他区域的点击行为。满足规则时点击立即提交研发，同一研发中的卡片再次点击提交取消，沿用不退款规则。研究状态读取 CrownArmyState.Progression.Research，沙漏、费用预告和再次点击取消均使用该状态。研究与主城生产、升本独立，主城忙碌或本回合已征召不阻止研究；同一玩家已有研究时，其他科技不能开始，状态使用 CROWN_RESEARCH_BUSY。重复完成项、占位项和其他条件仍由统一规则检查。

主城与科技入口均支持悬停，菜单之间通过 Dismiss 切换；NonPausingUiBlockers 允许该切换，模态页面仍阻挡入口。科技面板采用双向缓动，离开或取消后向上滑回，收回途中重新打开可从当前位置反向展开，不重复增加阻挡。收回完成才 Hide，同时关闭详情、清空UiList并释放阻挡；再次打开按当前玩家重新绑定。旧的居中弹窗内容、底部空闲文字、开始研发按钮已删除。

## 3. 所属GameStage

沿用CrownBattleStage、CrownUiScene及Crown/UI/CrownBattleUI。编辑场景为Assets/Scenes/UI/CrownBattleUI.unity，原页面与浮层组及导出根布局保持。
