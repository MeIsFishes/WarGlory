# 王冠与宪章 UI 美术文档

## 1. 文档范围

本文集中维护跨界面复用图片与稳定风格分组，并提供独立界面文档索引。项目级形状、线条、色彩和纹理以[美术风格总文档](../Style/art-style-overview.md)为准；每页专属图、构图和规格在对应模块维护。界面交互与数据流程属于程序、设计文档。

## 2. UI 通用资产分组

### 2.1 UI-STYLE-001 深蓝黄铜

**风格说明**：沿用总风格的海军蓝绘画纹理、黄铜细边、浅色衬线字与暖羊皮纸。面板和纸面分别应用共享乘色，保留纹理及边框。公共风格只维护这一组。

**适用范围**：主菜单、配置、战场 HUD 及对局内信息页面。

已整理的科技、技能、英雄升级图标、头像及公共 UI 图片采用完整源图与运行图分离：通用源图位于 `ArtSources/General/Originals/`，沿运行图相对 `Assets/Resources/` 的路径归档；已有动画专用源图继续保存在 `ArtSources/Animations/Originals/`。Resources 中对应运行图按参考布局的最大实际显示像素导出，共用图集计入所有使用位置及缩放，单元边界对齐像素。现有资源键、配色、留白与 Sprite 引用保持一致；按文本内容动态拉伸的浮窗分隔线保留原精度。

阵营页眉旗运行图为 128 方形，跨界面 AI 角色头像为 308 方形，兵种加成图标为 112 方形；竖旗按菜单最大显示框保留纵向比例。等级圆框、经验填充和底槽继续使用原裁切精灵，缩小画布时同步切片边界、Border 与 Pixels Per Unit，保持九宫格端部的显示厚度。编辑器工具纸面和配置规则纸面按边角及拉伸中心的最大采样需求导出；动态长面板、滚动条和文本分隔线保留满足其伸展范围的精度。

回合身份提示采用该组的深蓝干刷底图、低饱和玩家色边缘、无框放大头像与浅色衬线字。背景使用可染色的中性透明笔刷分层，头像使用既有个人或 AI 图像并沿横幅实内轮廓柔和裁切，淡笔触和孤立碎边不透出头像，玩家色边缘覆盖在头像上方且中心透明，缺失时纯黑填充；灰度噪声仅用于固定位置的渐显渐隐，暖白扫光从渐显中段开始，依次经过头像与名称字形一次，并在既有横幅总时长内放慢完成，具体构图与素材复用见[战场 HUD](battle/battle.md)。

战场待播队列复用 `Assets/Resources/Crown/Art/UI/Crown_UI_Parchment.png` 暖纸纹和 `Crown_UI_PrimaryButton.png` 蓝金标题，底部控制栏复用 `Crown_UI_Panel.png`。共享乘色仍由CrownUiColors控制；当前行以浅金半透明底与浅色细边识别，正文墨色衬线字、标题浅色衬线字。项目缩略模型保持原比例，名称可换行增加行高，未拉伸建筑图。

| 资产类型 | 共用视觉规格 | 状态与复用约束 |
| --- | --- | --- |
| 深蓝面板与标题 | 海军蓝绘画纹理、黄铜细边、小角饰和浅色标题字 | 面板保持九宫格边角；竖向梯形标签保持完整比例，不把所有标题装饰都作九宫格 |
| 羊皮纸与正文内衬 | 暖纸色、浅纹理与深褐文字，边缘保留画笔质感 | 共享乘色保留纹理；背景图等比裁切，纸面边框按切片规则拉伸 |
| 按钮与输入皮肤 | 蓝金按钮和浅纸字段、细边、留空中心，不烘焙文字 | 普通、悬停、按下、禁用与危险状态沿共享着色；小控件避免大面积透明留白 |
| 资源与属性图标 | 资源意象与属性符号采用图集或独立透明图，粗简轮廓、克制细节；贡品为三个叠放的俄式布包，红蓝色块、单条金饰边及简洁绳结，暖光与深褐描边匹配食物和黄金，不使用写实布纹与密集刺绣 | 按可见主体对齐尺寸，保留各类源比例。攻击详情标题左侧使用透明的 24×24 小图标。单剑、木弓、紫晶法杖和治疗杖沿用属性图的灰钢、暗铜、木色与深色细描边。两种法杖只画上半截，放大朝向左上的杖头，保留一小段木柄。治疗杖略偏左下，白色圆珠与右上方的绿色加号分开。深蓝标题栏上提亮图形，保持透明底且不加边框。原画位于 `ArtSources/General/Originals/Crown/Art/UI/Attacks/`。图标与叠字独立，资源用途不可混淆 |
| 命令与状态符号 | 透明背景、清楚轮廓，成组符号保留一致笔触与安全区 | 未解锁、研发、完成等状态复用；等比缩放，按用途着色或保持原色 |
| 滚动轨道、滑块与方向箭头 | 深蓝凹槽、黄铜滑块、浅金箭头；轨道和滑块均为无切角、无内凹及角饰的规整直角矩形，材质纹理克制 | 轨道与滑块使用九宫格保留直角细边；箭头为中性浅色透明PNG，在UI着黄铜色并旋转适配横纵方向，内容不可滚动或控件禁用时变暗，首尾端点保持正常亮度 |
| 等级圆框与经验条 | 深蓝内衬、柔和旧铜圆框及胶囊底槽，哑光铜色填充，低对比纹理 | 文字独立叠加，图片使用原色；圆框等比显示，底槽切片保留端部，填充按经验比例显示，不加明显高光或辉光 |
| 浮窗分隔细线 | 透明背景、柔和旧铜色直线、克制纹理与轻微淡出端点 | 在属性浮窗的攻击列之间按内容高度拉伸并延伸到底部，保持窄线宽，不添加辉光或强反光 |
| 阵营旗帜 | 窄长主旗采用约 2:3 画布，旗布两侧平行，下端收尖，保留浅色徽记、黄铜横杆与布料折痕 | 旗布可染玩家色，徽记和旗杆保持材质；整体等比，不使用面板切片规则 |
| 专用鼠标 | 32×32 透明画布，淡蓝 #9EDCFA 主体与深蓝 #1F4E70 细轮廓，无纹理、辉光或投影；默认指针为常规斜向箭头，方向提示为粗细一致的圆角折线箭头 | 默认指针与四方向变体共用比例和配色；方向箭头按同一几何轮廓旋转，以包含圆角描边的可见最外尖端作为热点，贴边时尖端与画面边缘对齐，保持原生像素大小，不染玩家色 |
| 界面环境背景 | 宽幅城堡、河谷或地图桌，人物取景背景保留纵向比例 | 低对比地景衬托前景主体；等比裁切，不拉伸风景或建筑 |

全局页面使用居中的16:9内容区，区域外由无纹理的纯黑色UI填充。`Assets/Resources/Crown/Art/UI/Crown_MapOutside_BluePattern.png`仍用于有效画面内的战场地图外侧底纹。

公共滚动皮肤使用 `Assets/Resources/Crown/Art/UI/Crown_UI_ScrollTrack.png`、`Crown_UI_ScrollHandle.png` 与 `Crown_UI_ScrollArrow.png`，归入 UI-STYLE-001 通用资产池。征兵、英雄悬浮选项、日志、建筑详情、配置与地图编辑器等现有滚动条共用该组；背景与滑块保持原配色，箭头通过统一着色区分正常、悬停、按下和禁用状态；到达首尾端点不减暗。滑块运动区域的两端留白缩至20，贴近箭头并保留清楚间隙。

专用鼠标位图保存在 `Assets/Resources/Crown/Art/Cursors/`，默认指针与圆角折线方向变体共用 UI-STYLE-001。素材使用透明背景与抗锯齿边缘，原生尺寸保持清晰。代表性素材：

![淡蓝色默认指针](../../../Assets/Resources/Crown/Art/Cursors/Crown_Cursor_Default.png) ![向右的圆角折线箭头](../../../Assets/Resources/Crown/Art/Cursors/Crown_Cursor_Right.png)

贡品公共图标使用原色透明图 Assets/Resources/Crown/Art/UI/Crown_TributeIcon.png，战场、生产详情和招募卡共用；运行图48×48按最大显示位置导出，完整源图归档于 ArtSources/General/Originals/Crown/Art/UI/Crown_TributeIcon.png。

## 3. 当前主要 UI 界面

地图编辑器主界面的构图及地形卡内边距见[地图编辑器](map-editor/map-editor.md)，沿用UI-STYLE-001共享面板、按钮和羊皮纸。

| 界面名称 | 界面用途 | 主要视觉区域 | UI 风格分组 ID | 使用的通用资产 | 专属美术资产及路径 |
| --- | --- | --- | --- | --- | --- |
| [主菜单](menu/menu.md) | 主菜单展示 | 详见独立页面的视觉构成 | UI-STYLE-001 | 共享面板、纸面与按钮；其他复用见页面 | `Assets/Resources/Crown/Art/UI/Crown_Menu_Backdrop.png` |
| [遭遇战配置](setup/setup.md) | 遭遇战配置展示 | 详见独立页面的视觉构成 | UI-STYLE-001 | 共享面板、纸面与按钮；其他复用见页面 | `Assets/Resources/Crown/Art/UI/Crown_Role_Mayor.png`、`Assets/Resources/Crown/Art/UI/Crown_Role_Consul.png`、`Assets/Resources/Crown/Art/UI/Crown_Skirmish_Background.png` |
| [战场 HUD](battle/battle.md) | 战场 HUD展示 | 战场信息及一体式据点菜单、旁侧悬停说明 | UI-STYLE-001 | 共享面板、纸面与按钮；其他复用见页面 | `Assets/Resources/Crown/Art/UI/Crown_MapBorder.png`、`Assets/Resources/Crown/Art/UI/Crown_MapOutside_BluePattern.png`、`Assets/Resources/Crown/Art/UI/Crown_UI_HeaderFlag_Empire.png`、`Assets/Resources/Crown/Art/UI/Crown_UI_HeaderFlag_Republic.png` |
| [部队生产](production/production.md) | 部队生产展示 | 详见独立页面的视觉构成 | UI-STYLE-001 | 共享面板、纸面与按钮；其他复用见页面 | `Assets/Resources/Crown/Art/UI/Crown_ProductionAttributeIcons.png` |
| [建筑详情](building/building.md) | 建筑详情展示 | 详见独立页面的视觉构成 | UI-STYLE-001 | 共享面板、纸面与按钮；其他复用见页面 | —（复用共享或其他模块素材） |
| [战斗日志](log/log.md) | 战斗日志展示 | 详见独立页面的视觉构成 | UI-STYLE-001 | 共享面板、纸面与按钮；其他复用见页面 | —（复用共享或其他模块素材） |
| [战役结算](result/result.md) | 战役结算展示 | 详见独立页面的视觉构成 | UI-STYLE-001 | 共享面板、纸面与按钮；其他复用见页面 | —（复用共享或其他模块素材） |
| [设置](settings/settings.md) | 设置展示 | 详见独立页面的视觉构成 | UI-STYLE-001 | 共享面板、纸面与按钮；其他复用见页面 | —（复用共享或其他模块素材） |
| [暂停菜单](pause/pause.md) | 暂停菜单展示 | 详见独立页面的视觉构成 | UI-STYLE-001 | 共享面板、纸面与按钮；其他复用见页面 | —（复用共享或其他模块素材） |
| [通用确认](confirmation/confirmation.md) | 通用确认展示 | 详见独立页面的视觉构成 | UI-STYLE-001 | 共享面板、纸面与按钮；其他复用见页面 | —（复用共享或其他模块素材） |
| [加载界面](loading/loading.md) | 加载界面展示 | 详见独立页面的视觉构成 | UI-STYLE-001 | 共享面板、纸面与按钮；其他复用见页面 | —（复用共享或其他模块素材） |
| [科技研发](technology/technology.md) | 科技研发展示 | 分级科技卡、状态角标与说明 | UI-STYLE-001 | 面板、纸面、锁与沙漏 | `Assets/Resources/Crown/Art/Technology/` |
| [属性来源提示](attribute-tooltip/attribute-tooltip.md) | 属性来源提示展示 | 普通说明与横向攻击分栏 | UI-STYLE-001 | 共享面板与滚动皮肤；其他复用见页面 | `Assets/Resources/Crown/Art/UI/Crown_UI_TooltipDivider.png` |

| [地图编辑器建筑配置](settlement-menu/settlement-menu.md) | 路线、升级与费用编辑 | 宽纸面、阶段列表、建筑模型与模拟 | UI-STYLE-001 | 共享面板、羊皮纸与按钮 | `Assets/Resources/Crown/Art/Buildings/Crown_Settlement_*.png` 六组模型 |
| [地图编辑器](map-editor/map-editor.md) | 地形与据点编辑 | 顶部操作栏、地形工具框、据点目录与属性纸面 | UI-STYLE-001 | 共享纸面与现有地图模型 | `Assets/Resources/Crown/Art/UI/Crown_Editor_ToolsPanel.png`、`Crown_Editor_ToolIcons.png`、`Crown_Editor_TerrainPalette.png` |

| [建筑效果编辑](settlement-effects/settlement-effects.md) | 编辑器效果配置 | 靠右纸面、上部配置、下部文字标签与预览 | UI-STYLE-001 | Crown_Editor_Field、Crown_Editor_Button、资源图集 | —（使用公共资产） |

## 4. UI 美术资产缺失



战场临时护盾复用 `Assets/Resources/Crown/Art/UI/Crown_AttributeIcons.png` 的盾形，以浅金乘色和独立“+数值”徽章显示，位于单位底部既有状态区。获取、减少和到期沿同一短暂缩放及当前单位轮廓的淡金反馈，零值淡出隐藏；HP/SP条保持独立。普通与强化伤害复用 `CrownUnit.prefab` 的同一TMP字体及深色描边材质，强化字号24、普通16，位移15/10，时长相同；每单位独立实例，避开HUD遮挡范围。

单位一览的兵种肖像、总部缩略图和资源图标沿用 UI-STYLE-001，见[单位一览](unit-bonus/unit-bonus.md)。
