# 正教牧师祷告实施 Plan

> 最终状态：本篇主干ART/FUNC与必要共享回归已实际通过，正式Review为AutoDoc/DesignPlan/Review/northern-prayer-review.md。原失败、修正次数及阶段记录保留，以正式Review终态为准；Git按用户整体提交授权收尾。

## 1. 需求明确

1. 用户明确允许In Design进入实施；2026-11-06由In Design切换In Progress，首次实施。绑定Northern_OrthodoxPriest，技能northern-prayer。
2. 20SP、友方含自己、完整占地最短曼哈顿距离≤3；占攻击并锁移动，从N到N+1己方回合开始，常规SP恢复前单体20～30治疗，不超生命上限，不回盾。使用既有治疗载荷与随机入口。允许满血友军起唱；到期已满血时正常结束并消耗原费用，实际治疗0不退款，不因现有即刻治疗的满血拒绝而卡住Channel；在同一治疗规则新增明确允许零实际收益的持续完成入口，仍用原Healing载荷Process/事件，不复制结算。
3. 每次实际位移/死亡/转属即时重验；目标一旦离距取消，返回不恢复；牧师移动/死亡/转属、目标死亡/转敌取消。仅受伤不中断；存活牧师退款原支付SP至当前上限，不返行动。吟唱期间及完成/取消所在己方开始不恢复SP，下一正常回合恢复。
4. 按原6.1流程log验收全部FUNC-01～05；ART-01检查实际人物/目标标识/范围/连线/治疗及中断提示编排，不以日志代替品质。与二本名册及经济/维护合并正式StageGroup会话。

## 2. 数据部分

### 2.1 原有运行时状态扩展

| 原有类 | 字段与职责 | 生命周期与兼容 |
| --- | --- | --- |
| CrownChannelState | Kind（默认施工、祷告）、CasterOwner、TargetOwner、PaidSp、AttackId；已有TargetUnitId/OriginCell/ReadyOwnTurn/SkillId继续共用 | 单位Channel唯一持续施法状态，Copy/战斗事件与序列化沿原路径，旧施工默认值行为不变 |
| CrownUnitState | SpRecoveryBlockedOwnTurn（默认0） | 记录祷告完成或取消当次所属回合禁止回复，含跨回合中止；不另建计时器 |

### 2.2 原有配置增加行

| 配置 | 内容 |
| --- | --- |
| CrownSkillCsvData.csv | northern-prayer：Heal、20SP、UsesAttackAction、CrownSkillCastCells友军范围0～3/WoundedOnly=false、独立即时效果图、既有CrownChannelAnimation与PrayerChannel请求组 |
| CrownAttackCsvData.csv | Northern_OrthodoxPriest_Prayer：Healing20～30，0～3，SkillOnly，Shared_Effects_HealingImpact；登记到牧师AttackIds且SkillOnly=true，由现有Select/Grid过滤普通攻击/治疗/反击候选 |
| Loc_zh_CN/Loc_en_US.csv | 技能效果/中断退款/吟唱目标说明；新增Crown_Skill_NorthernPrayer祷告图标（双手祈祷与十字架，单体语义，不冒用群体治疗波图标） |

## 3. 游戏逻辑部分

### 3.1 原有规则改动

| 入口 | 确定改动 |
| --- | --- |
| CrownChannelRules | BeginPrayer验证并登记状态；Validate按Kind区分，施工沿原行为，祷告校验原拥有者、目标阵营/生命和完整占地距离；Cancel祷告清状态并按存活/支付额退款；CompleteDuePrayer在本回合SP恢复前调用实际治疗入口，清状态但保留当前恢复阻塞 |
| CrownEconomyRules.BeginTurn / CrownEconomyRules.BeginTurn自然SP恢复分支 | 在恢复循环前完成到期祷告；仅此自然恢复分支检查Channel与阻塞OwnTurn，不影响科技/英雄主动恢复。成功时记录完成OwnTurn，取消时记录施法者当前OwnTurn（敌方回合取消不阻塞随后新OwnTurn）；退款按实际已支付额至当前SP上限，不通过Restore。池回收与Copy清零/保留对应字段，旧施工行为不变 |
| CrownUnitChanges.Notify / CrownActionRules / CrownCombatRules死亡 | 每次真实Position提交后调用Validate，死亡沿CollectDead钩子；新增公开ChangeOwner入口先取消施法者或已转敌目标关系再转属并发Ownership通知，禁止调用者任意改Owner；旧生成/编辑器预置不属于战斗转属。查询/AI代理不修改生产Channel |
| 即时效果Task | 最小登记节点TaskOnceCrownPrayer，调用BeginPrayer，不等待、不扣第二次SP，Context仍TaskContextCrownSkill；Task checker先审查是否现有节点可复用 |
| CrownSkillRules.AiAction | Heal沿原友军选择；吟唱不可重复，不免费施放，目标不合法拒绝，无额外AI调度 |

必要框架缺口为现有施工Channel只认识脚手架，没有持续目标/退款/完成治疗；在同一Channel内补类型和生命周期，不建立平行Channel。配置/状态增量兼容既有施工与存档默认；回归施工、取消及原治疗。策划案流程已授权所需框架整合。

## 4. UI部分

### 4.1 原有UI表现改动

| Controller | 已有来源与响应 |
| --- | --- |
| CrownBoardController及单位Controller | 从Channel状态在既有RefreshGrid/选择刷新中读取可见Channel目标，复用ExtraHint与CrownCellHintController.ChainGeometry画施法者到目标的单线；选中牧师显示射程3与目标标号，自身用目标标识不画零长线，目标不可见不泄漏位置；Channel清除/选择变化沿每次hint回池撤销；详情显示目标名与中止退款说明；渲染不启动效果或第二份Task |
| CrownSkillItemController | 现有技能费用/行动/吟唱可用性提示读取规则 |

CrownBoardView/CrownCellHintView不变，无新增静态控件、Prefab或UiScene；只在上述既有绘制层按状态输出，不运行时拼装静态页面。完成生命恢复事件沿原治疗Impact路由。

## 5. 美术部分

### 5.1 美术资产完整性检查

| 资产组 | 候选实际路径 | 判断与处理 |
| --- | --- | --- |
| 牧师身份与姿态 | DesignPlan/media/2026.11.06/northern-unit-roster/orthodox-priest-idle-v1.png | 仅原画、缺正式帧；复用单张完整吟唱姿态（用户最新要求），深蓝袍、高冠、十字架法器、紧凑比例 |
| 治疗特效 | 正式Shared_Effects_HealingImpact动画；当前无语义相符的祷告图标 | 治疗Impact沿实际现有资源复用，检查十二帧流动及目标Impact，不烘入人物；图标新增Crown_Skill_NorthernPrayer（源图ArtSources/General/Originals/Crown/Art/Skills/，运行Resources同镜像） |
| 范围/单体目标/连线 | 现有技能范围和Board绘制 | 复用既有颜色与线段入口，明确一条施法者到目标，不误示群疗；自身目标用单体标识 |

### 5.2 新增人物资产

单张完整透明吟唱姿态，和牧师待机同角色/画布/服饰/武器/透视；源图ArtSources/Animations/Originals/Crown/Art/Units/FlatFrames/Northern_OrthodoxPriest/，正式运行同Resources镜像。PrayerChannel正式SkillAction单帧，无事件/投射物/运动Task；CrownChannelAnimation支持任意非空帧序列，祷告保持Frame=0，原施工双帧节奏不变。由官方Editor直接序列化正式.asset，导出器生成运行帧，所有姿态及镜像同尺度检视。

## 6. 实现顺序与Todo

1. [x] 扩展Channel状态与单位SP恢复阻塞字段及Copy/旧施工兼容。
2. [x] 配置祷告技能/载荷/双语文本及Task图方案，经Task checker后创建最小节点与正式转换产物。
3. [x] 接入Begin/Validate/Cancel/回合完成与实际变化通知，复用治疗结算、消费和原AI技能入口。
4. [x] 既有Controller只读显示祷告目标/范围/连线/退款提示。
5. [x] 复用单张吟唱姿态并官方序列化动画/模型映射，复用治疗Impact/图标；正式导出及检视。
6. [x] 编译、代码审查、主代理正式StageGroup合并验收，更新Task/单位及Program/Design/Art现状文档，删除一次性验收脚本。

## 7. 分类验收覆盖

### 7.1 美术资产

| 原编号 | 主干case | 资产/编排与通过条件 |
| --- | --- | --- |
| ART-01 | PRAYER-ART | 牧师单张吟唱帧、PrayerChannel正式映射、单体连线/范围/头像提示、成功治疗Impact及中断文本；统一尺度及镜像检查完整身份与握持，完整目标标记非群疗，特效多帧独立流动 |

### 7.2 程序功能

| 原编号 | 主干case | 正式流程log操作与结果 |
| --- | --- | --- |
| FUNC-01 | PRAYER-COMPLETE | 实际技能施放20→0、占攻击锁移动；N+1开始一次20～30恢复、最大HP/盾边界；友军/自己和多格边缘距离3 |
| FUNC-02 | PRAYER-MOVE | 实际逐次移动目标到距离4再返回，首次离开取消退款≤20且不复活Channel；重复施放/非法目标不消费 |
| FUNC-03 | PRAYER-INTERRUPT | 位移牧师、目标死亡/转敌、牧师转属均取消；原行动不返，满SP上限退款；存档往返保持目标/费用/时间 |
| FUNC-04 | PRAYER-RECOVERY | 单纯受伤存活不中断，吟唱与完成当次均不恢复，下一己方恢复5；跨玩家回合不推进 |
| FUNC-05 | PRAYER-DEATH | 牧师死亡后目标无治疗、无死者可用退款；回收无残留Task/资源/连线 |

共享主干回归：原施工双姿态/取消/完成、原治疗与出生SP、单位控制权/位移/死亡通知、AI合法施法。所有编号通过才Completed；美术与功能分别记录。正式入口为GameStageEntryLauncher→CrownMenuStageEntry→CrownBattleStageGroup；首次验收与失败回路遵守原流程次数。

验收修正趟次1（共享施工回归）：两个动画并发等待同一未加载Sprite时，既有UniTask.Preserve只缓存完成结果而不支持挂多个未完成continuation。ResourceManager.FrameAnimation以既有UniTaskCompletionSource扇出同一加载结果，公开ResourceApi/租约/格式不改，保留失败与取消、代次和临时持有。既有FrameAnimationVerification新增确定未完成状态的双消费者回归；round2一次复审后重验Prayer+Will施工和资源回归。基线两源码另存NorthernTierThree-SourceBaseline。祷告单位JsonUtility序列化往返与深Copy不等同完整存档系统，后者项目无现成保存入口，不虚构。

验收修正趟次2（ART-01）：选中牧师的实际金色范围和单体连线已显示，离开后退款与断线也成立，但旧浮字仅+20SP，状态LastMessage中的“祷告中止”解释未呈现。复用SP恢复事件和原单位浮字：新增可选SpFeedbackLocKey，Cancel填已有CROWN_PRAYER_INTERRUPTED，原浮字按键格式化数值；旧事件不填仍+N SP。无单位/技能ID分支，无新UI控件/监听，不改退款数值与生命周期。基线NorthernPrayerRetry2Baseline，代码round3及正式复验后结案；不自动启动第三趟。

独立一致性候选（未应用）：只读追踪发现CrownPlayerUnitsListener消费UnitChanges，但CrownPlayerEntities.UpdateUnits过滤中不含Ownership。AutoDoc/Temp/2026-11-06-Northern-Ownership-Index.patch为两行候选，git apply --check通过，生产源码未改。现有运行消费者检索显示该派生列表没有直接战斗规则读取方；权威State.Units/Owner与本篇退款判断独立，不将其当作已实测的祷告失败。保留原验收修正1/2，不自动开启第三趟；待有编辑器窗口时按实际影响独立核对。


用户新增要求（2026-11-06）：祷告不需要双姿态，改为单一持续姿态。修订已应用：正式asset经官方Editor保留Channel_A单帧，Channel_B运行图与独立源图及派生登记已清理。编译0错误；原施工五等级141项检查通过；祷告单帧四个时间步均保持Frame0。取消回收探针8项通过；W-06正式玩家命令验证目标转属即时取消退款且行动不返、转回不续唱，其他玩家流程仍待补证。原施工双帧及既有retry1/2历史不变。本轮是明确需求变更，不把旧失败回路重置或自动追加第三趟。


W-07合并实测补证：实际完整Skill命令支付20SP，非北境回合严寒伤害不取消、SP仍0；同盟目标在己方回合沿生产Path和Wait命令从8,7移到8,10，首次距离4立刻取消并退20SP，牧师Acted仍true；使用剩余移动返回8,9（距离3）仍Channel=null、无额外SP。覆盖FUNC-02；与W-06目标转属取消共同补FUNC-03，不代替施法者强制位移、死亡或完成时序。共享证据见严寒review/w-07-flow-log.md。后续完整治疗补验脚本进入前发现原对局已切换，未执行其操作，不将此视为功能失败或第三趟修正。
最终合并验收结案：其余完成、自疗、死亡、受伤/SP、施法者强制位移及AI流程已由本任务补齐，详见正式northern-prayer-review.md；Prayer标Completed。上文各阶段待补证文字保留为历史时点，不表示最终仍缺验。单姿态8项及施工141项沿既有证据复核，无生产改动。
