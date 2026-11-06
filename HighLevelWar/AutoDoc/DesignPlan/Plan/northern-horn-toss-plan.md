# 半猛犸巨角抛物实施 Plan

> 最终状态：本篇主干ART/FUNC与必要共享回归已实际通过，正式Review为AutoDoc/DesignPlan/Review/northern-horn-toss-review.md。原失败、修正次数及阶段记录保留，以正式Review终态为准；Git按用户整体提交授权收尾。

## 1. 需求明确

1. 用户已明确授权将In Design纳入实施；2026-11-06切换In Progress。用户现已明确“非中心对称，轴对称”，两格仍为抓取区、单目标；上下保留X、左右保留Y，沿半猛犸对应中轴线镜像完整占地且保持朝向。20SP，占一次攻击，不附加长矛攻击；允许友敌、飞行、多格，禁止自身与建筑。
2. 先选择上/下/左/右，再从该侧紧邻两格相交单位选择目标；确认前展示抓取区、目标全占地和最终全占地。非法落点不得消费或造成伤害。完整落地后12～20物理伤害，跨过路径障碍而不撞击路径单位。
3. 原6.1为流程log验收，FUNC-01～05全为主干；ART-01～02由主代理检查实际资产编排，并检查动态抛投。与名册、冰冻/祷告中断合并正式StageGroup验收，分类case分别记录。

## 2. 数据部分

### 2.1 原有数据改动

| 数据 | 改动与唯一来源 |
| --- | --- |
| CrownSkillCsvData / CrownAttackCsvData行 | northern-horn-toss，Other类型，20SP/UsesAttackAction，IconKey=Crown_Skill_NorthernHornToss；Other的AttackId/TargetTask/PreviewTargetTask保持空，EffectBlackboard提供TossImpactAttackId=Northern_HalfMammoth_HornImpact；该载荷SkillOnly、物理12～20，禁止作为普通攻击候选 |
| TaskContextCrownSkill | 方向及落点由所选Cell与完整Footprint即时推导，查询、预览、确认分别重算；池回收清除，不在UI存第二份权威结果 |
| CrownBattleEvent | 增加通用位移起止格及是否抛物标记，既有事件复制/清理路径同步；默认无位移，旧事件表现不变 |
| Loc双语表 / 模型行 | 四向、无可抓目标、无落点原因；Northern_HalfMammoth_HornToss映射正式技能动作组 |

## 3. 游戏逻辑部分

### 3.1 原有逻辑与最小扩展

| 入口 | 确定实现 |
| --- | --- |
| CrownSkillRules及技能Task | 保留Other现有不运行目标Task契约：专用CastCell节点共用四向邻接查询，并按所选交叉格执行纯只读目标/落点校验，通过Problem与HintCells返回；UI调用同一只读规则取得完整目标和落点。Effect节点用EffectBlackboard的TossImpactAttackId重新校验后提交。新增两最小节点已由task_checker确认现有节点不足，主代理核对并采用Cell语义。AiAction当前已有通用CastCells候选格枚举，每格调用Error，合法才执行，直接复用，不特判技能ID；原Other/Instant技能回归 |
| CrownBoardRules.Footprint / FootprintCost / Occupant | 完整矩形抓取与落点校验，包含地图、地形、建筑、其他单位及施法者；仅忽略目标原位置，保留朝向。项目Y向下、锚点为左下，左右镜像锚点为(2*cx+cw-tx-tw, ty)，上下为(tx, 2*cy-ch-ty+th)，验收文档Y向上坐标先转换至图内 |
| CrownCombatRules | 增加通用技能冲击入口，以CrownAttackData.Acquire/Process结算既有物理载荷、护甲/盾/骰子/死亡事件；不走普通攻击射程、阵营过滤或反击，不复制伤害公式。只有确认所有条件后，先提交位置并Notify(Position)，再冲击伤害及CollectDead |
| CrownUnitChanges / CrownChannelRules | 使用现有Position通知立即重验祷告及施工，保留对应退款；不直接改Owner或跳过资源/位置通知 |
| CrownPresentation | 在既有战斗事件消费与单位表现中使用位移起止和弧线插值；不另建移动模拟器，目标仍使用自身正式模型/尺度，结束恢复正常表现 |

通用冲击和事件位移为必要框架缺口，策划案流程默认授权；局部增量、默认值兼容，回归普通攻击、反击、治疗、投射物和正常移动，最终Review记录契约及证据。

## 4. UI部分

### 4.1 原有UI改动

| View | 控件改动 |
| --- | --- |
| CrownBoardView / CrownSkillItemView | 无新增静态控件，复用四向邻格提示、既有技能确认/取消及动态CellHint |

| Controller | 数据与响应 |
| --- | --- |
| CrownBoardController技能交互/CombatPreview | 选择技能后先显示四个方向提示；点方向进入该侧抓取区，再点合法目标进入确认，取消回退。方向只作为Controller交互状态，换单位/技能、取消、关闭或Revision变化清除；最终action.Destination提交抓取区与目标占地交叉格，执行从该格重建唯一方向，不依赖UI残留。只读取规则结果，动态Hint回池；区分抓取/目标/落点色形，2×2全四格 |
| CrownSkillItemController | 读取费用/冻结/攻击行动条件；确认交CrownActionRules.Execute重验 |

无新增页面、Prefab静态层级或UiScene变更；禁止运行时拼装静态方向页面。

## 5. 美术部分

### 5.1 美术资产完整性

| 资产组 | 候选实际资产及复用结论 | 缺口与处理 |
| --- | --- | --- |
| 半猛犸巨角动作 | Assets/Resources/Crown/Data/Animations/Northern_HalfMammoth/Northern_HalfMammoth_HornToss.asset及Art/Units/FlatFrames/Northern_HalfMammoth/Crown_NOR_MAM_Pose_09.png | 已制作本体抬角姿态，接入动作事件；不复用长矛刺击，检查武器握持、体型及镜像 |
| 范围与落点 | CrownCellHintView既有范围/目标方格 | 复用同一动态条目，新增色形组合及全占地编排，不新增图片 |
| 抛投与落地 | 既有目标单位模型可复用；Shared_Effects现有Arcane/Holy/Healing均不符物理落地 | 新增六帧独立灰尘碎石落地效果Northern_HornToss_Impact，运行Resources/Crown/Art/Effects/Northern_HornToss/，源ArtSources/Animations/Originals同镜像，正式动画Data/Animations/Northern_HornToss_Impact.asset，冲击载荷Impact映射该组；目标自身模型弧线表现 |
| 技能图标 | 现有Catapult图标机械攻城语义不符 | 新增Crown_Skill_NorthernHornToss，巨角将轮廓抛至对侧，深海军蓝铺满、无边框文字，遵循edit-unit-ability/icons.md；Resources/Crown/Art/Skills/运行图，ArtSources/General/Originals同镜像原图，按实际UI显示尺寸导入并刷新索引 |

## 6. 实现顺序与Todo

1. [x] 扩展位移事件/Context生命周期，兼容旧事件与对象池。
2. [x] 配置技能、SkillOnly冲击载荷、双语文本及Task图；独立Task复用检查与正式转换。
3. [x] 实现完整占地镜像/原子确认、通用冲击、Notify及现有AI接入。
4. [x] 修改既有Controller两阶段方向/目标选择与全占地确认提示。
5. [x] 接入巨角正式动作、目标弧线、新增图标及六帧物理落地效果；主代理完整编排和多帧检查，覆盖暂停/跳过/目标死亡/战局卸载/回池，结束位置及朝向一致。
6. [x] 编译与独立代码审查；主代理正式StageGroup合并验收，更新技能CSV约束、Task节点/Context/图集及半猛犸正式单位文档、Program/Design/Art现状，删除临时验收脚本及专用附属文件。

## 7. 分类验收覆盖

### 7.1 美术资产主干

| 原编号 | case | 检视与通过条件 |
| --- | --- | --- |
| ART-01 | HORN-ART-PREVIEW | 既有Board/CellHint动态编排：四方向、两格抓取、目标全占地、镜像落点和不可用提示清晰可辨；1×1与2×2均实际检查 |
| ART-02 | HORN-ART-MOTION | 半猛犸_HornToss正式动作、目标自身模型与Shared物理命中组合；巨角发力、武器不串招、目标体量及落地正确，多帧动态证据检查 |

### 7.2 程序功能主干

| 原编号 | case | 正式流程log验证 |
| --- | --- | --- |
| FUNC-01、02 | HORN-MIRROR | 按文档坐标转换后实际施放1×1和2×2，落点分别(0,-1)/(0,-2)，20SP及一次攻击；确认12～20基础物理载荷、实际护甲/盾结算 |
| FUNC-03 | HORN-REJECT | 越界、地形、建筑、部分占地被占及确认前新障碍均拒绝，无扣费/行动/位置/伤害 |
| FUNC-04、05 | HORN-RELATIONS | 四方向友敌/飞行/多格，跨障碍，无路径单位伤害，友军受同一冲击；祷告位移即时取消退款，正常移动/攻击回归 |

正式入口GameStageEntryLauncher→CrownMenuStageEntry→CrownBattleStageGroup；与其他已通过a～d篇共享会话及日志，每篇保留原编号。无长期测试模块，正式Review独立记录两类结论与框架变更。



首次正式验收加载失败：HornImpact非治疗MinRange错误填0，被标准Validate拒绝未注册；修正1改1，代码round2后从正式入口重验。冲击入口不依据该射程筛选，玩法轴对称范围仍只由抓取规则决定，不改通用CSV约束。

验收修正趟次2：retry1录像中原单位详情挡住左侧完整落点/落地，本趟复用既有UnitPanel，抛投选择或待确认时暂隐藏（技能栏是Viewport独立子树，保留）；确认卡强制沿原horizontal450右侧编排，其他调用默认仍原布局；确认后清除选择以让完整飞行/落地可见；取消回正常详情。仅两个Controller差异，基线NorthernHornRetry2Baseline，code round3后复验，不新建静态UI或另一取景机制，不改规则数值，不追加第三趟。

