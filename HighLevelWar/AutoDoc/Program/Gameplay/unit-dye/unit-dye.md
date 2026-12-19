# 单位玩家色表现

## 1. 核心数据来源

### 1.1 Component

`CrownFrontEndComponent` 按源色板、玩家色、绘制用途、保护区域、头像分块和全身图材质参数复用染色材质。单位视图使用实际绑定精灵的资源名选择源色板。

`CrownPlayerColors` 使用有序规则表匹配完整键、前缀和名称片段。命中首条规则后停止。融合单位的规则独立匹配，肖像不使用全身材质。`CrownPlayerColors.UnitFinish` 为指定全身动作和预览返回暖色轮廓、笔触、边缘和哑光参数。`ConfigureSource` 将其写入 `Crown_UnitDye.shader` 的 `_UnitFinish`。原图决定染色区域，染色后再调整明暗与纹理，透明度沿用原图。参数全零时跳过处理，头像和法术特效沿用各自原有表现。穆萨的五级动作和对应地图预览共用 MutedBlue 源色板和一组 UnitFinish 参数。头巾、外袍与鞍毯上的蓝紫织物跟随玩家色，杖头宝石与金属镶边保留原色。

### 1.2 Csv和ScriptableObject配置项

单位和模型配置提供头像及动画组，`CrownAnimationData.Sequence`提供实际帧键。源色板识别由`CrownPlayerColors.SourceProfile`统一处理；`Crown_UnitDye.shader`按色板识别可染色布料，保留原图明暗与非染色材质。

同一外观的移动帧与普通待机使用相同的源色板。部分过渡帧使用完整模型名，资源名前缀与待机不同。征募与战场详情按当前模型普通待机第一帧的 SpriteKey 选择色板及保护区域。地图等场景中，帝国红布、共享牧师和哥布林红布的独立预览图按 `PreviewSpriteKey` 识别。食人魔的召唤出场也沿用红布色板。马丁肩披按青绿色识别，共和国旗帜保持原有识别范围。威尔及大篷车使用低饱和蓝布色板，瞭望塔另按明度排除暗窗。

`CrownPlayerColors.FusionProfiles` 统一识别融合单位的动作、移动过渡和独立预览。游荡者系按面巾、红布、蓝布、草裙或叶片材质选色。深色面巾限制在画布上部，并对命中部分提亮。猎鹰、蝙蝠和融合野猪用棕色明暗区分羽毛、翼膜和鬃毛。局部保护由 `CrownPresentationData.DyeExclusions` 按精灵键指定，矩形使用精灵左下角为原点的归一化坐标。

像素头像由 `CrownUnitCsvData.AvatarDyeTile` 指定遮罩。图集以左下角为起点逐行编号，每格 68×68 像素，向上扩展保持旧编号。着色器以对应格的 Alpha 替换全身图颜色判定。狼人像素头像使用第 144 至 157 格。独立英雄招募胸像保留原色。

约翰的动作帧和逐级预览共用 `Crown_John_L` 前缀及红色源色板，胸口十字、袖布与披风沿既有玩家色材质换色。锤面的暖金十字与箍边位于红布色板范围外，随当前素材保留金属本色。招募胸像保持原画色。 [约翰资源索引](../../../Project/Units/empire/imp-john.md)。

乔治的五级正式动画帧采用 `Empire_George_Level` 前缀，等级预览采用 `Crown_Empire_George_Level` 前缀。两者共用既有红色源色板，绯红纹样通过当前玩家色材质染色。两种授勋外观的正式帧（`Empire_OrderKnight_`、`Empire_SquireCavalry_`）及相应的独立预览也使用红色源色板。骑士团骑士的披风、滚边和十字随玩家换色，象牙白底布、木枪和钢盔保留材质色。

北境全身帧按素材分配源色板。猎人的绗缝棉衣使用色板 9，兼顾暖灰色褶皱。边防军、维京人战士和斧战士、僧侣战士、冰女巫基础外观及索菲亚各级使用色板 10，识别偏紫的灰蓝布料并排除高亮风痕。短名、完整动作名、移动过渡和对应全身预览沿用各自的材质规则。钢盔、斧刃和冰晶的局部保护来自 `CrownPresentationData.DyeExclusions`。猎人保护区内仍保留暖色绗缝的换色。

冰霜双足飞龙的 `Crown_NOR_FWY_` 动作与 `Crown_IdlePreview_Northern_FrostWyvern` 使用红布色板 0，识别原画中的颈布。独立肖像沿用普通蓝色板。其余 `Crown_NOR_` 帧默认使用低饱和蓝布色板 7，射击军的 `Crown_Northern_Streltsy_` 攻击资源也走同一色板。

`Crown_GOB_GrizzikFusion_Outlaw_`的预备姿态及独立预览`Goblin_GrizzikFusion_Outlaw_Preview`使用既有低饱和蓝布色板7，覆盖面巾和腰布。灰蓝原图在待机、疲劳、移动、刺击、射击及受击时沿同一源色板染色，绿皮、钢木和燃烧箭的橙黄火焰保留原材质色；预览以实际资源名进入相同路由。这一资源色板映射不创建可用单位或战斗行为。

屠夫的 `Crown_GOB_GrizzikFusion_ArmoredOgre_` 动作帧与 `Goblin_GrizzikFusion_ArmoredOgre_Preview` 共用低饱和蓝布色板，灰蓝围裙随队伍换色，米色衬衣、绿皮和挂肉保留原色。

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
