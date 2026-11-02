# 哥布林二本兵种实施 Plan

## 1. 需求明确

### 1.1 需求对齐

1. 输入：`2026.10.24/goblin-tier-two-roster.md`。2026-10-25用户确认文中补充规则，另明确治疗链选生命比例最低我方、闪电链选最近敌人，留后续法术篇落地。本篇只实现重装哥布林、野猪骑士、食人魔、萨满的真实招募、基础战斗、SP、被动、完整主体动画与单段普通闪电，不接入尚未完成的法术或三本占位。
2. ID：GOB-ARM、GOB-BOAR、GOB-OGR、GOB-SHM；Tier=2。HP/甲/移/食物/金/人口/攻击分别严格为20/3/4/90/0/3/6～12，25/2/5/120/0/3/10～19，80/2/5/0/180/8/21～44，20/0/4/0/75/4/6～12。重装对Infantry+3；三近战射程1，萨满魔法远程1～2且只命中一次。
3. 普通占地1×1，食人魔2×2、Large，无Beast附加标签；野猪骑士Mounted、LandCavalry/Cavalry、无Beast。重装Infantry/ShieldBearer/Armored；萨满Infantry/Mage。视野同类默认4，骑兵与巨型为5；无额外冲锋。生产1个，沿用Tier2即时生产与每回合订单限制。
4. 萨满入场SP20，上限20、己方回合开始+5封顶（初次开局不额外重复恢复）；SP展示与恢复不依赖后篇主动技能是否已授予。本篇暂不授予治疗波、闪电链，不以无效技能ID冒充完成。
5. 食人魔天生被动goblin-poor-defense：“反击时伤害降低50%。”每击统一护甲与减伤后减半一次，再沿统一最低1伤害、最终向下取整与临时盾/护盾/HP链路；不改主动攻击、承伤、反击资格或射程。相同20→10、10→5，奇数最终向下取整。
6. 最低村庄，聚落显示准确锁定原因，大王寨保留前八个实际单位；不能替换一本或提前放三本。阵营与大本营目前代码/配置入口已存在（原篇仍在其独立验收），复用当前真实入口，不改其状态或代替其验收。
   用户2026-10-25追加：原画重装哥布林斧刃方向反了，必须重绘。已将正文图换为armored-goblin-axe-forward-redraw.png，斧刃向前、斧背向后，角色/持斧手不反转；早期反刃Idle候选废弃，全部后续动画按修正版制作与逐帧审计。
7. 验收方式：6.1流程log验收，主代理经GameStageEntryLauncher启动正式StageGroup并实际操作；美术为资产编排检视，无正式游戏截图要求。全部ART-01～05、FUNC-01～07为主干，帝国/共和国既有招募、反击、多格移动与无SP单位为关键回归。不得将编译或代码审查当功能通过。

### 1.2 美术资产验收覆盖

| 原编号 | case | 资产落点、组合与主代理检视 | 通过条件 |
| --- | --- | --- | --- |
| ART-01 | T2-A1 | Additional/GOB-ARM与GOB-BOAR全动作、Previews、Presentation布局、正式Unit染色材质与选中状态 | 裸足、简陋甲与规整木盾/无鞍无镫无盾猪骑士；宽前窄根直斜尖砍刀跨全部帧一致，装备不串用；普通/选中/各玩家色保持身份 |
| ART-02 | T2-A2 | Additional/GOB-OGR、2×2占地高亮与CrownUnitController，技能被动图标/描述 | 巨型绿色大头、笔直同轴木棒、红衣源色独立染色；全四格选中，免费被动说明可读；关联T2-F3/F4/F7 |
| ART-03 | T2-A3 | Additional/GOB-SHM全动作与Preview，握杖、羽饰和前置杖端/层级 | 始终佝偻、无兜帽、赤脚、粗布与羽饰一致；杖端完整，不放大身体冒充直立角色 |
| ART-04 | T2-A4 | 萨满Primary动作、独立单道闪电投射物与ArcaneImpact、现有SP条和信息布局 | 普攻单目标，无链状素材误配；20/0SP均可读，无裁切；关联T2-F5/F6 |
| ART-05 | T2-A5 | 三个哥布林身体与IMP-MIL原生同基线统一尺度编排，骑手骨段分开标定，全部动作覆盖 | 自然站直裸足至裸露头顶为人类2/3，排除帽盔/羽饰/武器/猪；佝偻保留，食人魔和猪不缩为哥布林 |

### 1.3 程序功能验收覆盖

| 原编号 | case | 功能落点、操作和证据 |
| --- | --- | --- |
| FUNC-01 | T2-F1 | Faction/Unit CSV与Economy.Recruit；正式村庄前后查看、升级、各招募一次，记录费用、人口、属性；不足拒绝且不扣费，三本保留一本/二本 |
| FUNC-02 | T2-F2 | Attack BonusTags=Infantry/BonusValues=3，共用攻击数据与战斗操作；步兵和非步兵预览及实际结算对照 |
| FUNC-03 | T2-F3 | 原Footprint与BoardRules移动；食人魔进1格/2格通路、边界/占用终点和5/6步，记录实际动作拒绝/成功与整体占格 |
| FUNC-04 | T2-F4 | 原范围攻击/治疗按单位去重；使用现有真实范围伤害操作覆盖食人魔四格及邻人，核对同一攻击每个单位仅一次；不把新萨满链法术预先纳入 |
| FUNC-05 | T2-F5 | 普通魔法攻击1/2/3距离，指定目标命中6～12基础值、魔法统一减伤/护甲规则、无弹射；记录攻击组 |
| FUNC-06 | T2-F6 | InitialSp、Economy.OwnTurn恢复入口与SP UI；正常招募确认入场20，正式StageGroup用已有StartupData机制声明另一名萨满Sp=0的预耗尽初态，再通过真实结束回合操作记录0→5→10→15→20与封顶；敌方行动不恢复。本篇不验证后篇20SP施法消费，预耗尽初态不冒称实际施过尚未实现法术 |
| FUNC-07 | T2-F7 | DamagePreparing中的反击身份与被动倍率；正式StageGroup真实主动/反击对照并记录事件前后值与预览。T2-T4补充仅功能验收：最小一次性脚本在隔离战局调用生产Resolve/Preview，使用现有属性来源API在该隔离单位配置Strikes=2及固定掷值，验证多段每击一次、20→10/10→5、奇数向下取整和重复Grant；不写正式游戏Component、不复制伤害公式，测试配置只属于隔离输入并回池清理，不代替T2-T2的正式流程log |

## 2. 数据部分

### 2.1 涉及到的数据概览

静态表与作者资产统一DataApi，状态仍属于CrownBattleState/UnitState；不建Component或额外会话。保存技能身份和来源沿原被动生命周期，复用同期CounterDamageReduction属性与统一结算，无本篇新增反击事件载荷或存档格式。

### 2.2 原有数据类与配置改动

| 数据 | 改动 |
| --- | --- |
| CrownUnitCsvData.csv | 四Tier2单位，现有字段配置完整属性、标签、占地、InitialSp；食人魔SkillIds挂天生被动 |
| CrownFactionCsvData.csv | Goblin名册追加四真实ID，保留其他行及现有后续项 |
| CrownAttackCsvData.csv | 四PRIMARY行，复用实际已有CrownAttackMeleePhysical/CrownAttackMagical；重装+3，萨满无Scatter和额外Strikes |
| CrownUnitModelCsvData.csv | 四默认模型，Priority0，Idle/Move/Primary/Hit/Death及共用Impact路由 |
| CrownSkillCsvData.csv | 复用当前工作区已新增goblin-poor-defense Passive行，免费、无主动字段，CrownPassiveAttributes登记Changes=CounterDamageReduction:50:1；二本食人魔与食人魔战士共用同一来源 |
| CrownUnitStartupData / Economy.AddUnit | 沿现有HP/Shield输入增加Sp=-1（沿单位InitialSp）或0～SpMax的显式初态；启动校验并在正式初始化入口应用，既有入口缺省行为不变，用于载入预耗尽SP场景而不直接修改运行Component |
| CrownPresentationData.asset | 四CrownUnitPoses布局和预览引用，由Unity序列化；MapSize/Offset共同配准，不按逐帧包围框缩放 |
| Animations/CrownAnimation_GOB_* | 4×9正式动画资产，完整帧键/秒/Scale/Offset/事件/条件直接写正式asset，由Unity保存，不新建单位参数生成脚本 |
| Loc_zh_CN/Loc_en_US | 单位、攻击、被动名称/描述及阶段提示配对，本地化描述含真实参数 |

## 3. 游戏逻辑部分

### 3.1 涉及到的游戏逻辑概览

单位按原招募与攻击入口工作；被动沿现有属性来源登记CounterDamageReduction，真实攻击上下文的Counter传给统一CounterAmount，预览读取同一属性。SP资格从现有主动技能或显式非零InitialSp确定，保留仅被动普通单位无SP资格。

### 3.2 原有逻辑改动

| 类/入口 | 改动方向 |
| --- | --- |
| CrownAttackData.Process / CrownCombatRules.CounterAmount | 复用工作区同期新增的统一CounterDamageReduction来源与公开CounterAmount，真实Counter控制护甲/事件后一次减伤，无新增事件事实或平行倍率节点；核验正式命中上下界与预览一致 |
| CrownSkillRules.Restore / SP展示资格 | 增加HasSpResource入口：有主动技能或定义InitialSp>0且SpMax>0；Restore与单位SP条复用；HasActiveSkill保持原含义，其他无技能单位不新增SP |
| CrownPlayerColors.SourceProfile / Crown_UnitDye | ARM/OGR/SHM新前缀及Preview使用现有red profile0；BOAR前缀及Preview使用新增的通用高饱和红布profile6（仍在同一染色材质内，red色相筛选后chroma/hi由.54至.68渐入），排除野猪粉鼻的低饱和红，不写位置遮罩或逐帧例外。现有profile0–5语义保持。重装同形颈布统一中暗红，其余三者沿原红布；8色核对不染绿色皮肤、木盾/木棒/猪毛/粉鼻/金属 |
| CrownCombatRules.AppendPreviewStrikes | 复用同期CounterDamageReduction期望值入口与原属性来源副本，不挂活监听/抽随机；被动属性来源由原有AttributeSources复制，预览与实际同源，不手写技能ID/黑板解释 |
| CrownBoardController.AnimateBattle / CrownAnimationChoices.PrepareCurrent | 首次流程验收暴露冷加载竞态：时钟已等异步资源，UI仍可能提前取PreparedSprite。修正趟次1让绘制也沿同一PrepareCurrent门槛，未准备好时保留既有基础姿态，真实加载失败仍由原租约报错；不增加同步加载/AssetDatabase回退、资源索引或单位特例。复验首次移动与普攻/受击/升级等相邻事件 |

### 3.3 Task图与节点

调查时task_checker确认旧框架缺少本次反击修正。实施中工作区另一路三本兵种工作已新增统一CounterDamageReduction属性、CounterAmount及同名被动，现状能力发生变化；本篇改为直接复用CrownPassiveAttributes，无新增/修改Task图或节点。已撤回本篇尚未接入的Counter/Preview事件扩展、倍率节点与生成图，保留他人新增统一属性/技能/Startup.Sp，不双重减半。旧临时Task方案保留为审查过程证据，不作为当前实施输入。最终code reviewer核对该实质变化和原有审查关注点，不自动重跑Plan审查。

## 4. UI部分

### 4.1 原有UI改动

无新增View、静态控件、Prefab或UiScene。复用现有生产/信息/被动图标和四格高亮；只调整SP已有控件的资格查询。

| View | 页面 | 控件改动 |
| --- | --- | --- |
| CrownUnitView | 棋盘单位 | 无；已有SpTrack/SpFill显示逻辑改用HasSpResource |

| Controller | 数据来源/响应 |
| --- | --- |
| CrownUnitController.UnitStatus | UnitState和UnitCsv，萨满即使当前尚未授予法术也显示SP；无技能低阶单位维持隐藏 |

## 5. 美术部分

### 5.1 涉及到的美术表现概览

沿现有手绘深描边、正常头身、朝右3/4，UI-STYLE-001。四原画已逐张查看，保持皮肤/甲片/衣破边/羽饰/刀盾/猪体一致。重装颈部原有同形布围统一改中暗红色作为可染布饰，不改形制；野猪骑士红围巾、食人魔红肩带/腰裙、萨满红前垂布沿原画，全部帧保持同源并按既有red profile染色。只有食人魔皮带可保留其原画裹腿；全部哥布林无鞋袜/裹脚。

### 5.2 美术资产完整性检查

| 资产组 | 候选实际路径 | 结论与缺口 | 处理 |
| --- | --- | --- | --- |
| 四主体 | DesignPlan/media/2026.10.24/goblin-tier-two-roster/四张正文原画 | 可作身份参考，不是动作，暂无二本运行帧 | 原图为恒定外观约束，以imagegen生成每套动作并全帧检查 |
| 普通闪电 | Crown_FX_Spell及现有法术投射物 | 通用法球不满足“单道闪电” | 新建窄蓝白电弧透明PNG，禁止直接用链状原画 |
| 被动图标 | Crown_Skill_Goblin_PoorDefense.png | 同期共享被动已提供该图标和稳定技能ID | 复用当前图标，检查独立身份、深海军蓝背景、无文字/烘焙边框及技能引用，不重复覆盖他人图 |
| 通用UI与选中/四格边界 | Crown/UI现有Prefabs与Board高亮 | 可直接复用，已有占地逻辑 | 保留现有引用，不绘整页UI |
| 状态/受击共用特效与声音 | ArcaneImpact、现有击打/死亡/脚步资源与事件 | 普通命中可复用，避免生成无关音频 | 用现有动画事件图配置真实时点 |

### 5.3 新增美术资产

| 资产组 | 类型/规格 | 预期路径 |
| --- | --- | --- |
| 4×9动作共336帧 | Idle/Move/轻重Attack/轻重Hit各8帧，前/后/侧死亡各12；透明完整PNG，无背景或地块 | 原始制作ArtSources/GoblinTierTwo/；完整逐帧Originals/Crown/Art/Units/Additional/GOB-{ARM,BOAR,OGR,SHM}/，运行Assets/Resources/Crown/Art/Units/Additional同子路径 |
| 四预览 | Idle首帧完整身体/武器/坐骑512×512 | Assets/Resources/Crown/Art/Units/Previews/Crown_GOB_*_Preview.png，调用现有CrownUnitPreviewAssets.Build |
| 萨满普通闪电 | 透明窄蓝白单段电弧，端点可定位、不遮整格 | Assets/Resources/Crown/Art/Units/Additional/Effects/Crown_GOB_SHM_Bolt.png，完整原图由ImportSprite捕获 |
| 防守不周图标 | 方形PNG，深海军蓝满背景、主体约七成，无烘焙边框/文字，沿现有技能图标规格 | Assets/Resources/Crown/Art/Skills/Crown_Skill_Goblin_PoorDefense.png |

制作前在Temp写四单位独立分段剧本；轻击/重击动作不同，三死亡受力、失衡/支撑丧失、接地部位、终态与武器去向分别明确。每套指定Idle F1基准，全部336帧逐对检查体型、颜色、衣物细节、部位比例、关节、脚底、重心、握点与武器端点；循环8→1，非致死末帧→Idle，死亡连续至最终倒地。发现问题用imagegen单帧重绘，保留前/后和邻帧证据，重导入复看整段和事件。

动画作者参数只经Unity直接维护正式CrownAnimationData.asset；不得创建角色/动作参数覆盖脚本或以manifest作为作者源。通用图片工具可无损分离生成图的格子、处理透明边缘，不画出替代AI动作，不按每帧外接框归一体型。ImportSprite、现有精度导出器、ResourcesDictionaryBuilder/ResourceApi资源索引沿公开流程；检查Originals/运行hash、尺寸/GUID和所有帧键。统一显示尺度原生Controller+PlaybackSequence覆盖全部实际帧，静态拼图/资产校验/播放结果分别记录。

开发补充：等分矩形切图会裁断跨格的完整部位，补通用像素工具CrownSpriteSheetComponents，按透明连通部件提取并保留共同原点/画布，不生成动画参数；只用alpha核心划分归属，原始软边像素全部保留并校验守恒。Padding按整个clip统一，正式Scale仅按共同画布尺寸变化保持物理像素尺度，不用每帧外接框归一。真实源外沿裁切和错误绘图仍单帧重绘。发现BOAR Death-Side、OGR Death-Front、SHM Death-Side的F6/F7人物连接时，显式只提取其他十帧，排除像素单独计数，F6/F7用原源姿态/邻帧作输入单帧重绘，不把排除视为完成或交付空帧。

开发修复补充：首批26张单帧重绘包含15处源外沿裁切、6张连接缺损帧，以及重复/多余手臂、缺失斧头/刀刃。重装前扑F6斧头实际跨格被错误归入F10，F7才是原画真缺斧；保留已重绘F6/F7，只重提取F10并将本次新审计组件6归F6，消除F10重复斧，不能套用旧审计的组件编号。重绘图先按未改变的身体区域注册，只采纳需要修复的区域；通用CrownSpriteRepairAssets仅处理图片注册、合成与孤立切图残留，不写任何动画参数。BOAR前扑F8脱手刀组件9改归F8，移除F12误收的重复刀。BOAR侧倒全12帧统一由554增加96像素四侧透明边距至746；正式asset用同一746/554比例保留身体尺度。清理仅删除远离主体核心的小孤立像素，保留主体RGBA与邻近抗锯齿，审计原图/清理图和已重绘像素；不能以清理计数或注册分数代替相邻帧/实际播放检查。

原生开发复查新增单帧修复：BOAR前扑F4补脱手刀（出现第三手的v2候选拒绝，最终只取v3的独立刀像素覆盖原始两手基线）、F5删后侧第三臂，侧倒F8刀刃转向/长度与F7衔接。OGR重受击F2–F6按原剧本重绘为后仰、屈膝止退和恢复，双手始终近身持一根直棒；五张保持同一源画布归一尺度1.03，仅以前脚底/中心平移注册，拒绝自动拟合造成的整体缩小。全部正式Scale不按逐帧包围框归一。已修片必须重采原生全帧，后续以最终复采而非初次拼图作为视觉证据。

变体可达条件沿实际Task：Idle=CrownAnimationNotMoving，Move=CrownAnimationMoving；Primary轻/重分别CrownAnimationLightAttack/HeavyAttack，Hit轻/重为CrownAnimationLightHit/HeavyHit；三个Death候选同用CrownAnimationFatal、独立ID，由现有Select等概率选取。正式资产Validate及实际输入选择均检查，不靠文件存在证明可达。

### 5.4 Plan独立审查处理

2026-10-25专用reviewer一次审查为不通过，指出三个P1与两项补充。攻击构建键已改CrownAttackMagical；所属色已限定四新资源前缀red profile0并将重装同形颈布设红；补全真实变体条件和多段反击仅功能趟次。预览原拟复制Skills和事件派发的修正，后因工作区统一CounterDamageReduction能力已落地，改为现有AttributeSources副本/同一反击属性入口，彻底撤回本篇并行事件方案；该变化解决原预览缺被动问题且不额外挂活监听。修正均在同一Plan，不重新调用Plan reviewer。正式Review记录最终实际框架归属、兼容性和回归证据。

## 6. 实现顺序建议

### 6.1 实现顺序与Todo

1. 配置数据：预留上述稳定ID，按用户规则填写四单位/攻击/阵营/被动与双语文本；暂不发布无完整资源单位。
2. Utils/同步规则：复用当前统一反击属性/CounterAmount与预览；实现SP资格，复用现有CrownPassiveAttributes，不重复新建已不必要的节点/图。
3. UI Controller：已有SP条复用HasSpResource，验证无SP单位隐藏。
4. 美术资产：剧本→四Idle基准→36套全动作→逐帧修复→正式动画与布局维护→原图/运行导出→预览与索引→全量统一尺度检查；不在Assets写meta。
5. 编译/独立代码审查：Console与模型Validate，处理成立意见，初始不超过两轮。
6. 验收：先明确a～d门槛，再由主代理执行T2-T1招募/升级与不足、T2-T2占地与范围/基础攻击/反击/SP流程、T2-T3资产编排、T2-T4反击精确数值/多段边界补充仅功能验证；必要时同类case共享路径而不混合ART与FUNC。
7. 现状文档与交付：四AutoDoc/Project/Units/goblin/<unit-id>.md按九章、Program/Design/Art直接相关文档；自足Review、五行终态、清单与报告。正式操作证据不足则保持In Progress，不能以输出文件存在算通过。

Todo与上述序号一一对应，依赖顺序不变。主干失败按首次+最多两趟修改/每趟一次独立code复审/复验，不自动第三趟。临时验收脚本优先MCP内存执行，确有落盘在验收后删除源码及测试专用附属物，meta交Unity管理。Git根目录及父目录无仓库，记录提交/推送不适用，不初始化或改用户仓库设置；其他既有文件不得误纳入。每篇结束关闭全部专用审查子代理。
