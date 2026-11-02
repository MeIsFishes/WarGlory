## 1. 实现方式

萨满自带两种20SP链法术，共用确定性选链与逐击结算，接入完整路径确认、独立施法动画及黄白治疗和蓝白闪电表现。

## 2. 验收

### 2.1 验收方式

主代理执行原案6.1的流程log验收，美术采用实际资产内容与编排检查，补充最小隔离生产入口验收；没有游戏内截图要求。需求以用户定稿为准：治疗弹射当前HP/有效MaxHP最低的同玩家受伤单位，闪电弹射最近敌人；最多三个不同目标，各后段两格、不衰减。

| 实际趟次 | 正式入口、场景与操作 | 证据及映射 |
| --- | --- | --- |
| S1 | GameStageEntryLauncher启动原CrownBattleStageEntry，forest-ridges | ARM(20,16)不能站立，入口拒绝，未到战场，不判任何功能通过；改输入为(19,16)后独立启动S1b |
| S1b | 同一正式StageGroup，21单位达到StrongReady | 新技能预览触发Profile拥有检查异常：单位未登记技能AttackIds；保留首次失败，进入修正趟次1 |
| S1r1 | UTC 2026-10-25 17:27:25Z，forest-ridges，20己兵1敌，初态Revision0 | 治疗、完整预览、真实牧师改变待确认目标、再次确认、取消、19/0SP、先移后法、自身各跳、四格目标及真实回合恢复。S-F1/2/4/5/6/8；关联S-A1/2/3、R4/5 |
| S2r1 | UTC 17:48:13Z，forest-ridges，5萨满11敌，Revision0 | 闪电三敌、最近排序、首目标死亡续跳、首段/后段边界、单目标、旧死格拒绝、普通攻击。S-F3/4/5/6/7/8；关联S-A2/3、R1/5 |
| S3r1 | UTC 17:58:46Z，anse-islands，四槽三玩家12单位，玩家0/1同队、玩家2敌、槽3关闭 | 同Owner/盟友/满血/敌我/建筑选择，地面→自己→空中治疗，空中首杀→地面闪电，EndTurn后真实牧师治疗与属性文字尺寸。S-F8及R2/4/5；关联S-A1/2/3 |
| S4 | 不进入游戏；CrownVerificationDataScope加载现状，16×16平原、种子20260913，三玩家Team1/2/1 | 35项全部通过；直接调用Error/Preview/Execute、Combat/Healing及Task生产入口。覆盖S-F5/6/7/8、R3和Context清理，不替代前三次实际游戏流程 |

总计五次正式入口调用，其中S1输入拒绝、S1b暴露实现错误，三次r1流程完成。只使用一次实现修正及其唯一round3复审，修正趟次2未使用。各实际启动独立保存输入、UTC、日志偏移、flow-log、console、最终状态，目录为`AutoDoc/Temp/goblin-shaman-chain-spells-*`；本Review在下文摘录关键输出，可独立复核结论。

原e规划的S5额外美术编排趟次，按用户最后“接下来仅作逻辑校验即可，然后给策划案收尾”不再执行；没有补拍、生成、渲染或重新进入Play。ART结论使用此前已完成的完整源/运行拼图检视、正式编排、实际UI状态与时序证据。收尾只核对配置及引用，最终56项逻辑/引用检查全部通过。

### 2.2 美术资产验收

全部为主干，以下分别判定，不用程序命中正确代替图片内容检查。

| 美术case / 原编号 | 实际资产与编排证据 | 结果 |
| --- | --- | --- |
| S-A1 / ART-01 | `Assets/Resources/Crown/Art/Skills/Crown_Goblin_HealingWave.png`、`Crown_Goblin_ChainLightning.png`为512方图，深蓝底同一木杖/羽饰身份，分别黄白连接、蓝白电弧，无内嵌文字或第二套边框。Skill CSV分别引用，沿原SkillItem的100格/76图、SP徽章及共用提示面板。S1r1实际两条icon键各正确、cost20；不足时沿原Grayscale变灰，条目仍允许点击查看原因，实际指令拒绝“SP 不足”，不把interactable=true误写成按钮禁用。确认面板显示技能名、20SP/主要行动和逐目标区间，取消回范围；S3实际标题440×88、preferredHeight74.73，标签72×32/31.62、值104×36/35.93、底部380×104/31.62均容纳。双语名称及动态模板均存在，无替换字符，费用/范围读取真实配置 | 通过 |
| S-A2 / ART-02 | 正式`Assets/Resources/Crown/Data/Animations/CrownAnimation_GOB_SHM_{HealingWave,ChainLightning,HealLink_Projectile,LightningLink_Projectile,HealHit,LightningHit}.asset`分别8/8/4/4/4/4帧，Model/Attack指向独立施法与小命中组。两角色序列首末复用Idle1，8张独立新身体图；共16个身体序列帧、16个效果帧。完整源在`ArtSources/Animations/Originals/Crown/Art/Units/Additional/`，运行图在同键Additional目录。此前逐帧对Idle、全部相邻对及回Idle检视，源拼图`ArtSources/GoblinShamanChains/HealingWave-contact-v2.png`、`ChainLightning-contact-v2.png`及对应runtime-max3-contact均已查看；它们是资产检查图，不是实战截图。身体636统一画布/共同缩放，运行164，Scale1.16及共同Offset，不逐帧包围盒归一。治疗为细黄白连接/弱暖色小命中，无巨大光团、绿藤或星芒；闪电为蓝白折线和紧凑小电击，无冰晶或整格白屏。两连接4帧、两小命中4帧均接原投射物/命中播放器，支持0/1/2次弹射和提前结束 | 通过 |
| S-A3 / ART-03 | 复用既有CrownCellHint的PathRoot、TargetMark、UiPathShape.SetLink和UiList；每个实际目标一组标记和序号，段起点取上一目标足迹中心，四格目标按一个单位边界标记。S1r1实际三行“野猪(4,3)→重装(4,1)→食人魔(5,3)”及每个5～10区间，真实治疗后更新重装为5～9；点击非锚占格(6,2)只选食人魔Id4一次。取消和切技能的空范围paths=0，旧移动悬停paths=2，回收Bind清理旧箭头；既有轮廓/路径层次沿原View，数值在共用详情面板逐行展示 | 通过 |

用户指出的治疗F05长臂及远手残缺已采用**完整单帧重绘**，最终原始图`ArtSources/GoblinShamanChains/Candidates/HealingWave-F05-full-redraw-v5.png`，相邻F04同样重新绘制。两条完整手臂肩肘腕连续、空掌收至胸前、另一手握杖；没有把旧残损躯干拼回。保留羽饰、红垂布白带、破衣、脚与木杖身份，接入`Crown_GOB_SHM_HealingWave_05`及04的正式源/运行资源后重新核对邻对和统一尺度。最终生成约束摘要：同一绿色弯背萨满整帧重绘，仅两条正常比例完整手臂，握杖与空掌连接合理，服饰/羽饰/脚/杖尺度一致，透明背景；这是约束摘要，不冒称原始逐字prompt。

时序编排另有实用事件支持：两施法F5在0.4秒首发；后跳ReleaseTime=0，不重复施法者起手，BeamHold=0.16；S1自身第二、第三目标结束castingSpritesAtEnd=0。治疗源依次(2,-3)→(4,-3)→(4,-1)，闪电死亡后仍以(5,-3)为下一段源，连接终点对应实际目标。六正式动画Validate均成功。24组新独立PNG源/运行SHA、OutputSourceHash、Complete与资源索引一致，两图标和链Task均已登记；没有把文件存在单独作为美术通过依据。

### 2.3 程序功能验收

全部为主干，含受影响关键旧功能回归。

| 功能case / 原编号 | 操作、实际输出与判定 | 结果 |
| --- | --- | --- |
| S-F1 / FUNC-01 | S1r1五次预览均2,3,4，RNG20260913不变、HP10/SP20/Acted=false不变；取消不消费。真实19/0SP命令在Revision8、RNG665392742拒绝，状态不变。主链及其他成功链均20→0且Acted；H8正常移动(9,10)→(10,10)，MovementSpent2、未Acted，再施法成功；法后Move/Attack拒绝且位置/Revision不变。真实10次双方EndTurn：已消费H1为0→5→10→15→20→20，敌方回合不额外恢复，最终Revision19、OwnTurn0=6 | 通过 |
| S-F2 / FUNC-02 | S1r1主链1→2,3,4：roll5/10/10，基础范围始终5～10，实际治疗5/9/10，目标HP15/20/70，封顶而无衰减。初始重装2/20、缺18，食人魔60/80、缺20；牧师真实先治重装至11/20后仍选它而非更近食人魔，证明最低比例优先。自身第二6→7,6、第三9→10,11,9、首目标12→12均成功；单体19/20仅回1。S3地面→自身→飞行2,1,4，各基础5～10，飞行缺7仅回7，盟友不被治疗 | 通过 |
| S-F3 / FUNC-03 | S2主闪电目标6,7,9，各roll7/4/6、基础4～8，三段独立且不衰减；首目标HP1死亡，后两目标HP14/74，SP0。距离1的7优先于距离2但HP3的8，后者保持3；第三四格食人魔只有一次主命中。S3敌空11→敌地10各roll5，空首杀后仍继续。未误用普通6～12 | 通过 |
| S-F4 / FUNC-04 | S1治疗首段2合法，3格食人魔首选返回超射程，但它可作为第三目标生效。S2闪电首段3合法、4格实际点击panel=false/SP20/RNG不变；第二群10→11间距2连接，12距前目标3不连接，实际只两命中；单体后继距3也不接。从上一命中足迹测量，非总链长或施法者恒定半径 | 通过 |
| S-F5 / FUNC-05 | S1单体自疗/仅缺1均成功结束；S2单体14后结束且SP0、不退费。S4首杀无后继只有一命中、死者回收/费用保留。两次真实Execute中，首击同步回调通过生产Healing将预定后继补满或Combat将其击杀，初预览2,3,4，实际均2,4,5；callback=true、SP20→0一次、Acted，证明每击回调返回后重新选择，而非仅单测Next | 通过 |
| S-F6 / FUNC-06 | S1/S2四格目标Id去重，非锚点击仍只选Id4。S4有效最大生命：9/40优先于更近5/20；10/20与20/40同比例后按距离；闪电再按HP、Top、Left、Id，逆序枚举仍稳定。末级Id测试故意同几何，明确属于合成排序输入，未称合法站位。S1待确认时真实牧师Heal将重装2→11/20、Revision0→1；首次Confirm队列仍0/SP20、提示状态变化并更新5～9，第二次Confirm才入队。首Id不偷换 | 通过 |
| S-F7 / FUNC-07 | S2首目标Id6被击杀并回收，第二段HasEffectOrigin=true/(5,-3)，之后正常7→9；首死不取消整链，不从萨满重测。S3飞行首目标死亡仍续地面；S4唯一首死无后继正常结束。来源为击前值足迹，不访问已回收目标引用 | 通过 |
| S-F8 / FUNC-08 | S3实际拒绝同队异Owner伤兵治疗、己满血地/空、敌治疗、友/盟友闪电；均panel=false、SP20、RNG不变。建筑(7,7)确有建筑且无单位，两技能均拒绝。受伤自身、同Owner伤地/空治疗和敌空/地闪电实际成功。S2旧死亡格治疗拒绝且不重选首目标；S4中立Owner=-1、死亡对象通过生产Error拒绝。无SP普通兵SP条隐藏 | 通过 |

关键旧功能：R1真实普通萨满PRIMARY单目标，roll11/6～12、ChainIndex0、Beam=false，SP仍20。R2真实EndTurn到玩家1，牧师Id9正常Heal盟友Id8，roll8/6～12、HP1→9、Acted、无flight/Beam，ImpactAt0.445保留ContactTime。R3隔离旧投石三次Error不抽RNG，实际三不同随机格、ChainIndex全0；卡尔实际固定八槽按原顺序、ChainIndex全0、SP40→20。R4取消/切技能/旧移动路径及无SP面板均如上。R5三次实际流程各StrongReady后回Ready；独立日志分别170/76/68条Crown记录，Exception均0，未混入S1b异常。

补充分类回归：0/19/20SP萨满普通威胁均12格、最大2，AI普通武器仅一个/最大2，普通Healer=false；旧牧师Healer=true。旧技能36项开发回归在修正后再通过。S4池化Context回收后无链规格、步骤、访问Id、State残留，临时监听finally移除。

## 4. 详细审查意见

最终结论：**通过**。主代理复核全部ART-01～03、FUNC-01～08及关键旧回归均有对应实际证据，不把独立代码通过代替验收。用户后续只做逻辑校验的范围已遵守，额外S5未执行；已取得的美术证据足够覆盖本篇资产编排条件，没有遗留需用户决策的非主干项。

独立Plan审查仅一次，原“不通过”的五项成立意见已在同一Plan补足：正式入口/隔离补充/清理、动态Attack描述缺口、固定章节与Todo、独立缺失节点规格、具名现状文档与最终Review；主代理按处理表核对后进入实施，未重复索取通过。d round1“不通过”的后跳自身重播姿态、池化提示残留箭头两P2成立：自身分支限制ChainIndex≤1，Bind先关闭PathRoot并保留旧移动Path→Preview顺序；另补全确认快照的目标Id/完整足迹/HP/有效MaxHP和施法者状态。d round2通过，主代理复读。

首次S1b未登记技能攻击档案，保留真实失败，修正趟次1在单位AttackIds追加两SkillOnly档案、PRIMARY仍首项。该趟唯一round3原“不通过”保留：普通Threat/AI直接枚举漏排SkillOnly，及Healer分类影响成立；主代理同趟修正CrownThreatRules、CrownAiObservation和默认PrimaryAttack/HealingAttack过滤，未追加reviewer。技能显式使用自己的攻击档案，未绕过Profile拥有检查、未按萨满Id特判。针对性校验解除硬阻塞后，主代理重新完成S1r1/S2r1/S3r1及S4；修正回路至此结束，不消耗第二趟。

必要框架缺口与实际整合：原技能目标图不足以表达确定性纯预览/回调后选链、原事件不能保存已死亡目标来源、普通投射物不能表达连接段。新增CrownSkillChainRules和typed ChainTargets节点，沿原TaskApi/.setting转换注册；独立阶段Context仅复制已确定格子、Id/足迹值和链规格，回池清理。每段仍走公共SkillAttack及原Combat/Healing、技能局部死亡事件与最终CollectDead，不复制伤害/治疗公式、不另建播放器。技能CSV增加可选PreviewTargetTask/Blackboard，旧行为空；BattleEvent的ChainIndex/HasEffectOrigin默认0/false，Beam/BeamHold默认false/0，旧普通飞行和无投射物治疗保留原命中时机。动态描述只增加真实Attack.DamageMin/Max投影。UI沿既有序列化View/UiList/PathShape，确认值快照池化，不新增静态战局管理器。上述必要改动在正式策划案流程授权范围内，兼容证据见R1～R5，无无关重构。

正式动画由Unity序列化直接维护asset，导入/精度/索引使用现有工具；完整原图、运行精度、资源键已核对。早期错误候选只作修复对照，不运行。二本已完成的斧刃及野猪骑士多手修复保持，其他会话三本/卡尔等同期改动没有撤销或纳为本篇产物。22文件有限基线不能证明整个工作区差异归属，未夸大为完整Git差异。

清理与环境：一次性Runtime/Editor两验收脚本已通过Unity正式资产删除工具清理，源码及其由Unity管理的附属meta均不存在，未手动编辑meta；当前类型均未加载，Editor playing=false、compiling=false，未发现CS编译错误。本篇公开演出观察器均退订；原Startup/FullTechnology按备份通过SerializedObject恢复并重载相等（forest-ridges、FullTechnology=false）。工作区及父目录不是Git仓库，提交/分支/upstream/推送不适用，未初始化或改变远端。所有原始审查与失败材料保留供追溯，正式当前状态以本Review和已确认的配置/代码为准。
