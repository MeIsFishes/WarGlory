# 单位玩家色表现

## 1. 核心数据来源

### 1.1 Component

`CrownFrontEndComponent`持有按源色板、玩家色与绘制用途复用的染色材质。单位视图使用实际绑定精灵的资源名选择源色板。

### 1.2 Csv和ScriptableObject配置项

单位和模型配置提供头像及动画组，`CrownAnimationData.Sequence`提供实际帧键。源色板识别由`CrownPlayerColors.SourceProfile`统一处理；`Crown_UnitDye.shader`按色板识别可染色布料，保留原图明暗与非染色材质。

约翰的动作帧和逐级预览共用 `Crown_John_L` 前缀及红色源色板，胸口十字、袖布与披风沿既有玩家色材质换色。锤面的暖金十字与箍边位于红布色板范围外，随当前素材保留金属本色。招募胸像保持原画色。 [约翰资源索引](../../../Project/Units/empire/imp-john.md)。

乔治的五级正式动画帧采用 `Empire_George_Level` 前缀，等级预览采用 `Crown_Empire_George_Level` 前缀。两者共用既有红色源色板，绯红纹样通过当前玩家色材质染色。两种授勋外观的正式帧（`Empire_OrderKnight_`、`Empire_SquireCavalry_`）及相应的独立预览也使用红色源色板。骑士团骑士的披风、滚边和十字随玩家换色，象牙白底布、木枪和钢盔保留材质色。

`Crown_NOR_`使用低饱和蓝布色板，霜翼专用前缀保留独立识别。射击军的既有`Crown_Northern_Streltsy_`攻击资源同样使用低饱和蓝布色板，使待机、近战和射击一致；资源键与GUID保持原值。

`Crown_GOB_GrizzikFusion_Outlaw_`的预备姿态及独立预览`Goblin_GrizzikFusion_Outlaw_Preview`使用既有低饱和蓝布色板7，覆盖面巾和腰布。灰蓝原图在待机、疲劳、移动、刺击、射击及受击时沿同一源色板染色，绿皮、钢木和燃烧箭的橙黄火焰保留原材质色；预览以实际资源名进入相同路由。这一资源色板映射不创建可用单位或战斗行为。

屠夫沿用稳定精灵前缀`Crown_GOB_GrizzikFusion_ArmoredOgre_`，当前十姿态使用同一既有低饱和蓝布色板（Profile7）处理灰蓝工作围裙，替代普通蓝布识别；米色衬衣、绿皮、挂肉与钢木保留原材质色。此处只增加来源色板路由，未修改着色器或增加玩法绑定，EditMode预览同样按实际帧键取色板。

格里兹克英雄、基础与双项外观的独立预览沿普通A资源名追加`_Preview`，保留原前缀，直接进入同一SourceProfile分支。`CrownPresentationData.DyeExclusions`按精灵键提供可选UV保护矩形，英雄预览的保护区域由原普通A矩形按正式预览裁口换算；原动画保护不变。`ConfigureSource`同时提交色板与当前精灵的保护区域，预览不额外增加色板别名或运行时坐标换算。

## 2. 逻辑驱动

### 2.1 System

当前没有独立的单位染色System，由已有视图绘制路径调用。

#### 2.1.1 重要的System顺序依赖

先绑定当前精灵，再按其资源名取得染色材质；动作换图沿相同路径更新，不能沿用不匹配的源色板。

### 2.2 StageListener

当前没有独立的单位染色StageListener。

### 2.3 关联Task启动入口

当前没有独立染色Task。动画Task仍只提交原姿态、位移、虚影及效果参数，染色不改变战斗结算。

### 2.4 调用链路梳理

视图绑定精灵后，经`CrownPlayerColors.Apply`使用原材质缓存及着色器完成玩家色表现；原生精灵和UI Image均沿此路径。主要入口为`CrownPlayerColors.SourceProfile/Apply`、`CrownFrontEndComponent.DyeMaterial`与`Crown_UnitDye.shader`。Edit Mode姿态审图也按实际精灵名选择源色板。

## 3. 所属GameStage

沿既有Crown前端、战场与地图编辑器视图使用，不增加GameStage。编辑器姿态审图在隔离预览场景中执行。
