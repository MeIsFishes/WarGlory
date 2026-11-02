## 1. 实现方式

沿用阵营、总部、单位与动画配置接入哥布林，三级总部复用招募升级流程；完整逐帧动画使用正式原生资产与统一精度导出。

## 2. 验收

### 2.1 验收方式

2026-10-25主代理执行“流程log验收”，美术采用实际资产编排检查。按本篇第0节已确认基础范围交付阵营入口、三级总部及四个真实一本单位；二三本、法术、英雄和专属科技不计入本篇。一本篇另完成突袭及完整战斗边界。文档中的其他会话全批次扩展不是本次任务范围。

HQ-T1：GameStageEntryLauncher→CrownMenuStageEntry→正常菜单遭遇战配置→forest-ridges，实际选择哥布林、查看名册、不足升级、正常回合积累、连续两次升级和满阶拒绝，再开帝国/共和国回归。覆盖HQ-F1～5及旧阵营身份/科技目录。

HQ-T2及HQ-R1-T2：Edit Mode使用实际CrownVillageController、Shader、模板、动画和菜单引用，检视三阶段×八玩家色、两总部升级16帧、同尺度身体和四单位36段336帧。首次旗帜及接地失败后修正一趟；仍有动画色跳/握点失败后进入第二趟。

HQ-R2-T2：最终精度下重新输出小子/掷矛兵18段168帧，逐对查看并核对循环尾首和Idle衔接；长矛手/蝙蝠未变，保留上一趟168帧逐帧证据并核对完整哈希。身体对照重新渲染。HQ-R2-T1：经现有UnitAnimationTest正式Battle入口、原Startup字段预置四哥布林与三帝国，双方Local，无AI/雾/全科技，实际Confirm命令完成小子移动和掷矛攻击；未写运行Component。

过程材料：`AutoDoc/Temp/goblin-faction-and-headquarters-HQ-T1-flow-log.md`、HQ-T2-art-composition、attempt-initial/retry-1/retry-2、HQ-R2-T1-flow-log，以及`goblin-hq-retry-1-art-review/`、`goblin-animation-retry-1-native-review/`、`goblin-animation-retry-2-final-review/`。下文摘录关键证据，结论不依赖临时文件单独存在。全部case为主干。

### 2.2 美术资产验收

| case／原编号 | 资产与编排直接证据 | 结果 |
| --- | --- | --- |
| HQ-A1／ART-01 | `Assets/Resources/Crown/Art/Buildings/Crown_HQ_Goblin_1/2/3.png`经总部CSV关联hq-goblin-1/2/3模板；聚落木板与棚屋、村庄主厅和塔、大王寨加固主厅及高塔的阶段轮廓不同，透明院落与入口保持。两HQUpgrade-Goblin动画各8帧，对应静态首尾，固定门口与2×2逻辑占地；地图前景/遮挡和菜单缩略引用相同阶段 | 通过 |
| HQ-A2／ART-02 | `Crown_Flag_Goblin`与`Crown_UI_HeaderFlag_Goblin`、三总部通过CrownPlayerColors与原两Shader profile着色；24组合覆盖A83248/299E91/497DCD/A567CC/D5AD43/DB7842/C7CED7/526070。绿旗转玩家色清晰，骨白野猪徽记、旗杆、茅草、木墙保持；单位帧键不套总部绿旗profile | 通过 |
| HQ-A3／ART-03 | 真实工具栏进入ShowVillageActions/ConstructionOptions升级卡；聚落、村庄、大王寨及对应图一致，不足状态显示食物/黄金不足，可升级显示费用与耗时，满阶无后续阶段。Production实际四卡，标题/阶段分组与双语文本一致；旧UpgradeController兼容页另检视，不冒充当前主入口 | 通过 |
| HQ-A4／ART-04 | `CrownPresentationData.asset`四布局与36份正式动画通过CrownUnitController同相机渲染。自然身体三哥布林约30.150、人类IMP-MIL约45.225地图像素，足底同为-19；排除木棒、长矛与头巾外飘。蝙蝠独立MapSize65.685715及悬空根点，未套哥布林身体缩放 | 通过 |

动画专项：三个哥布林草绿肤色、赤脚、破褐衣服；小子为破木条方盾、长矛手双手一杆无盾、掷矛兵破木条圆盾与过顶托握；蝙蝠无骑手。每套非死亡8帧、死亡12帧，36段336帧全部逐帧和邻帧检查。轻重攻击/受击独立，三死亡前伏/后仰/侧倒独立，蝙蝠从空中失速落地，武器脱手后落定。Idle/Move尾首与非致死动作回Idle已检视。

第二趟最终修复：Boy Move八张原画逐帧重绘统一衣料/盾棒色调，尾首没有前次暖色闪变；全段共同Scale1.00300157，并按真实支撑足底登记Y，膝踝承重连续，无逐帧独立缩放。JAV轻击F4单帧重绘使掌指在F3后引与F5放手之间真实握杆，消除悬空及额外手候选；F5仍为唯一放手事件，F6空手、F7后侧取备用矛。完整作者画布493×513与697×378保留；运行图119×124、200×108由正式精度流程生成。最终168帧再次查看没有发现体型、颜色、衣物、比例或动作的非预期跳变。

### 2.3 程序功能验收

| case／原编号 | 实际操作与可复核结果 | 结果 |
| --- | --- | --- |
| HQ-F1／FUNC-01 | 正常遭遇战阵营选项为帝国/共和国/哥布林；选Goblin进入forest-ridges，初始100食物/50黄金，V1 tier1聚落，地图默认部队3/4均为GOB-BOY，未混入旧阵营步兵 | 通过 |
| HQ-F2／FUNC-02 | Production真实四卡GOB-BOY/SPR/JAV/BAT，全部tier1；基础篇验收时三个总部阶段目录均4，不存在高阶占位 | 通过 |
| HQ-F3／FUNC-03 | 初始100/50提交升级，`result=食物或黄金不足`，revision0且余额/订单不变。正常结束回合积累至417/156，升级扣300/100剩117/56，下一本人回合成村庄；随后880/310升级扣600/250剩280/60，下一本人回合成大王寨 | 通过 |
| HQ-F4／FUNC-04 | 满阶后余额477/126，重复升级`result=已达最高等级`，revision16、OrderNone及余额不变，无第四阶段；一本四单位保留 | 通过 |
| HQ-F5／FUNC-05 | 两次升级前后部队3/GOB-BOY@3,4及4/GOB-BOY@3,13的ID、身份、数量和位置一致，无转职、复制或位移 | 通过 |

关键回归：帝国、共和国正常选择/开局、原指挥官和四科技类别正常；哥布林无共和国指挥官误回退，科技入口根据实际目录关闭，HQ仍可操作。总部共用当前经济与补给规则，不引入哥布林专用上限。

第二趟运行证据：06:38:16Z通过Confirm提交小子10,12→11,12→12,12，实际Move01～08并循环后回Idle，revision1、moved=True、无错误。06:38:56Z掷矛兵1在10,14攻击目标5在12,14，轻投释放时间.36秒，起点(10.27,-13.83)，实际飞行至(12.01,-13.74)；F4握杆、F5释放后出现飞行体，最终事件HP loss1/HPafter29，revision2回Ready、blockers0。原ActionSettings的ImpactFrame4、LaunchOffset(13,8)/(23,6)保持。接地/移动和受影响轻投回归通过，未把元数据存在当运行通过。

## 4. 详细审查意见

结论：通过。

唯一Plan独立审查初次不通过的成立项均由主代理修订并自核关闭：死亡12帧合法范围、真实条件键、正式菜单入口、地图Spawn与显式Startup单位边界、独立投射物和取矛衔接。初始代码round1指出第三阵营错误套共和国指挥官及科技空分类，沿原展示/实际目录能力修正后round2通过。

首次主代理美术验收发现绿旗过暗及全单位高于地线22像素；修正趟次1调整既有Shader profile阈值、四布局MapOffset和投矛发射点，round3通过。主代理重验旗帜与身体通过，但发现Boy Move色闪及JAV轻击F4握点缺失；第二趟使用图像工具逐帧重绘九图，沿公开ImportSprite/Plan/Start/Continue/ConfigureImports/VerifyImports/Finish导出，并调整一个正式Move资产。round4通过，主代理再验后主干全部通过；没有第三趟或以代码复审代替验收。

必要框架能力补齐为既有旗帜profile、总部增量模板导入、非方形完整帧显示及Ranged复合目标选择器；保留旧字段、枚举值与既有生命周期。新增菜单入口继承GameStageEntryAsset，经框架Launcher派发，不复制Play Mode调度。当前正式动画.asset是唯一参数源，完整原画在ArtSources/Animations/Originals，运行帧为ResourceApi正式资源；已退役生成器不恢复。最终6787项hash/源版本无失败，仅指定九图在快照中变化，336帧GUID/资源索引和36动画注册完整，九项导入检查failures0。

未发现按单位ID纠偏、逐帧包围盒归一缩放、平行运行状态或手写导出产物。一次非法陪验位置在入口初始化被拒绝，校正输入后重开；一次内存探针命名空间错误纠正，均没有改生产代码。观察器自动注销、退出Play Mode、原验收入口恢复、Main清洁。四单位正式文档按实际资产整理；蝙蝠当前尚无突袭，下一本兵种篇负责，未写为已实现。

当前目录及其祖先未接入Git，提交/推送不适用，未初始化仓库。其他会话二三本内容不纳入本篇交付、验收或修改归属。以上范围限制不改变本基础篇主干通过结论。

2026-10-25本次非二本策划案核验补记：按用户要求不进游戏，通过实际Recruit/Upgrade/BeginTurn/RecruitProblems复验共享阶段规则。当前Goblin名册11项，聚落／村庄／大王寨允许招募数分别4／8／11；阶段名称对应正确，两次升级分别扣300/100、600/250，满阶与资源不足拒绝均无状态副作用。已有GOB-OGR升级前后完整ID、位置12,10及HP80/甲2/移动5/攻击21～44保持，未自动转职。帝国、共和国名册仍存在。证据为`AutoDoc/Temp/2026-10-25-design-plan-F-ECO-functional-result.md`及`F-REGRESSION-functional-result.md`（同前缀）。本基础篇保留Completed；本补记不代验二本兵种或萨满法术。
