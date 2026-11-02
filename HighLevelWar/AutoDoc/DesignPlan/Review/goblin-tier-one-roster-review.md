## 1. 实现方式

四个一本兵种沿现有招募、足印及攻击框架接入；蝙蝠突袭使用被动声明与逐击生命条件，同步实际结算、预览和缓存。

## 2. 验收

### 2.1 验收方式

2026-10-25，按用户本次明确要求改用“仅功能验收（不进游戏）”，覆盖原第6.1节流程log验收的功能条件；未启动StageGroup或Play Mode。主代理通过Unity MCP内存C#直接调用生产入口，输入隔离的CrownBattleState，沿项目既有CrownVerificationDataScope加载并恢复正式CSV、动画与布局。没有复制生产算法或新增测试框架。

趟次与证据：F-ECO→T1-F1/F2；F-COMBAT→T1-F3/F4；F-BOARD→T1-F5；A-ASSET→T1-A1～4及跨半血/实际控件；F-REGRESSION→池化与旧阵营。结果分别保存于`AutoDoc/Temp/2026-10-25-design-plan-{趟次}-functional-result.md`，均包含实际调用输出和playing=False。所有原ART/FUNC按主干判定。

本次不重做既有实现、Plan或独立代码审查。原Plan审查意见已修正，`goblin-tier-one-roster-code-review-round-1.md`结论通过；本轮无生产代码、配置或资源参数修改。

### 2.2 美术资产验收

| case／原编号 | 直接资产及编排证据 | 结果 |
| --- | --- | --- |
| T1-A1／ART-01 | `Assets/Resources/Crown/Art/Units/Additional/GOB-BOY/`、`GOB-SPR/`、`GOB-JAV/`，配套Previews与`CrownUnitModelCsvData.csv`三个默认模型，分别路由Idle/Move/Primary/Hit/Death。复用既有阵营正式Review及`goblin-tier-one-roster-T1-ART-composition.md`的全状态检视：草绿、赤脚、破衣；木棒方盾／双手一杆无盾／过顶托握标枪圆盾。当前每外观9段84帧，正式资产Validate成功；源和运行帧hash均匹配正式精度manifest。 | 通过 |
| T1-A2／ART-02 | `Additional/GOB-BAT/`与对应默认模型，9段84帧完整，独立MapSize65.68571、MapOffset(-3.82,13.06)。沿既有全帧审计确认无骑手、翼拍悬空与三种死亡，不用地面站姿代替飞行；本次模型组和预览真实加载成功。 | 通过 |
| T1-A3／ART-03 | `CrownUnitCard.prefab`、`CrownSkillItem.prefab`真实控制器编排，四张卡片名称、立绘及费用对应；`Crown_Skill_GoblinAmbush.png`为深蓝底俯袭图标。主代理打开`2026-10-25-acceptance-native-info.png`确认无错配或裁字；实际Button不可交互、无SP徽章、强制onClick不选择。原T1-ART已检视HP9/10/11提示布局；本次预览/结算重新确认相同条件。 | 通过 |
| T1-A4／ART-04 | `CrownPresentationData.asset`三个哥布林布局及实际动画，复用阵营正式Review同地线身体30.150／人类45.225的检视；排除武器、盾和头饰，蝙蝠独立尺度。本次未调整任何布局或动作参数，当前模型及帧链完整。 | 通过 |

七个本轮验收兵种共64段596帧的原图hash、运行图hash、源版本和Complete标记全部符合现有manifest，缺失／不符0项；它只作为资产完整性辅助，不代替上述已有图像审计与本次实际控件检视。

### 2.3 程序功能验收

| case／原编号 | 实际入口、输入与输出 | 结果 |
| --- | --- | --- |
| T1-F1／FUNC-01 | Recruit→DeployCompleted/AddUnit：聚落、充足资源，依次隔离招募BOY/SPR/JAV/BAT。分别扣55食／55食／55食／30金，其他资源0；各占20人口十分位，只产出1个对应ID，订单清空。实际HP/护甲/移动/攻击依次15/1/4/5～10、15/0/4/5～10、12/0/4/4～8、12/0/5/4～12。 | 通过 |
| T1-F2／FUNC-02 | Recruit/RecruitProblems：食物54、黄金29、聚落人口已满三组输入。分别返回食物或黄金不足／补给不足，详情原因区分食物、黄金、人口；调用前后完整状态JSON相同，费用、订单、单位和人口均未增加。 | 通过 |
| T1-F3／FUNC-03 | Acquire/Resolve实际攻击：小子→Infantry+3，长矛→Cavalry+3，掷矛→Flying+3、Siege远程+4。Create以隔离stats输入Cavalry|Beast、Archer|Flying、Archer|Mage|Flying，实际Bonus6/7/7；护甲5时伤害6～11／6～10／6～10。不同条目相加，复合远程只算一次。 | 通过 |
| T1-F4／FUNC-04 | Preview/Acquire/Resolve：最大生命20的目标当前9/10/11，模式分别Advantage/Normal/Normal，真实攻击事件一致；预览不改原生命/RNG。合法反击对8/18目标也为Advantage。缓存不增Revision、目标11→9→10仍逐次刷新。41/80目标首击Normal，伤后32/80，后一次独立蝙蝠攻击Advantage，首击不追溯。重复Grant仅一份被动，无主动资格；序列化克隆重建一份来源；回池清理技能及属性来源，无泄漏到后续旧单位。 | 通过 |
| T1-F5／FUNC-05 | Path/ValidatePath/FootprintCost/AttackError：移动预算4/4/4/5内可达，超一格拒绝；水格地面三兵-1、飞行蝙蝠1，蝙蝠保留Beast。距离1/2/3分别验证：小子、长矛、蝙蝠仅1合法，掷矛仅2合法，沿当前统一射程规则。 | 通过 |

关键回归：原有无生命条件的大型优势正常；三本实际反击与预览沿同一规则可用；帝国、共和国名册保持；技能所有权、缓存和对象池无残留。总部阶段升级后低阶名册保留。

## 4. 详细审查意见

结论：通过。原ART-01～04、FUNC-01～05及上述关键回归全部取得通过证据，可标记Completed。

沿用唯一实施Plan及既有独立code round1结论。本轮不产生需要新代码复审的实现差异；以真实函数行为补齐此前因其他单位目录不完整而缺失的功能验收，当前全目录ValidateCatalog通过。没有以静态检查或函数存在冒充运行结果。

实现边界保持DataApi、ResourceApi、CrownPassiveAttributes、真实攻击构建Task、统一优势/物理伤害、技能来源及池化生命周期。TargetHpBelowPercent为通用声明，旧六段规则保持默认无条件；无蝙蝠ID战斗特判、反复加减状态、平行战斗系统或手写导出产物。

工具内存探针首次出现命名空间重复，已在调用前修正；补充跨半血输入首次把第二只蝙蝠放在巨型目标的对角距离，正式入口正确拒绝，改为相邻输入后通过。此为探针输入修正，未修改产品代码。所有内存探针结束释放状态与数据作用域，没有创建验收.cs或.meta。未进入游戏，未新增本轮游戏流程log或游戏截图。

本次只维护验收与状态，不改变玩法/美术/程序现状，因此对应正式现状文档无需因状态流转重写。当前目录未接入Git，提交和推送不适用。
