## 1. 实现方式

六对View/Controller与独立Builder接入原UI场景及导出链；一阶必选、单位一览与来源提示读取统一规则，动态名单和槽复用既有UiList。

## 2. 验收

### 2.1 验收方式

通过。主代理经CrownBattleStageEntry→GameStageEntryLauncher.Start进入安塞列岛，G1实际八待选、三阵营长名单、升级/易主和互斥；首次美术不通过，执行UI修正趟次1，与G2容量/AI功能合并复验，不额外重开。A0及修正后的正式Prefab编排检视负责ART，实际流程log负责FUNC。

两趟原日志/摘要统一归属机制篇`AutoDoc/Temp/unit-bonus-loadout-system-G{1,2}-{flow-log,functional-result}.md`。本篇initial、retry-1 attempt保留失败/关闭经过；未用审查结论代替验收。原型是节选，实际名单完整帝国12/共和国11/哥布林11。

### 2.2 美术资产验收

正式资产为`Assets/Resources/Crown/UI/`下Assignment、Overview、Tooltip、Group、Row、Slot六个CrownUnitBonus/UnitOverview Prefab；三页面配置源`Assets/Scenes/UI/CrownBattleUI.unity`，导出同名资源18项，Overview位于Pages、Assignment/Tooltip位于Modal，均默认隐藏。三个动态项经原PreLoad预初始化。

| case/本篇原编号 | 直接编排证据及结果 |
| --- | --- |
| A-ASSIGN / ART-01 | 通过。蓝金外框/暖纸详情、居中标题进度、来源条、左滚动名单、右完整插画、确认前后容量、效果/来源两卡、固定确认；无关闭/返回/跳过。静态装饰层补偿透明留边，按钮逻辑区域与图像分离，正文不压页脚。G2真实候选及Reserve说明可读。 |
| A-OVERVIEW / ART-02 | 通过。Board只新增一枚单位图标，无顶部文字/箭头；左侧面板内标题、真实总部模型/三组名、兵种插画、外部等级及计数。名单纵滚，88间距槽横滚，七槽尾部可达，名称及4/7固定，无库存区；右侧结束回合/资源保留。 |
| A-TIP / ART-03 | 通过。四简约图标、灰色空槽与外部等级明确；四禁用原因区分。520宽提示按来源长度增高，图标/标题/效果/来源/目标分层，全部Graphic射线false，屏内夹取。中英文实际一览与提示各57文本overflow0、有效字形越文本框0；开发强制页两语言无溢出，实际强制页目检居中和留白通过。 |

主代理最终并排复读两张原画与G2成品：边框、纸面、完整人物、效果卡及固定确认已尽量还原。保留现有立绘/总部模型和公用纹样，因此不是像素级重绘；完整名单比示意节选更长，7槽按规则横滚。实际GameView1101×519，内容区1920×1080；没有宣称穷举所有分辨率。补充图片在本篇media的G2-*.png，正式方式仍为流程log及资产编排，不依赖单张照片判功能。

### 2.3 程序功能验收

| case/本篇原编号 | 操作及直接结果 |
| --- | --- |
| F-MANDATORY / FUNC-01 | 通过。G1/G2一阶完工真实强制页，Cancel事件不能关闭；外部射线命中Shade，结束/移动/其他菜单受阻，权威队列也拒绝。普通农田/商站/HQ不触发，II升级不再次选择。 |
| F-MANDATORY / FUNC-02 | 通过。切候选不写来源/槽，合法确认只一命令；双击没有重复效果，最后确认后阻挡归零。 |
| F-MANDATORY / FUNC-03 | 通过。G2同时真实检视Full、Duplicate、Locked、Reserve；Reserve农兵征募会耗尽后两铸剑的合法分配，按钮不可确认，改选长矛兵后继续。没有卸下/库存绕行。 |
| F-OVERVIEW / FUNC-04 | 通过。真实顶部按钮展开、再按/取消/外部关闭及切换既有菜单；互斥先收旧页再处理横幅，当前战场选中Building未变，关闭不残留blocker。 |
| F-OVERVIEW / FUNC-05 | 通过。G1三阵营12/11/11完整普通名单，三组真实等级名称、生产顺序、未解锁可见/灰化，滚到底；无英雄/召唤。G2七槽按快照显示，名称和计数固定。 |
| F-TIP / FUNC-06 | 通过。G1实际升级原槽、自然失去释放槽、重占不继承。G2真实EventSystem PointerEnter显示医馆II/+5，提示不拦射线且在屏内；实际Surrender使来源消失时即时关闭提示、4槽→0，AI来源保持。 |
| F-MANDATORY / FUNC-07 | 通过。G1八项按稳定顺序显示进度、逐一确认，名单实时更新；G2两项及三项待选连续处理，结束前不能回战场，最后blockers0。 |
| F-OTHER / FUNC-08 | 通过。G1换本地拥有者时自己的待选先处理；G2真实AI自动为自身来源选择，不出现本地代选窗口，同队同兵种不共享来源。 |

## 4. 详细审查意见

最终结论：**通过**。初始一次Plan及round-1代码审查通过，原动态HeroUpgradeChoice单例查询问题已去除并回归。首次ART-01～03因装饰/按钮及卡片层次与原画差异判失败，没有以功能通过掩盖；修正趟次1完成必要Builder/View/文本差异，未改玩法。

本趟唯一独立复审round-2原结论“不通过”：R2-01共用Frame误启Tooltip面板射线。主代理按该成立意见同趟修正，原Builder重建与Exporter等价重导true，所有Tooltip Graphic.raycastTarget=false，G2真实悬停、关闭再入、边缘及失去刷新通过。原审查保留，不伪称独立round-2通过，不追加reviewer；无未关闭硬阻塞。retry-1实际重新验收通过，结束回路，未执行retry-2。

框架上沿MVC、UiList池、生命周期及正式编辑场景导出；无运行时建页、手写导出、直接内部管理器或平行合法性规则。CrownUiEditor仅新增可选按钮像素密度，缺省保持其他界面；装饰静态子层不扩大命中，槽区和提示输入边界经复核。首次字体探针读到空TMP池数组残留的12条是假阳性，改为characterCount后两语言均0，未改产品字体来绕断言。

入口/CSV已原样恢复，Main未脏，测试脚本无遗留。当前范围未发现文字超框、排列/中心错位或生命周期阻挡残留；共用素材与原画局部纹样差异如上如实保留。Git未接入的提交处理见批次报告。
