# 据点建设菜单

## 1. 核心数据来源

### 1.1 Component

`CrownMapEditorComponent` 保存 EditingMenu、选中路线/阶段、地图修订号、ConstructionBufferRevision，以及独立 EditingEffects 缓冲和模拟阶段序列。`CrownSettlementMenuRules.Open` 深拷贝目标菜单；Edit 原子修改父缓冲，自动清除过期效果子缓冲和模拟结果。SetNodeEnabled按模板VisualId开放或关闭节点；AddRoute支持直接选择固定根节点，AddStage仅开放其固定后继，复制拒绝。关闭节点从该阶段截断后续链，维持剩余前后链接。未知节点或缺少前置时在修改缓冲之前拒绝。

### 1.2 Csv和ScriptableObject配置项

林岭地图的CSV索引指向JSON中的完整阵营模型与道路，字段见[地图内容与据点配置](../../Gameplay/map-content/map-content.md)。规范完成VisualId集合继续定位整村状态及过渡，JSON选择对应阵营图片；安塞列岛保留原建设规则和占位外观。

模板、Visual及菜单结构继续校验固定路线、前置、互斥和容量。编辑器中的阶段预览与模拟结果由 `CrownMapPreview.RenderBuilding` 显示完整目标。普通据点的战场建设卡与悬停详情共用阶段图标，见[棋盘界面](../crown-board/crown-board.md)。卡片绑定只读观察者已知状态，不扣费、不执行效果或修改草稿。战场据点建设与升阶立即完成并显示完整成品，费用在条目和详情中显示非零资源图标及数值，不触发施工聚焦；预览仍使用正式施工资源；占领继续清除功能建筑、订单及原拥有者来源。

内置林岭长形村庄开放granary/market，十字农庄开放mill/post；这些玩法ID、路线与累计建设规则保留，表现使用对应完整模型。

## 2. UI界面

原独立UiBuilder经CrownUiEditor.Save对已有ScrollRect的Scrollbar应用共享CrownScrollbarSkin，静态保存轨道、滑块、两端箭头及引用。组件[UiScrollbarArrows](../../../UIItem/UiScrollbarArrows/UiScrollbarArrows.md)沿View初始化和销毁注册/移除点击，显示期间更新可滚动状态，仅无溢出或滚动条不可用时禁用；端点保持可点击与亮度，值通过Clamp01钳制；保留原ScrollRect方向和自动隐藏策略，不创建运行时静态层级。导入参数由CrownScrollbarSkin.ConfigureSampling接入公共ImportArt。

### 2.1 关联界面Controller列表

CrownSettlementMenuController负责菜单工作副本、输入和模拟；CrownSettlementStageRowController负责阶段行选择；删除使用CrownConfirmationController。

界面列出模板全部固定节点，按RouteId和Level排列。勾选根节点直接开放对应路线，升级前置未开放时禁用勾选；开放节点可以选择并编辑名称说明、费用和效果。关闭节点使用确认页面，明确说明同时关闭全部依赖升级，并同时关闭后续升级。新增/复制路线、复制阶段及模型切换控件已移除，互斥输入只读。输入框保留未提交文本；切换或应用前转换整数，失败保留输入及原菜单，不静默取零。阶段名称与说明支持本地化键或作者原文，通过DisplayName/DescriptionText查询LocApi；只修改费用时保留原键，修改名称说明时写入编辑文本，相关输入关闭富文本。阶段行、战场建设条目、属性来源及建设事件使用相同的本地化显示规则，建设条目同时显示阶段说明和自动效果。

PreviewRoute 使用临时选择状态调用运行时同一 Eligibility，不创建战斗、扣费、产生事件或执行 Task。初建和升级各消耗一次累计额度，升级替换当前最终阶段，费用累加；拒绝候选不写入模拟序列。模拟滚动区显示最终阶段、费用、种类、额度及最终阶段的全部自动本地化效果；升级后不重复统计旧级效果。改动节点会清除模拟序列。页面语言变化刷新固定标签与说明，保留未提交输入。

### 2.2 每个Controller监听的Component变量

Apply 调用原地图 Change 一次提交整个菜单，形成一个 Undo；返回清理缓冲并丢弃未提交输入。Controller 通过 ModelWrapper 的 Show 生命周期监听 Changed，地图修订导致缓冲失效时隐藏，换目标/隐藏/关闭释放行和模型引用。菜单显示期间 MapEditor 阻止底图指针编辑和快捷键；确认删除使用现有确认页面。

### 2.3 不同Controller之间的跳转关系

效果编辑规则已有 OpenEffects/CancelEffects/ApplyEffects、增删复制、过滤标签和包含/排除单位入口。子缓冲独立于父菜单，应用只回父缓冲；标签校验拒绝 None/未知值，排除优先。当前 Prefab 的效果入口打开CrownSettlementEffectsController；子页显示期间父页CanvasGroup隐藏并停止交互，父工作副本保持，子页关闭恢复。效果说明为按配置生成的只读本地化文本，详见[效果编辑](../crown-settlement-effects/crown-settlement-effects.md)。


## 3. 所属GameStage

地图编辑器的据点属性入口调用 `CrownSettlementMenuController.EditSettlement`，打开 Group1 默认隐藏的建筑菜单。静态结构由 `CrownSettlementMenuUiBuilder` 生成对应 Prefab；源场景为 `Assets/Scenes/UI/CrownMapEditorUI.unity`，经 `CrownUiSceneAssets.BuildMapEditorScene` 实际导出。阶段行独立使用 `CrownSettlementStageRowView/Controller/UiBuilder`，通过预加载映射和 UiList 复用。
