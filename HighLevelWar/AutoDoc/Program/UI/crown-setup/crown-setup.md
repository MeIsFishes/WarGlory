# 遭遇战配置UI

## 1. 核心数据来源
### 1.1 Component
CrownFrontEndComponent.Setup保存MapId、Players深快照、FirstPlayer。每槽记录Control、RoleId、Faction、LastLocalFaction/HasLocalFaction、ColorRgb和Team；SetupChanged通知刷新，Loading和LoadError决定入口状态。CrownSetupRules在面板刷新中只检查角色身份、活动人数、队伍、颜色及地图容量；打开页面、切图、角色列表和角色选择不检查行为树、黑板、兵种与科技内容，完整角色和地图校验保留到开始战斗；允许零本地玩家，全 AI 与本地对局共用配置就绪提示，加载失败时显示错误。角色科技校验使用包含自带技能的单位属性。新建默认本地帝国与执政官共和国；旧无身份AI设置要求重选，不静默改阵营。RoleId保留在ArmyState中，当前没有整场对局文件的加载入口。
玩家行通过等级数字左、右两侧的按钮递减、递增 AiResourceLevel。两个按钮通过 UiEventListener 的悬停事件打开通用说明窗，移出时按箭头关闭。该值随席位快照传入战斗，并随战斗状态还原到席位。角色 AI 的有效范围为 0 至 5，本地与关闭席位的有效值为 0。预览与回合结算均在 SettleResources 中按每级 10% 计算基础产出加成，角色固有的发展储备另行计算。

### 1.2 Csv和ScriptableObject配置项

本地玩家阵营选择读取CrownFaction枚举与CrownFactionCsvData，当前提供帝国、共和国、哥布林、北境之民、沙漠游牧民和狼人阵营。阵营选项从 CrownFactionCsvData 读取 EmblemKey、DifficultyStars 和富文本简介 DescriptionKey，通过同一选项悬浮窗展示。FactionCSV.StartingUnitId明确地图默认部队的阵营适配：帝国Empire_Spearman、共和国Republic_SwordMilitia、哥布林Goblin_GoblinBoy、沙漠游牧民DesertNomads_Tribesman、狼人阵营Werewolf_Farmer。CrownStages初始化地图Units/Guards时使用，Startup.Players.Units中的显式单位保持原输入身份。哥布林和沙漠游牧民各有独立的主城配置，共用经济、占地与生产规则。

AI 角色头像为可选表现资源，不参与角色可选资格校验。缺失时操作者显示框与下拉选项使用黑色填充，战斗身份保留空头像键，不借用本地玩家的个人头像。
CrownMapCatalogData提供地图、MaxPlayers与出生配置，当前目录含林岭争途与安塞列岛；作者数据支持2—8槽，每槽独立SpawnPoint出生村庄和合法单位出生。出生村庄固定2×2，可单独配置产出；ActiveMap只把启用槽位替换成阵营主城，关闭槽位保留中立村庄。初始资源读取规则配置。CrownPlayerColors提供八种颜色。

地图预览头像读取本地 CrownPreferences.Current.PlayerPortraitKey 或 AI 角色 PortraitKey；本地未配置头像和 AI 缺失头像均保留编号，不互相借用头像。

CrownAiRoleCsvData由Crown数据组加载，保存角色显示信息与入口JsonKey；入口JSON加载完成后，DataApi以CrownAiRoleData按角色id提供名称、难度、所属阵营、人物资料和行为树key。角色预览通过本地化Biography显示简短背景与以兵种编成、战斗方式为主的介绍，正文首行显示阵营及本地化难度标签，角色背景之后用本地化格式单列 RosterText。CSV 的 DifficultyStars 为 1 至 5 的整数，用等量实心星和补足五颗的空心星显示。列表包含本地玩家、镇长、执政官、男爵和关闭；角色条目由启用索引及DisplayOrder产生，男爵固定为帝国阵营，名称、难度星级、堡内坐姿头像与人物介绍均由配置提供；缺失、停用或阵营无效的角色显示不可用原因；角色内容错误在开始战斗时提示并保留配置。

## 2. UI界面

原独立UiBuilder经CrownUiEditor.Save对已有ScrollRect的Scrollbar应用共享CrownScrollbarSkin，静态保存轨道、滑块、两端箭头及引用。组件[UiScrollbarArrows](../../../UIItem/UiScrollbarArrows/UiScrollbarArrows.md)沿View初始化和销毁注册/移除点击，显示期间更新可滚动状态，仅无溢出或滚动条不可用时禁用；端点保持可点击与亮度，值通过Clamp01钳制；保留原ScrollRect方向和自动隐藏策略，不创建运行时静态层级。导入参数由CrownScrollbarSkin.ConfigureSampling接入公共ImportArt。
### 2.1 关联界面Controller列表
CrownSetupController组织玩家行、地图行、公共规则和预览。CrownSetupMapPreview在打开及切换地图时，直接读取地图地形与建筑占地，生成草地色块、树石、连通道路和村庄图标，不加载战斗材质、单位或完整建筑模型。村庄按占地面积选择独立构图：小村庄使用主屋与连接侧翼，大村庄使用中央主屋和左右两座侧屋，共享庭院水井与短围栏。小村庄保留原版构图比例；大村庄各房屋等比缩放。现有出生村庄与十字村庄使用小图标，横长村庄使用三屋图标。庭院采用交叠的自然椭圆轮廓，不描绘占地格子或外框；整体面积随实际占格数缩放，长宽参考占地比例并限制极端拉伸，不逐格拼排建筑。预览细节由 CPU 几何绘制：淡网格与草地小笔触、分层树冠及投影、多面岩体、共享边铺满的连续道路、房屋屋檐与烟囱；不读取战场纹理、运行纹理适配器或使用战场种子。相邻路格按方向合并为连续矩形，并排路格及交叉点不留网格孔洞；桥栏只绘组合区域外缘。地形类型和建筑占地在每次绘制前生成线性索引，邻接判断不再反复遍历地图配置。普通规则修改复用预览。首次绘制后将PNG缓存到 `%LOCALAPPDATA%\BbxStudio\Crown\Cache\Maps\<地图内容SHA-256>\`，随后打开页面或切回地图优先读取磁盘缓存；文件名使用排除地图ID的内容指纹前缀及CacheVersion，地图变化或绘制版本递增会重建，每个内容目录只保留当前绘制版本。缓存写入先完成同目录临时文件，再原子替换；缺失、损坏、尺寸不符或目录不可写时继续现场绘制。当前内容未变时复用同一Sprite，尺寸相同复用纹理和绘图缓冲；缓存加载不分配CPU绘图缓冲。隐藏、关闭和销毁时释放纹理、Sprite与缓冲，磁盘缓存保留。完整战场预览在每轮加载页Open时由CrownMapPreview准备，结束加载后Close释放并回池；进度变化采用底层通知，只更新进度显示，菜单地图选择不触发加载页准备。Profiler标记CrownSetup.SelectMap、CrownSetup.Refresh、CrownSetup.PlayerRow.Bind和CrownSetup.Preview.Render用于区分选择回调、刷新、玩家行与缩略图耗时，完整帧仍需同时核对其他Controller更新。CrownSetupView仅保存引用。Players和Maps使用UiList及CrownSetupPlayerRow/CrownSetupMapRow，选项使用UiChoiceButton/UiChoicePopup和CrownChoiceOption。CrownUiEditor.Save 将带箭头且使用 UiCrownSurface 的选择框设为 TintOnly，普通按钮沿用 EdgeMarks。每项Builder与Prefab一一对应，Controller包装节点在Bind设置顶部锚点，View局部位置归零。

页面标题为“遭遇战”。玩家表标题区不再配置 Count 文本，View 与 Controller 无人数统计显示引用。共享下拉面板由页面 Builder 保存为平直细框与拉伸内底，不使用带外凸角的装饰 Sprite。左侧玩家表和规则、右侧简化地图预览及地图列表、底部独立开始/返回。页面 Builder 在两栏蓝色底板上放置主标题。左栏 PlayerPanel 的 Frame 单独绘制三边留白的外底板，PlayerPaper 保留完整纸面，外纸保留原尺寸并在被规则区覆盖的底端裁去卷角，子节点 RulesPanel 按切片透明留边内收，可见直边与外纸对齐。规则标题位于蓝色底板上，RulesPaper 水平拉伸并预留切片透明边补偿，使两侧可见轮廓与底板对齐，承载选择框与校验提示滚动区。右栏内衬贯穿预览和列表。地图预览框降低高度，Image.preserveAspect保证宽或高撑满且不裁切，留白复用规则羊皮纸中心纹理并冷灰着色，外层为浅灰细框。出生编号按实际图像范围和村庄重心定位，颜色随设置刷新，预览文字显示本地化“玩家”与槽位编号；关闭槽位保留关闭提示，不再显示队伍编号。下方滚动区域显示名称、尺寸、容量和地图DescriptionKey本地化简介；简介可在地图编辑器配置，不复用战斗目标。地图列表使用统一蓝底与标题分隔线，ScrollRect绑定常驻Scrollbar，条目仍由UiList复用；CrownSetupMapRowController.Bind写入Image选中底色，点击入口不变，取消独立按钮外框。静态布局由对应 Builder 维护，预览留白纹理的导入参数由 CrownUiEditor 维护，Builder在独立临时编辑场景构建并恢复原活动场景。旗帜保持完整比例，玩家色块独立。弹窗支持方向键、Enter、Esc、滚动、向上展开及占用禁用原因；外点仅关闭，注册选择器之间可单击切换。

操作者已选显示框使用原色头像，保留上下留白；角色阵营由角色确定，UiChoiceButton.SetSelectable(false)隐藏按钮背景和Arrow并禁用请求，只保留旗帜与名称；没有锁定文案。切回本地恢复最近本地阵营及选择控件。菜单 UI 场景注册局内共用的 CrownAttributeTooltipController，UiChoicePopup 以选项为锚点调用 Open 并传入标题、正文与头像，鼠标延时预览并提供跨隙宽限，键盘切焦点预览；正文独立滚动，预览不提交角色。选项行取消独立九宫格外框，以纯色行和分隔线呈现，图标限制在可用区域内并裁剪。CrownPageInputSystem仅从取消快捷键处理页面退出，右键不再取消下拉或退出配置。背景引用独立河谷原画，人物与背景Importer保留源尺寸。
### 2.2 每个Controller监听的Component变量
使用ModelWrapper.CreateVariableDirtyListener，以Show生命周期绑定SetupChanged。公共规则回调在OnCrownShow绑定，适配Stage/Controller回池重用。业务变更发送SetupChanged，不在View持有状态。

RefreshSpawns 随同当前设置快照更新 SpawnPortraits：头像置于独立圆形 Mask 内，外侧 SpawnColors 与 Outline 保留，存在头像时隐藏 SpawnNumbers，下方玩家标记保留；关闭槽位、无效地图或缺失头像时清理旧 Sprite。颜色按钮 Prefab 不含 Label，UiChoiceButton.Set 支持空 Label；行内按钮由 CrownSetupPlayerRowUiBuilder 经共用 Choice 入口配置，复用其他选择框的 Crown_UI_PrimaryButton 圆角切片及采样参数，使用与其他选择框一致的高度并缩小方形色块，保留锚定右下角的小 Arrow，字形下界与色块对齐；玩家行 Builder、Bind 的行高/间距以及 Refresh 的列表内容高度同步调整，避免放大后的边框重叠，CrownSetupPlayerRowController.Bind 通过 Set 的 iconSize 参数保持色块尺寸，刷新时不会恢复为通用小图标。展开面板和选项背景共用 CrownUiColors.ChoiceBackground，行内选择框沿用其他选择按钮的蓝底图片；CrownChoiceOptionUiBuilder 将 Button.targetGraphic 绑定到最后一个子节点 Highlight，通过原生 ColorTint 控制半透明白色覆盖层，悬停和键盘聚焦同时提亮背景与色块，正常状态覆盖层透明。颜色选项仅传色块，复用选项行在无名称时隐藏 Label，恢复文字选项时重新显示。颜色下拉的全部选项均可选，不传占用原因；SetColor 在目标色由另一活动玩家使用时先把当前色交给对方，再更新当前行，通过一次 Changed 通知刷新双方与出生标记。空闲色直接设置，自身色保持不变；关闭槽位不参与互换。纯色列表由 UiChoicePopup 自动适配按钮可见宽度，UiChoiceButton.PopupHorizontalInset 排除装饰图片两侧透明留边，并同时收紧展开定位边界；其他选择器默认零保持原行为。行高由色块高度与留白决定，不随宽度增大；定位焦点前刷新 Canvas 布局以取得当前 viewport 尺寸，首尾颜色保持可达。CrownChoiceOptionController 使用居中方形色块并隐藏文字、勾选和分隔线，回到普通选项时恢复原布局。重新启用槽位发生颜色自动分配时不生成颜色提示。CrownSetupPlayerRowUiBuilder 与页面 Builder 均在临时编辑场景构建并恢复原场景。
### 2.3 不同Controller之间的跳转关系
CrownMenuController打开配置；返回保留草稿。切小地图经通用确认后原子迁移，取消不改变草稿；关闭槽保留行配置，恢复时只为冲突行分配空闲色并提示。开始复制启动快照，经完整角色内容、结构及地图校验后调用EnterBattleStageGroup；失败留页显示原因。

## 3. 所属GameStage
依赖CrownBaseStage，界面属于CrownMenuStage。编辑源Assets/Scenes/UI/CrownMenuUI.unity中的Connected Prefab，经公开Exporter导出Assets/Resources/Crown/UI/CrownMenuUI.asset；三个动态条目使用正式预加载资源。
