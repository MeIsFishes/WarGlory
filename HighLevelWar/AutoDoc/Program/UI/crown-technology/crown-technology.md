# 科技面板

## 1. 核心数据来源

### 1.1 Component

CrownBoardController将当前CrownBattleComponent传入科技面板；面板读取State与Commands，提交带Player、Revision、Building、TechnologyId的Research或CancelOrder；CancelOrder 携带 TechnologyId 时只取消对应研究，不取消主城生产或升本订单。显示时增加UiBlockers和NonPausingUiBlockers，隐藏时配对释放。展开阻挡棋盘操作但不暂停演出。

### 1.2 Csv和ScriptableObject配置项

CrownTechnologyCsvData提供阵营、等级、建筑归属、名称、说明、费用及IconKey。科技目录直接沿用CSV表内顺序，按阵营、等级和建筑筛选时保留相对顺序，不设额外排序字段或排序逻辑。Building只控制视觉行，不要求玩家建造对应建筑。CrownFactionCsvData提供阵营名称，CrownHeadquartersCsvData提供等级标题。效果配置为ResponseTargets、TaskKeys、TaskBlackboard，详见科技Task图集；旧的专用效果列已移除。名称、建筑和描述列保存本地化 key，显示属性查询 LocApi。Description 与 Targets 通过 CrownTechnologyText.Get(key, Responses.Blackboard) 传入完整 TaskBlackboardInjection；译文中的 `{Food}`、`{Crown.AlchemyAmount}` 等直接匹配黑板 key，`{Changes.DamageMax.Flat}`、`{Changes.Hp.Multiplier}` 读取 Changes 内对应属性项。占位符可指定标准数字格式，TMP 的粗体和颜色标记原样保留；未知黑板 key 抛出格式异常。效果数值只在 TaskBlackboard 中维护，描述模板不重复录入。

Prefab为CrownTechnology、CrownTechnologyCard、CrownTechnologyTooltip及CrownBoard；各自由同名UiBuilder维护。卡片通过PreLoadUiData和UiList复用。资源不足的图标使用CrownTechnologyGrayscale材质及Crown/UI Grayscale着色器，兼容UI裁剪。

科技卡在 Icon 下使用深蓝 IconBackground，透明科技插图与已有蓝底插图共用黄铜边框。科技继续沿用建筑行和时代列布局，每行3张、104间距，建筑行按三个时代列中最大卡片数量计算高度；保留原最小行高。Panel、SlideClip、Paper、遮罩、标签与分隔线共同适配，Builder保存typed View引用。面板高度由当前目录计算，右侧详情读取同一配置与黑板。

Buildings按当前阵营返回四个分类：帝国王宫、铁匠铺、马厩、训练场；共和国市民广场、军械库、军营、兽栏。宗教科技合并到首行，锥头箭、淬火、步兵护甲、骑兵护甲在铁匠铺或军械库各占分阶段卡片；骑兵护甲使用Crown_Tech_CavalryArmor，步兵护甲复用锁子甲插图。卡片数量和行高直接来自当前CSV，不以旧目录数量作限制。

## 2. UI界面

### 2.1 关联界面Controller列表

CrownTechnologyController管理建筑行与等级列、向下展开、离开后的收起和直接研发切换。CrownTechnologyCardController管理悬停、点击、资源灰态、占位锁、研发沙漏及完成勾。CrownTechnologyTooltipController在主面板右侧显示名称、建筑与等级、效果和粮金费用，不显示研发时间、可研发状态或操作按钮。

未解锁等级列使用一整块连续深灰蒙版，覆盖等级标题、纸面、分割线，蒙版位于科技卡片之上，连同图标整体压暗，上下与羊皮纸矩形边界一致并露出外侧蓝色边框，不拦截射线。首末列蒙版分别延伸至羊皮纸左、右边界，左上角阵营科技标题及其 View 引用已移除。资源不足在图标材质上单独置灰，研发中及完成的图标不因剩余资源变灰。完整面板和说明栏按Canvas共同缩放。

### 2.2 每个Controller监听的Component变量

中英文科技描述使用简短效果句；攻击加成以区间显示，其余以属性加减或倍率显示。译文保留黑板占位符、条件效果范围与未开放提示。描述区分受益单位身份、具体攻击标签与目标身份：近战物理和魔法加成描述为攻击效果，标签克制目标描述为弓弩手或魔法师；弩车由弩手标签覆盖，立即装填列出弩手与火器单位并说明仅实际装填攻击触发。

主面板和详情在Show生命周期监听CrownBattleComponent.Changed；卡片由主面板刷新。主面板每帧更新展开位置及鼠标区域判断。事件回调由Prefab已有UiEventListener承接。科技卡悬停将费用写入CrownBattleComponent.ViewedResourceChange，由资源栏监听显示红色扣除；移出、提交命令或关闭面板按Source归属清理。完成、当前研发中及占位科技不预告再次扣费；存在模态阻挡时不覆盖其他面板的预览。

### 2.3 不同Controller之间的跳转关系

主城与科技下拉框按传入的 ResourcePanel 底边定位，并补偿共用边框素材透明留边，使可见上沿紧贴上边栏。科技 Prefab 不含独立退出按钮，移出收回与 Escape 仍生效。

Board左上角用城堡与尺规图标分别打开大本营升级和科技；科技支持悬停展开及点击打开。鼠标可在入口、面板、右侧说明之间移动，离开这些区域后收起，Escape也收起。出现其他阻挡页面时隐藏。卡片悬停切换右侧详情；满足规则时点击立即提交研发，同一研发中的卡片再次点击提交取消，沿用不退款规则。研究状态读取 CrownArmyState.Progression.Research，沙漏、费用预告和再次点击取消均使用该状态。研究与主城生产、升本独立，主城忙碌或本回合已征召不阻止研究；同一玩家已有研究时，其他科技不能开始，状态使用 CROWN_RESEARCH_BUSY。重复完成项、占位项和其他条件仍由统一规则检查。

主城与科技入口均支持悬停，菜单之间通过 Dismiss 切换；NonPausingUiBlockers 允许该切换，模态页面仍阻挡入口。科技面板采用双向缓动，离开或取消后向上滑回，收回途中重新打开可从当前位置反向展开，不重复增加阻挡。收回完成才 Hide，同时关闭详情、清空UiList并释放阻挡；再次打开按当前玩家重新绑定。旧的居中弹窗内容、底部空闲文字、开始研发按钮已删除。

## 3. 所属GameStage

沿用CrownBattleStage、CrownUiScene及Crown/UI/CrownBattleUI。编辑场景为Assets/Scenes/UI/CrownBattleUI.unity，原页面与浮层组及导出根布局保持。
