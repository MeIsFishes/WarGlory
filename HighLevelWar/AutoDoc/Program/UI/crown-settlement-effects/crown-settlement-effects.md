## 1. 核心数据来源

### 1.1 Component

`CrownMapEditorComponent`保存父菜单工作副本、独立EditingEffects、选中效果及地图/父缓冲修订号。效果修改经CrownSettlementMenuRules执行，ApplyEffects只回写父工作副本；外层菜单应用才形成地图Undo。资源效果配置Resource/Amount，属性效果配置Attribute/Operation/Amount和Filter；不保存效果说明译文。

### 1.2 Csv和ScriptableObject配置项

单位CSV提供名称和标签，属性目录提供属性名称、单位、合法范围与适用性。地图Catalog提供目标，据点Visual CSV提供固定阶段，SettlementModel CSV提供该阶段对应的完整据点模型。Loc_zh_CN/Loc_en_US提供带占位符的完整句式。PreLoadUiData注册效果行、筛选行；CrownMapEditorUI.asset由对应编辑场景导出。

## 2. UI界面

原独立UiBuilder经CrownUiEditor.Save对已有ScrollRect的Scrollbar应用共享CrownScrollbarSkin，静态保存轨道、滑块、两端箭头及引用。组件[UiScrollbarArrows](../../../UIItem/UiScrollbarArrows/UiScrollbarArrows.md)沿View初始化和销毁注册/移除点击，显示期间更新可滚动状态，仅无溢出或滚动条不可用时禁用；端点保持可点击与亮度，值通过Clamp01钳制；保留原ScrollRect方向和自动隐藏策略，不创建运行时静态层级。导入参数由CrownScrollbarSkin.ConfigureSampling接入公共ImportArt。

### 2.1 关联界面Controller列表

CrownSettlementEffectsController负责配置、校验、父子缓冲和选择器；CrownSettlementEffectRowController负责效果选择/删除；CrownSettlementFilterTagRowController负责竖排文字勾选。每个View、Prefab、UiBuilder独立对应，重复行由UiList复用。

效果说明通过CrownSettlementEffectText.Description从配置生成只读文本，按当前阶段的效果顺序汇总全部条目，资源、固定属性和百分比使用独立本地化模板。Filter格式化全部/任意/排除标签及包含/排除兵种，运行时匹配仍调用Filter.Matches。说明和当前选中效果的匹配结果分别滚动，匹配区不重复效果标题。页面检测当前语言变化，刷新静态标签、选项显示和动态说明并关闭旧语言弹层。标题图片使用完整阶段据点模型，缺失时清理旧图并显示模型问题。

### 2.2 每个Controller监听的Component变量

主Controller通过ModelWrapper在Show周期监听Changed，并绑定当前会话；地图或父菜单修订失效时隐藏并取消编辑。行Controller接收Bind数据，不向ECS挂裸delegate。关闭时清理委托、UiList和模型，选择器回池再开时重新注册。

### 2.3 不同Controller之间的跳转关系

CrownSettlementMenuController的效果入口调用EditEffects。父页CanvasGroup隐藏并停止交互，工作副本保持；子页应用或返回恢复父页。删除使用CrownConfirmationController。无效数值保留输入并阻止提交；草稿可保留语义错误，发布使用正式组合校验。来源标签及阶段标题通过DisplayName显示本地化名称或作者原文，效果文案不作为运行时权威数据。

## 3. 所属GameStage

地图编辑GameStage使用CrownMapEditorUI，Effects位于Group1默认隐藏；Confirmation位于Group2。源场景Assets/Scenes/UI/CrownMapEditorUI.unity通过CrownUiSceneAssets.BuildMapEditorScene导出。页面内部结构与皮肤由CrownSettlementEffectsUiBuilder及CrownEditorSkin生成，未在Controller创建静态控件。

ValidateMenu在非空建筑菜单上调用CrownSettlementEffectRules.ValidateExecution，经公开TaskApi.ValidateImmediateDefinition检查CrownAttributeSourceSet和CrownGlobalIncome的同步图及Context契约；发布与战斗初始化沿该菜单验证入口使用相同预检。ApplySources和Income在实际RunImmediate前再次验证对应图，错误以本地化ExecutionDefinition附流程key和框架原因返回，不等到付费完工才首次发现错误Context。

科技基准预览共用CrownSettlementCombinationRules.VisitBaselines和CrownAttributeRules.VisitProjection。VisitEffectPreviews只遍历该兵种支持阵营内、影响当前阶段属性或攻击区间的科技子集，Describe读取科技来源，不研究科技、不创建军队。每个匹配兵种列出阵营、基础/相关科技名称、当前选中属性作用前后数值，并按该阶段全部效果共同验证适用性和区间冲突。攻击属性逐攻击配置的基础值投影；不存在对应攻击时采用FinalValue。访客接收的来源列表和投影对象只在回调内借用，不保留。说明与匹配预览继续独立滚动、文字标签勾选，中文和英文使用完整句式占位符。英文效果类型缩短为Unit bonus以适配现有选择栏。


建筑加成后的每项攻击最终次数为1—64；属性目录显示上限，共享来源与组合校验拒绝超限，预览、发布和实际下单使用相同约束。不对攻击次数增加概率机制；优势逐击双掷取高，劣势取低。
