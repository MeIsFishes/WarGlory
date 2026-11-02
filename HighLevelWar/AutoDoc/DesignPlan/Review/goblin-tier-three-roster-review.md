## 1. 实现方式

三本三兵种沿名册、招募、完整足印和模型配置接入；摔跤手、防守不周复用通用被动，普攻、反击与SP回合使用现有规则。

## 2. 验收

### 2.1 验收方式

2026-10-25，按用户本次明确要求改用“仅功能验收（不进游戏）”，替代原流程log方式。本篇只验收三本基础单位、普攻、被动和SP；混沌主动独立策划案尚未实现，不把预制施法动作当作技能。

主代理通过Unity MCP内存代码调用真实入口，使用隔离状态及现有CrownVerificationDataScope恢复正式数据。F-ECO→F-RECRUIT/F-REGRESSION；F-BOARD→F-FOOTPRINT；F-COMBAT→F-COMBAT/F-SP/F-COUNTER；A-ASSET→A-RIDER/A-OGRE/A-PRIEST/A-INFO/A-SCALE及功能补充；F-REGRESSION→池化与旧阵营。输出在`AutoDoc/Temp/2026-10-25-design-plan-{趟次}-functional-result.md`，所有ART/FUNC均按主干。

另通过项目现有CrownAnimationReviewAssets在Edit Mode推进真实FrameAt/Controller，输出`2026-10-25-acceptance-native/`：三本28段260帧，连同普通人类参照共37段370帧。该输出为非游戏资产预览；主代理检查当前代表性待机、移动、普攻、施法和死亡编排，并复用已有完整逐帧审计。未启动Launcher、Play Mode或任何战斗Scene。

原a～d完成，唯一Plan及code round1审查通过，本轮没有生产实现差异。此前全目录缺二本模型的阻塞已消失，本次真实ValidateCatalog成功。

### 2.2 美术资产验收

| case／原编号 | 直接资产及编排证据 | 结果 |
| --- | --- | --- |
| A-RIDER／ART-01 | `Assets/Resources/Crown/Art/Units/Additional/GOB-ABR/`84帧、对应Previews、9份正式动画及GOB-ABR默认模型；主代理打开本次Idle/Move/Primary-Light编排图，赤脚草绿骑手、简鞍、无镫、额头单片、身侧直背斜尖砍刀及粗圆盾保持。沿`goblin-tier-three-animation-audit.md`完整84帧检查结果核对其余状态；本次蓝队Idle图与先前蓝队图逐字节一致。 | 通过 |
| A-OGRE／ART-02 | `Additional/GOB-OGW/`84帧与9动画、MapSize96。当前Idle/重击/侧倒图显示黄色皮肤、衣物蓝队色、同轴尖刺巨棒与接地动作。实际CrownCellHintController组合四个选中格；Preview消费真实2×2配置，目的地边框两轴长度92，四格选择均启用。主代理打开`2026-10-25-acceptance-native-footprint.png`核对主体/四格/边框层次；通路与去重另由FUNC-03判定。 | 通过 |
| A-PRIEST／ART-03 | `Additional/GOB-HPR/`92帧与10动画，含独立Chaos动作组。当前Idle、Primary-Heavy、Cast-Chaos、Death-Front图已打开：草绿赤脚、羽饰完整，双手同一根斜直杖，无佝偻抵地萨满混用；重击04与轻击02的既有重绘见全帧审计，当前蓝队Idle与旧输出一致。施法动画存在不代表拥有混沌。 | 通过 |
| A-INFO／ART-04 | `CrownUnitCard.prefab`、`CrownSkillItem.prefab`实际控制器绑定三本立绘、名称、费用及两个被动；主代理打开native-info图确认无图文错配和裁字。摔跤手/防守不周两技能所有权并存，独立深蓝图标、双语动态说明完整；不可主动点击且无SP徽章。HPR两个Primary资产的ActionSettings均引用`Crown_Goblin_Lightning`单束闪电、既有ArcaneImpact，不引用混沌或链式法术。 | 通过 |
| A-SCALE／ART-05 | 三布局与正式动画通过同相机、160视野、每地图单位3像素输出，IMP-MIL原生参照已打开；复用先前身体地标人类43.4／哥布林约29的完整审计。三蓝队Idle与旧图逐字节一致，骑手排除坐骑、祭司排除羽饰和杖，OGW保留巨型尺度；当前三者衣物着蓝色而草绿／黄皮肤保持。 | 通过 |

三本28段260帧源/运行图、完整源版本及Complete标记全部匹配正式精度manifest；连同一本共64段596帧，失败0。该检查只作完整性证据。其余动作/相邻对与八种队色复用已有`goblin-tier-three-animation-audit.md`全帧审计；本次未重制或重写动画参数。

### 2.3 程序功能验收

| case／原编号 | 实际入口、输入与输出 | 结果 |
| --- | --- | --- |
| F-RECRUIT／FUNC-01 | Recruit在Tier2分别拒绝ABR/OGW/HPR，前后状态不变；Tier3分别扣180食物／250金／100金，保留人口40／120／50十分位。订单1回合，未即时出兵；BeginTurn后各产出1个，订单None。实际HP/甲/移动/攻击为30/3/5/14～22、110/4/5/24～50、25/0/4/10～18。 | 通过 |
| F-REGRESSION／FUNC-02 | Upgrade→BeginTurn从Tier1依次到2、3，已有GOB-BOY与二本GOB-OGR保持原ID/HP15、80、数量2；新名册没有替换旧行，满阶重复升级拒绝且状态不变。当前11个名册项均通过忽略资源的RecruitProblems，低阶段目录保留。 | 通过 |
| F-FOOTPRINT／FUNC-03 | Path/ValidatePath：水障仅留1格宽缺口时2×2寻路null，留2格宽时路径5步且合法；边缘(19,19)不能放完整2×2。Resolve真实散射入口输入覆盖同一OGW四格，实际伤害事件1次，110→101、总HP loss9，未按四格重复。 | 通过 |
| F-COMBAT／FUNC-04 | Acquire/Resolve：OGW对真实Large GOB-OGR为Advantage，对普通IMP-MIL为Normal；固定Bonus均0，真实攻击事件模式一致，无额外固定伤害或控制。优势使用全游戏实际规则。 | 通过 |
| F-SP／FUNC-05 | AttackError分别输入距离1/2/3，仅2合法。实际Resolve对护甲4目标仍为魔法10～18单目标一次，普攻不消耗SP、不产生混沌。HPR以SP0进入：己方BeginTurn到5，敌方回合仍5，多次己方回合封顶20；初始19/20分别恢复或维持20。当前SkillIds为空，不继承萨满主动。 | 通过 |
| F-COUNTER／FUNC-06 | AddUnit授予两个被动、CounterDamageReduction50。真实CounterAmount输入20/10/11/1/0，取整结果10/5/5/1/0。三组种子1/13/20261025下合法反击，实际原始抽样37/44/41，护甲4后减半分别16/20/18，事件上下界10～23；主动攻击上下界20～46。真实Preview反击期望HP损失16，无护盾损失；克隆重建两被动和50减伤。 | 通过 |

关键回归：一本生命条件优势、预览缓存、源状态不变、旧阵营名册通过；单位回池清空技能和属性来源，随后旧小子没有反击减伤泄漏。两被动不新增反击资格或主动施放资格。

## 4. 详细审查意见

结论：通过。原ART-01～05、FUNC-01～06及关键回归通过，可标记Completed。混沌主动未实现，保持独立Todo，不影响本篇明确排除的技能范围。

沿用`goblin-tier-three-roster-code-review-round-1.md`通过结论，保留其有界基线及框架审查事实。必要共用能力为CounterDamageReduction属性、预览/实结算统一修正和可选Startup.Sp输入；旧单位默认0、旧输入-1，技能来源、Task、对象池和Stage生命周期保持。通用预览工具只推进生产Controller/FrameAt，不生成角色动画参数；正式asset和导出manifest仍分别是作者源与派生产物。

本次没有代码、CSV、Unity资产参数改动，没有新增业务绕行或手写导出。一次补充探针把反击预测事件的未填采样上下界当判据，出现0/0；检查生产接口后改用真实预测HpLoss字段，结果16，与现有ExpectedDamage规则及真实结算范围一致。另一探针输入为对角攻击被正式入口拒绝，校正为相邻后通过；均为探针修正，未进行玩法修复，不能计作产品主干失败或代码修正趟次。

内存代码无验收.cs及.meta，临时Scene/Camera/Texture/UI和数据作用域全部释放，原活动场景恢复。未进入游戏，未声称完成本轮UI系统调度或游戏内观感复验。原三本开发期完整动画审计与本次实际控件、功能行为分别作为ART/FUNC依据。

本次只变更验收与文档状态，无玩法现状变化，现有设计、美术、程序文档不需因状态流转改写。工作目录未接入Git，提交和推送不适用。
