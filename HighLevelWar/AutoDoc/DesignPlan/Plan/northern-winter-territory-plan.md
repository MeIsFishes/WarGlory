# 北境严寒疆域实施 Plan

## 1. 需求明确

1. 用户2026-11-06指定实施本篇，原In Design，在制定Plan前转In Progress。按正文首版字面口径，不新增北境免疫。
2. 非北境席位每次结束玩家回合结算一次；北境结束和单位行动不触发，多人局不封顶。
3. 使用实际玩家疆域OwnerAt，不使用地表换皮或观察者投影。所有北境玩家领土合并；任一占地格相交的存活单位（含自身阵营、队友、敌人、中立、飞行）只损2生命，忽略护甲/两类护盾，可致死、不反击。
4. 在批量伤害之前冻结受影响对象，批量之后沿统一死亡/经验/Channel清理；不捏造攻击者、不新增最后一击奖励。
5. 使用既有领土边界、伤害数字和死亡动画，新增本地化严寒来源标签。事件记录时采集可见性，隐藏单位身份与位置不进入无权战报和演出。
6. 本篇全部FUNC为流程log验收，ART由主代理检查资产编排；合并二本/祷告/HQ维护验收，不改变各篇判据。

## 2. 数据部分

### 2.1 涉及数据概览

| 权威数据 | 生产与消费 |
| --- | --- |
| CrownBattleState.Territory.CellOwners/OwnerAt | 既有疆域规则生产；严寒读取当前实际玩家所有者，FlushDirty后取样 |
| CrownBattleState.Units/Armies | 既有单局ECS承载；读取结束席位阵营、占地及生命，回写现有Hp |
| CrownBattleEvent与PendingLog | 既有事件/演出快照；记录损失、护盾未变化、严寒来源和可见性 |

### 2.2 原有CsvData新增字段

| 类与配置 | 字段 | 值与兼容 |
| --- | --- | --- |
| CrownFactionCsvData / CrownFactionCsvData.csv | TerritoryEndTurnLifeLoss、TerritoryDamageNameKey | Northern=2/CROWN_NORTHERN_WINTER；旧阵营=0/空，缺列默认0。非负，非零须有标签键 |

不新增Component、每轮计数、Unit状态、技能或Task。配置是阵营固有规则，与单位技能授予无关。

## 3. 游戏逻辑部分

### 3.1 原有逻辑类改动

| 入口 | 修改与边界 |
| --- | --- |
| CrownTerritoryRules（新partial文件） | ResolveEndTurnHazards：遍历有非零配置且不同于结束席位阵营的来源阵营；按当前实际OwnerAt构造池化目标名单，完整占地任一相交即加入一次；全部名单构造后再实施损失。相同阵营多玩家不重复；0配置没有新行为 |
| CrownCombatRules | ApplyLifeLoss复用池化CrownDamageEvent并调用统一ApplyDamage提交入口，专用于忽略护盾/减伤且无攻击归属的环境效果；只按实扣量记事件、Lost与死亡。批量后调用既有CollectDead，仍由原规则分发经验、取消Channel和回池；无PendingAttackDeaths虚构击杀 |
| CrownActionRules.EndTurn | 既有OwnTurnEnded被动之后、RefreshVillagePresence与胜负/换席之前调用一次。AdvanceTurn(false)也代表正式自动结束时调用一次；alreadyEnded=true避免双结算，round结束player=-1不触发 |
| CrownBattleLog | 将疆域伤害按targetKnown/拥有者捕获，不以虚构actor可见性过滤；死亡继承同目标前序可见伤害，战报用来源标签与生命损失展示 |
| CrownPresentation | 新事件复用区域伤害的时长和Hp/Shield/TemporaryShield快照应用；保留独立死亡事件，不建立攻击/弹道 |

伤害目标列表在CollectDead之前释放，不能在池化单位移除后继续访问引用。统一ApplyDamage承接普通攻击、区域伤害、严寒的损失提交，沿既有Absorb原语扩展穿盾；其必要性是现有区域魔法伤害不能满足“穿护盾且不受减伤”时的明确能力补齐；旧ApplyAreaDamage/普通攻击语义不改。

## 4. UI部分

### 4.1 原有Controller改动

| Controller | 数据与响应 |
| --- | --- |
| CrownBoardController | 读取既有CrownBattleEvent；疆域伤害保留损失数字，CrownDamageEvent.PlayHitReaction=false时跳过受击姿态/闪白/震动/虚影，数字附本地化严寒标签，不画攻击者或目标连线 |

既有View、Prefab、UiScene布局不变，不需要新增控件或重导出；显示由原反馈文本承载。CrownLocalization与zh_CN/en_US增来源键。

## 5. 美术部分

### 5.1 美术资产完整性

| 资产组 | 路径/编排 | 复用结论与检视 |
| --- | --- | --- |
| 北境疆域边界 | 既有CrownTerritoryRules投影、CrownBoard/CrownTerrain表现 | 直接复用，实际OwnerAt规则与可见边界分别核对；雪地不是判定源 |
| 伤害及死亡反馈 | CrownUnit.prefab的Feedback/HitFlash，单位各HitReaction组、既有CrownPresentation | 直接复用；严寒标签+−2与普通攻击可区分；低血致死沿既有死亡表现 |
| 严寒提示文本 | Loc_zh_CN/Loc_en_US CROWN_NORTHERN_WINTER及战报 | 新文字，无新位图；主代理检查文字、伤害与边界组合及隐藏状态 |

无新增图片/音频，也不把已有图重复列为待制作。ART-01主干case W-ART：检查边界、反馈文字/数字、受击/死亡组的引用组合、可见与隐藏状态。流程log不代替ART。

## 6. 实现顺序与Todo

1. 配置数据：扩展Faction CSV可选字段，北境2，双语来源文本。
2. 游戏规则：固定生命损失与既有统一死亡结合、实际疆域快照及回合触发，不新增Stage/System。
3. 表现与UI：现有事件可见性/日志/快照、反馈与死亡组接入。
4. 文档：更新Program/Design北境机制；本篇审查及分类合并验收。

Todo与上述对应：[ ]配置数据；[ ]规则；[ ]表现UI；[ ]文档/审查/验收。

## 7. 分类验收覆盖与合并入口

本篇ART-01→W-ART，主干，由主代理检查实际资产组合；FUNC全部主干，按以下case经CrownMenuStageEntry/GameStageEntryLauncher正常菜单→北境设置→forest-ridges战场执行。复用2026-11-06-NorthernTierTwo-MergedAcceptance.md一个正式Play会话，日志归入名册T2-01并引用本篇路径区分重号。前置a-d含代码审查全部满足才开始正式验收；本轮正式CrownUnitModelAssets.Validate已全目录通过；四个外部三本定义与模型保留，不再视为现存目录阻塞。

| 本篇原编号 | case | 操作/预期/证据 |
| --- | --- | --- |
| FUNC-01 | W-ALL | 非北境EndTurn，疆域内北境/友军/敌军/中立/飞行各−2，护盾/临盾/护甲不抵消；原疆域外不伤；日志记输入与实际HP/盾 |
| FUNC-02 | W-NORTH | 北境EndTurn及单单位行动均无严寒事件/额外生命损失 |
| FUNC-03 | W-FOOTPRINT | 2×2仅一格进入−2、整组跨两个北境玩家仍−2；按预先名单，即使首个死亡导致疆域变化也保持本批名单 |
| FUNC-04 | W-DEATH | 2HP死亡统一移除/经验与Channel取消，无反击、无虚构最后一击，盾保留至死亡快照 |
| FUNC-05 | W-MULTI-FOG | 多非北境席位连续结束各触发一次，同回合不封顶；按观察者战报/事件mask/演出过滤，无隐藏身份位置泄漏 |

回归：普通伤害吸收/魔法减伤、原回合被动顺序、祷告受伤不中断/死亡中断、熊骑欠薪不致死、经验唯一分发、退休/胜负/自动跳席；旧0字段阵营表现不变。验收专用脚本仅工具会话，若落盘须结束删除，禁止新增测试框架。框架增量默认授权，最终Review记录必要性、兼容和回归证据。


用户明确简化（2026-11-06）：只在现有池化CrownDamageEvent加PlayHitReaction bool，默认true并在回池重置。最终CrownBattleEvent以SuppressHitReaction反向传递同一选择，默认false兼容旧记录；不是新增一套表现配置。统一提交ApplyDamage仅整理原有护盾/生命损失与该标记，原减伤/回调/归属/经验边界保留。普通攻击和区域伤害默认有受击；严寒false，仅静默受击，独立死亡仍沿原流程。修订已应用，官方刷新编译0错误。定向检查通过普通盾吸收顺序、穿盾2HP损失且双盾不变、静默致死快照、同池实例回收恢复true和旧事件默认兼容；独立代码审查通过（祷告round4／严寒共享round2）。这些检查不替代本篇玩家流程和实际表现验收，后者仍待稳定编辑器窗口。

合并验收W-06/W-07实证：FUNC-01全类型（北境自身、同盟共和国、敌方帝国、中立、飞行）8目标每次各−2且不耗双盾；FUNC-02真实北境结束无事件；FUNC-03实际OwnerAt=[1,1,0,1]及[3,0,3,3]的两只2×2各一次−2；FUNC-04实际2HP目标穿盾死亡、独立死亡事件一次、无反击、统一移除；FUNC-05连续帝国/共和国结束各触发，隐藏目标Observer/Target/CellMask=10，观察者2无权，ForPlayer(2)无隐藏目标或坐标，可见目标mask15。正式证据归档本篇media/review/w-06-flow-log.md与w-07-flow-log.md。初次纯地图投影未含启动后的HQ替换，边界断言拒绝后按ActiveMap重算、真实OwnerAt复核，再执行实际回合；未修改生产规则，也未把错误夹具算作通过。

剩余收尾：死亡经验/通知唯一、祷告死亡联动及静默受击与独立死亡表现组合仍需补充回归证据，正式ART与最终Review未结。不得仅由五个FUNC局部通过提前标Completed。
最终W-08补验完成：严寒致死Died/Removed/死亡事件各1，英雄XP0→14后整轮仍14；目标死亡退款和施法者死亡无退款/无图均通过。名单快照在首个死亡中以公开Set/FlushDirty改变后续目标疆域0→1后仍按原名单伤害一次。静默UI现场读回严寒−2、Flashfalse、Idle_A，独立死亡Hit_Heavy；两段80帧录像已全部解码检视，关键原帧正式归档。普通攻击及反击默认受击、公开区域伤害默认false/正常盾吸收通过。四席位退休自动结束一次、跳过退休席位、严寒决定胜负后不BeginTurn均实际通过。正式Review已创建并复核，ART-01/FUNC-01~05及关键回归通过；先前“剩余收尾”是当时历史，现上述缺口关闭。提交/全仓清洁另行审计，不由本篇完成状态推定。