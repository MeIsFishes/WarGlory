# 战斗日志UI

## 1. 核心数据来源
### 1.1 Component
CrownBattleComponent.State.History保存按成功行动归组的CrownActionLog。每组保存行动发生时的轮数、行动方、修订号、动作名，以及各观察者当时合法可见的文本。同队可见性来自统一共享情报，败退后的历史继续保留。CrownBattleLog在事件发生时捕获可见性和名称，不用当前地图反推历史。死亡单位回池后仍能显示名称。新记录的名称和文案以 `[loc:CROWN_...]` token 保存，数字与当时可见信息保留，CrownLogController 显示时通过 CrownLocalization.ResolveMessage 按当前语言解析。旧版本已保存的普通文本保留原文，不改写历史。

Pending记录通过项目对象池分配，提交、失败及Stage卸载时回收；持久历史随对局状态保留。表现游标、倍速和跳过不写历史。

### 1.2 Csv和ScriptableObject配置项
CrownUnitCsvData提供兵种名称和攻击次数，CrownRulesData提供占领阈值。页面使用既有字体和Crown UI面板资源，没有独立日志配置。

## 2. UI界面

原独立UiBuilder经CrownUiEditor.Save对已有ScrollRect的Scrollbar应用共享CrownScrollbarSkin，静态保存轨道、滑块、两端箭头及引用。组件[UiScrollbarArrows](../../../UIItem/UiScrollbarArrows/UiScrollbarArrows.md)沿View初始化和销毁注册/移除点击，显示期间更新可滚动状态，仅无溢出或滚动条不可用时禁用；端点保持可点击与亮度，值通过Clamp01钳制；保留原ScrollRect方向和自动隐藏策略，不创建运行时静态层级。导入参数由CrownScrollbarSkin.ConfigureSampling接入公共ImportArt。
### 2.1 关联界面Controller列表
CrownLogController负责观察方过滤、倒序分页、滚动内容高度及输入阻塞；CrownLogView保存静态引用。CrownLogUiBuilder.Build显式生成Prefab，CrownUiSceneAssets.BuildBoardScene从真实编辑场景通过UiSceneExporter导出。

### 2.2 每个Controller监听的Component变量
当前无变量监听器。显示时读取稳定状态并固定当前观察方，每页最多8组可见行动。显示期间UiBlockers加1，隐藏时归还；Presenting和Handoff阶段拒绝显示。隐藏历史不计入观察方页数。

### 2.3 不同Controller之间的跳转关系
CrownBoardController的“战斗日志”按钮打开页面；返回按钮与CrownPageInputSystem统一返回输入关闭。较早/较新按钮翻页，到边界时禁用。敌方部分可见行动的组标题使用“战场记录”，不暴露其视野外最终指令。

攻击、反击和散射记录击数、盾血损失及剩余值；提前死亡仍保留原计划攻击次数。散射空落点、治疗、移动、占领和指挥加成分别成行。坐标与棋盘详情一致，使用从0开始的地图坐标。

## 3. 所属GameStage
依赖CrownBaseStage，属于CrownBattleStage；编辑源Assets/Scenes/UI/CrownBattleUI.unity，导出Assets/Resources/Crown/UI/CrownBattleUI.asset。日志仅存在于当前对局内存，退出对局后清理。
