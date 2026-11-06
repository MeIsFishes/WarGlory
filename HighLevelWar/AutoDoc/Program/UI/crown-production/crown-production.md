# 生产界面

## 1. 核心数据来源

### 1.1 Component

单人补给与 ProductionCount 乘得的整批预占均以整数 Supply 传递；费用行通过 CrownEconomyRules.SupplyText 显示整数，属性提示的补给倍率以百分比显示。招募预览与正式生产共用有效属性投影和取整规则。

CrownProductionController读取CrownBattleComponent.State，向Commands提交招募指令，并在显示和隐藏时管理UiBlockers。

### 1.2 Csv和ScriptableObject配置项

通过DataApi读取CrownUnitCsvData及CrownMapCatalogData，显示兵种属性（DamageMin~DamageMax伤害范围）、费用、肖像和建筑信息。攻击范围使用 ASCII `~`，与单位信息卡一致。生命与护盾只显示科技修正后的上限。CrownUnitCsvData.DescriptionKey关联中英本地化表，每个兵种提供两句背景与战场定位；费用下不再拼接旧能力、出生规则及驻军费用说明。招募可用性复用RecruitProblems，仅有问题时显示提示。本回合征召次数已使用时，Reasons只显示CROWN_RECRUIT_TURN_LIMIT（本回合已征召），不叠加资源不足或其他原因。生产入口仅检查RecruitmentEnabled；兵种解锁统一读取大本营等级。页头不设据点等级限制副标题。详情不显示大本营等级；所有兵种（含英雄）的生产耗时统一读取 CrownEconomyRules.RecruitTurns，使用 CROWN_RECRUIT_INSTANT 显示立即生产，强征兵役的批量数量仍保留。静态界面由CrownProductionUiBuilder维护CrownProduction.prefab，归属CrownBattleUI。

普通单位的基础食物和黄金费用读取CrownUnitCsvData.Food/Gold，经CrownUnitStats应用有效属性修正；强征兵役通过CrownTechnologyCsvData的TaskBlackboard同时增加征召农兵每单食物费用和生产人数。英雄黄金费用沿CrownHeroRules.RecruitmentGold统一返回，单位表中的英雄费用须通过ValidateCatalog一致性校验；生产确认、资源不足检查与扣费共用有效属性，不在界面复制价格。

各阵营的兵种只由 `CrownFactionCsvData.UnitIds` 关联，按等级分组，同级保留阵营表顺序；`CrownUiText.SortRoster` 显式接收当前展示阵营，不从任一兵种推断。兵种表不保存 `Faction` 或 `Shared`。双方名册引用同一牧师 `Shared_Priest` 和同一猎鹰 `Shared_Falcon`，没有共和国专用牧师定义。CrownFactionCsvData.HeadquartersId引用CrownHeadquartersCsvData的单个大本营类型行；其按等级排列的DisplayNames、ModelKeys及UpgradeAnimationKeys提供分组名称、建筑模型和升级动画，最高级动画为空。列表按条目数量计算内容高度，视口接收滚轮与拖动，滚动条自动隐藏；UiList复用卡片，关闭清空、重开回到顶部。

纸面及蓝色面板使用 CrownUiColors 共用配色，操作按钮复用结束回合蓝金图片。详情与升级基地页的滚动视口顶部留白，Builder与Controller动态排版保持一致。按钮标签通过共享Builder按最终尺寸保存拉伸内边距，避免运行时调整按钮高度后文字贴边。

RosterScroll及DetailScroll使用CrownScrollbarSkin的公共图片和UiScrollbarArrows两端按钮，点击按归一化步长滚动；原装饰Image笔画箭头已移除。RosterScroll与DetailScroll分别按列表与详情的滚动需求配置滚轮灵敏度。属性名称绑定UiEventListener并作为CrownAttributeTooltipController的锚点；攻击项使用OpenAttacks及当前玩家有效属性投影，其他项使用原Open正文，数值不接收射线；隐藏页面按名称锚点关闭提示。标签移到肖像下方左侧，右侧只排基础属性。费用第一行征募横排食物和黄金、第二行补给显示肉棒和整批占用。右下开始生产紧邻返回左侧，已有征兵订单时原位显示取消订单；建设或总部升级期间仍显示征兵按钮和费用预览；删除征募后余额与队列展示控件。Reasons归属Panel，红字固定在生产按钮左侧，宽120、高88，长提示自动缩小字号；右侧纸面上下边距固定124，不随提示显隐改变。生产、返回与取消按钮距底部中心68，提示不参与详情滚动。左侧列表下边距为24。详情内容按标签和简介的实际高度布局。

据点生产资格统一由CrownEconomyRules.RecruitmentEnabled读取玩法模板布尔配置；RecruitProblems与Recruit共用该资格，不读取普通据点Tier。AI编制生产支援同样使用该入口。安塞列岛全部模板开放生产，包含中央营地及四类加成据点。CrownAdditionalMaps不再通过抬高林岭村庄等级开放兵种。

## 2. UI界面

原独立UiBuilder经CrownUiEditor.Save对已有ScrollRect的Scrollbar应用共享CrownScrollbarSkin，静态保存轨道、滑块、两端箭头及引用。组件[UiScrollbarArrows](../../../UIItem/UiScrollbarArrows/UiScrollbarArrows.md)沿View初始化和销毁注册/移除点击，显示期间更新可滚动状态，仅无溢出或滚动条不可用时禁用；端点保持可点击与亮度，值通过Clamp01钳制；保留原ScrollRect方向和自动隐藏策略，不创建运行时静态层级。导入参数由CrownScrollbarSkin.ConfigureSampling接入公共ImportArt。

OnCrownUpdate通过UiCanvasViewport.GetContentRoot取得16:9内容区，根据内容区rect计算Panel高度、顶部与底部留白及anchoredPosition。面板与按钮保持在有效画面内，外围由Canvas纯黑填充。

### 2.1 关联界面Controller列表

单位标签由 CrownAttributeRules.Tags 根据 ECrownUnitTag 输出本地化文本。Beast 使用 CROWN_UNIT_TAG_BEAST（野兽 / Beast），当前仅在 CrownUnitCsvData 的 Shared_Falcon 行配置，骑兵及飞行骑兵没有该标签；其余显示入口共用该标签投影。

CrownProductionController配对CrownProductionView，通过UiList复用CrownUnitCardController。列表及详情通过CrownUnitPortrait.Key按VisualId读取CrownPresentationData中的PreviewSpriteKey，再由ResourceApi.LoadSprite与CrownPlayerColors.Apply显示；未配置预览时回退PortraitKey。外观预览使用Idle首帧完整分层导出图，详情localScale统一为1，背景框及RectMask2D沿用既有配置。CrownUnitPreviewAssets.Build通过Unity导出透明Sprite，并保存地图配准；修改正式待机后显式调用该通用预览入口更新对应外观。

征兵卡片 `Bind` 显式接收玩家颜色，生产列表读取当前玩家颜色，建筑详情读取实际建筑 Owner 的颜色。共享兵种不携带默认所属阵营来决定染色。牧师在两个阵营页面共享模型与预览，显示颜色与属性仍按各页面上下文确定。

CrownUiText.BaseName按所属阵营显示各等级基地名称；帝国为营垒/城堡/要塞，共和国为议事厅/城镇中心/参议院。建筑详情同样使用该名称投影。当前升级入口转战场一体式分栏菜单，建筑详情按钮为“建造与升级”；主城行显示升级目标和悬停费用，沿用原扣费、订单和取消规则。CrownUpgradeController与Prefab保留，但当前入口不打开该独立页。

升级页面由 CrownUpgradeUiBuilder 保存 SlideClip 与 RectMask2D，取消全屏 Shade。OpenBuilding 使用 Board 主城图标与资源栏定位菜单，保留原有正文及升级、取消确认操作，隐藏返回按钮。HeadquartersHover 通过 UiEventListener 打开页面。菜单在入口与可见面板内保持，移出后滑回；Escape、模态页面或切换科技入口通过 Dismiss 收回。收回完成才 Hide，重新移入可反向展开。显示和隐藏成对管理 UiBlockers 与 NonPausingUiBlockers。建筑菜单及村庄升级按钮复用同一入口。

### 2.2 每个Controller监听的Component变量

通过Show生命周期的ListenableItemListener监听CrownBattleComponent.Changed并调用Refresh。选中兵种向ViewedResourceChange写入订单成本及ProductionCount 乘单兵 Supply，悬停另一卡片临时覆盖，移出恢复选择；提交订单与关闭页面按Source归属清除，避免清掉其他面板预览。兵种卡通过UiEventListener的PointerClick.clickCount处理双击，复用Send的RecruitProblems与队列检查，不绕过资源、等级或每回合安排限制。UiEventListener新增默认关闭的ForwardScrollDrag，仅生产卡启用，将完整拖动序列转发给父ScrollRect，保留卡片拖动滚动。

### 2.3 不同Controller之间的跳转关系

OpenBuilding设置建筑ID并显示页面；返回隐藏页面，取消订单使用CrownConfirmationController确认，按钮与双击成功招募后，Changed监听通过RecruitmentUsedThisTurn确认成功并Hide，新征兵直接创建单位，不覆盖已有总部升级订单；失败保留页面显示原因。手动部署按钮已删除，由经济规则预先规划整批空位并自动部署，旧订单仍保留空位重试。重开时优先显示当前招募订单兵种。

## 3. 所属GameStage

英雄招募模式由`OpenHeroes(buildingId, unitId)`进入同一生产页，仅接受本人所属的大本营；普通名单过滤英雄，英雄名单读取阵营Hero CSV。身份来自CrownHeroCsvData，属性及攻击仍来自单位/攻击CSV。英雄模式展示初始成长状态，固定招募资源与单人订单，补给读取有效属性；已有或待部署的同一英雄禁止重复，玩家之间的名额独立。英雄详情显示当前真实能力及可选升级说明，未学习效果不计入当前能力。限制原因完整列出；上文单行本回合已征召的优先显示仅适用于普通生产模式。成功仍走原Recruit、AddUnit及Commands链，关闭页面；空名册禁用Start并隐藏人物Image。

战场Hero下拉和CrownHeroPreview绑定CrownObserver.Player的本地玩家，非本人回合/演出显示只读且不能打开招募页；当前回合或观察者变化及模态页面打开会关闭旧浮窗。预览为760×660，双列属性，当前能力纵向滚动，CrownHeroUpgradeCard通过UiList横向滚动；悬停独立能力说明支持长文。HeroRosterCard与UpgradeCard均在正式UI预加载数据中登记。悬停判断消费UiApi.PointerScreenPosition，连接空隙属于同一悬停组；取消键先关能力说明再关整组。

CrownBattleStage通过CrownUiScene和Crown/UI/CrownBattleUI加载页面；UI编辑场景为Assets/Scenes/UI/CrownBattleUI.unity。

手枪骑兵详情按当前AttackIds顺序展示枪与刀的伤害区间、射程及装填信息，费用与补给读取有效属性，招募耗时沿用统一立即生产规则。

哥布林名册沿同一生产页和总部等级门槛开放Goblin_ArmoredGoblin/BOAR/OGR/SHM；招募数量、食物与黄金费用及补给均读取有效属性。每回合征召额度、资源不足说明、自动部署及高阶名册沿既有规则。四张完整512预览由对应Presentation PreviewSpriteKey与所属色投影读取。
