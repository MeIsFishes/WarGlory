# 团队结算UI

## 1. 核心数据来源

### 1.1 Component

CrownBattleComponent.State的Winner、Armies、Round及VictoryReason。WinnerTeam把获胜代表玩家映射到队伍；名单保留所有启用参与者，包括已败退队友，关闭槽不显示。

### 1.2 Csv和ScriptableObject配置项

通过 CrownFactionCsvData 读取胜方旗帜、参战者的小旗和阵营名称。

## 2. UI界面

### 2.1 关联界面Controller列表

CrownResultController显示时从UiList.ModifyCount复用CrownResultPlayerRowController，Bind设置旗帜、独立颜色、玩家/队伍/阵营、存活或败退及征募/损失/占领统计。没有额外持久状态或单独监听；View只保存序列化引用。

### 2.2 每个Controller监听的Component变量

CrownResultController 显示时读取终局快照，CrownResultPlayerRowController 在绑定时读取参战者状态。两者均无持续监听。结果列表按行布局，Controller包装根顶部锚定，位置与父内容高度按行索引、条目数和间距计算。滚动重新打开回顶部，标题及操作按钮固定。显示时增加UiBlockers并借用Board终局地图；两张世界合成面板和相机投影同步切换至结算视口，地图内容保持固定；隐藏时归还锁，并恢复棋盘视口、相机 Pan 与 Zoom。若棋盘已进入销毁流程，只清除地图借用状态。

### 2.3 不同Controller之间的跳转关系

结果页通过 CrownTeamRules.WinnerTeam 和观察玩家队伍区分胜负，平局隐藏胜方旗。CrownResultPlayerRowController 以独立列显示征募、损失、占领和状态。点击地图或查看战场隐藏结算；再来一局由原State生成StartupData；调整对局返回菜单并打开Setup；返回主菜单走正式StageGroup。页面/条目分别由CrownResultUiBuilder和CrownResultPlayerRowUiBuilder生成，条目通过公开预加载导出，沿用UiList池化。

## 3. 所属GameStage

CrownBattleStage。Prefab位于Assets/Resources/Crown/UI/；编辑源Assets/Scenes/UI/CrownBattleUI.unity，Connected源经UiSceneExporter导出到同名CrownBattleUI.asset。
